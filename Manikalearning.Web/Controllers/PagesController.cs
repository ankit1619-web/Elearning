using FluentValidation;
using Manikalearning.Application.Features.Handlers.Assessments.Users;
using Manikalearning.Application.Interface;
using Manikalearning.Web.Helpers;
using Manikalearning.Web.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Manikalearning.Web.Controllers
{
    [AllowAnonymous]
    public class PagesController : Controller
    {
        private readonly IMediator _mediator;
        private readonly ICaptchaService _captcha ;
        public PagesController(IMediator mediator,ICaptchaService captchaService)
        {
            _mediator = mediator;
            _captcha = captchaService; 
        }
        [HttpGet("about-us")]
        public IActionResult About()
        {
            return View();
        }
        private string? GetClientIp()
        {
            var cfIp = Request.Headers["CF-Connecting-IP"].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(cfIp)) return cfIp.Trim();

            var xff = Request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(xff))
                return xff.Split(',')[0].Trim();

            return HttpContext.Connection.RemoteIpAddress?.ToString();
        }
        [HttpGet("contact-us")]
        public IActionResult Contact(bool sent = false) => View(new ContactFormVm
        {
            RenderedAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            IsSubmitted = sent
        });

        private bool IsAjaxRequest() =>
    string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase) ||
    (Request.Headers["Accept"].FirstOrDefault()?.Contains("application/json", StringComparison.OrdinalIgnoreCase) ?? false);

        private Dictionary<string, string[]> GetModelStateErrors() =>
            ModelState
                .Where(kvp => kvp.Value?.Errors.Count > 0)
                .ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value!.Errors.Select(e => e.ErrorMessage).Where(m => !string.IsNullOrWhiteSpace(m)).ToArray()
                );

        private IActionResult BuildContactJson(bool success, string message, long renderedAtUnix)
        {
            var fresh = _captcha.Generate("contact");
            return Json(new
            {
                success,
                message,
                errors = GetModelStateErrors(),
                token = fresh.Token,
                imageDataUri = fresh.ImageDataUri,
                renderedAtUnix
            });
        }

        [AllowAnonymous]
        [HttpPost("contact-us")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitContact(ContactFormVm vm, string? captchaAction, CancellationToken ct)
        {
            var nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var isAjax = IsAjaxRequest();

            if (string.Equals(captchaAction, "regenerate", StringComparison.OrdinalIgnoreCase))
            {
                ModelState.Clear();
                vm.CaptchaAnswer = string.Empty;
                vm.RenderedAtUnix = nowUnix;
                return View("Contact", vm);
            }

            if (!string.IsNullOrWhiteSpace(vm.Website))
                return isAjax ? BuildContactJson(true, "Thank you! Your message has been sent.", nowUnix) : RedirectToAction(nameof(Contact), new { sent = true });

            if (vm.RenderedAtUnix <= 0 || (nowUnix - vm.RenderedAtUnix) < 3)
                ModelState.AddModelError(string.Empty, "Please take a moment before submitting the form.");

            if (!_captcha.Validate(vm.CaptchaToken, vm.CaptchaAnswer, "contact"))
                ModelState.AddModelError(nameof(vm.CaptchaAnswer), "Invalid or expired captcha.");

            if (!ModelState.IsValid)
            {
                vm.RenderedAtUnix = nowUnix;
                return isAjax
                    ? BuildContactJson(false, "Please fix the validation errors below.", nowUnix)
                    : View("Contact", vm);
            }

            try
            {
                var ip = GetClientIp();
                var result = await _mediator.Send(
                    new SubmitContactCommand(vm.Name, vm.Email, vm.Subject, vm.Message, ip), ct);

                if (result.IsSuccess)
                    return isAjax
                        ? BuildContactJson(true, "Thank you! Your message has been sent. We will get back to you soon.", nowUnix)
                        : RedirectToAction(nameof(Contact), new { sent = true });

                ModelState.AddModelError(string.Empty, result.Message ?? "We could not send your message.");
            }
            catch (ValidationException ex)
            {
                foreach (var e in ex.Errors)
                    ModelState.AddModelError(e.PropertyName, e.ErrorMessage);
            }

            var updatedUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            vm.RenderedAtUnix = updatedUnix;
            return isAjax
                ? BuildContactJson(false, "Please fix the validation errors below.", updatedUnix)
                : View("Contact", vm);
        }
        [AllowAnonymous]
        [HttpGet("contact-us/captcha")]
        public IActionResult RefreshContactCaptcha()
        {
            var generated = _captcha.Generate("contact");
            return Json(new
            {
                token = generated.Token,
                imageDataUri = generated.ImageDataUri,
                renderedAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            });
        }

        [HttpGet("careers")]
        public IActionResult Careers()
        {
            return View();
        }

        [HttpGet("faqs")]
        public IActionResult Faq()
        {
            return View();
        }

        [HttpGet("privacy-policy")]
        public IActionResult Privacy()
        {
            return View();
        }

        [HttpGet("terms-and-conditions")]
        public IActionResult Terms()
        {
            return View();
        }

        [HttpGet("refund-policy")]
        public IActionResult Refund()
        {
            return View();
        }
    }
}