using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Web.BLL.ServicesInterfaces;
using Web.ViewModel;

namespace Web.Controllers
{
    public class ContactController : Controller
    {
        private readonly ISupportTicketService _supportTicketService;

        public ContactController(ISupportTicketService supportTicketService)
        {
            _supportTicketService = supportTicketService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            return View(await BuildViewModelAsync(new ContactViewModel(), cancellationToken));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ContactViewModel model, CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!ModelState.IsValid)
            {
                return View(await BuildViewModelAsync(model, cancellationToken));
            }

            var result = await _supportTicketService.CreateAsync(
                userId,
                model.Subject,
                model.Category,
                model.Message,
                cancellationToken,
                model.GuestName,
                model.GuestEmail);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "تعذر إرسال الرسالة.");
                return View(await BuildViewModelAsync(model, cancellationToken));
            }

            TempData["Message"] = string.IsNullOrWhiteSpace(userId)
                ? "تم إرسال رسالتك. سيتواصل معك فريق الدعم عبر بريدك الإلكتروني."
                : "تم إرسال رسالتك. ستصلك الإجابة داخل صفحة تواصل معنا.";
            TempData["MessageType"] = "success";
            return RedirectToAction(nameof(Index));
        }

        private async Task<ContactViewModel> BuildViewModelAsync(
            ContactViewModel model,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            model.Tickets = string.IsNullOrWhiteSpace(userId)
                ? Array.Empty<Web.BLL.DTOs.SupportTicketDto>()
                : await _supportTicketService.GetForUserAsync(userId, cancellationToken);
            return model;
        }
    }
}
