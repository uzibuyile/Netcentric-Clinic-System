/* =============================================================================
   Reservoir Hills Clinic - ARCHIVED DESTRUCTIVE DEMO SCHEMA
   Target: SQL Server 2019 / LocalDB  (Data Source=(localdb)\MSSQLLocalDB)

   Reverse-engineered from the ADO.NET repositories under:
     Auth/Repositories, Booking/Repositories, Booking/Services,
     Staff/Repositories, Dashboard/Repositories

   Legacy layer: the singular tables below are dropped and recreated. This
   DESTROYS legacy data, so only run it against the local development database.
   The additive canonical foundation at the end deliberately keeps its plural
   tables separate so current Web Forms repositories remain compatible.
   ============================================================================= */

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/* This archived script is retained for fixture extraction, not execution. */
RAISERROR('Archived reset script: use Database/Apply-WebsiteMigrations.ps1 or Tests/Prepare-TestEnvironment.ps1. This session is switched to NOEXEC.', 16, 1);
SET NOEXEC ON;
GO
IF DB_ID('ClinicManagementDB') IS NULL
    CREATE DATABASE ClinicManagementDB;
GO

USE ClinicManagementDB;
GO

/* ---- drop in reverse dependency order -------------------------------------- */
DROP TABLE IF EXISTS dbo.Prescription;
DROP TABLE IF EXISTS dbo.Consultation;
DROP TABLE IF EXISTS dbo.Appointment;
DROP TABLE IF EXISTS dbo.StaffTask;
DROP TABLE IF EXISTS dbo.Administrator;
DROP TABLE IF EXISTS dbo.Receptionist;
DROP TABLE IF EXISTS dbo.Doctor;
DROP TABLE IF EXISTS dbo.Patient;
DROP TABLE IF EXISTS dbo.Staff;
-- dbo.Users is now the additive canonical account table. It is intentionally
-- preserved here; a retired pre-canonical table is safely renamed below.
GO

/* ---- Staff ---------------------------------------------------------------------
   staffRole values must match the UserRole enum names the app parses with
   Enum.TryParse: 'Doctor', 'Receptionist', 'HospitalAdmin', 'SystemAdmin'.
   resetQuestion / resetAnswerHash are read by StaffRepository.ReadStaff (SELECT *)
   but never written by the current code - kept nullable so the reader doesn't
   throw on a missing column.
--------------------------------------------------------------------------------- */
CREATE TABLE dbo.Staff
(
    staffID             INT            IDENTITY(1,1) NOT NULL CONSTRAINT PK_Staff PRIMARY KEY,
    staffNumber         NVARCHAR(30)   NULL,
    firstName           NVARCHAR(100)  NOT NULL,
    lastName            NVARCHAR(100)  NOT NULL,
    gender              NVARCHAR(20)   NULL,
    dateOfBirth         DATE           NULL,
    phoneNumber         NVARCHAR(40)   NULL,
    idNumber            NVARCHAR(40)   NULL,
    emailAddress        NVARCHAR(256)  NULL,
    username            NVARCHAR(100)  NULL,
    passwordHash        NVARCHAR(512)  NULL,
    mustChangePassword  BIT            NOT NULL CONSTRAINT DF_Staff_mustChangePassword DEFAULT (0),
    staffRole           NVARCHAR(40)   NOT NULL,
    staffStatus         NVARCHAR(40)   NULL,
    resetQuestion       NVARCHAR(256)  NULL,
    resetAnswerHash     NVARCHAR(512)  NULL,
    isDeleted           BIT            NOT NULL CONSTRAINT DF_Staff_isDeleted DEFAULT (0)
);
GO

/* ---- Patient ----------------------------------------------------------------- */
CREATE TABLE dbo.Patient
(
    patientID        INT            IDENTITY(1,1) NOT NULL CONSTRAINT PK_Patient PRIMARY KEY,
    patientNumber    NVARCHAR(30)   NULL,
    firstName        NVARCHAR(100)  NOT NULL,
    lastName         NVARCHAR(100)  NOT NULL,
    race             NVARCHAR(50)   NULL,
    phoneNumber      NVARCHAR(40)   NULL,
    idNumber         NVARCHAR(40)   NULL,
    emailAddress     NVARCHAR(256)  NULL,
    patientStatus    NVARCHAR(40)   NULL,
    passwordHash     NVARCHAR(512)  NULL,
    createdByStaffID INT            NULL CONSTRAINT FK_Patient_CreatedByStaff REFERENCES dbo.Staff(staffID),
    isDeleted        BIT            NOT NULL CONSTRAINT DF_Patient_isDeleted DEFAULT (0)
);
GO

/* ---- Doctor / Receptionist / Administrator  (1:1 extensions of Staff) ------- */
CREATE TABLE dbo.Doctor
(
    staffID            INT           NOT NULL CONSTRAINT PK_Doctor PRIMARY KEY
                                     CONSTRAINT FK_Doctor_Staff REFERENCES dbo.Staff(staffID),
    specialization     NVARCHAR(120) NULL,
    availabilityStatus NVARCHAR(40)  NULL,   -- NULL / '' / 'Available' are all treated as bookable
    shiftName          NVARCHAR(40)  NULL,   -- 'Morning' | 'Afternoon' | 'Evening' | 'Night'
    isDeleted          BIT           NOT NULL CONSTRAINT DF_Doctor_isDeleted DEFAULT (0)
);
GO

CREATE TABLE dbo.Receptionist
(
    staffID   INT          NOT NULL CONSTRAINT PK_Receptionist PRIMARY KEY
                           CONSTRAINT FK_Receptionist_Staff REFERENCES dbo.Staff(staffID),
    shiftName NVARCHAR(40) NULL,
    isDeleted BIT          NOT NULL CONSTRAINT DF_Receptionist_isDeleted DEFAULT (0)
);
GO

CREATE TABLE dbo.Administrator
(
    staffID   INT          NOT NULL CONSTRAINT PK_Administrator PRIMARY KEY
                           CONSTRAINT FK_Administrator_Staff REFERENCES dbo.Staff(staffID),
    adminType NVARCHAR(40) NULL,   -- 'System' | 'Clinic'
    isDeleted BIT          NOT NULL CONSTRAINT DF_Administrator_isDeleted DEFAULT (0)
);
GO

