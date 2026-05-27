using System.ComponentModel.DataAnnotations;

namespace HospitalApi.Models;

public class Patient
{
    public int Id { get; set; }

    public int UserId { get; set; }

    [MaxLength(500)]
    public string? MedicalHistory { get; set; }

    [MaxLength(100)]
    public string? BloodType { get; set; }

    [MaxLength(200)]
    public string? Allergies { get; set; }

    [MaxLength(200)]
    public string? Address { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public User User { get; set; } = null!;
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
