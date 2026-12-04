using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using StudentManagementSystem.Data;
using StudentManagementSystem.Models;

namespace StudentManagementSystem.Controllers;

[Authorize(Roles = Constants.AdminRole)]
public class AdminController : Controller
{
    private readonly IStudentRepository _repo;
    private readonly IPasswordHasher<object> _hasher;

    public AdminController(IStudentRepository repo, IPasswordHasher<object> hasher)
    {
        _repo = repo;
        _hasher = hasher;
    }

    // ---------- Dashboard ----------
    public IActionResult Index(string? search, string? department)
    {
        var all = _repo.GetStudents();
        var attendance = _repo.GetAttendance();
        var byStudent = attendance.ToLookup(a => a.StudentId);

        var items = all.Select(s => new StudentListItem { Student = s, Summary = AttendanceSummary.From(byStudent[s.Id]) }).ToList();

        var filtered = items.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim();
            filtered = filtered.Where(i => i.Student.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                                        || i.Student.Email.Contains(q, StringComparison.OrdinalIgnoreCase)
                                        || i.Student.StudentCode.Contains(q, StringComparison.OrdinalIgnoreCase));
        }
        if (!string.IsNullOrWhiteSpace(department))
            filtered = filtered.Where(i => i.Student.Department == department);

        var today = DateOnly.FromDateTime(DateTime.Today);
        var todayRecords = attendance.Where(a => a.Date == today).ToList();