/* ---- Appointment ----------------------------------------------------------------
   appointmentDate is DATE and appointmentTime is TIME(0): the code binds
   DateTime.Today / DateTime.Now.TimeOfDay and reads the time back as TimeSpan.
--------------------------------------------------------------------------------- */
CREATE TABLE dbo.Appointment
(
    appointmentID     INT           IDENTITY(1,1) NOT NULL CONSTRAINT PK_Appointment PRIMARY KEY,
    patientID         INT           NOT NULL CONSTRAINT FK_Appointment_Patient      REFERENCES dbo.Patient(patientID),
    doctorStaffID     INT           NOT NULL CONSTRAINT FK_Appointment_DoctorStaff  REFERENCES dbo.Staff(staffID),
    bookedByStaffID   INT           NULL     CONSTRAINT FK_Appointment_BookedByStaff REFERENCES dbo.Staff(staffID),
    appointmentDate   DATE          NOT NULL,
    appointmentTime   TIME(0)       NOT NULL,
    reason            NVARCHAR(500) NULL,
    appointmentStatus NVARCHAR(20)  NOT NULL CONSTRAINT DF_Appointment_status DEFAULT ('Booked'),  -- 'Booked' | 'Completed' | 'Cancelled'
    isDeleted         BIT           NOT NULL CONSTRAINT DF_Appointment_isDeleted DEFAULT (0)
);
GO
CREATE INDEX IX_Appointment_Doctor_Date ON dbo.Appointment(doctorStaffID, appointmentDate);
GO

/* ---- Consultation --------------------------------------------------------------- */
CREATE TABLE dbo.Consultation
(
    consultationID     INT            IDENTITY(1,1) NOT NULL CONSTRAINT PK_Consultation PRIMARY KEY,
    appointmentID      INT            NOT NULL CONSTRAINT FK_Consultation_Appointment  REFERENCES dbo.Appointment(appointmentID),
    patientID          INT            NOT NULL CONSTRAINT FK_Consultation_Patient      REFERENCES dbo.Patient(patientID),
    doctorStaffID      INT            NOT NULL CONSTRAINT FK_Consultation_DoctorStaff  REFERENCES dbo.Staff(staffID),
    consultationDate   DATETIME2(0)   NOT NULL,
    symptoms           NVARCHAR(MAX)  NULL,
    diagnosis          NVARCHAR(MAX)  NULL,
    consultationNotes  NVARCHAR(MAX)  NULL,
    consultationStatus NVARCHAR(40)   NULL,   -- app writes 'Completed'
    isDeleted          BIT            NOT NULL CONSTRAINT DF_Consultation_isDeleted DEFAULT (0)
);
GO

/* ---- Prescription ------------------------------------------------------------- */
CREATE TABLE dbo.Prescription
(
    prescriptionID  INT            IDENTITY(1,1) NOT NULL CONSTRAINT PK_Prescription PRIMARY KEY,
    consultationID  INT            NOT NULL CONSTRAINT FK_Prescription_Consultation REFERENCES dbo.Consultation(consultationID),
    patientID       INT            NOT NULL CONSTRAINT FK_Prescription_Patient      REFERENCES dbo.Patient(patientID),
    doctorStaffID   INT            NOT NULL CONSTRAINT FK_Prescription_DoctorStaff  REFERENCES dbo.Staff(staffID),
    medicationName  NVARCHAR(200)  NOT NULL,
    dosage          NVARCHAR(120)  NULL,
    instructions    NVARCHAR(MAX)  NULL,
    startDate       DATE           NOT NULL,
    endDate         DATE           NULL,
    isDeleted       BIT            NOT NULL CONSTRAINT DF_Prescription_isDeleted DEFAULT (0)
);
GO

/* ---- StaffTask -------------------------------------------------------------------
   taskStatus values: 'Pending' | 'InProgress' | 'Completed'
--------------------------------------------------------------------------------- */
CREATE TABLE dbo.StaffTask
(
    taskID             INT            IDENTITY(1,1) NOT NULL CONSTRAINT PK_StaffTask PRIMARY KEY,
    assignedToStaffID  INT            NOT NULL CONSTRAINT FK_StaffTask_AssignedTo REFERENCES dbo.Staff(staffID),
    assignedByStaffID  INT            NOT NULL CONSTRAINT FK_StaffTask_AssignedBy REFERENCES dbo.Staff(staffID),
    taskTitle          NVARCHAR(200)  NOT NULL,
    taskDescription    NVARCHAR(MAX)  NULL,
    taskStatus         NVARCHAR(40)   NOT NULL CONSTRAINT DF_StaffTask_status DEFAULT ('Pending'),
    dueDate            DATE           NULL,
    isDeleted          BIT            NOT NULL CONSTRAINT DF_StaffTask_isDeleted DEFAULT (0)
);
GO

PRINT 'Schema created in ClinicManagementDB.';
GO

/* =============================================================================
   CANONICAL CLINIC FOUNDATION (additive / re-runnable)

   The active Web Forms repositories use the singular legacy tables above
   (Patient, Doctor, Appointment, etc.).  These plural tables are deliberately
   separate and have no foreign keys to those legacy tables.  They establish the
   normalized shared contract for the patient-facing site and the future desktop
   application without changing current screens or legacy seed runs.

   This section is additive: it creates missing canonical objects and indexes,
   but never drops canonical rows.  A pre-existing retired dbo.Users table is
   renamed once rather than deleted, because dbo.Users is now part of the
   canonical model.

   Personal identity numbers are intentionally not stored in plaintext.  The
   application must encrypt the value before it reaches
   IdentificationNumberCiphertext and store a keyed HMAC-SHA-256 value in
   IdentificationNumberHash for duplicate detection.  Never use an unhashed
   identifier, URL, log entry, or audit metadata as a lookup value.
   ============================================================================= */
USE ClinicManagementDB;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
GO

/* Preserve a retired JSON/AccountStore Users table if this script encounters
   one.  Current Web Forms code does not query dbo.Users. */
IF OBJECT_ID(N'dbo.Users', N'U') IS NOT NULL
   AND (COL_LENGTH(N'dbo.Users', N'UserId') IS NULL
        OR COL_LENGTH(N'dbo.Users', N'PhoneE164') IS NULL
        OR COL_LENGTH(N'dbo.Users', N'PasswordHash') IS NULL)
BEGIN
    IF OBJECT_ID(N'dbo.LegacyUsers_Retired', N'U') IS NOT NULL
        THROW 50001, 'A non-canonical dbo.Users and dbo.LegacyUsers_Retired both exist. Resolve the retired table name before applying the canonical foundation.', 1;

    EXEC sys.sp_rename N'dbo.Users', N'LegacyUsers_Retired';
