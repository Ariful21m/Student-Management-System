using StudentManagementSystem.Models;

namespace StudentManagementSystem.Data;

/// <summary>
/// Data access for students, admins and attendance. The app only talks to this
/// interface, so the JSON file store can be swapped for EF Core / SQL Server later
/// without touching controllers.
/// </summary>
public interface IStudentRepository
{
    IReadOnlyList<Student> GetStudents();
    Student? GetStudent(int id);
    Student? FindStudentByEmail(string email);
    Student AddStudent(Student student);
    bool UpdateStudent(Student student);
    bool DeleteStudent(int id);

    AdminUser? FindAdmin(string username);

    IReadOnlyList<AttendanceRecord> GetAttendance();
    IReadOnlyList<AttendanceRecord> GetAttendanceForStudent(int studentId);
    IReadOnlyList<AttendanceRecord> GetAttendanceOn(DateOnly date);

    /// <summary>Insert or update one record per student for the date (no duplicates).</summary>
    void SaveAttendance(DateOnly date, IEnumerable<(int StudentId, AttendanceStatus Status)> entries);
    bool UpdateAttendanceRecord(int recordId, AttendanceStatus status);
}
