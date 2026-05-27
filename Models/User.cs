using System.ComponentModel.DataAnnotations;
using HospitalApi.Enums;

namespace HospitalApi.Models;

public class User
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    [Phone, MaxLength(20)]
    public string? PhoneNumber { get; set; }

    public Gender Gender { get; set; }

    public DateTime? DateOfBirth { get; set; }

    public UserRole Role { get; set; } = UserRole.Patient;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public Patient?  PatientProfile { get; set; }
    public Doctor?   DoctorProfile  { get; set; }
}
