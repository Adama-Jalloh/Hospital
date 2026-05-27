using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HospitalApi.Data;
using HospitalApi.DTOs;
using HospitalApi.Enums;
using HospitalApi.Models;
using HospitalApi.Services;

namespace HospitalApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[Produces("application/json")]
[Tags("Appointments")]
public class AppointmentsController : ControllerBase
{
    private readonly AppDbContext        _db;
    private readonly IJwtService         _jwt;
    private readonly IAppointmentService _appointmentService;

    public AppointmentsController(
        AppDbContext db, IJwtService jwt, IAppointmentService svc)
    {
        _db                 = db;
        _jwt                = jwt;
        _appointmentService = svc;
    }

    // ── POST /api/appointments ────────────────────────────────────────────────

    /// <summary>Book a new appointment. Patients only.</summary>
    [HttpPost]
    [Authorize(Roles = "Patient")]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Book([FromBody] BookAppointmentRequest req)
    {
        var userId  = _jwt.GetUserIdFromToken(User);
        var patient = await _db.Patients.FirstOrDefaultAsync(p => p.UserId == userId);
        if (patient is null) return NotFound(new { message = "Patient profile not found." });

        var (valid, error) = await _appointmentService.ValidateSlotAsync(
            req.DoctorId, req.AppointmentDate, req.StartTime);

        if (!valid) return BadRequest(new { message = error });

        var endTime = _appointmentService.CalculateEndTime(req.DoctorId, req.StartTime, _db);

        var appointment = new Appointment
        {
            PatientId       = patient.Id,
            DoctorId        = req.DoctorId,
            AppointmentDate = req.AppointmentDate.Date,
            StartTime       = req.StartTime,
            EndTime         = endTime,
            Reason          = req.Reason,
            Status          = AppointmentStatus.Pending
        };

        _db.Appointments.Add(appointment);
        await _db.SaveChangesAsync();

        await LoadNavigationProps(appointment);
        return CreatedAtAction(nameof(GetById), new { id = appointment.Id }, ToDto(appointment));
    }

    // ── GET /api/appointments ─────────────────────────────────────────────────

    /// <summary>
    /// Get appointments. Patients see their own; Doctors see theirs; Admins see all.
    /// Supports filtering by status and date range.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AppointmentResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] AppointmentStatus? status,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var userId = _jwt.GetUserIdFromToken(User);

        var query = _db.Appointments
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .AsQueryable();

        // Scope by role
        if (User.IsInRole("Patient"))
        {
            var patient = await _db.Patients.FirstOrDefaultAsync(p => p.UserId == userId);
            if (patient is null) return Ok(new PagedResult<AppointmentResponse>());
            query = query.Where(a => a.PatientId == patient.Id);
        }
        else if (User.IsInRole("Doctor"))
        {
            var doctor = await _db.Doctors.FirstOrDefaultAsync(d => d.UserId == userId);
            if (doctor is null) return Ok(new PagedResult<AppointmentResponse>());
            query = query.Where(a => a.DoctorId == doctor.Id);
        }

