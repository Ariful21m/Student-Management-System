using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using StudentManagementSystem.Data;
using StudentManagementSystem.Models;

namespace StudentManagementSystem.Controllers;

[AllowAnonymous]
public class AccountController : Controller
{
    private readonly IStudentRepository _repo;
    private readonly IPasswordHasher<object> _hasher;

    public AccountController(IStudentRepository repo, IPasswordHasher<object> hasher)
    {
        _repo = repo;
        _hasher = hasher;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        ClaimsPrincipal? principal = null;

        var admin = _repo.FindAdmin(model.Username);
        if (admin != null && Verify(admin.PasswordHash, model.Password))
        {
            principal = BuildPrincipal(admin.Username, admin.DisplayName, Constants.AdminRole);
        }
        else
        {
            var student = _repo.FindStudentByEmail(model.Username);
            if (student != null && Verify(student.PasswordHash, model.Password))
                principal = BuildPrincipal(student.Id.ToString(), student.Name, Constants.StudentRole);
        }

        if (principal is null)
        {
            ModelState.AddModelError(string.Empty, "Invalid email/username or password.");
            return View(model);
        }

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return LocalRedirect(model.ReturnUrl);
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Message"] = "You have been signed out.";
        return RedirectToAction(nameof(Login));
    }

    public IActionResult AccessDenied() => View();

    private bool Verify(string hash, string password) =>
        _hasher.VerifyHashedPassword(new object(), hash, password) != PasswordVerificationResult.Failed;

    private static ClaimsPrincipal BuildPrincipal(string id, string name, string role)
    {
        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, id),
            new Claim(ClaimTypes.Name, name),
            new Claim(ClaimTypes.Role, role)
        }, CookieAuthenticationDefaults.AuthenticationScheme);
        return new ClaimsPrincipal(identity);
    }
}