END;
GO

IF OBJECT_ID(N'dbo.Roles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Roles
    (
        RoleId          INT            IDENTITY(1,1) NOT NULL CONSTRAINT PK_Roles PRIMARY KEY,
        RoleCode        NVARCHAR(50)   NOT NULL,
        DisplayName     NVARCHAR(100)  NOT NULL,
        Description     NVARCHAR(500)  NULL,
        IsActive        BIT            NOT NULL CONSTRAINT DF_Roles_IsActive DEFAULT (1),
        CreatedAtUtc    DATETIME2(3)   NOT NULL CONSTRAINT DF_Roles_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc    DATETIME2(3)   NOT NULL CONSTRAINT DF_Roles_UpdatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_Roles_RoleCode UNIQUE (RoleCode),
        CONSTRAINT CK_Roles_RoleCode_NotBlank CHECK (LEN(LTRIM(RTRIM(RoleCode))) > 0),
        CONSTRAINT CK_Roles_DisplayName_NotBlank CHECK (LEN(LTRIM(RTRIM(DisplayName))) > 0)
    );
END;
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users
    (
        UserId               BIGINT         IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
        PhoneE164            VARCHAR(16)    NOT NULL,
        EmailAddress         NVARCHAR(256)  NULL,
        EmailNormalized      NVARCHAR(256)  NULL,
        DisplayName          NVARCHAR(200)  NULL,
        PasswordHash         NVARCHAR(512)  NOT NULL,
        AccountStatus        NVARCHAR(32)   NOT NULL CONSTRAINT DF_Users_AccountStatus DEFAULT (N'PendingVerification'),
        PhoneVerifiedAtUtc   DATETIME2(3)   NULL,
        EmailVerifiedAtUtc   DATETIME2(3)   NULL,
        FailedLoginCount     SMALLINT       NOT NULL CONSTRAINT DF_Users_FailedLoginCount DEFAULT (0),
        LockoutUntilUtc      DATETIME2(3)   NULL,
        LastLoginAtUtc       DATETIME2(3)   NULL,
        CreatedAtUtc         DATETIME2(3)   NOT NULL CONSTRAINT DF_Users_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc         DATETIME2(3)   NOT NULL CONSTRAINT DF_Users_UpdatedAtUtc DEFAULT (SYSUTCDATETIME()),
        RowVersion           ROWVERSION     NOT NULL,
        CONSTRAINT CK_Users_PhoneE164 CHECK
        (
            LEN(PhoneE164) BETWEEN 8 AND 16
            AND PhoneE164 LIKE '+[1-9]%'
            AND PhoneE164 NOT LIKE '%[^0-9+]%'
            AND CHARINDEX('+', PhoneE164) = 1
        ),
        CONSTRAINT CK_Users_EmailPair CHECK
        (
            (EmailAddress IS NULL AND EmailNormalized IS NULL)
            OR
            (
                EmailAddress IS NOT NULL
                AND EmailNormalized IS NOT NULL
                AND LEN(LTRIM(RTRIM(EmailAddress))) > 3
                AND EmailAddress LIKE N'%_@_%._%'
                AND LEN(LTRIM(RTRIM(EmailNormalized))) > 3
            )
        ),
        CONSTRAINT CK_Users_PasswordHash_NotBlank CHECK (LEN(LTRIM(RTRIM(PasswordHash))) > 0),
        CONSTRAINT CK_Users_AccountStatus CHECK
        (
            AccountStatus IN (N'PendingVerification', N'Active', N'Locked', N'Disabled')
        ),
        CONSTRAINT CK_Users_FailedLoginCount CHECK (FailedLoginCount BETWEEN 0 AND 100)
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Users') AND name = N'UX_Users_PhoneE164'
)
    CREATE UNIQUE INDEX UX_Users_PhoneE164 ON dbo.Users(PhoneE164);
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Users') AND name = N'UX_Users_EmailNormalized'
)
    CREATE UNIQUE INDEX UX_Users_EmailNormalized
        ON dbo.Users(EmailNormalized)
        WHERE EmailNormalized IS NOT NULL;
GO

