using FleetIQ.Application.Identity;
using FleetIQ.Web.Models.Account;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FleetIQ.Web.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AccountController(IAccountAuthentication authentication) : Controller
{
    [AllowAnonymous, HttpGet]
    public IActionResult Login(string? returnUrl = null) => View(new LoginInput
    {
        ReturnUrl = SanitizeReturnUrl(returnUrl)
    });

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginInput input)
    {
        input.ReturnUrl = SanitizeReturnUrl(input.ReturnUrl);
        if (ModelState.IsValid && await authentication.SignInAsync(input.Email, input.Password))
            return SafeRedirect(input.ReturnUrl);

        if (ModelState.IsValid)
            ModelState.AddModelError("", "Unable to sign in. Check your credentials and try again.");
        input.Password = "";
        ModelState.SetModelValue(nameof(input.Password), "", "");
        return View(input);
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout(string? returnUrl = null)
    {
        await authentication.SignOutAsync();
        return SafeRedirect(returnUrl);
    }

    [AllowAnonymous, HttpGet]
    public IActionResult AccessDenied() => StatusCode(StatusCodes.Status403Forbidden);

    private string? SanitizeReturnUrl(string? returnUrl)
    {
        var safeReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
        // Razor inputs prefer ModelState's attempted value over the model property.
        // Replace only this field's value, retaining all validation errors.
        ModelState.SetModelValue(nameof(LoginInput.ReturnUrl), safeReturnUrl, safeReturnUrl);
        return safeReturnUrl;
    }

    private IActionResult SafeRedirect(string? returnUrl) => Url.IsLocalUrl(returnUrl)
        ? LocalRedirect(returnUrl!) : RedirectToAction("Index", "Home");
}
