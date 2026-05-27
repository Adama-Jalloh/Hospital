# 🏥 Hospital Appointment Booking API

A modern, well-structured ASP.NET Core 8 REST API for managing hospital appointments with role-based access control, JWT authentication, and full scheduling logic.

---

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Visual Studio 2022 or VS Code with C# extension

---

## Quick Start

```bash
dotnet restore
dotnet run
# Swagger UI → http://localhost:5000
```

---

## Project Structure

```
HospitalApi/
├── Controllers/
│   ├── AuthController.cs          # Register & Login
│   ├── PatientsController.cs      # Patient profiles
│   ├── DoctorsController.cs       # Doctor profiles & schedules
│   └── AppointmentsController.cs  # Booking & management
├── Data/
│   └── AppDbContext.cs            # EF Core + SQLite + seed data
├── DTOs/
│   └── Dtos.cs                    # All request/response shapes
├── Enums/
│   └── Enums.cs                   # AppointmentStatus, Gender, UserRole
├── Models/
│   ├── User.cs
│   ├── Patient.cs
│   ├── Doctor.cs
│   ├── DoctorSchedule.cs
│   └── Appointment.cs
├── Services/
│   ├── JwtService.cs              # Token generation
│   └── AppointmentService.cs      # Slot validation logic
├── appsettings.json
└── Program.cs                     # App bootstrap
```

---

## API Endpoints

### 🔓 Auth (Public)

| Method | Route                   | Description              |
|--------|-------------------------|--------------------------|
| POST   | /api/auth/register      | Register as a patient    |
| POST   | /api/auth/login         | Login, receive JWT token |

### 👤 Patients

| Method | Route              | Roles          | Description              |
|--------|--------------------|----------------|--------------------------|
| GET    | /api/patients      | Admin          | List all patients        |
| GET    | /api/patients/me   | Patient        | Own profile              |
| GET    | /api/patients/{id} | Admin, Doctor  | Get patient by ID        |
| PUT    | /api/patients/me   | Patient        | Update medical profile   |

### 👨‍⚕️ Doctors

| Method | Route                            | Roles          | Description               |
|--------|----------------------------------|----------------|---------------------------|
| GET    | /api/doctors                     | Public         | List doctors (filter by specialization) |
| GET    | /api/doctors/{id}                | Public         | Doctor profile + schedule |
| POST   | /api/doctors/register            | Admin          | Create a doctor account   |
| PUT    | /api/doctors/{id}/profile        | Doctor, Admin  | Update profile            |
| GET    | /api/doctors/{id}/schedules      | Public         | View weekly schedule      |
| POST   | /api/doctors/{id}/schedules      | Doctor, Admin  | Add a schedule slot       |
| DELETE | /api/doctors/{id}/schedules/{sid}| Doctor, Admin  | Deactivate a slot         |

### 📅 Appointments

| Method | Route                          | Roles            | Description                    |
|--------|--------------------------------|------------------|--------------------------------|
| POST   | /api/appointments              | Patient          | Book appointment               |
| GET    | /api/appointments              | All              | List (scoped by role)          |
| GET    | /api/appointments/{id}         | All              | Get by ID                      |
| PATCH  | /api/appointments/{id}/status  | Doctor, Admin    | Confirm / complete / cancel    |
| DELETE | /api/appointments/{id}         | Patient, Admin   | Cancel appointment             |

---

## Status Flow

```
Pending → Confirmed → Completed
    ↓           ↓
 Cancelled   Cancelled
```

---

## Roles & Permissions

| Role    | Capabilities |
|---------|-------------|
| Patient | Register, book appointments, manage own profile |
| Doctor  | Manage schedule, view assigned appointments, add notes |
| Admin   | Full access — manage users, doctors, all appointments |

---

## Default Admin Account

```
Email:    admin@hospital.com
Password: Admin@123
```

---

## Try It in Swagger

1. `POST /api/auth/login` with admin credentials
2. Copy the `token` value
3. Click **Authorize** → paste the token
4. Register a doctor via `POST /api/doctors/register`
5. Add a schedule via `POST /api/doctors/{id}/schedules`
6. Register a patient via `POST /api/auth/register`
7. Book an appointment via `POST /api/appointments`

---

## Configuration

Change `Jwt.Key` in `appsettings.json` before deploying:

```json
{
  "Jwt": {
    "Key": "your-strong-secret-key-here-min-32-chars",
    "Issuer": "HospitalApi",
    "Audience": "HospitalApiClients",
    "ExpiryMinutes": "120"
  }
}
```

> ⚠️ Never commit real secrets to source control. Use environment variables or a secrets manager in production.