IF OBJECT_ID(N'dbo.UserRoles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.UserRoles
    (
        UserId          BIGINT        NOT NULL,
        RoleId          INT           NOT NULL,
        AssignedAtUtc   DATETIME2(3)  NOT NULL CONSTRAINT DF_UserRoles_AssignedAtUtc DEFAULT (SYSUTCDATETIME()),
        AssignedByUserId BIGINT       NULL,
        CONSTRAINT PK_UserRoles PRIMARY KEY (UserId, RoleId),
        CONSTRAINT FK_UserRoles_User FOREIGN KEY (UserId)
            REFERENCES dbo.Users(UserId) ON DELETE CASCADE,
        CONSTRAINT FK_UserRoles_Role FOREIGN KEY (RoleId)
            REFERENCES dbo.Roles(RoleId),
        CONSTRAINT FK_UserRoles_AssignedBy FOREIGN KEY (AssignedByUserId)
            REFERENCES dbo.Users(UserId)
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.UserRoles') AND name = N'IX_UserRoles_RoleId'
)
    CREATE INDEX IX_UserRoles_RoleId ON dbo.UserRoles(RoleId, UserId);
GO

IF OBJECT_ID(N'dbo.Departments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Departments
    (
        DepartmentId    INT            IDENTITY(1,1) NOT NULL CONSTRAINT PK_Departments PRIMARY KEY,
        DepartmentCode  NVARCHAR(30)   NOT NULL,
        DepartmentName  NVARCHAR(150)  NOT NULL,
        Description     NVARCHAR(1000) NULL,
        PhoneE164       VARCHAR(16)    NULL,
        IsActive        BIT            NOT NULL CONSTRAINT DF_Departments_IsActive DEFAULT (1),
        CreatedAtUtc    DATETIME2(3)   NOT NULL CONSTRAINT DF_Departments_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc    DATETIME2(3)   NOT NULL CONSTRAINT DF_Departments_UpdatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_Departments_DepartmentCode UNIQUE (DepartmentCode),
        CONSTRAINT UQ_Departments_DepartmentName UNIQUE (DepartmentName),
        CONSTRAINT CK_Departments_PhoneE164 CHECK
        (
            PhoneE164 IS NULL
            OR
            (
                LEN(PhoneE164) BETWEEN 8 AND 16
                AND PhoneE164 LIKE '+[1-9]%'
                AND PhoneE164 NOT LIKE '%[^0-9+]%'
                AND CHARINDEX('+', PhoneE164) = 1
            )
        )
    );
END;
GO

IF OBJECT_ID(N'dbo.Patients', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Patients
    (
        PatientId                       BIGINT         IDENTITY(1,1) NOT NULL CONSTRAINT PK_Patients PRIMARY KEY,
        UserId                          BIGINT         NULL,
        PatientNumber                   NVARCHAR(32)   NOT NULL,
        FirstName                       NVARCHAR(100)  NOT NULL,
        LastName                        NVARCHAR(100)  NOT NULL,
        DateOfBirth                     DATE           NULL,
        MobileE164                      VARCHAR(16)    NULL,
        EmailAddress                    NVARCHAR(256)  NULL,
        EmailNormalized                 NVARCHAR(256)  NULL,
        IdentificationType              NVARCHAR(32)   NOT NULL CONSTRAINT DF_Patients_IdentificationType DEFAULT (N'Unspecified'),
        IdentificationNumberCiphertext  VARBINARY(MAX) NULL,
        IdentificationNumberHash        VARBINARY(32)  NULL,
        IdentificationLastFour          CHAR(4)        NULL,
        IsIdStructurallyValid           BIT            NULL,
        PrivacyNoticeAcceptedAtUtc      DATETIME2(3)   NULL,
        PatientStatus                   NVARCHAR(32)   NOT NULL CONSTRAINT DF_Patients_PatientStatus DEFAULT (N'Active'),
        CreatedAtUtc                    DATETIME2(3)   NOT NULL CONSTRAINT DF_Patients_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc                    DATETIME2(3)   NOT NULL CONSTRAINT DF_Patients_UpdatedAtUtc DEFAULT (SYSUTCDATETIME()),
        RowVersion                      ROWVERSION     NOT NULL,
        CONSTRAINT UQ_Patients_PatientNumber UNIQUE (PatientNumber),
        CONSTRAINT FK_Patients_User FOREIGN KEY (UserId)
            REFERENCES dbo.Users(UserId) ON DELETE SET NULL,
        CONSTRAINT CK_Patients_MobileE164 CHECK
        (
            MobileE164 IS NULL
            OR
            (
                LEN(MobileE164) BETWEEN 8 AND 16
                AND MobileE164 LIKE '+[1-9]%'
                AND MobileE164 NOT LIKE '%[^0-9+]%'
                AND CHARINDEX('+', MobileE164) = 1
            )
        ),
        CONSTRAINT CK_Patients_EmailPair CHECK
        (
            (EmailAddress IS NULL AND EmailNormalized IS NULL)
            OR
            (
                EmailAddress IS NOT NULL
                AND EmailNormalized IS NOT NULL
                AND LEN(LTRIM(RTRIM(EmailAddress))) > 3
                AND EmailAddress LIKE N'%_@_%._%'
                AND LEN(LTRIM(RTRIM(EmailNormalized))) > 3
            )
        ),
        CONSTRAINT CK_Patients_IdentificationType CHECK
        (
            IdentificationType IN
            (
                N'SouthAfricanId', N'Passport', N'AsylumSeekerPermit',
                N'Other', N'Unspecified'
            )
        ),
        CONSTRAINT CK_Patients_ProtectedIdentityPair CHECK
        (
            (IdentificationNumberCiphertext IS NULL
                AND IdentificationNumberHash IS NULL
                AND IdentificationLastFour IS NULL)
            OR
            (IdentificationNumberCiphertext IS NOT NULL
                AND IdentificationNumberHash IS NOT NULL
                AND DATALENGTH(IdentificationNumberHash) = 32)
        ),
        CONSTRAINT CK_Patients_PatientStatus CHECK
        (
            PatientStatus IN (N'Active', N'Inactive', N'Archived', N'Deceased')
        )
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Patients') AND name = N'UX_Patients_UserId'
)
    CREATE UNIQUE INDEX UX_Patients_UserId ON dbo.Patients(UserId) WHERE UserId IS NOT NULL;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Patients') AND name = N'UX_Patients_MobileE164'
)
    CREATE UNIQUE INDEX UX_Patients_MobileE164 ON dbo.Patients(MobileE164) WHERE MobileE164 IS NOT NULL;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Patients') AND name = N'UX_Patients_EmailNormalized'
)
    CREATE UNIQUE INDEX UX_Patients_EmailNormalized
        ON dbo.Patients(EmailNormalized)
        WHERE EmailNormalized IS NOT NULL;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Patients') AND name = N'UX_Patients_IdentificationHash'
)
    CREATE UNIQUE INDEX UX_Patients_IdentificationHash
        ON dbo.Patients(IdentificationType, IdentificationNumberHash)
        WHERE IdentificationNumberHash IS NOT NULL;
GO

IF OBJECT_ID(N'dbo.Doctors', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Doctors
    (
        DoctorId            BIGINT         IDENTITY(1,1) NOT NULL CONSTRAINT PK_Doctors PRIMARY KEY,
        UserId              BIGINT         NOT NULL,
        DepartmentId        INT            NULL,
        RegistrationNumber  NVARCHAR(80)   NULL,
        Specialty           NVARCHAR(160)  NULL,
        IsActive            BIT            NOT NULL CONSTRAINT DF_Doctors_IsActive DEFAULT (1),
        CreatedAtUtc        DATETIME2(3)   NOT NULL CONSTRAINT DF_Doctors_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc        DATETIME2(3)   NOT NULL CONSTRAINT DF_Doctors_UpdatedAtUtc DEFAULT (SYSUTCDATETIME()),
        RowVersion          ROWVERSION     NOT NULL,
        CONSTRAINT FK_Doctors_User FOREIGN KEY (UserId)
            REFERENCES dbo.Users(UserId),
        CONSTRAINT FK_Doctors_Department FOREIGN KEY (DepartmentId)
            REFERENCES dbo.Departments(DepartmentId)
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Doctors') AND name = N'UX_Doctors_UserId'
)
    CREATE UNIQUE INDEX UX_Doctors_UserId ON dbo.Doctors(UserId);
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Doctors') AND name = N'UX_Doctors_RegistrationNumber'
)
    CREATE UNIQUE INDEX UX_Doctors_RegistrationNumber
        ON dbo.Doctors(RegistrationNumber)
        WHERE RegistrationNumber IS NOT NULL;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Doctors') AND name = N'IX_Doctors_DepartmentId'
)
    CREATE INDEX IX_Doctors_DepartmentId ON dbo.Doctors(DepartmentId) WHERE DepartmentId IS NOT NULL;
