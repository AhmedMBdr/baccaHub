using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Web.BLL;
using Web.BLL.ServicesInterfaces;
using Web.ViewModel;

namespace Web.Controllers;

public sealed class CertificatesController : Controller
{
    private readonly ICertificateService _certificateService;

    public CertificatesController(ICertificateService certificateService) => _certificateService = certificateService;

    [Authorize(Roles = AppRoles.Student)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();

        var certificates = await _certificateService.GetForStudentAsync(userId, cancellationToken);
        return View(certificates);
    }

    [Authorize]
    public async Task<IActionResult> View(string? code, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();

        var certificate = await _certificateService.GetForViewerAsync(
            userId, User.IsInRole(AppRoles.Admin), code, cancellationToken);
        return certificate is null ? NotFound() : View(certificate);
    }

    [AllowAnonymous]
    public async Task<IActionResult> Verify(string? code, CancellationToken cancellationToken)
    {
        var certificate = await _certificateService.GetByCodeAsync(code, cancellationToken);
        return View(new CertificateVerifyViewModel
        {
            Code = code,
            Certificate = certificate
        });
    }
}
