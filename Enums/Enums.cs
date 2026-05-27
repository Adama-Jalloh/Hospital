namespace HospitalApi.Enums;

public enum AppointmentStatus
{
    Pending   = 0,
    Confirmed = 1,
    Cancelled = 2,
    Completed = 3
}

public enum Gender
{
    Male   = 0,
    Female = 1,
    Other  = 2
}

public enum UserRole
{
    Patient = 0,
    Doctor  = 1,
    Admin   = 2
}
