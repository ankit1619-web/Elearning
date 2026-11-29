using FluentValidation;
using Manikalearning.Application.Features.Handlers.Assessments.Users;
using Manikalearning.Application.Interface;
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
        public PagesController(IMediator mediator)
        {
            _mediator = mediator;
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

        [AllowAnonymous]
        [HttpPost("contact-us")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitContact(ContactFormVm vm, CancellationToken ct)
        {
            var nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
             
            if (!string.IsNullOrWhiteSpace(vm.Website))
            {
                return RedirectToAction(nameof(Contact), new { sent = true });
            }
             
            if (vm.RenderedAtUnix <= 0 || (nowUnix - vm.RenderedAtUnix) < 3)
            {
                ModelState.AddModelError(string.Empty, "Please take a moment before submitting the form.");
                vm.RenderedAtUnix = nowUnix;
                return View("Contact", vm);
            }

            if (!ModelState.IsValid)
            {
                vm.RenderedAtUnix = nowUnix;
                return View("Contact", vm);
            }

            try
            {
                var ip = GetClientIp();
                var result = await _mediator.Send(
                    new SubmitContactCommand(vm.Name, vm.Email, vm.Subject, vm.Message, ip), ct);

                if (result.IsSuccess)
                {
                    return RedirectToAction(nameof(Contact), new { sent = true });
                }

                ModelState.AddModelError(string.Empty, result.Message ?? "We could not send your message.");
            }
            catch (ValidationException ex)
            {
                foreach (var e in ex.Errors)
                    ModelState.AddModelError(e.PropertyName, e.ErrorMessage);
            }

            vm.RenderedAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            return View("Contact", vm);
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