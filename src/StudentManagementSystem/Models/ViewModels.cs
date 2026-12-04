using System.ComponentModel.DataAnnotations;

namespace StudentManagementSystem.Models;

public class LoginViewModel
{
    [Required(ErrorMessage = "Enter your email or admin username.")]
    [Display(Name = "Email or username")]
    public string Username { get; set; } = "";

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }
}

public class StudentFormViewModel
{
    public int? Id { get; set; }

    [Required, StringLength(80, MinimumLength = 2)]
    [Display(Name = "Full name")]
    public string Name { get; set; } = "";

    [Required, EmailAddress, StringLength(120)]
    public string Email { get; set; } = "";

    [Required]
    public string Department { get; set; } = "CSE";

    [Range(1, 12)]
    public int Semester { get; set; } = 1;

    [Phone, StringLength(20)]
    public string? Phone { get; set; }

    /// <summary>Required when creating; optional when editing (blank keeps the current password).</summary>
    [StringLength(64, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters.")]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string? Password { get; set; }
}

public class StudentListItem
{
    public Student Student { get; init; } = null!;
    public AttendanceSummary Summary { get; init; } = null!;
}

public class DepartmentStat
{
    public string Department { get; init; } = "";
    public int Students { get; init; }
    public double? AttendanceRate { get; init; }
}

public class AdminDashboardViewModel
{
    public List<StudentListItem> Students { get; init; } = new();
    public List<DepartmentStat> Departments { get; init; } = new();
    public int TotalStudents { get; init; }
    public double? OverallRate { get; init; }
    public AttendanceSummary? Today { get; init; }
    public int AtRiskCount { get; init; }
    public int DaysRecorded { get; init; }
    public string? Search { get; init; }
    public string? Department { get; init; }
}

public class AttendanceRow
{
    public int StudentId { get; set; }
    public string StudentName { get; set; } = "";
    public string StudentCode { get; set; } = "";
    public string Department { get; set; } = "";
    public AttendanceStatus Status { get; set; } = AttendanceStatus.Present;
}

public class AttendanceSheetViewModel
{
    [DataType(DataType.Date)]
    public DateOnly Date { get; set; }
    public bool AlreadyTaken { get; set; }
    public string? Department { get; set; }
    public List<AttendanceRow> Rows { get; set; } = new();
}

public class StudentAttendanceViewModel
{
    public Student Student { get; init; } = null!;
    public AttendanceSummary Summary { get; init; } = null!;
    public List<AttendanceRecord> History { get; init; } = new();
}

public class ProfileEditViewModel
{
    [Required, EmailAddress, StringLength(120)]
    public string Email { get; set; } = "";

    [Phone, StringLength(20)]
    public string? Phone { get; set; }
}

public class ChangePasswordViewModel
{
    [Required, DataType(DataType.Password)]
    [Display(Name = "Current password")]
    public string CurrentPassword { get; set; } = "";

    [Required, StringLength(64, MinimumLength = 6), DataType(DataType.Password)]
    [Display(Name = "New password")]
    public string NewPassword { get; set; } = "";

    [Required, DataType(DataType.Password), Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match.")]
    [Display(Name = "Confirm new password")]
    public string ConfirmPassword { get; set; } = "";
}

public class ErrorViewModel
{
    public string? RequestId { get; set; }
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
