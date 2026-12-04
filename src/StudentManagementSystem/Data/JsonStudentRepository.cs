using System.Text.Json;
using StudentManagementSystem.Models;

namespace StudentManagementSystem.Data;

/// <summary>
/// Thread-safe repository that keeps all data in memory and persists it to a JSON
/// file after every change (written to a temp file first, then swapped in atomically).
/// Simple, dependency-free and persistent across restarts.
/// </summary>
public class JsonStudentRepository : IStudentRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly object _gate = new();
    private readonly string _path;
    private readonly AppData _data;

    public JsonStudentRepository(string path, Func<AppData> seed)
    {
        _path = path;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        if (File.Exists(path))
        {
            _data = JsonSerializer.Deserialize<AppData>(File.ReadAllText(path), JsonOptions) ?? seed();
        }
        else
        {
            _data = seed();
            Persist();
        }
    }

    // ---------- Students ----------
    public IReadOnlyList<Student> GetStudents()
    {
        lock (_gate) return _data.Students.OrderBy(s => s.Name).ToList();
    }

    public Student? GetStudent(int id)
    {
        lock (_gate) return _data.Students.FirstOrDefault(s => s.Id == id);
    }

    public Student? FindStudentByEmail(string email)
    {
        lock (_gate)
            return _data.Students.FirstOrDefault(s => string.Equals(s.Email, email.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public Student AddStudent(Student student)
    {
        lock (_gate)
        {
            student.Id = _data.NextStudentId++;
            student.StudentCode = $"SMS-{DateTime.UtcNow:yy}-{student.Id:D4}";
            student.CreatedAt = DateTime.UtcNow;
            _data.Students.Add(student);
            Persist();
            return student;
        }
    }

    public bool UpdateStudent(Student student)
    {
        lock (_gate)
        {
            var index = _data.Students.FindIndex(s => s.Id == student.Id);
            if (index < 0) return false;
            _data.Students[index] = student;
            Persist();
            return true;
        }
    }

    public bool DeleteStudent(int id)
    {
        lock (_gate)
        {
            var removed = _data.Students.RemoveAll(s => s.Id == id) > 0;
            if (removed)
            {
                _data.Attendance.RemoveAll(a => a.StudentId == id); // cascade delete
                Persist();
            }
            return removed;
        }
    }

    // ---------- Admins ----------
    public AdminUser? FindAdmin(string username)
    {
        lock (_gate)
            return _data.Admins.FirstOrDefault(a => string.Equals(a.Username, username.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    // ---------- Attendance ----------
    public IReadOnlyList<AttendanceRecord> GetAttendance()
    {
        lock (_gate) return _data.Attendance.ToList();
    }

    public IReadOnlyList<AttendanceRecord> GetAttendanceForStudent(int studentId)
    {
        lock (_gate)
            return _data.Attendance.Where(a => a.StudentId == studentId).OrderByDescending(a => a.Date).ToList();
    }

    public IReadOnlyList<AttendanceRecord> GetAttendanceOn(DateOnly date)
    {
        lock (_gate) return _data.Attendance.Where(a => a.Date == date).ToList();
    }

    public void SaveAttendance(DateOnly date, IEnumerable<(int StudentId, AttendanceStatus Status)> entries)
    {
        lock (_gate)
        {
            var validIds = _data.Students.Select(s => s.Id).ToHashSet();
            foreach (var (studentId, status) in entries)
            {
                if (!validIds.Contains(studentId)) continue;
                var existing = _data.Attendance.FirstOrDefault(a => a.StudentId == studentId && a.Date == date);
                if (existing is null)
                    _data.Attendance.Add(new AttendanceRecord { Id = _data.NextAttendanceId++, StudentId = studentId, Date = date, Status = status });
                else
                    existing.Status = status;
            }
            Persist();
        }
    }

    public bool UpdateAttendanceRecord(int recordId, AttendanceStatus status)
    {
        lock (_gate)
        {
            var record = _data.Attendance.FirstOrDefault(a => a.Id == recordId);
            if (record is null) return false;
            record.Status = status;
            Persist();
            return true;
        }
    }

    // Caller must hold _gate.
    private void Persist()
    {
        var tmp = _path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(_data, JsonOptions));
        File.Move(tmp, _path, overwrite: true);
    }
}