GO

IF OBJECT_ID(N'dbo.ClinicServices', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ClinicServices
    (
        ClinicServiceId     INT            IDENTITY(1,1) NOT NULL CONSTRAINT PK_ClinicServices PRIMARY KEY,
        DepartmentId        INT            NOT NULL,
        ServiceCode         NVARCHAR(40)   NOT NULL,
        ServiceName         NVARCHAR(160)  NOT NULL,
        Description         NVARCHAR(2000) NULL,
        DurationMinutes     SMALLINT       NOT NULL CONSTRAINT DF_ClinicServices_DurationMinutes DEFAULT (30),
        SlotCapacity        SMALLINT       NOT NULL CONSTRAINT DF_ClinicServices_SlotCapacity DEFAULT (1),
        RequiresDoctor      BIT            NOT NULL CONSTRAINT DF_ClinicServices_RequiresDoctor DEFAULT (1),
        IsActive            BIT            NOT NULL CONSTRAINT DF_ClinicServices_IsActive DEFAULT (1),
        CreatedAtUtc        DATETIME2(3)   NOT NULL CONSTRAINT DF_ClinicServices_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc        DATETIME2(3)   NOT NULL CONSTRAINT DF_ClinicServices_UpdatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_ClinicServices_ServiceCode UNIQUE (ServiceCode),
        CONSTRAINT UQ_ClinicServices_Department_ServiceName UNIQUE (DepartmentId, ServiceName),
        CONSTRAINT FK_ClinicServices_Department FOREIGN KEY (DepartmentId)
            REFERENCES dbo.Departments(DepartmentId),
        CONSTRAINT CK_ClinicServices_DurationMinutes CHECK (DurationMinutes BETWEEN 5 AND 480),
        CONSTRAINT CK_ClinicServices_SlotCapacity CHECK (SlotCapacity BETWEEN 1 AND 100)
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.ClinicServices') AND name = N'IX_ClinicServices_Department_Active'
)
    CREATE INDEX IX_ClinicServices_Department_Active
        ON dbo.ClinicServices(DepartmentId, IsActive, ServiceName);
GO

IF OBJECT_ID(N'dbo.DoctorAvailability', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DoctorAvailability
    (
        DoctorAvailabilityId BIGINT        IDENTITY(1,1) NOT NULL CONSTRAINT PK_DoctorAvailability PRIMARY KEY,
        DoctorId             BIGINT        NOT NULL,
        DayOfWeekIso         TINYINT       NOT NULL,
        StartTimeLocal       TIME(0)       NOT NULL,
        EndTimeLocal         TIME(0)       NOT NULL,
        TimeZoneId           NVARCHAR(64)  NOT NULL CONSTRAINT DF_DoctorAvailability_TimeZoneId DEFAULT (N'Africa/Johannesburg'),
        EffectiveFrom        DATE          NOT NULL,
        EffectiveTo          DATE          NULL,
        SlotDurationMinutes  SMALLINT      NOT NULL CONSTRAINT DF_DoctorAvailability_SlotDurationMinutes DEFAULT (30),
        IsActive             BIT           NOT NULL CONSTRAINT DF_DoctorAvailability_IsActive DEFAULT (1),
        CreatedAtUtc         DATETIME2(3)  NOT NULL CONSTRAINT DF_DoctorAvailability_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc         DATETIME2(3)  NOT NULL CONSTRAINT DF_DoctorAvailability_UpdatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_DoctorAvailability_Doctor FOREIGN KEY (DoctorId)
            REFERENCES dbo.Doctors(DoctorId),
        CONSTRAINT CK_DoctorAvailability_DayOfWeekIso CHECK (DayOfWeekIso BETWEEN 1 AND 7),
        CONSTRAINT CK_DoctorAvailability_TimeRange CHECK (EndTimeLocal > StartTimeLocal),
        CONSTRAINT CK_DoctorAvailability_EffectiveRange CHECK
        (
            EffectiveTo IS NULL OR EffectiveTo >= EffectiveFrom
        ),
        CONSTRAINT CK_DoctorAvailability_SlotDurationMinutes CHECK
        (
            SlotDurationMinutes BETWEEN 5 AND 480
        )
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.DoctorAvailability')
      AND name = N'UX_DoctorAvailability_Rule'
)
    CREATE UNIQUE INDEX UX_DoctorAvailability_Rule
        ON dbo.DoctorAvailability(DoctorId, DayOfWeekIso, StartTimeLocal, EffectiveFrom);
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.DoctorAvailability')
      AND name = N'IX_DoctorAvailability_Lookup'
)
    CREATE INDEX IX_DoctorAvailability_Lookup
        ON dbo.DoctorAvailability(DoctorId, DayOfWeekIso, IsActive, EffectiveFrom, EffectiveTo);
GO

IF OBJECT_ID(N'dbo.Appointments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Appointments
    (
        AppointmentId       BIGINT         IDENTITY(1,1) NOT NULL CONSTRAINT PK_Appointments PRIMARY KEY,
        AppointmentReference NVARCHAR(32)  NOT NULL,
        PatientId           BIGINT         NOT NULL,
        DoctorId            BIGINT         NULL,
        ClinicServiceId     INT            NOT NULL,
        ScheduledStartUtc   DATETIME2(3)   NOT NULL,
        ScheduledEndUtc     DATETIME2(3)   NOT NULL,
        Status              NVARCHAR(24)   NOT NULL CONSTRAINT DF_Appointments_Status DEFAULT (N'Scheduled'),
        BookingSource       NVARCHAR(24)   NOT NULL CONSTRAINT DF_Appointments_BookingSource DEFAULT (N'PatientPortal'),
        PatientNote         NVARCHAR(1000) NULL,
        CancellationReason  NVARCHAR(500)  NULL,
        CancelledAtUtc      DATETIME2(3)   NULL,
        CreatedAtUtc        DATETIME2(3)   NOT NULL CONSTRAINT DF_Appointments_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc        DATETIME2(3)   NOT NULL CONSTRAINT DF_Appointments_UpdatedAtUtc DEFAULT (SYSUTCDATETIME()),
        RowVersion          ROWVERSION     NOT NULL,
        CONSTRAINT UQ_Appointments_AppointmentReference UNIQUE (AppointmentReference),
        CONSTRAINT FK_Appointments_Patient FOREIGN KEY (PatientId)
            REFERENCES dbo.Patients(PatientId),
        CONSTRAINT FK_Appointments_Doctor FOREIGN KEY (DoctorId)
            REFERENCES dbo.Doctors(DoctorId),
        CONSTRAINT FK_Appointments_ClinicService FOREIGN KEY (ClinicServiceId)
            REFERENCES dbo.ClinicServices(ClinicServiceId),
        CONSTRAINT CK_Appointments_Reference_NotBlank CHECK
        (
            LEN(LTRIM(RTRIM(AppointmentReference))) BETWEEN 6 AND 32
        ),
        CONSTRAINT CK_Appointments_TimeRange CHECK (ScheduledEndUtc > ScheduledStartUtc),
        CONSTRAINT CK_Appointments_Status CHECK
        (
            Status IN
            (
                N'Scheduled', N'Confirmed', N'CheckedIn', N'InProgress',
                N'Completed', N'Cancelled', N'NoShow'
            )
        ),
        CONSTRAINT CK_Appointments_BookingSource CHECK
        (
            BookingSource IN (N'PatientPortal', N'Reception', N'ClinicalStaff', N'Import')
        ),
        CONSTRAINT CK_Appointments_CancellationState CHECK
        (
            (Status = N'Cancelled' AND CancelledAtUtc IS NOT NULL)
            OR (Status <> N'Cancelled' AND CancelledAtUtc IS NULL)
        )
    );
END;
GO

/* A doctor cannot hold two active appointments at precisely the same start
   instant.  Service-level capacity is retained on ClinicServices and must be
   enforced in the booking transaction for services without a named doctor. */
IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Appointments')
      AND name = N'UX_Appointments_Doctor_ActiveSlot'
)
    CREATE UNIQUE INDEX UX_Appointments_Doctor_ActiveSlot
        ON dbo.Appointments(DoctorId, ScheduledStartUtc)
        WHERE DoctorId IS NOT NULL
          AND Status <> N'Completed'
          AND Status <> N'Cancelled'
          AND Status <> N'NoShow';
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Appointments')
      AND name = N'IX_Appointments_Patient_ScheduledStartUtc'
)
    CREATE INDEX IX_Appointments_Patient_ScheduledStartUtc
        ON dbo.Appointments(PatientId, ScheduledStartUtc DESC)
        INCLUDE (Status, AppointmentReference, ClinicServiceId, DoctorId);
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Appointments')
      AND name = N'IX_Appointments_Service_ScheduledStartUtc'
)
    CREATE INDEX IX_Appointments_Service_ScheduledStartUtc
        ON dbo.Appointments(ClinicServiceId, ScheduledStartUtc)
        INCLUDE (Status, DoctorId);
