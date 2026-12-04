# StudentHub — Student Management System

An **ASP.NET Core 8 MVC** web application for managing student records and class attendance, with separate admin and student portals.

Built as the course project for **Visual Programming** (BSc CSE, IUBAT), then refactored with secure authentication, persistent storage and deployment.

**Live demo:** https://studenthub-ariful.onrender.com  
Admin: `admin` / `Admin@123` · Student: `rahim@uni.com` / `Student@123`  
*(Free hosting sleeps when idle, so the first load can take about 30–50 seconds.)*

![Admin dashboard](docs/screenshots/admin-dashboard.png)

## Features

**Admin portal**
- Dashboard with total students, overall attendance, today's attendance and an **at-risk** count (below 75%)
- Student list with search (name, email or ID), department filter, and an attendance rate for every student
- Attendance rate by department, with the 75% minimum marked on each bar
- Register, edit and delete students (delete also removes their attendance history)
- **Batch attendance:** mark a whole class Present, Late or Absent on one screen, with a live tally and "all present" or "all absent" shortcuts. Re-opening a date edits that day's sheet instead of creating duplicates
- Per-student history with one-click corrections
- Export all attendance as CSV

**Student portal**
- Personal dashboard: attendance ring, present/late/absent counts, a strip of the last 20 class days, and a warning with the number of classes needed to recover when below 75%
- Update contact details and change password

| Take attendance | Student profile |
|---|---|
| ![Take attendance](docs/screenshots/take-attendance.png) | ![Student profile](docs/screenshots/student-profile.png) |

## Security

The first version had no real access control. This version fixes that:

| Before | Now |
|---|---|
| Admin pages open to anyone who knew the URL | Cookie authentication with `Admin` and `Student` roles; `[Authorize(Roles = ...)]` on every controller |
| Any student could see or edit another's profile by changing `?id=` | The student is always taken from the signed-in user's claims, never the URL |
| Plain-text passwords | Hashed with ASP.NET Core's `PasswordHasher` (PBKDF2) |
| Delete through a GET link | Delete is a POST, and **every** form POST is checked with an anti-forgery token (global `AutoValidateAntiforgeryToken` filter) |
| Open redirects possible after login | `returnUrl` must be a local URL |

## Architecture

```
Controllers ──> IStudentRepository ──> JsonStudentRepository ──> App_Data/data.json
   │                 (interface)          (thread-safe, atomic writes)
   └──> Razor views (_Layout + partials), Bootstrap 5
```

- **Repository pattern:** controllers depend only on `IStudentRepository`, so the JSON store can be swapped for EF Core and SQL Server without touching them.
- **Storage:** an in-memory model guarded by a lock and saved atomically (written to a temp file, then swapped in) after every change. Demo data is seeded on first run.
- **View models with DataAnnotations** for validation on both client and server.

## Tech stack

ASP.NET Core 8 MVC · C# 12 · Razor · Cookie authentication · Bootstrap 5.3 and Bootstrap Icons · Docker · Render

## Run locally

Requirements: [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0). Visual Studio 2022 also works: open `StudentManagementSystem.sln` and press F5.

```bash
git clone https://github.com/Ariful21m/student-management-system.git
cd student-management-system
dotnet run --project src/StudentManagementSystem
```

Open the URL shown in the terminal (for example http://localhost:5229). Delete `src/StudentManagementSystem/App_Data/data.json` at any time to reset to the demo data.

### With Docker

```bash
docker build -t studenthub .
docker run -p 8080:8080 studenthub
```

## Project structure

```
student-management-system/
├── src/StudentManagementSystem/
│   ├── Controllers/        # Account, Home, Admin, Student
│   ├── Data/               # IStudentRepository, JsonStudentRepository, SeedData
│   ├── Models/             # Entities, view models, attendance summary
│   ├── Views/              # Razor views and shared layout and partials
│   └── wwwroot/            # CSS, JS, bundled Bootstrap
├── docs/screenshots/
├── Dockerfile
├── render.yaml
└── StudentManagementSystem.sln
```

## Author

**Ariful Islam**, BSc CSE, IUBAT · [Portfolio](https://ariful21m.github.io) · [GitHub](https://github.com/Ariful21m)

## License

MIT
