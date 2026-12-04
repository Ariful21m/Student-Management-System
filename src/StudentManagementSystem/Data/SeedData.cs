using Microsoft.AspNetCore.Identity;
using StudentManagementSystem.Models;

namespace StudentManagementSystem.Data;

/// <summary>Demo data created the first time the app runs (no data file yet).</summary>
public static class SeedData
{
    public const string DemoAdminUser = "admin";
    public const string DemoAdminPassword = "Admin@123";
    public const string DemoStudentPassword = "Student@123";

    private static readonly (string Name, string Dept, int Sem)[] Students =
    {
        ("Rahim Uddin", "CSE", 7), ("Karim Hossain", "EEE", 5), ("Sadia Akter", "BBA", 3), ("Jamal Mia", "Civil", 6),
        ("Fatima Begum", "English", 2), ("Tanvir Ahmed", "CSE", 7), ("Nusrat Jahan", "BBA", 4), ("Hassan Ali", "EEE", 8),
        ("Aisha Siddika", "CSE", 1), ("Kamal Hasan", "Civil", 5), ("Rina Das", "BBA", 6), ("Farhan Kabir", "EEE", 2),
        ("Meem Rahman", "English", 3), ("Sakib Al Hasan", "CSE", 4), ("Tasnim Ferdous", "BBA", 8), ("Imran Khan", "Civil", 7),
        ("Nadia Islam", "EEE", 1), ("Rubel Sarkar", "CSE", 5), ("Shumi Akhter", "English", 6), ("Arif Chowdhury", "BBA", 2)
    };

    public static AppData Create(IPasswordHasher<object> hasher)
    {
        var data = new AppData();
        data.Admins.Add(new AdminUser
        {
            Username = DemoAdminUser,
            DisplayName = "Registrar Office",
            PasswordHash = hasher.HashPassword(new object(), DemoAdminPassword)
        });

        // One hash reused for all demo students keeps first start fast.
        var studentHash = hasher.HashPassword(new object(), DemoStudentPassword);
        var year = DateTime.UtcNow.ToString("yy");
        foreach (var (name, dept, sem) in Students)
        {
            var id = data.NextStudentId++;
            data.Students.Add(new Student
            {
                Id = id,
                StudentCode = $"SMS-{year}-{id:D4}",
                Name = name,
                Email = $"{name.Split(' ')[0].ToLowerInvariant()}@uni.com",
                PasswordHash = studentHash,
                Department = dept,
                Semester = sem,
                CreatedAt = DateTime.UtcNow.AddDays(-60)
            });
        }

        // ~4 weeks of class days (Sunday–Thursday) with a different attendance habit per student
        var rng = new Random(2026);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var days = Enumerable.Range(1, 40).Select(d => today.AddDays(-d))
            .Where(d => d.DayOfWeek is not (DayOfWeek.Friday or DayOfWeek.Saturday))
            .Take(20).OrderBy(d => d).ToList();

        foreach (var s in data.Students)
        {
            var reliability = 0.70 + rng.NextDouble() * 0.29; // 70%–99% chance of attending
            foreach (var day in days)
            {
                var roll = rng.NextDouble();
                var status = roll < reliability * 0.85 ? AttendanceStatus.Present
                           : roll < reliability ? AttendanceStatus.Late
                           : AttendanceStatus.Absent;
                data.Attendance.Add(new AttendanceRecord { Id = data.NextAttendanceId++, StudentId = s.Id, Date = day, Status = status });
            }
        }
        return data;
    }
}
