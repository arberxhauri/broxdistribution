// Services/TurnstileVerifier.cs
using System.Text.Json;
using BroxDistribution1.Models;
using Microsoft.Extensions.Options;

namespace BroxDistribution1.Services
{
    /// <summary>
    /// Checks the Cloudflare Turnstile token that the contact form posts. Turnstile is
    /// invisible to real visitors but has to be solved by whatever is driving a script,
    /// which is the one thing rate limiting alone cannot do.
    /// </summary>
    public class TurnstileVerifier
    {
        private const string VerifyUrl = "https://challenges.cloudflare.com/turnstile/v0/siteverify";
        public const string FormFieldName = "cf-turnstile-response";

        private readonly HttpClient _http;
        private readonly TurnstileSettings _settings;

        public TurnstileVerifier(HttpClient http, IOptions<TurnstileSettings> settings)
        {
            _http = http;
            _settings = settings.Value;
        }

        public bool IsEnabled =>
            !string.IsNullOrWhiteSpace(_settings.SiteKey) &&
            !string.IsNullOrWhiteSpace(_settings.SecretKey);

        public string SiteKey => _settings.SiteKey;

        public async Task<bool> VerifyAsync(string? token, string clientIp)
        {
            if (!IsEnabled)
                return true;

            if (string.IsNullOrWhiteSpace(token))
            {
                Console.WriteLine("🔐 Turnstile token missing from submission");
                return false;
            }

            try
            {
                var payload = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["secret"] = _settings.SecretKey,
                    ["response"] = token,
                    ["remoteip"] = clientIp
                });

                var response = await _http.PostAsync(VerifyUrl, payload);
                var body = await response.Content.ReadAsStringAsync();

                using var document = JsonDocument.Parse(body);
                var success = document.RootElement.TryGetProperty("success", out var flag) && flag.GetBoolean();

                if (!success)
                    Console.WriteLine($"🔐 Turnstile rejected a submission: {body}");

                return success;
            }
            catch (Exception ex)
            {
                // If Cloudflare cannot be reached, let the message through rather than
                // turning a Cloudflare outage into a dead contact form. The rate limits
                // are still in force during that window.
                Console.WriteLine($"⚠️ Turnstile check failed, allowing through: {ex.Message}");
                return true;
            }
        }
    }
}
