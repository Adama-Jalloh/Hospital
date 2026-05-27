using Microsoft.EntityFrameworkCore;
using HospitalApi.Models;
using HospitalApi.Enums;

namespace HospitalApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User>           Users           => Set<User>();
    public DbSet<Patient>        Patients        => Set<Patient>();
    public DbSet<Doctor>         Doctors         => Set<Doctor>();
    public DbSet<DoctorSchedule> DoctorSchedules => Set<DoctorSchedule>();
    public DbSet<Appointment>    Appointments    => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        base.OnModelCreating(mb);

        // ── User ──────────────────────────────────────────────────────────────
        mb.Entity<User>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.Role).HasConversion<string>();
            e.Property(u => u.Gender).HasConversion<string>();
        });

        // ── Patient ───────────────────────────────────────────────────────────
        mb.Entity<Patient>(e =>
        {
            e.HasOne(p => p.User)
             .WithOne(u => u.PatientProfile)
             .HasForeignKey<Patient>(p => p.UserId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── Doctor ────────────────────────────────────────────────────────────
        mb.Entity<Doctor>(e =>
        {
            e.HasOne(d => d.User)
             .WithOne(u => u.DoctorProfile)
             .HasForeignKey<Doctor>(d => d.UserId)
             .OnDelete(DeleteBehavior.Cascade);

            e.Property(d => d.ConsultationFee).HasColumnType("decimal(10,2)");
            e.Property(d => d.IsAvailable).HasDefaultValue(true);
        });

        // ── Appointment ───────────────────────────────────────────────────────
        mb.Entity<Appointment>(e =>
        {
            e.Property(a => a.Status).HasConversion<string>();

            e.HasOne(a => a.Patient)
             .WithMany(p => p.Appointments)
             .HasForeignKey(a => a.PatientId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(a => a.Doctor)
             .WithMany(d => d.Appointments)
             .HasForeignKey(a => a.DoctorId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ── Seed: Admin user ──────────────────────────────────────────────────
        mb.Entity<User>().HasData(new User
        {
            Id           = 1,
            FirstName    = "System",
            LastName     = "Admin",
            Email        = "admin@hospital.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
            Role         = UserRole.Admin,
            Gender       = Gender.Other,
            CreatedAt    = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        });
    }
}
