using Ganss.Xss; 
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Net;
using System.Text.RegularExpressions;

namespace Manikalearning.Web.Helpers
{
    public static class RichTextExtensions
    {
        private static readonly HtmlSanitizer Sanitizer = Create();

        private static HtmlSanitizer Create()
        {
            var s = new HtmlSanitizer();
            s.AllowedSchemes.Add("data");     
            return s;
        }

        public static string Clean(string? html) =>
            string.IsNullOrWhiteSpace(html) ? "" : Sanitizer.Sanitize(html);
         
        public static IHtmlContent RichText(this IHtmlHelper _, string? html) =>
            new HtmlString(Clean(html));
         
        public static string Plain(string? html, int max = 140)
        {
            var text = WebUtility.HtmlDecode(Regex.Replace(html ?? "", "<.*?>", " "));
            text = Regex.Replace(text, @"\s+", " ").Trim();
            return text.Length <= max ? text : text[..max] + "…";
        }
    }
}
