-- ============================================================
--  HOSPITAL APPOINTMENT BOOKING — SSMS SETUP SCRIPT
--  Run this entire file in SSMS before starting the API.
--  Steps: Create DB → Tables → Indexes → Seed Data
-- ============================================================


-- ─────────────────────────────────────────────────────────────
-- 1. CREATE DATABASE
-- ─────────────────────────────────────────────────────────────
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'HospitalDb')
BEGIN
    CREATE DATABASE HospitalDb;
    PRINT 'Database HospitalDb created.';
END
ELSE
    PRINT 'Database HospitalDb already exists.';
GO

USE HospitalDb;
GO


-- ─────────────────────────────────────────────────────────────
-- 2. TABLES
-- ─────────────────────────────────────────────────────────────

-- Users
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name = 'Users' AND xtype = 'U')
BEGIN
    CREATE TABLE Users (
        Id          INT IDENTITY(1,1) PRIMARY KEY,
        FirstName   NVARCHAR(100)  NOT NULL,
        LastName    NVARCHAR(100)  NOT NULL,
        Email       NVARCHAR(200)  NOT NULL,
        PasswordHash NVARCHAR(MAX) NOT NULL,
        PhoneNumber NVARCHAR(20)   NULL,
        Gender      NVARCHAR(10)   NOT NULL DEFAULT 'Other',
        DateOfBirth DATETIME2      NULL,
        Role        NVARCHAR(20)   NOT NULL DEFAULT 'Patient',
        CreatedAt   DATETIME2      NOT NULL DEFAULT GETUTCDATE()
    );
    PRINT 'Table Users created.';
END
GO

-- Unique index on Email
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Users_Email')
BEGIN
    CREATE UNIQUE INDEX IX_Users_Email ON Users(Email);
    PRINT 'Index IX_Users_Email created.';
END
GO

-- Patients
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name = 'Patients' AND xtype = 'U')
BEGIN
    CREATE TABLE Patients (
        Id             INT IDENTITY(1,1) PRIMARY KEY,
        UserId         INT            NOT NULL,
        MedicalHistory NVARCHAR(500)  NULL,
        BloodType      NVARCHAR(10)   NULL,
        Allergies      NVARCHAR(200)  NULL,
        Address        NVARCHAR(200)  NULL,
        CreatedAt      DATETIME2      NOT NULL DEFAULT GETUTCDATE(),

        CONSTRAINT FK_Patients_Users FOREIGN KEY (UserId)
            REFERENCES Users(Id) ON DELETE CASCADE
    );
    PRINT 'Table Patients created.';
END
GO

-- Doctors
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name = 'Doctors' AND xtype = 'U')
BEGIN
    CREATE TABLE Doctors (
        Id                 INT IDENTITY(1,1) PRIMARY KEY,
        UserId             INT             NOT NULL,
        Specialization     NVARCHAR(150)   NOT NULL,
        LicenseNumber      NVARCHAR(100)   NULL,
        Bio                NVARCHAR(300)   NULL,
        YearsOfExperience  INT             NOT NULL DEFAULT 0,
        ConsultationFee    DECIMAL(10,2)   NOT NULL DEFAULT 0.00,
        IsAvailable        BIT             NOT NULL DEFAULT 1,
        CreatedAt          DATETIME2       NOT NULL DEFAULT GETUTCDATE(),

        CONSTRAINT FK_Doctors_Users FOREIGN KEY (UserId)
            REFERENCES Users(Id) ON DELETE CASCADE
    );
    PRINT 'Table Doctors created.';
END
GO

-- DoctorSchedules
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name = 'DoctorSchedules' AND xtype = 'U')
BEGIN
    CREATE TABLE DoctorSchedules (
        Id                  INT IDENTITY(1,1) PRIMARY KEY,
        DoctorId            INT          NOT NULL,
        DayOfWeek           INT          NOT NULL,  -- 0=Sun, 1=Mon ... 6=Sat
        StartTime           TIME         NOT NULL,
        EndTime             TIME         NOT NULL,
        SlotDurationMinutes INT          NOT NULL DEFAULT 30,
        IsActive            BIT          NOT NULL DEFAULT 1,

        CONSTRAINT FK_DoctorSchedules_Doctors FOREIGN KEY (DoctorId)
            REFERENCES Doctors(Id) ON DELETE CASCADE
    );
    PRINT 'Table DoctorSchedules created.';
END
GO

