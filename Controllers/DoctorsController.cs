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
[Produces("application/json")]
[Tags("Doctors")]
public class DoctorsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IJwtService  _jwt;

    public DoctorsController(AppDbContext db, IJwtService jwt)
    {
        _db  = db;
        _jwt = jwt;
    }

    // ── GET /api/doctors ──────────────────────────────────────────────────────

    /// <summary>List all available doctors. Optionally filter by specialization.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResult<DoctorResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? specialization,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var query = _db.Doctors
            .Include(d => d.User)
            .Where(d => d.IsAvailable);

        if (!string.IsNullOrWhiteSpace(specialization))
            query = query.Where(d =>
                d.Specialization.ToLower().Contains(specialization.ToLower()));

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(d => d.User.LastName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(d => ToDto(d))
            .ToListAsync();

        return Ok(new PagedResult<DoctorResponse>
        {
            Items      = items,
            TotalCount = total,
            Page       = page,
            PageSize   = pageSize
        });
    }

    // ── GET /api/doctors/{id} ─────────────────────────────────────────────────

    /// <summary>Get a doctor's full profile including schedule.</summary>
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(DoctorResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var doctor = await _db.Doctors
            .Include(d => d.User)
            .Include(d => d.Schedules.Where(s => s.IsActive))
            .FirstOrDefaultAsync(d => d.Id == id);

        return doctor is null ? NotFound() : Ok(ToDto(doctor));
    }

    // ── POST /api/doctors/register  (Admin only) ──────────────────────────────

    /// <summary>Register a new doctor account. Admin only.</summary>
    [HttpPost("register")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(DoctorResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegisterDoctor([FromBody] RegisterDoctorRequest req)
    {
        if (await _db.Users.AnyAsync(u => u.Email == req.Email.ToLower()))
            return Conflict(new { message = "Email is already registered." });

        var user = new User
        {
            FirstName    = req.FirstName.Trim(),
            LastName     = req.LastName.Trim(),
            Email        = req.Email.ToLower().Trim(),
            PhoneNumber  = req.PhoneNumber,
            Gender       = req.Gender,
            DateOfBirth  = req.DateOfBirth,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            Role         = UserRole.Doctor
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var doctor = new Doctor
        {
            UserId            = user.Id,
            Specialization    = req.Specialization.Trim(),
            LicenseNumber     = req.LicenseNumber,
            Bio               = req.Bio,
            YearsOfExperience = req.YearsOfExperience,
            ConsultationFee   = req.ConsultationFee
        };

        _db.Doctors.Add(doctor);
        await _db.SaveChangesAsync();

        await _db.Entry(doctor).Reference(d => d.User).LoadAsync();
        return CreatedAtAction(nameof(GetById), new { id = doctor.Id }, ToDto(doctor));
    }

    // ── PUT /api/doctors/{id}/profile ─────────────────────────────────────────

    /// <summary>Update doctor profile. Doctor can update own profile; Admin can update any.</summary>
    [HttpPut("{id:int}/profile")]
    [Authorize(Roles = "Doctor,Admin")]
    [ProducesResponseType(typeof(DoctorResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateProfile(int id, [FromBody] DoctorProfileRequest req)
    {
        var doctor = await _db.Doctors.Include(d => d.User).FirstOrDefaultAsync(d => d.Id == id);
        if (doctor is null) return NotFound();

        var currentUserId = _jwt.GetUserIdFromToken(User);
        var isAdmin = User.IsInRole("Admin");

        if (!isAdmin && doctor.UserId != currentUserId)
            return Forbid();

        doctor.Specialization    = req.Specialization.Trim();
        doctor.LicenseNumber     = req.LicenseNumber;
        doctor.Bio               = req.Bio;
        doctor.YearsOfExperience = req.YearsOfExperience;
        doctor.ConsultationFee   = req.ConsultationFee;

        await _db.SaveChangesAsync();
        return Ok(ToDto(doctor));
    }

    // ── POST /api/doctors/{id}/schedules ──────────────────────────────────────

    /// <summary>Add a weekly schedule slot for a doctor.</summary>
    [HttpPost("{id:int}/schedules")]
    [Authorize(Roles = "Doctor,Admin")]
    [ProducesResponseType(typeof(ScheduleResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddSchedule(int id, [FromBody] ScheduleRequest req)
    {
        var doctor = await _db.Doctors.FindAsync(id);
        if (doctor is null) return NotFound();

        var currentUserId = _jwt.GetUserIdFromToken(User);
        if (!User.IsInRole("Admin") && doctor.UserId != currentUserId) return Forbid();

        if (req.EndTime <= req.StartTime)
            return BadRequest(new { message = "EndTime must be after StartTime." });

        var schedule = new DoctorSchedule
        {
            DoctorId            = id,
            DayOfWeek           = req.DayOfWeek,
            StartTime           = req.StartTime,
            EndTime             = req.EndTime,
            SlotDurationMinutes = req.SlotDurationMinutes
        };

        _db.DoctorSchedules.Add(schedule);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id }, ToScheduleDto(schedule));
    }

    // ── GET /api/doctors/{id}/schedules ───────────────────────────────────────

    /// <summary>Get all active schedule slots for a doctor.</summary>
    [HttpGet("{id:int}/schedules")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IEnumerable<ScheduleResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSchedules(int id)
    {
        var schedules = await _db.DoctorSchedules
            .Where(s => s.DoctorId == id && s.IsActive)
            .OrderBy(s => s.DayOfWeek)
            .ThenBy(s => s.StartTime)
            .Select(s => ToScheduleDto(s))
            .ToListAsync();

        return Ok(schedules);
    }

    // ── DELETE /api/doctors/{id}/schedules/{scheduleId} ───────────────────────

    /// <summary>Deactivate a schedule slot.</summary>
    [HttpDelete("{id:int}/schedules/{scheduleId:int}")]
    [Authorize(Roles = "Doctor,Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteSchedule(int id, int scheduleId)
    {
        var schedule = await _db.DoctorSchedules
            .FirstOrDefaultAsync(s => s.Id == scheduleId && s.DoctorId == id);

        if (schedule is null) return NotFound();

        schedule.IsActive = false;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ── Mappers ───────────────────────────────────────────────────────────────

    private static DoctorResponse ToDto(Doctor d) => new()
    {
        Id                = d.Id,
        UserId            = d.UserId,
        FullName          = $"{d.User.FirstName} {d.User.LastName}",
        Email             = d.User.Email,
        PhoneNumber       = d.User.PhoneNumber,
        Specialization    = d.Specialization,
        LicenseNumber     = d.LicenseNumber,
        Bio               = d.Bio,
        YearsOfExperience = d.YearsOfExperience,
        ConsultationFee   = d.ConsultationFee,
        IsAvailable       = d.IsAvailable
    };

    private static ScheduleResponse ToScheduleDto(DoctorSchedule s) => new()
    {
        Id                  = s.Id,
        DoctorId            = s.DoctorId,
        DayOfWeek           = s.DayOfWeek.ToString(),
        StartTime           = s.StartTime,
        EndTime             = s.EndTime,
        SlotDurationMinutes = s.SlotDurationMinutes,
        IsActive            = s.IsActive
    };
}
