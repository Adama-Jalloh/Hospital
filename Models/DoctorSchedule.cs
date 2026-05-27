using System.ComponentModel.DataAnnotations;

namespace HospitalApi.Models;

public class DoctorSchedule
{
    public int Id { get; set; }

    public int DoctorId { get; set; }

    /// <summary>0 = Sunday … 6 = Saturday</summary>
    public DayOfWeek DayOfWeek { get; set; }

    public TimeSpan StartTime { get; set; }

    public TimeSpan EndTime { get; set; }

    /// <summary>Slot duration in minutes (e.g. 30)</summary>
    public int SlotDurationMinutes { get; set; } = 30;

    public bool IsActive { get; set; } = true;

    // Navigation
    public Doctor Doctor { get; set; } = null!;
}
