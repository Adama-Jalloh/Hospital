using System.ComponentModel.DataAnnotations;
using HospitalApi.Enums;

namespace HospitalApi.DTOs;

// ══════════════════════════════════════════════════════════════════════════════
// AUTH
// ══════════════════════════════════════════════════════════════════════════════

public class RegisterRequest
{
    [Required, MaxLength(100)] public string FirstName   { get; set; } = string.Empty;
    [Required, MaxLength(100)] public string LastName    { get; set; } = string.Empty;
    [Required, EmailAddress]   public string Email       { get; set; } = string.Empty;
    [Required, MinLength(6)]   public string Password    { get; set; } = string.Empty;
    [Phone]                    public string? PhoneNumber { get; set; }
    public Gender Gender     { get; set; }
    public DateTime? DateOfBirth { get; set; }
}

public class LoginRequest
{
    [Required, EmailAddress] public string Email    { get; set; } = string.Empty;
    [Required]               public string Password { get; set; } = string.Empty;
}

public class AuthResponse
{
    public string   Token     { get; set; } = string.Empty;
    public string   Email     { get; set; } = string.Empty;
    public string   Role      { get; set; } = string.Empty;
    public string   FullName  { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}

// ══════════════════════════════════════════════════════════════════════════════
// PATIENT
// ══════════════════════════════════════════════════════════════════════════════

public class PatientProfileRequest
{
    [MaxLength(500)] public string? MedicalHistory { get; set; }
    [MaxLength(100)] public string? BloodType      { get; set; }
    [MaxLength(200)] public string? Allergies      { get; set; }
    [MaxLength(200)] public string? Address        { get; set; }
}

public class PatientResponse
{
    public int      Id             { get; set; }
    public int      UserId         { get; set; }
    public string   FullName       { get; set; } = string.Empty;
    public string   Email          { get; set; } = string.Empty;
    public string?  PhoneNumber    { get; set; }
    public string   Gender         { get; set; } = string.Empty;
    public DateTime? DateOfBirth   { get; set; }
    public string?  MedicalHistory { get; set; }
    public string?  BloodType      { get; set; }
    public string?  Allergies      { get; set; }
    public string?  Address        { get; set; }
}

// ══════════════════════════════════════════════════════════════════════════════
// DOCTOR
// ══════════════════════════════════════════════════════════════════════════════

public class DoctorProfileRequest
{
    [Required, MaxLength(150)] public string Specialization    { get; set; } = string.Empty;
    [MaxLength(100)]           public string? LicenseNumber    { get; set; }
    [MaxLength(300)]           public string? Bio              { get; set; }
    public int     YearsOfExperience { get; set; }
    public decimal ConsultationFee   { get; set; }
}

public class RegisterDoctorRequest
{
    [Required, MaxLength(100)] public string  FirstName         { get; set; } = string.Empty;
    [Required, MaxLength(100)] public string  LastName          { get; set; } = string.Empty;
    [Required, EmailAddress]   public string  Email             { get; set; } = string.Empty;
    [Required, MinLength(6)]   public string  Password          { get; set; } = string.Empty;
    [Phone]                    public string? PhoneNumber       { get; set; }
    public Gender              Gender                           { get; set; }
    public DateTime?           DateOfBirth                      { get; set; }
    [Required, MaxLength(150)] public string  Specialization    { get; set; } = string.Empty;
    [MaxLength(100)]           public string? LicenseNumber     { get; set; }
    [MaxLength(300)]           public string? Bio               { get; set; }
    public int                 YearsOfExperience                { get; set; }
    public decimal             ConsultationFee                  { get; set; }
}

public class DoctorResponse
{
    public int     Id                { get; set; }
    public int     UserId            { get; set; }
    public string  FullName          { get; set; } = string.Empty;
    public string  Email             { get; set; } = string.Empty;
    public string? PhoneNumber       { get; set; }
    public string  Specialization    { get; set; } = string.Empty;
    public string? LicenseNumber     { get; set; }
    public string? Bio               { get; set; }
    public int     YearsOfExperience { get; set; }
    public decimal ConsultationFee   { get; set; }
    public bool    IsAvailable       { get; set; }
}

// ══════════════════════════════════════════════════════════════════════════════
// SCHEDULE
// ══════════════════════════════════════════════════════════════════════════════

public class ScheduleRequest
{
    [Required] public DayOfWeek DayOfWeek          { get; set; }
    [Required] public TimeSpan  StartTime          { get; set; }
    [Required] public TimeSpan  EndTime            { get; set; }
               public int       SlotDurationMinutes { get; set; } = 30;
}

public class ScheduleResponse
{
    public int       Id                  { get; set; }
    public int       DoctorId            { get; set; }
    public string    DayOfWeek           { get; set; } = string.Empty;
    public TimeSpan  StartTime           { get; set; }
    public TimeSpan  EndTime             { get; set; }
    public int       SlotDurationMinutes { get; set; }
    public bool      IsActive            { get; set; }
}

// ══════════════════════════════════════════════════════════════════════════════
// APPOINTMENT
// ══════════════════════════════════════════════════════════════════════════════

public class BookAppointmentRequest
{
    [Required] public int      DoctorId        { get; set; }
    [Required] public DateTime AppointmentDate { get; set; }
    [Required] public TimeSpan StartTime       { get; set; }
    [MaxLength(500)] public string? Reason     { get; set; }
}

public class UpdateAppointmentRequest
{
    public AppointmentStatus? Status             { get; set; }
    [MaxLength(1000)] public string? Notes       { get; set; }
    [MaxLength(500)]  public string? CancellationReason { get; set; }
}

public class AppointmentResponse
{
    public int    Id              { get; set; }
    public int    PatientId       { get; set; }
    public string PatientName     { get; set; } = string.Empty;
    public int    DoctorId        { get; set; }
    public string DoctorName      { get; set; } = string.Empty;
    public string Specialization  { get; set; } = string.Empty;
    public DateTime AppointmentDate { get; set; }
    public TimeSpan StartTime     { get; set; }
    public TimeSpan EndTime       { get; set; }
    public string Status          { get; set; } = string.Empty;
    public string? Reason         { get; set; }
    public string? Notes          { get; set; }
    public string? CancellationReason { get; set; }
    public DateTime CreatedAt     { get; set; }
}

// ══════════════════════════════════════════════════════════════════════════════
// SHARED
// ══════════════════════════════════════════════════════════════════════════════

public class PagedResult<T>
{
    public IEnumerable<T> Items      { get; set; } = Enumerable.Empty<T>();
    public int            TotalCount { get; set; }
    public int            Page       { get; set; }
    public int            PageSize   { get; set; }
    public int            TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
}
