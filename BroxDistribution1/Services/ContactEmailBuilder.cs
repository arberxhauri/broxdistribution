using System.Net;
using System.Text;
using BroxDistribution.Models;
using BroxDistribution.Seo;
using Microsoft.Extensions.Options;

namespace BroxDistribution.Services
{
    /// <summary>HTML bodies for the trade enquiry emails. Every visitor value is HTML-encoded.</summary>
    public sealed class ContactEmailBuilder
    {
        private readonly BusinessOptions _business;

        public ContactEmailBuilder(IOptions<BusinessOptions> business)
        {
            _business = business.Value;
        }

        public static string AdminSubject(ContactForm model) =>
            !string.IsNullOrEmpty(model.WineName)
                ? $"Trade price request: {model.WineName}"
                : "New trade account enquiry";

        public const string ConfirmationSubject = "Thank you for contacting Brox Distribution";

        public string AdminHtml(ContactForm model)
        {
            var body = new StringBuilder();
            body.AppendLine("<!DOCTYPE html><html><head><style>");
            body.AppendLine("body { font-family: Arial, sans-serif; line-height: 1.6; color: #333; }");
            body.AppendLine(".container { max-width: 600px; margin: 0 auto; padding: 20px; }");
            body.AppendLine(".header { background: #1c1c1e; color: #FF5722; padding: 20px; text-align: center; }");
            body.AppendLine(".content { background: #f8f9fa; padding: 30px; margin-top: 20px; }");
            body.AppendLine(".field { margin-bottom: 15px; } .field-label { font-weight: bold; color: #1c1c1e; }");
            body.AppendLine(".wine-info { background: #fff; border-left: 4px solid #FF5722; padding: 15px; margin: 20px 0; }");
            body.AppendLine(".message-box { background: #fff; padding: 20px; margin-top: 20px; border: 1px solid #ddd; }");
            body.AppendLine("</style></head><body><div class='container'>");
            body.AppendLine($"<div class='header'><h2>{Enc(AdminSubject(model))}</h2></div>");
            body.AppendLine("<div class='content'>");

            body.AppendLine("<h3 style='color: #1c1c1e;'>Contact information</h3>");
            Field(body, "Name", model.Name);
            body.AppendLine($"<div class='field'><span class='field-label'>Email:</span> <a href='mailto:{Enc(model.Email)}'>{Enc(model.Email)}</a></div>");
            Field(body, "Phone", model.PhoneNumber);
            Field(body, "Company", model.Company);
            Field(body, "Business type", BusinessTypes.Label(model.BusinessType));
            Field(body, "Postcode", model.Postcode?.Trim().ToUpperInvariant());

            if (!string.IsNullOrEmpty(model.WineName))
            {
                body.AppendLine("<div class='wine-info'>");
                body.AppendLine("<h3 style='color: #FF5722; margin-top: 0;'>Wine</h3>");
                Field(body, "Wine", model.WineName);
                Field(body, "Producer", model.WineBrand);
                Field(body, "Category", model.WineCategory);
                Field(body, "Vintage", model.WineYear?.ToString());
                Field(body, "Origin", model.WineCountry);
                body.AppendLine("</div>");
            }

            body.AppendLine("<div class='message-box'><h3 style='color: #1c1c1e; margin-top: 0;'>Message</h3>");
            body.AppendLine($"<p>{Enc(model.Description).Replace("\n", "<br/>")}</p></div>");
            body.AppendLine($"<p style='margin-top: 20px; color: #666; font-size: 12px;'>Submitted at: {model.SubmittedAt:yyyy-MM-dd HH:mm:ss} UTC</p>");
            body.AppendLine("</div></div></body></html>");
            return body.ToString();
        }

        public string ConfirmationHtml(ContactForm model)
        {
            var body = new StringBuilder();
            body.AppendLine("<!DOCTYPE html><html><head><style>");
            body.AppendLine("body { font-family: Arial, sans-serif; line-height: 1.6; color: #333; }");
            body.AppendLine(".container { max-width: 600px; margin: 0 auto; padding: 20px; }");
            body.AppendLine(".header { background: #1c1c1e; color: #FF5722; padding: 30px; text-align: center; }");
            body.AppendLine(".content { background: #faf8f5; padding: 40px; margin-top: 20px; }");
            body.AppendLine(".wine-summary { background: #fff; border-left: 4px solid #FF5722; padding: 20px; margin: 20px 0; }");
            body.AppendLine(".footer { text-align: center; padding: 20px; color: #666; font-size: 12px; }");
            body.AppendLine("</style></head><body><div class='container'>");
            body.AppendLine("<div class='header'><h1 style='margin: 0; font-size: 28px;'>BROX DISTRIBUTION</h1>");
            body.AppendLine("<p style='margin: 10px 0 0 0; font-size: 14px; letter-spacing: 2px;'>ITALIAN WINE DISTRIBUTION</p></div>");

            body.AppendLine("<div class='content'>");
            body.AppendLine($"<h2 style='color: #1c1c1e;'>Thank you, {Enc(model.Name)}!</h2>");
            body.AppendLine("<p>We have received your enquiry and our team will review it shortly.</p>");

            if (!string.IsNullOrEmpty(model.WineName))
            {
                body.AppendLine("<div class='wine-summary'><h3 style='color: #FF5722; margin-top: 0;'>Your wine enquiry</h3>");
                body.AppendLine($"<p style='font-size: 18px; margin: 10px 0;'><strong>{Enc(model.WineName)}</strong></p>");
                if (!string.IsNullOrEmpty(model.WineBrand))
                    body.AppendLine($"<p style='margin: 5px 0;'>Producer: {Enc(model.WineBrand)}</p>");
                if (model.WineYear.HasValue)
                    body.AppendLine($"<p style='margin: 5px 0;'>Vintage: {model.WineYear}</p>");
                body.AppendLine("</div>");
            }

            body.AppendLine("<p>We will reply within one business day with pricing and availability.</p>");
            body.AppendLine("<p style='margin-top: 30px;'>Best regards,<br/><strong>The Brox Distribution Team</strong></p></div>");
            body.AppendLine("<div class='footer'>");
            body.AppendLine($"<p>{Enc(_business.Name)} | {Enc(_business.Locality)}, UK</p>");
            body.AppendLine($"<p>Email: {Enc(_business.Email)} | Phone: {Enc(_business.TelephoneDisplay)}</p>");
            body.AppendLine("</div></div></body></html>");
            return body.ToString();
        }

        private static void Field(StringBuilder body, string label, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                body.AppendLine($"<div class='field'><span class='field-label'>{label}:</span> {Enc(value)}</div>");
            }
        }

        private static string Enc(string? value) => WebUtility.HtmlEncode(value ?? "");
    }
}
