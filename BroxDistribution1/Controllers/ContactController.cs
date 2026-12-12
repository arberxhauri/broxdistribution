using System.Text;
using BroxDistribution.Models;
using BroxDistribution.Repositories;
using BroxDistribution.Seo;
using BroxDistribution.Services;
using BroxDistribution1.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace BroxDistribution.Controllers
{
    /// <summary>"Open a trade account" form at /contact, and its thank-you page.</summary>
    [Route("contact")]
    public class ContactController : Controller
    {
        // A form filled in faster than this was not filled in by a human.
        private static readonly TimeSpan MinimumFillTime = TimeSpan.FromSeconds(3);

        private readonly GraphMailSettings _mail;
        private readonly ContactRepository _contactRepository;
        private readonly IEmailService _emailService;
        private readonly ContactEmailBuilder _emails;
        private readonly SpamGuard _spamGuard;
        private readonly TurnstileVerifier _turnstile;
        private readonly WineCatalogue _catalogue;
        private readonly ILogger<ContactController> _logger;

        public ContactController(
            IOptions<GraphMailSettings> mailOptions,
            ContactRepository contactRepository,
            IEmailService emailService,
            ContactEmailBuilder emails,
            SpamGuard spamGuard,
            TurnstileVerifier turnstile,
            WineCatalogue catalogue,
            ILogger<ContactController> logger)
        {
            _mail = mailOptions.Value;
            _contactRepository = contactRepository;
            _emailService = emailService;
            _emails = emails;
            _spamGuard = spamGuard;
            _turnstile = turnstile;
            _catalogue = catalogue;
            _logger = logger;
        }

        /// <param name="wine">A wine's slug; pre-fills the message with that wine.</param>
        [HttpGet("")]
        public async Task<IActionResult> Index(string? wine)
        {
            var model = new ContactForm();

            var lookup = string.IsNullOrWhiteSpace(wine) ? null : await _catalogue.FindBySlugAsync(wine);
            if (lookup is not null)
            {
                PrefillWine(model, lookup.Wine);
            }

            SpamGuard.EnsureDeviceId(HttpContext);
            return ContactView(model);
        }

        [HttpPost("")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ContactForm model)
        {
            ModelState.Remove(nameof(ContactForm.ReplyMessage));

            var clientIp = SpamGuard.GetClientIp(HttpContext);
            var deviceId = SpamGuard.EnsureDeviceId(HttpContext);

            // Bots fill every field they can see, including the hidden one, and they
            // post the form the moment they load it. Either way we accept the request
            // and quietly throw it away, so the sender never learns it was caught.
            if (!string.IsNullOrWhiteSpace(Request.Form["website"]))
            {
                _spamGuard.RecordBotSignal(clientIp, model.Email, deviceId, "Honeypot field filled");
                return RedirectToAction(nameof(ThankYou));
            }

            if (SubmittedTooFast())
            {
                _spamGuard.RecordBotSignal(clientIp, model.Email, deviceId, "Form submitted faster than a human can type");
                return RedirectToAction(nameof(ThankYou));
            }

            var guard = await _spamGuard.CheckAsync(clientIp, model.Email, deviceId);
            if (guard.Verdict == SpamVerdict.Blocked)
            {
                return Redirect("/");
            }

            if (guard.Verdict == SpamVerdict.Throttled)
            {
                ModelState.AddModelError("", guard.Message);
                return ContactView(model);
            }

            if (!BusinessTypes.IsValid(model.BusinessType))
            {
                ModelState.AddModelError(nameof(ContactForm.BusinessType), "Please choose a business type from the list.");
            }

            if (!ModelState.IsValid)
            {
                return ContactView(model);
            }

            // Cloudflare Turnstile, when configured. Invisible to real visitors, but a
            // script driving the form cannot produce a valid token.
            var turnstileToken = Request.Form[TurnstileVerifier.FormFieldName].FirstOrDefault();
            if (!await _turnstile.VerifyAsync(turnstileToken, clientIp))
            {
                _spamGuard.RecordBotSignal(clientIp, model.Email, deviceId, "Failed Turnstile verification");
                ModelState.AddModelError("", "We could not verify that you are a real visitor. Please reload the page and try again.");
                return ContactView(model);
            }

            if (string.IsNullOrWhiteSpace(_mail.SenderUpn) || string.IsNullOrWhiteSpace(_mail.AdminToEmail))
            {
                _logger.LogError("GraphMail SenderUpn or AdminToEmail is not configured");
                ModelState.AddModelError("", "We could not send your message right now. Please call or email us instead.");
                return ContactView(model);
            }

            // Counted before sending, not after, so a failing mail server cannot be used
            // to hammer the form for free.
            await _spamGuard.RecordAsync(clientIp, model.Email, deviceId);

            try
            {
                model.SubmittedAt = DateTime.UtcNow;
                model.Postcode = model.Postcode?.Trim().ToUpperInvariant();
                await _contactRepository.AddAsync(model);

                await _emailService.SendEmailAsync(_mail.AdminToEmail, ContactEmailBuilder.AdminSubject(model), _emails.AdminHtml(model));
                await _emailService.SendEmailAsync(model.Email, ContactEmailBuilder.ConfirmationSubject, _emails.ConfirmationHtml(model));

                return RedirectToAction(nameof(ThankYou));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not store or send a trade enquiry");
                ModelState.AddModelError("", "There was a problem sending your message. Please try again later.");
                return ContactView(model);
            }
        }

        [HttpGet("thank-you")]
        public IActionResult ThankYou()
        {
            this.SetSeo(PageSeo.ThankYou());
            return View();
        }

        private IActionResult ContactView(ContactForm model)
        {
            ViewData["FormRenderedAt"] = DateTime.UtcNow.Ticks.ToString();
            ViewData["TurnstileSiteKey"] = _turnstile.IsEnabled ? _turnstile.SiteKey : "";
            this.SetSeo(PageSeo.Contact());
            return View("Index", model);
        }

        private static void PrefillWine(ContactForm model, Wine wine)
        {
            model.WineName = WineDisplay.Name(wine);
            model.WineBrand = WineDisplay.Producer(wine);
            model.WineCategory = wine.Category;
            model.WineYear = wine.Year > 0 ? wine.Year : null;
            model.WineCountry = wine.Region ?? wine.Country;

            var message = new StringBuilder();
            message.AppendLine("Please send trade pricing and availability for:");
            message.AppendLine();
            message.AppendLine($"Wine: {model.WineName}");
            if (!string.IsNullOrEmpty(model.WineBrand)) message.AppendLine($"Producer: {model.WineBrand}");
            if (model.WineYear.HasValue) message.AppendLine($"Vintage: {model.WineYear}");
            message.AppendLine();
            message.AppendLine("Estimated cases per month: ");
            model.Description = message.ToString();
        }

        /// <summary>
        /// True when the form was posted before a person could realistically have
        /// filled it in. A missing or unreadable timestamp is left to the rate limits.
        /// </summary>
        private bool SubmittedTooFast()
        {
            var stamp = Request.Form["formRenderedAt"].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(stamp) || !long.TryParse(stamp, out var ticks))
            {
                return false;
            }

            var elapsed = DateTime.UtcNow - new DateTime(ticks, DateTimeKind.Utc);
            return elapsed < MinimumFillTime;
        }
    }
}