        if (status.HasValue) query = query.Where(a => a.Status == status.Value);
        if (from.HasValue)   query = query.Where(a => a.AppointmentDate >= from.Value.Date);
        if (to.HasValue)     query = query.Where(a => a.AppointmentDate <= to.Value.Date);

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(a => a.AppointmentDate)
            .ThenBy(a => a.StartTime)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => ToDto(a))
            .ToListAsync();

        return Ok(new PagedResult<AppointmentResponse>
        {
            Items = items, TotalCount = total, Page = page, PageSize = pageSize
        });
    }

    // ── GET /api/appointments/{id} ────────────────────────────────────────────

    /// <summary>Get a single appointment by ID.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var appointment = await _db.Appointments
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment is null) return NotFound();

        if (!await CanAccessAppointment(appointment)) return Forbid();

        return Ok(ToDto(appointment));
    }

    // ── PATCH /api/appointments/{id}/status ───────────────────────────────────

    /// <summary>Update appointment status or add notes. Doctors confirm/complete; Patients cancel.</summary>
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateAppointmentRequest req)
    {
        var appointment = await _db.Appointments
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment is null) return NotFound();
        if (!await CanAccessAppointment(appointment)) return Forbid();

        // Role-based status transitions
        if (req.Status.HasValue)
        {
            var (allowed, err) = CanChangeStatus(appointment.Status, req.Status.Value);
            if (!allowed) return BadRequest(new { message = err });
            appointment.Status = req.Status.Value;
        }

        if (req.Notes is not null)              appointment.Notes              = req.Notes;
        if (req.CancellationReason is not null) appointment.CancellationReason = req.CancellationReason;

        appointment.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return Ok(ToDto(appointment));
    }

    // ── DELETE /api/appointments/{id} ─────────────────────────────────────────

    /// <summary>Cancel an appointment. Patients can cancel pending; Admins can cancel any.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Cancel(int id, [FromQuery] string? reason)
    {
        var appointment = await _db.Appointments
            .Include(a => a.Patient)
            .Include(a => a.Doctor)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment is null) return NotFound();
        if (!await CanAccessAppointment(appointment)) return Forbid();

        if (appointment.Status == AppointmentStatus.Completed)
            return BadRequest(new { message = "Cannot cancel a completed appointment." });

        appointment.Status             = AppointmentStatus.Cancelled;
        appointment.CancellationReason = reason;
        appointment.UpdatedAt          = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private async Task<bool> CanAccessAppointment(Appointment appt)
    {
        if (User.IsInRole("Admin")) return true;

        var userId = _jwt.GetUserIdFromToken(User);

        if (User.IsInRole("Patient"))
        {
            var patient = await _db.Patients.FirstOrDefaultAsync(p => p.UserId == userId);
            return patient?.Id == appt.PatientId;
        }

        if (User.IsInRole("Doctor"))
        {
            var doctor = await _db.Doctors.FirstOrDefaultAsync(d => d.UserId == userId);
            return doctor?.Id == appt.DoctorId;
        }

        return false;
    }

    private static (bool allowed, string error) CanChangeStatus(
        AppointmentStatus current, AppointmentStatus next) =>
        (current, next) switch
        {
            (AppointmentStatus.Pending,   AppointmentStatus.Confirmed)  => (true,  ""),
            (AppointmentStatus.Pending,   AppointmentStatus.Cancelled)  => (true,  ""),
            (AppointmentStatus.Confirmed, AppointmentStatus.Completed)  => (true,  ""),
            (AppointmentStatus.Confirmed, AppointmentStatus.Cancelled)  => (true,  ""),
            _ => (false, $"Cannot transition from {current} to {next}.")
        };

    private async Task LoadNavigationProps(Appointment a)
    {
        await _db.Entry(a).Reference(x => x.Patient).LoadAsync();
        await _db.Entry(a.Patient).Reference(x => x.User).LoadAsync();
        await _db.Entry(a).Reference(x => x.Doctor).LoadAsync();
        await _db.Entry(a.Doctor).Reference(x => x.User).LoadAsync();
    }

    private static AppointmentResponse ToDto(Appointment a) => new()
    {
        Id                 = a.Id,
        PatientId          = a.PatientId,
        PatientName        = $"{a.Patient.User.FirstName} {a.Patient.User.LastName}",
        DoctorId           = a.DoctorId,
        DoctorName         = $"Dr. {a.Doctor.User.FirstName} {a.Doctor.User.LastName}",
        Specialization     = a.Doctor.Specialization,
        AppointmentDate    = a.AppointmentDate,
        StartTime          = a.StartTime,
        EndTime            = a.EndTime,
        Status             = a.Status.ToString(),
        Reason             = a.Reason,
        Notes              = a.Notes,
        CancellationReason = a.CancellationReason,
        CreatedAt          = a.CreatedAt
    };
}
