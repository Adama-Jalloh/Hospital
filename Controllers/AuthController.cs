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
[Tags("Auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IJwtService  _jwt;

    public AuthController(AppDbContext db, IJwtService jwt)
    {
        _db  = db;
        _jwt = jwt;
    }

    /// <summary>Register a new patient account.</summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest req)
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
            Role         = UserRole.Patient
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        // Auto-create patient profile
        _db.Patients.Add(new Patient { UserId = user.Id });
        await _db.SaveChangesAsync();

        var (token, expiresAt) = _jwt.GenerateToken(user);

        return CreatedAtAction(nameof(Register), new AuthResponse
        {
            Token     = token,
            Email     = user.Email,
            Role      = user.Role.ToString(),
            FullName  = $"{user.FirstName} {user.LastName}",
            ExpiresAt = expiresAt
        });
    }

    /// <summary>Login and receive a JWT access token.</summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        var user = await _db.Users.SingleOrDefaultAsync(
            u => u.Email == req.Email.ToLower());

        if (user is null || !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
            return Unauthorized(new { message = "Invalid email or password." });

        var (token, expiresAt) = _jwt.GenerateToken(user);

        return Ok(new AuthResponse
        {
            Token     = token,
            Email     = user.Email,
            Role      = user.Role.ToString(),
            FullName  = $"{user.FirstName} {user.LastName}",
            ExpiresAt = expiresAt
        });
    }
}
