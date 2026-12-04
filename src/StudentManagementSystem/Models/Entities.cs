using System.Text.Json.Serialization;

namespace StudentManagementSystem.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum AttendanceStatus
{
    Present,
    Late,
    Absent
}

public class Student
{
    public int Id { get; set; }
    public string StudentCode { get; set; } = "";
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Department { get; set; } = "";
    public int Semester { get; set; } = 1;
    public string? Phone { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [JsonIgnore]
    public string Initials => string.Concat(Name.Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Take(2).Select(p => char.ToUpperInvariant(p[0])));
}

public class AttendanceRecord
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public DateOnly Date { get; set; }
    public AttendanceStatus Status { get; set; }
}

public class AdminUser
{
    public string Username { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string PasswordHash { get; set; } = "";
}

/// <summary>Everything the app stores, persisted as one JSON document.</summary>
public class AppData
{
    public List<Student> Students { get; set; } = new();
    public List<AdminUser> Admins { get; set; } = new();
    public List<AttendanceRecord> Attendance { get; set; } = new();
    public int NextStudentId { get; set; } = 1;
    public int NextAttendanceId { get; set; } = 1;
}

/// <summary>Attendance totals for one student or group.</summary>
public record AttendanceSummary(int Present, int Late, int Absent)
{
    public int Total => Present + Late + Absent;

    /// <summary>Late counts as attended. Returns null when nothing has been recorded.</summary>
    public double? Rate => Total == 0 ? null : Math.Round((Present + Late) * 100.0 / Total, 1);

    public bool AtRisk => Rate is < Constants.MinimumAttendancePercent;

    public static AttendanceSummary From(IEnumerable<AttendanceRecord> records)
    {
        int p = 0, l = 0, a = 0;
        foreach (var r in records)
        {
            switch (r.Status)
            {
                case AttendanceStatus.Present: p++; break;
                case AttendanceStatus.Late: l++; break;
                default: a++; break;
            }
        }
        return new AttendanceSummary(p, l, a);
    }
}

public static class Constants
{
    public const double MinimumAttendancePercent = 75;
    public const string AdminRole = "Admin";
    public const string StudentRole = "Student";

    public static readonly string[] Departments = { "CSE", "EEE", "BBA", "Civil", "English", "Law" };
}
