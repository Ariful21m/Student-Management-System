using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentManagementSystem.Models;

namespace StudentManagementSystem.Controllers;

public class HomeController : Controller
{
    /// <summary>Sends each user to the right place for their role.</summary>
    [AllowAnonymous]
    public IActionResult Index()
    {
        if (User.IsInRole(Constants.AdminRole)) return RedirectToAction("Index", "Admin");
        if (User.IsInRole(Constants.StudentRole)) return RedirectToAction("Profile", "Student");
        return RedirectToAction("Login", "Account");
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
