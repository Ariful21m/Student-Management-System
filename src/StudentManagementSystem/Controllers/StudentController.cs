using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using StudentManagementSystem.Data;
using StudentManagementSystem.Models;

namespace StudentManagementSystem.Controllers;

/// <summary>
/// Self-service pages. The student is always taken from the signed-in user's claims,
/// never from the URL, so one student can't view or edit another's record.
/// </summary>
[Authorize(Roles = Constants.StudentRole)]
public class StudentController : Controller
{
    private readonly IStudentRepository _repo;
    private readonly IPasswordHasher<object> _hasher;

    public StudentController(IStudentRepository repo, IPasswordHasher<object> hasher)
    {
        _repo = repo;
        _hasher = hasher;
    }

    private Student? CurrentStudent() =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? _repo.GetStudent(id) : null;

    public IActionResult Profile()
    {
        var s = CurrentStudent();
        if (s is null) return RedirectToAction("Logout", "Account");
        var history = _repo.GetAttendanceForStudent(s.Id).ToList();
        return View(new StudentAttendanceViewModel { Student = s, History = history, Summary = AttendanceSummary.From(history) });
    }

    [HttpGet]
    public IActionResult Edit()
    {
        var s = CurrentStudent();
        if (s is null) return RedirectToAction("Login", "Account");
        return View(new ProfileEditViewModel { Email = s.Email, Phone = s.Phone });
    }

    [HttpPost]
    public IActionResult Edit(ProfileEditViewModel model)
    {
        var s = CurrentStudent();
        if (s is null) return RedirectToAction("Login", "Account");
        var other = _repo.FindStudentByEmail(model.Email ?? "");
        if (other != null && other.Id != s.Id)
            ModelState.AddModelError(nameof(model.Email), "This email is already in use.");
        if (!ModelState.IsValid) return View(model);

        s.Email = model.Email!.Trim().ToLowerInvariant();
        s.Phone = model.Phone?.Trim();
        _repo.UpdateStudent(s);
        TempData["Message"] = "Your contact details were updated.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost]
    public IActionResult ChangePassword(ChangePasswordViewModel model)
    {
        var s = CurrentStudent();
        if (s is null) return RedirectToAction("Login", "Account");
        if (ModelState.IsValid &&
            _hasher.VerifyHashedPassword(new object(), s.PasswordHash, model.CurrentPassword) == PasswordVerificationResult.Failed)
            ModelState.AddModelError(nameof(model.CurrentPassword), "Current password is incorrect.");
        if (!ModelState.IsValid) return View(model);

        s.PasswordHash = _hasher.HashPassword(new object(), model.NewPassword);
        _repo.UpdateStudent(s);
        TempData["Message"] = "Password changed.";
        return RedirectToAction(nameof(Profile));
    }
}
