using System.ComponentModel.DataAnnotations;

namespace Manikalearning.Web.Models
{
    public class ContactFormVm
    {
        [Required(ErrorMessage = "Name is required.")]
        [StringLength(100, ErrorMessage = "Name cannot exceed 100 characters.")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Subject is required.")]
        [StringLength(150, ErrorMessage = "Subject cannot exceed 150 characters.")]
        public string Subject { get; set; } = string.Empty;

        [Required(ErrorMessage = "Message is required.")]
        [StringLength(2000, ErrorMessage = "Message cannot exceed 2000 characters.")]
        public string Message { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please solve the captcha.")]
        public string CaptchaAnswer { get; set; } = string.Empty;

        public string CaptchaToken { get; set; } = string.Empty;

        public string? Website { get; set; }
        public long RenderedAtUnix { get; set; }
        public bool IsSubmitted { get; set; }
    }
}
