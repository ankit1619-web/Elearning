using Microsoft.AspNetCore.DataProtection;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace Manikalearning.Web.Helpers
{
    public interface ICaptchaService
    {
        (string Token, string ImageDataUri) Generate(string purpose);
        bool Validate(string? token, string? userAnswer, string purpose);
    }
    
    public sealed class CaptchaService : ICaptchaService
    {
        private readonly ITimeLimitedDataProtector _protector;

        public CaptchaService(IDataProtectionProvider provider)
        {
            _protector = provider
                .CreateProtector("Manikalearning.Captcha.v1")
                .ToTimeLimitedDataProtector();
        }

        public (string Token, string ImageDataUri) Generate(string purpose)
        {
            int a = RandomNumberGenerator.GetInt32(11, 49);
            int b = RandomNumberGenerator.GetInt32(2, 19);
            bool isAdd = RandomNumberGenerator.GetInt32(0, 2) == 0;

            string question = isAdd ? $"{a} + {b} = ?" : $"{a} - {b} = ?";
            string answer = (isAdd ? a + b : a - b).ToString();
             
            string nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(8));
            string payload = $"{purpose}|{answer}|{nonce}";
             
            string token = _protector.Protect(payload, TimeSpan.FromMinutes(5));
            string svgUri = BuildSvgDataUri(question);

            return (token, svgUri);
        }

        public bool Validate(string? token, string? userAnswer, string purpose)
        {
            if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(userAnswer))
                return false;

            try
            {
                string unprotected = _protector.Unprotect(token);
                var parts = unprotected.Split('|');
                if (parts.Length != 3) return false;

                if (!string.Equals(parts[0], purpose, StringComparison.Ordinal))
                    return false;

                return CryptographicOperations.FixedTimeEquals(
                    Encoding.UTF8.GetBytes(parts[1]),
                    Encoding.UTF8.GetBytes(userAnswer.Trim()));
            }
            catch
            { 
                return false;
            }
        }

        private static string BuildSvgDataUri(string text)
        {
            int x1 = RandomNumberGenerator.GetInt32(5, 40);
            int y1 = RandomNumberGenerator.GetInt32(8, 36);
            int x2 = RandomNumberGenerator.GetInt32(110, 155);
            int y2 = RandomNumberGenerator.GetInt32(8, 36);
            int rot = RandomNumberGenerator.GetInt32(-4, 5);

            string svg = $@"<svg xmlns='http://www.w3.org/2000/svg' width='160' height='44' viewBox='0 0 160 44'>
  <rect width='160' height='44' rx='8' fill='#f1f5f9'/>
  <line x1='{x1}' y1='{y1}' x2='{x2}' y2='{y2}' stroke='#cbd5e1' stroke-width='2'/>
  <circle cx='{x2 - 25}' cy='{y1}' r='10' fill='none' stroke='#e2e8f0' stroke-width='1.5'/>
  <text x='80' y='28' text-anchor='middle' font-family='monospace' font-size='19' font-weight='700'
        fill='#1e1b4b' letter-spacing='2' transform='rotate({rot} 80 22)'>{WebUtility.HtmlEncode(text)}</text>
</svg>";

            return "data:image/svg+xml;base64," + Convert.ToBase64String(Encoding.UTF8.GetBytes(svg));
        }
    }
}