GO

IF OBJECT_ID(N'dbo.AppointmentStatusHistory', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AppointmentStatusHistory
    (
        AppointmentStatusHistoryId BIGINT        IDENTITY(1,1) NOT NULL CONSTRAINT PK_AppointmentStatusHistory PRIMARY KEY,
        AppointmentId              BIGINT        NOT NULL,
        PreviousStatus             NVARCHAR(24)  NULL,
        NewStatus                  NVARCHAR(24)  NOT NULL,
        ChangedByUserId            BIGINT        NULL,
        ChangeReason               NVARCHAR(500) NULL,
        ChangedAtUtc               DATETIME2(3)  NOT NULL CONSTRAINT DF_AppointmentStatusHistory_ChangedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_AppointmentStatusHistory_Appointment FOREIGN KEY (AppointmentId)
            REFERENCES dbo.Appointments(AppointmentId),
        CONSTRAINT FK_AppointmentStatusHistory_ChangedByUser FOREIGN KEY (ChangedByUserId)
            REFERENCES dbo.Users(UserId),
        CONSTRAINT CK_AppointmentStatusHistory_PreviousStatus CHECK
        (
            PreviousStatus IS NULL OR PreviousStatus IN
            (
                N'Scheduled', N'Confirmed', N'CheckedIn', N'InProgress',
                N'Completed', N'Cancelled', N'NoShow'
            )
        ),
        CONSTRAINT CK_AppointmentStatusHistory_NewStatus CHECK
        (
            NewStatus IN
            (
                N'Scheduled', N'Confirmed', N'CheckedIn', N'InProgress',
                N'Completed', N'Cancelled', N'NoShow'
            )
        )
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.AppointmentStatusHistory')
      AND name = N'IX_AppointmentStatusHistory_Appointment_ChangedAtUtc'
)
    CREATE INDEX IX_AppointmentStatusHistory_Appointment_ChangedAtUtc
        ON dbo.AppointmentStatusHistory(AppointmentId, ChangedAtUtc DESC);
GO

IF OBJECT_ID(N'dbo.OtpVerifications', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtpVerifications
    (
        OtpVerificationId      BIGINT         IDENTITY(1,1) NOT NULL CONSTRAINT PK_OtpVerifications PRIMARY KEY,
        UserId                 BIGINT         NULL,
        PhoneE164              VARCHAR(16)    NOT NULL,
        Purpose                NVARCHAR(32)   NOT NULL,
        CodeHash               VARBINARY(32)  NOT NULL,
        ExpiresAtUtc           DATETIME2(3)   NOT NULL,
        MaxAttempts            TINYINT        NOT NULL CONSTRAINT DF_OtpVerifications_MaxAttempts DEFAULT (5),
        AttemptCount           TINYINT        NOT NULL CONSTRAINT DF_OtpVerifications_AttemptCount DEFAULT (0),
        IsUsed                 BIT            NOT NULL CONSTRAINT DF_OtpVerifications_IsUsed DEFAULT (0),
        UsedAtUtc              DATETIME2(3)   NULL,
        InvalidatedAtUtc       DATETIME2(3)   NULL,
        RequestedFromIpHash    VARBINARY(32)  NULL,
        CreatedAtUtc           DATETIME2(3)   NOT NULL CONSTRAINT DF_OtpVerifications_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_OtpVerifications_User FOREIGN KEY (UserId)
            REFERENCES dbo.Users(UserId) ON DELETE SET NULL,
        CONSTRAINT CK_OtpVerifications_PhoneE164 CHECK
        (
            LEN(PhoneE164) BETWEEN 8 AND 16
            AND PhoneE164 LIKE '+[1-9]%'
            AND PhoneE164 NOT LIKE '%[^0-9+]%'
            AND CHARINDEX('+', PhoneE164) = 1
        ),
        CONSTRAINT CK_OtpVerifications_Purpose CHECK
        (
            Purpose IN (N'Registration', N'PasswordReset', N'PhoneChange')
        ),
        CONSTRAINT CK_OtpVerifications_CodeHash CHECK (DATALENGTH(CodeHash) = 32),
        CONSTRAINT CK_OtpVerifications_Expiry CHECK (ExpiresAtUtc > CreatedAtUtc),
        CONSTRAINT CK_OtpVerifications_Attempts CHECK
        (
            MaxAttempts BETWEEN 1 AND 5
            AND AttemptCount BETWEEN 0 AND MaxAttempts
        ),
        CONSTRAINT CK_OtpVerifications_UsedState CHECK
        (
            (IsUsed = 0 AND UsedAtUtc IS NULL)
            OR (IsUsed = 1 AND UsedAtUtc IS NOT NULL)
        ),
        CONSTRAINT CK_OtpVerifications_RequestIpHash CHECK
        (
            RequestedFromIpHash IS NULL OR DATALENGTH(RequestedFromIpHash) = 32
        )
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.OtpVerifications')
      AND name = N'IX_OtpVerifications_ActiveLookup'
)
    CREATE INDEX IX_OtpVerifications_ActiveLookup
        ON dbo.OtpVerifications(PhoneE164, Purpose, ExpiresAtUtc DESC)
        INCLUDE (UserId, AttemptCount, MaxAttempts, IsUsed, InvalidatedAtUtc)
        WHERE IsUsed = 0;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.OtpVerifications')
      AND name = N'IX_OtpVerifications_Cleanup'
)
    CREATE INDEX IX_OtpVerifications_Cleanup
        ON dbo.OtpVerifications(ExpiresAtUtc)
        INCLUDE (IsUsed);
GO

IF OBJECT_ID(N'dbo.NotificationPreferences', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.NotificationPreferences
    (
        NotificationPreferenceId BIGINT        IDENTITY(1,1) NOT NULL CONSTRAINT PK_NotificationPreferences PRIMARY KEY,
        PatientId                BIGINT        NOT NULL,
        AllowSms                 BIT           NOT NULL CONSTRAINT DF_NotificationPreferences_AllowSms DEFAULT (1),
        AllowEmail               BIT           NOT NULL CONSTRAINT DF_NotificationPreferences_AllowEmail DEFAULT (0),
        AllowAppointmentReminders BIT         NOT NULL CONSTRAINT DF_NotificationPreferences_AllowAppointmentReminders DEFAULT (1),
        QuietHoursStartLocal     TIME(0)       NULL,
        QuietHoursEndLocal       TIME(0)       NULL,
        CreatedAtUtc             DATETIME2(3)  NOT NULL CONSTRAINT DF_NotificationPreferences_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc             DATETIME2(3)  NOT NULL CONSTRAINT DF_NotificationPreferences_UpdatedAtUtc DEFAULT (SYSUTCDATETIME()),
        RowVersion               ROWVERSION    NOT NULL,
        CONSTRAINT UQ_NotificationPreferences_Patient UNIQUE (PatientId),
        CONSTRAINT FK_NotificationPreferences_Patient FOREIGN KEY (PatientId)
            REFERENCES dbo.Patients(PatientId)
    );
END;
GO

IF OBJECT_ID(N'dbo.Notifications', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Notifications
    (
        NotificationId        BIGINT         IDENTITY(1,1) NOT NULL CONSTRAINT PK_Notifications PRIMARY KEY,
        UserId                BIGINT         NULL,
        PatientId             BIGINT         NULL,
        AppointmentId         BIGINT         NULL,
        Channel               NVARCHAR(16)   NOT NULL,
        NotificationType      NVARCHAR(64)   NOT NULL,
        RecipientAddress      NVARCHAR(256)  NOT NULL,
        MessageBody           NVARCHAR(1000) NULL,
        DeliveryStatus        NVARCHAR(16)   NOT NULL CONSTRAINT DF_Notifications_DeliveryStatus DEFAULT (N'Pending'),
        AttemptCount          TINYINT        NOT NULL CONSTRAINT DF_Notifications_AttemptCount DEFAULT (0),
        ScheduledAtUtc        DATETIME2(3)   NOT NULL CONSTRAINT DF_Notifications_ScheduledAtUtc DEFAULT (SYSUTCDATETIME()),
        ProcessingStartedAtUtc DATETIME2(3)  NULL,
        SentAtUtc             DATETIME2(3)   NULL,
        FailedAtUtc           DATETIME2(3)   NULL,
        ProviderMessageId     NVARCHAR(128)  NULL,
        FailureCode           NVARCHAR(64)   NULL,
        FailureDetail         NVARCHAR(500)  NULL,
        DedupeKey             NVARCHAR(160)  NULL,
        CreatedAtUtc          DATETIME2(3)   NOT NULL CONSTRAINT DF_Notifications_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc          DATETIME2(3)   NOT NULL CONSTRAINT DF_Notifications_UpdatedAtUtc DEFAULT (SYSUTCDATETIME()),
        RowVersion            ROWVERSION     NOT NULL,
        CONSTRAINT FK_Notifications_User FOREIGN KEY (UserId)
            REFERENCES dbo.Users(UserId) ON DELETE SET NULL,
        CONSTRAINT FK_Notifications_Patient FOREIGN KEY (PatientId)
            REFERENCES dbo.Patients(PatientId),
        CONSTRAINT FK_Notifications_Appointment FOREIGN KEY (AppointmentId)
            REFERENCES dbo.Appointments(AppointmentId),
        CONSTRAINT CK_Notifications_Target CHECK
        (
            UserId IS NOT NULL OR PatientId IS NOT NULL
        ),
        CONSTRAINT CK_Notifications_Channel CHECK
        (
            Channel IN (N'SMS', N'Email', N'InApp')
        ),
        CONSTRAINT CK_Notifications_RecipientAddress CHECK
        (
            (Channel = N'SMS'
                AND LEN(RecipientAddress) BETWEEN 8 AND 16
                AND RecipientAddress LIKE N'+[1-9]%'
                AND RecipientAddress NOT LIKE N'%[^0-9+]%'
                AND CHARINDEX(N'+', RecipientAddress) = 1)
            OR
            (Channel = N'Email' AND RecipientAddress LIKE N'%_@_%._%')
            OR
            (Channel = N'InApp' AND LEN(LTRIM(RTRIM(RecipientAddress))) > 0)
        ),
        CONSTRAINT CK_Notifications_DeliveryStatus CHECK
        (
            DeliveryStatus IN
            (
                N'Pending', N'Processing', N'Sent', N'Failed',
                N'Cancelled', N'Suppressed'
            )
        ),
        CONSTRAINT CK_Notifications_AttemptCount CHECK (AttemptCount BETWEEN 0 AND 10)
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Notifications')
      AND name = N'UX_Notifications_DedupeKey'
)
    CREATE UNIQUE INDEX UX_Notifications_DedupeKey
        ON dbo.Notifications(DedupeKey)
        WHERE DedupeKey IS NOT NULL;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Notifications')
      AND name = N'UX_Notifications_ProviderMessageId'
)
    CREATE UNIQUE INDEX UX_Notifications_ProviderMessageId
        ON dbo.Notifications(ProviderMessageId)
        WHERE ProviderMessageId IS NOT NULL;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Notifications')
      AND name = N'IX_Notifications_DeliveryQueue'
)
    CREATE INDEX IX_Notifications_DeliveryQueue
        ON dbo.Notifications(DeliveryStatus, ScheduledAtUtc)
        INCLUDE (Channel, RecipientAddress, AttemptCount, AppointmentId);
GO

IF OBJECT_ID(N'dbo.AuditLogs', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AuditLogs
    (
        AuditLogId          BIGINT            IDENTITY(1,1) NOT NULL CONSTRAINT PK_AuditLogs PRIMARY KEY,
        ActorUserId         BIGINT            NULL,
        EventType           NVARCHAR(100)     NOT NULL,
        EntityType          NVARCHAR(100)     NULL,
        EntityId            NVARCHAR(128)     NULL,
        CorrelationId       UNIQUEIDENTIFIER  NULL,
        SourceIpHash        VARBINARY(32)     NULL,
        MetadataJson        NVARCHAR(MAX)     NULL,
        OccurredAtUtc       DATETIME2(3)      NOT NULL CONSTRAINT DF_AuditLogs_OccurredAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_AuditLogs_ActorUser FOREIGN KEY (ActorUserId)
            REFERENCES dbo.Users(UserId) ON DELETE SET NULL,
        CONSTRAINT CK_AuditLogs_EventType_NotBlank CHECK (LEN(LTRIM(RTRIM(EventType))) > 0),
        CONSTRAINT CK_AuditLogs_SourceIpHash CHECK
        (
            SourceIpHash IS NULL OR DATALENGTH(SourceIpHash) = 32
        ),
        CONSTRAINT CK_AuditLogs_MetadataJson CHECK
        (
            MetadataJson IS NULL OR ISJSON(MetadataJson) = 1
        )
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.AuditLogs')
      AND name = N'IX_AuditLogs_Entity_OccurredAtUtc'
)
    CREATE INDEX IX_AuditLogs_Entity_OccurredAtUtc
        ON dbo.AuditLogs(EntityType, EntityId, OccurredAtUtc DESC);
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.AuditLogs')
      AND name = N'IX_AuditLogs_Actor_OccurredAtUtc'
)
    CREATE INDEX IX_AuditLogs_Actor_OccurredAtUtc
        ON dbo.AuditLogs(ActorUserId, OccurredAtUtc DESC)
        WHERE ActorUserId IS NOT NULL;
GO

IF OBJECT_ID(N'dbo.ContactMessages', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ContactMessages
    (
        ContactMessageId    BIGINT         IDENTITY(1,1) NOT NULL CONSTRAINT PK_ContactMessages PRIMARY KEY,
        UserId              BIGINT         NULL,
        SenderName          NVARCHAR(160)  NOT NULL,
        EmailAddress        NVARCHAR(256)  NULL,
        PhoneE164           VARCHAR(16)    NULL,
        Subject             NVARCHAR(200)  NULL,
        Message             NVARCHAR(4000) NOT NULL,
        SpamStatus          NVARCHAR(16)   NOT NULL CONSTRAINT DF_ContactMessages_SpamStatus DEFAULT (N'Pending'),
        SourceIpHash        VARBINARY(32)  NULL,
        UserAgent           NVARCHAR(512)  NULL,
        SubmittedAtUtc      DATETIME2(3)   NOT NULL CONSTRAINT DF_ContactMessages_SubmittedAtUtc DEFAULT (SYSUTCDATETIME()),
        ReviewedAtUtc       DATETIME2(3)   NULL,
        ReviewedByUserId    BIGINT         NULL,
        CONSTRAINT FK_ContactMessages_User FOREIGN KEY (UserId)
            REFERENCES dbo.Users(UserId) ON DELETE SET NULL,
        CONSTRAINT FK_ContactMessages_ReviewedByUser FOREIGN KEY (ReviewedByUserId)
            REFERENCES dbo.Users(UserId),
        CONSTRAINT CK_ContactMessages_SenderName_NotBlank CHECK
        (
            LEN(LTRIM(RTRIM(SenderName))) > 0
        ),
        CONSTRAINT CK_ContactMessages_EmailAddress CHECK
        (
            EmailAddress IS NULL OR EmailAddress LIKE N'%_@_%._%'
        ),
        CONSTRAINT CK_ContactMessages_PhoneE164 CHECK
        (
            PhoneE164 IS NULL
            OR
            (
                LEN(PhoneE164) BETWEEN 8 AND 16
                AND PhoneE164 LIKE '+[1-9]%'
                AND PhoneE164 NOT LIKE '%[^0-9+]%'
                AND CHARINDEX('+', PhoneE164) = 1
            )
        ),
        CONSTRAINT CK_ContactMessages_Message_NotBlank CHECK
        (
            LEN(LTRIM(RTRIM(Message))) > 0
        ),
        CONSTRAINT CK_ContactMessages_SpamStatus CHECK
        (
            SpamStatus IN (N'Pending', N'Accepted', N'Spam', N'Closed')
        ),
        CONSTRAINT CK_ContactMessages_SourceIpHash CHECK
        (
            SourceIpHash IS NULL OR DATALENGTH(SourceIpHash) = 32
        )
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.ContactMessages')
      AND name = N'IX_ContactMessages_ReviewQueue'
)
    CREATE INDEX IX_ContactMessages_ReviewQueue
        ON dbo.ContactMessages(SpamStatus, SubmittedAtUtc DESC)
        INCLUDE (SenderName, Subject, EmailAddress, PhoneE164);
GO

PRINT 'Canonical plural foundation is ready alongside the legacy schema.';
GO