-- Appointments
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name = 'Appointments' AND xtype = 'U')
BEGIN
    CREATE TABLE Appointments (
        Id                 INT IDENTITY(1,1) PRIMARY KEY,
        PatientId          INT            NOT NULL,
        DoctorId           INT            NOT NULL,
        AppointmentDate    DATETIME2      NOT NULL,
        StartTime          TIME           NOT NULL,
        EndTime            TIME           NOT NULL,
        Status             NVARCHAR(20)   NOT NULL DEFAULT 'Pending',
        Reason             NVARCHAR(500)  NULL,
        Notes              NVARCHAR(1000) NULL,
        CancellationReason NVARCHAR(500)  NULL,
        CreatedAt          DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
        UpdatedAt          DATETIME2      NULL,

        CONSTRAINT FK_Appointments_Patients FOREIGN KEY (PatientId)
            REFERENCES Patients(Id),

        CONSTRAINT FK_Appointments_Doctors FOREIGN KEY (DoctorId)
            REFERENCES Doctors(Id)
    );
    PRINT 'Table Appointments created.';
END
GO


-- ─────────────────────────────────────────────────────────────
-- 3. INDEXES  (performance on common queries)
-- ─────────────────────────────────────────────────────────────

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Appointments_DoctorId_Date')
    CREATE INDEX IX_Appointments_DoctorId_Date
        ON Appointments(DoctorId, AppointmentDate);
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Appointments_PatientId')
    CREATE INDEX IX_Appointments_PatientId
        ON Appointments(PatientId);
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Appointments_Status')
    CREATE INDEX IX_Appointments_Status
        ON Appointments(Status);
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_DoctorSchedules_DoctorId')
    CREATE INDEX IX_DoctorSchedules_DoctorId
        ON DoctorSchedules(DoctorId);
GO

PRINT 'Indexes created.';
GO


-- ─────────────────────────────────────────────────────────────
-- 4. SEED DATA
-- ─────────────────────────────────────────────────────────────

-- Admin user (Password: Admin@123)
IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'admin@hospital.com')
BEGIN
    INSERT INTO Users (FirstName, LastName, Email, PasswordHash, Gender, Role, CreatedAt)
    VALUES (
        'System', 'Admin',
        'admin@hospital.com',
        '$2a$11$ow9L0GgWFgXmqGeNjpLqLujkFUmJqhJ3BgYgJSBczTqhrHnFCcv7m', -- Admin@123
        'Other',
        'Admin',
        '2024-01-01T00:00:00Z'
    );
    PRINT 'Admin user seeded.';
END
GO

-- Sample Doctor user (Password: Doctor@123)
IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'dr.smith@hospital.com')
BEGIN
    INSERT INTO Users (FirstName, LastName, Email, PasswordHash, PhoneNumber, Gender, Role, CreatedAt)
    VALUES (
        'John', 'Smith',
        'dr.smith@hospital.com',
        '$2a$11$92IXUNpkjO0rOQ5byMi.Ye4oKoEa3Ro9llC/.og/at2uheWG/igi.',  -- Doctor@123
        '555-0101',
        'Male',
        'Doctor',
        '2024-01-01T00:00:00Z'
    );

    DECLARE @DoctorUserId INT = SCOPE_IDENTITY();

    INSERT INTO Doctors (UserId, Specialization, LicenseNumber, Bio, YearsOfExperience, ConsultationFee, IsAvailable)
    VALUES (
        @DoctorUserId,
        'Cardiology',
        'LIC-12345',
        'Experienced cardiologist with 10+ years in cardiac care.',
        10,
        150.00,
        1
    );

    DECLARE @DoctorId INT = SCOPE_IDENTITY();

    -- Monday–Friday schedule: 09:00–17:00, 30-min slots
    INSERT INTO DoctorSchedules (DoctorId, DayOfWeek, StartTime, EndTime, SlotDurationMinutes, IsActive)
    VALUES
        (@DoctorId, 1, '09:00', '17:00', 30, 1),  -- Monday
        (@DoctorId, 2, '09:00', '17:00', 30, 1),  -- Tuesday
        (@DoctorId, 3, '09:00', '17:00', 30, 1),  -- Wednesday
        (@DoctorId, 4, '09:00', '17:00', 30, 1),  -- Thursday
        (@DoctorId, 5, '09:00', '17:00', 30, 1);  -- Friday

    PRINT 'Sample doctor seeded with schedule.';
