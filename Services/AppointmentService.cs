using Microsoft.EntityFrameworkCore;
using HospitalApi.Data;
using HospitalApi.Enums;
using HospitalApi.Models;

namespace HospitalApi.Services;

public interface IAppointmentService
{
    Task<(bool isValid, string error)> ValidateSlotAsync(
        int doctorId, DateTime date, TimeSpan startTime, int? excludeAppointmentId = null);
    TimeSpan CalculateEndTime(int doctorId, TimeSpan startTime, AppDbContext db);
}

public class AppointmentService : IAppointmentService
{
    private readonly AppDbContext _db;

    public AppointmentService(AppDbContext db) => _db = db;

    public async Task<(bool isValid, string error)> ValidateSlotAsync(
        int doctorId, DateTime date, TimeSpan startTime, int? excludeId = null)
    {
        // 1. Check doctor exists and is available
        var doctor = await _db.Doctors
            .Include(d => d.Schedules)
            .FirstOrDefaultAsync(d => d.Id == doctorId);

        if (doctor is null)        return (false, "Doctor not found.");
        if (!doctor.IsAvailable)   return (false, "Doctor is not currently accepting appointments.");

        // 2. Check appointment is not in the past
        var appointmentDateTime = date.Date + startTime;
        if (appointmentDateTime < DateTime.UtcNow)
            return (false, "Cannot book an appointment in the past.");

        // 3. Check doctor has a schedule for that day
        var schedule = doctor.Schedules.FirstOrDefault(
            s => s.DayOfWeek == date.DayOfWeek && s.IsActive);

        if (schedule is null)
            return (false, $"Doctor has no schedule on {date.DayOfWeek}.");

        // 4. Check slot is within working hours
        var endTime = startTime.Add(TimeSpan.FromMinutes(schedule.SlotDurationMinutes));
        if (startTime < schedule.StartTime || endTime > schedule.EndTime)
            return (false, "Requested time is outside doctor's working hours.");

        // 5. Check for conflicts
        var conflict = await _db.Appointments
            .Where(a => a.DoctorId == doctorId
                     && a.AppointmentDate.Date == date.Date
                     && a.Status != AppointmentStatus.Cancelled
                     && (excludeId == null || a.Id != excludeId)
                     && a.StartTime < endTime
                     && a.EndTime   > startTime)
            .AnyAsync();

        if (conflict)
            return (false, "This time slot is already booked.");

        return (true, string.Empty);
    }

    public TimeSpan CalculateEndTime(int doctorId, TimeSpan startTime, AppDbContext db)
    {
        var slotMinutes = db.DoctorSchedules
            .Where(s => s.DoctorId == doctorId && s.IsActive)
            .Select(s => s.SlotDurationMinutes)
            .FirstOrDefault(30);

        return startTime.Add(TimeSpan.FromMinutes(slotMinutes));
    }
}
