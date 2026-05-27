using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HospitalApi.Data;
using HospitalApi.DTOs;
using HospitalApi.Services;

namespace HospitalApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[Produces("application/json")]
[Tags("Patients")]
public class PatientsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IJwtService  _jwt;

    public PatientsController(AppDbContext db, IJwtService jwt)
    {
        _db  = db;
        _jwt = jwt;
    }

    /// <summary>Get all patients. Admin only.</summary>
    [HttpGet]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(PagedResult<PatientResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        var query = _db.Patients.Include(p => p.User);
        var total = await query.CountAsync();
        var items = await query
            .OrderBy(p => p.User.LastName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => ToDto(p))
            .ToListAsync();

        return Ok(new PagedResult<PatientResponse>
        {
            Items = items, TotalCount = total, Page = page, PageSize = pageSize
        });
    }

    /// <summary>Get own patient profile.</summary>
    [HttpGet("me")]
    [Authorize(Roles = "Patient")]
    [ProducesResponseType(typeof(PatientResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMe()
    {
        var userId  = _jwt.GetUserIdFromToken(User);
        var patient = await _db.Patients.Include(p => p.User)
                                        .FirstOrDefaultAsync(p => p.UserId == userId);

        return patient is null ? NotFound() : Ok(ToDto(patient));
    }

    /// <summary>Get patient by ID. Admin only.</summary>
    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin,Doctor")]
    [ProducesResponseType(typeof(PatientResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var patient = await _db.Patients.Include(p => p.User)
                                        .FirstOrDefaultAsync(p => p.Id == id);

        return patient is null ? NotFound() : Ok(ToDto(patient));
    }

    /// <summary>Update own medical profile.</summary>
    [HttpPut("me")]
    [Authorize(Roles = "Patient")]
    [ProducesResponseType(typeof(PatientResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateMe([FromBody] PatientProfileRequest req)
    {
        var userId  = _jwt.GetUserIdFromToken(User);
        var patient = await _db.Patients.Include(p => p.User)
                                        .FirstOrDefaultAsync(p => p.UserId == userId);

        if (patient is null) return NotFound();

        patient.MedicalHistory = req.MedicalHistory;
        patient.BloodType      = req.BloodType;
        patient.Allergies      = req.Allergies;
        patient.Address        = req.Address;

        await _db.SaveChangesAsync();
        return Ok(ToDto(patient));
    }

    private static PatientResponse ToDto(Models.Patient p) => new()
    {
        Id             = p.Id,
        UserId         = p.UserId,
        FullName       = $"{p.User.FirstName} {p.User.LastName}",
        Email          = p.User.Email,
        PhoneNumber    = p.User.PhoneNumber,
        Gender         = p.User.Gender.ToString(),
        DateOfBirth    = p.User.DateOfBirth,
        MedicalHistory = p.MedicalHistory,
        BloodType      = p.BloodType,
        Allergies      = p.Allergies,
        Address        = p.Address
    };
}