        var model = new AdminDashboardViewModel
        {
            Students = filtered.ToList(),
            TotalStudents = all.Count,
            OverallRate = AttendanceSummary.From(attendance).Rate,
            Today = todayRecords.Count > 0 ? AttendanceSummary.From(todayRecords) : null,
            AtRiskCount = items.Count(i => i.Summary.AtRisk),
            DaysRecorded = attendance.Select(a => a.Date).Distinct().Count(),
            Departments = items.GroupBy(i => i.Student.Department).OrderBy(g => g.Key).Select(g => new DepartmentStat
            {
                Department = g.Key,
                Students = g.Count(),
                AttendanceRate = AttendanceSummary.From(g.SelectMany(i => byStudent[i.Student.Id])).Rate
            }).ToList(),
            Search = search,
            Department = department
        };
        return View(model);
    }

    // ---------- Create / edit / delete ----------
    [HttpGet]
    public IActionResult Create() => View("StudentForm", new StudentFormViewModel());

    [HttpPost]
    public IActionResult Create(StudentFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Password))
            ModelState.AddModelError(nameof(model.Password), "Set an initial password for the student.");
        ValidateCommon(model);
        if (!ModelState.IsValid) return View("StudentForm", model);

        var student = _repo.AddStudent(new Student
        {
            Name = model.Name.Trim(),
            Email = model.Email.Trim().ToLowerInvariant(),
            Department = model.Department,
            Semester = model.Semester,
            Phone = model.Phone?.Trim(),
            PasswordHash = _hasher.HashPassword(new object(), model.Password!)
        });
        TempData["Message"] = $"{student.Name} was registered as {student.StudentCode}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Edit(int id)
    {
        var s = _repo.GetStudent(id);
        if (s is null) return NotFound();
        return View("StudentForm", new StudentFormViewModel
        {
            Id = s.Id, Name = s.Name, Email = s.Email, Department = s.Department, Semester = s.Semester, Phone = s.Phone
        });
    }

    [HttpPost]
    public IActionResult Edit(int id, StudentFormViewModel model)
    {
        var s = _repo.GetStudent(id);
        if (s is null) return NotFound();
        model.Id = id;
        ValidateCommon(model);
        if (!ModelState.IsValid) return View("StudentForm", model);

        s.Name = model.Name.Trim();
        s.Email = model.Email.Trim().ToLowerInvariant();
        s.Department = model.Department;
        s.Semester = model.Semester;
        s.Phone = model.Phone?.Trim();
        if (!string.IsNullOrWhiteSpace(model.Password))
            s.PasswordHash = _hasher.HashPassword(new object(), model.Password);
        _repo.UpdateStudent(s);
        TempData["Message"] = $"{s.Name}'s record was updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        var s = _repo.GetStudent(id);
        if (s != null && _repo.DeleteStudent(id))
            TempData["Message"] = $"{s.Name} and their attendance history were removed.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Batch attendance ----------
    [HttpGet]
    public IActionResult TakeAttendance(DateOnly? date, string? department)
    {
        var day = date ?? DateOnly.FromDateTime(DateTime.Today);
        var existing = _repo.GetAttendanceOn(day).ToDictionary(a => a.StudentId, a => a.Status);
        var students = _repo.GetStudents().Where(s => string.IsNullOrEmpty(department) || s.Department == department);

        return View(new AttendanceSheetViewModel
        {
            Date = day,
            Department = department,
            AlreadyTaken = existing.Count > 0,
            Rows = students.Select(s => new AttendanceRow
            {
                StudentId = s.Id, StudentName = s.Name, StudentCode = s.StudentCode, Department = s.Department,
                Status = existing.TryGetValue(s.Id, out var st) ? st : AttendanceStatus.Present
            }).ToList()
        });
    }

    [HttpPost]
    public IActionResult TakeAttendance(AttendanceSheetViewModel model)
    {
        if (model.Date > DateOnly.FromDateTime(DateTime.Today))
        {
            TempData["Error"] = "Attendance can't be recorded for a future date.";
            return RedirectToAction(nameof(TakeAttendance), new { date = model.Date.ToString("yyyy-MM-dd"), model.Department });
        }
        _repo.SaveAttendance(model.Date, model.Rows.Select(r => (r.StudentId, r.Status)));
        var absent = model.Rows.Count(r => r.Status == AttendanceStatus.Absent);
        TempData["Message"] = $"Attendance saved for {model.Date:dd MMM yyyy}: {model.Rows.Count - absent} attended, {absent} absent.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Student history ----------
    [HttpGet]
    public IActionResult ViewAttendance(int id)
    {
        var s = _repo.GetStudent(id);
        if (s is null) return NotFound();
        var history = _repo.GetAttendanceForStudent(id).ToList();
        return View(new StudentAttendanceViewModel { Student = s, History = history, Summary = AttendanceSummary.From(history) });
    }

    [HttpPost]
    public IActionResult UpdateAttendance(int studentId, int recordId, AttendanceStatus status)
    {
        if (_repo.UpdateAttendanceRecord(recordId, status))
            TempData["Message"] = "Attendance record corrected.";
        return RedirectToAction(nameof(ViewAttendance), new { id = studentId });
    }

    // ---------- CSV export ----------
    [HttpGet]
    public IActionResult ExportAttendance()
    {
        var students = _repo.GetStudents().ToDictionary(s => s.Id);
        var sb = new StringBuilder("Date,StudentCode,Name,Department,Status\n");
        foreach (var r in _repo.GetAttendance().OrderBy(a => a.Date).ThenBy(a => a.StudentId))
        {
            if (!students.TryGetValue(r.StudentId, out var s)) continue;
            sb.AppendLine(string.Join(',', r.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                s.StudentCode, Csv(s.Name), s.Department, r.Status));
        }
        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", $"attendance-{DateTime.Today:yyyyMMdd}.csv");
    }

    private static string Csv(string v) => v.Contains(',') || v.Contains('"') ? $"\"{v.Replace("\"", "\"\"")}\"" : v;

    private void ValidateCommon(StudentFormViewModel model)
    {
        if (!Constants.Departments.Contains(model.Department))
            ModelState.AddModelError(nameof(model.Department), "Choose a valid department.");
        var other = string.IsNullOrWhiteSpace(model.Email) ? null : _repo.FindStudentByEmail(model.Email);
        if (other != null && other.Id != model.Id)
            ModelState.AddModelError(nameof(model.Email), "Another student already uses this email.");
    }
}
