using System.ComponentModel.DataAnnotations;

namespace HospitalApi.Models;

public class Doctor
{
    public int Id { get; set; }

    public int UserId { get; set; }

    [Required, MaxLength(150)]
    public string Specialization { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? LicenseNumber { get; set; }

    [MaxLength(300)]
    public string? Bio { get; set; }

    public int YearsOfExperience { get; set; }

    public decimal ConsultationFee { get; set; }

    public bool IsAvailable { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public User User { get; set; } = null!;
    public ICollection<Appointment>    Appointments    { get; set; } = new List<Appointment>();
    public ICollection<DoctorSchedule> Schedules       { get; set; } = new List<DoctorSchedule>();
}