END
GO

-- Sample Patient user (Password: Patient@123)
IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'jane.doe@email.com')
BEGIN
    INSERT INTO Users (FirstName, LastName, Email, PasswordHash, PhoneNumber, Gender, DateOfBirth, Role, CreatedAt)
    VALUES (
        'Jane', 'Doe',
        'jane.doe@email.com',
        '$2a$11$92IXUNpkjO0rOQ5byMi.Ye4oKoEa3Ro9llC/.og/at2uheWG/igi.',  -- Patient@123
        '555-0202',
        'Female',
        '1990-05-15',
        'Patient',
        '2024-01-01T00:00:00Z'
    );

    DECLARE @PatientUserId INT = SCOPE_IDENTITY();

    INSERT INTO Patients (UserId, BloodType, Allergies, Address)
    VALUES (@PatientUserId, 'O+', 'Penicillin', '123 Main Street, City');

    PRINT 'Sample patient seeded.';
END
GO


-- ─────────────────────────────────────────────────────────────
-- 5. VERIFICATION QUERIES  (run to confirm everything is set up)
-- ─────────────────────────────────────────────────────────────

SELECT 'Users'           AS TableName, COUNT(*) AS RowCount FROM Users
UNION ALL
SELECT 'Patients',        COUNT(*) FROM Patients
UNION ALL
SELECT 'Doctors',         COUNT(*) FROM Doctors
UNION ALL
SELECT 'DoctorSchedules', COUNT(*) FROM DoctorSchedules
UNION ALL
SELECT 'Appointments',    COUNT(*) FROM Appointments;
GO

PRINT '✅ HospitalDb setup complete. You can now run the API.';
GO


-- ─────────────────────────────────────────────────────────────
-- 6. USEFUL QUERIES FOR DAILY USE IN SSMS
-- ─────────────────────────────────────────────────────────────

-- View all appointments with patient and doctor names
/*
SELECT
    a.Id,
    CONCAT(pu.FirstName, ' ', pu.LastName)  AS Patient,
    CONCAT('Dr. ', du.FirstName, ' ', du.LastName) AS Doctor,
    d.Specialization,
    CAST(a.AppointmentDate AS DATE)         AS Date,
    a.StartTime,
    a.EndTime,
    a.Status,
    a.Reason
FROM Appointments a
JOIN Patients p  ON a.PatientId = p.Id
JOIN Users    pu ON p.UserId    = pu.Id
JOIN Doctors  d  ON a.DoctorId  = d.Id
JOIN Users    du ON d.UserId    = du.Id
ORDER BY a.AppointmentDate DESC, a.StartTime;
*/

-- View all doctors with their schedules
/*
SELECT
    CONCAT('Dr. ', u.FirstName, ' ', u.LastName) AS Doctor,
    d.Specialization,
    d.ConsultationFee,
    CASE ds.DayOfWeek
        WHEN 0 THEN 'Sunday'
        WHEN 1 THEN 'Monday'
        WHEN 2 THEN 'Tuesday'
        WHEN 3 THEN 'Wednesday'
        WHEN 4 THEN 'Thursday'
        WHEN 5 THEN 'Friday'
        WHEN 6 THEN 'Saturday'
    END AS Day,
    ds.StartTime,
    ds.EndTime,
    ds.SlotDurationMinutes
FROM Doctors d
JOIN Users           u  ON d.UserId   = u.Id
JOIN DoctorSchedules ds ON ds.DoctorId = d.Id
WHERE ds.IsActive = 1
ORDER BY d.Id, ds.DayOfWeek;
*/

-- Count appointments by status
/*
SELECT Status, COUNT(*) AS Total
FROM Appointments
GROUP BY Status;
*/

-- Find today's appointments
/*
SELECT
    CONCAT(pu.FirstName, ' ', pu.LastName)         AS Patient,
    CONCAT('Dr. ', du.FirstName, ' ', du.LastName) AS Doctor,
    a.StartTime, a.EndTime, a.Status, a.Reason
FROM Appointments a
JOIN Patients p  ON a.PatientId = p.Id
JOIN Users    pu ON p.UserId    = pu.Id
JOIN Doctors  d  ON a.DoctorId  = d.Id
JOIN Users    du ON d.UserId    = du.Id
WHERE CAST(a.AppointmentDate AS DATE) = CAST(GETUTCDATE() AS DATE)
ORDER BY a.StartTime;
*/
