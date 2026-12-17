/* Additive only. Apply to a backed-up shared database after contract review. */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
GO
IF COL_LENGTH('dbo.Appointment','websiteRevision') IS NULL
    ALTER TABLE dbo.Appointment ADD websiteRevision ROWVERSION;
IF COL_LENGTH('dbo.Appointment','bookingChannel') IS NULL
    ALTER TABLE dbo.Appointment ADD bookingChannel NVARCHAR(20) NULL;
IF COL_LENGTH('dbo.Appointment','websiteRequestId') IS NULL
    ALTER TABLE dbo.Appointment ADD websiteRequestId UNIQUEIDENTIFIER NULL;
IF COL_LENGTH('dbo.Patient','privacyAcknowledgedAtUtc') IS NULL
    ALTER TABLE dbo.Patient ADD privacyAcknowledgedAtUtc DATETIME2(3) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.Appointment') AND name='UX_Appointment_WebsiteRequest')
    CREATE UNIQUE INDEX UX_Appointment_WebsiteRequest ON dbo.Appointment(websiteRequestId) WHERE websiteRequestId IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.Appointment') AND name='IX_Appointment_Patient_Date')
    CREATE INDEX IX_Appointment_Patient_Date ON dbo.Appointment(patientID,appointmentDate,appointmentTime) INCLUDE (appointmentStatus,isDeleted,doctorStaffID);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.Patient') AND name='UX_Patient_ActiveIdNumber')
BEGIN
    IF EXISTS(SELECT idNumber FROM dbo.Patient WHERE isDeleted=0 AND idNumber IS NOT NULL GROUP BY idNumber HAVING COUNT(*)>1)
        THROW 50050,'Duplicate active identity numbers need reviewed resolution before the website migration can continue.',1;
    CREATE UNIQUE INDEX UX_Patient_ActiveIdNumber ON dbo.Patient(idNumber) WHERE isDeleted=0 AND idNumber IS NOT NULL;
END;
GO
IF OBJECT_ID('dbo.WebsiteAppointmentEvent','U') IS NULL
CREATE TABLE dbo.WebsiteAppointmentEvent
(
    EventId BIGINT IDENTITY PRIMARY KEY,
    AppointmentId INT NOT NULL REFERENCES dbo.Appointment(appointmentID),
    EventType NVARCHAR(32) NOT NULL,
    ActorPatientId INT NULL,
    OccurredAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    PreviousDate DATE NULL, PreviousTime TIME(0) NULL,
    NewDate DATE NULL, NewTime TIME(0) NULL
);
GO
IF OBJECT_ID('dbo.WebsiteNotification','U') IS NULL
CREATE TABLE dbo.WebsiteNotification
(
    NotificationId BIGINT IDENTITY PRIMARY KEY,
    DeduplicationKey NVARCHAR(160) NOT NULL UNIQUE,
    PatientId INT NOT NULL REFERENCES dbo.Patient(patientID),
    AppointmentId INT NULL REFERENCES dbo.Appointment(appointmentID),
    Recipient VARCHAR(16) NOT NULL,
    Message NVARCHAR(1000) NOT NULL,
    Status NVARCHAR(20) NOT NULL DEFAULT N'Pending',
    AttemptCount INT NOT NULL DEFAULT 0,
    CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    NextAttemptAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    DeliveredAtUtc DATETIME2(3) NULL,
    LastErrorCategory NVARCHAR(40) NULL,
    CONSTRAINT CK_WebsiteNotification_Status CHECK(Status IN ('Pending','Processing','Submitted','Delivered','Failed','Suppressed'))
);
GO
IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID('dbo.WebsiteNotification') AND name='CK_WebsiteNotification_Status' AND definition NOT LIKE '%Submitted%')
BEGIN
    ALTER TABLE dbo.WebsiteNotification DROP CONSTRAINT CK_WebsiteNotification_Status;
    ALTER TABLE dbo.WebsiteNotification ADD CONSTRAINT CK_WebsiteNotification_Status CHECK(Status IN ('Pending','Processing','Submitted','Delivered','Failed','Suppressed'));
END;
GO
IF OBJECT_ID('dbo.WebsiteNotificationPreference','U') IS NULL
CREATE TABLE dbo.WebsiteNotificationPreference
(
    PatientId INT PRIMARY KEY REFERENCES dbo.Patient(patientID),
    AppointmentSmsEnabled BIT NOT NULL DEFAULT 1
);
GO
IF OBJECT_ID('dbo.WebsiteSecurityEvent','U') IS NULL
CREATE TABLE dbo.WebsiteSecurityEvent
(
    SecurityEventId BIGINT IDENTITY PRIMARY KEY,
    EventType NVARCHAR(50) NOT NULL,
    AccountType NVARCHAR(10) NULL,
    AccountId INT NULL,
    OccurredAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    Outcome NVARCHAR(20) NOT NULL
);
GO
IF OBJECT_ID('dbo.WebsiteOtpChallenge','U') IS NULL
CREATE TABLE dbo.WebsiteOtpChallenge
(
    ChallengeId BIGINT IDENTITY PRIMARY KEY,
    AccountType NVARCHAR(10) NOT NULL,
    AccountId INT NOT NULL,
    Channel NVARCHAR(10) NOT NULL,
    Destination NVARCHAR(256) NOT NULL,
    Purpose NVARCHAR(40) NOT NULL,
    CodeHash VARBINARY(64) NOT NULL,
    CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    ExpiresAtUtc DATETIME2(3) NOT NULL,
    FailedAttempts INT NOT NULL DEFAULT 0,
    UsedAtUtc DATETIME2(3) NULL,
    CONSTRAINT CK_WebsiteOtpChallenge_Account CHECK(AccountType IN ('Patient','Staff')),
    CONSTRAINT CK_WebsiteOtpChallenge_Channel CHECK(Channel IN ('Phone','Email')),
    CONSTRAINT CK_WebsiteOtpChallenge_Attempts CHECK(FailedAttempts BETWEEN 0 AND 5)
);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.WebsiteOtpChallenge') AND name='IX_WebsiteOtpChallenge_Account')
    CREATE INDEX IX_WebsiteOtpChallenge_Account ON dbo.WebsiteOtpChallenge(AccountType,AccountId,Purpose,CreatedAtUtc);
GO
/* Scheduling invariant shared by all writers, including a desktop connection.
   Existing historical records are preserved. Only new or rescheduled slots
   are validated. A deadlock victim retries by refreshing current availability. */
CREATE OR ALTER TRIGGER dbo.TR_Appointment_SharedScheduling
ON dbo.Appointment AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT (UPDATE(appointmentDate) OR UPDATE(appointmentTime) OR UPDATE(doctorStaffID) OR UPDATE(patientID) OR UPDATE(appointmentStatus)) RETURN;
    DECLARE @LockResult INT;
    EXEC @LockResult=sys.sp_getapplock @Resource=N'Clinic.SharedAppointmentSchedule',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
    IF @LockResult<0 THROW 50030,'The schedule is busy. Refresh availability and try again.',1;
    IF EXISTS
    (
        SELECT 1 FROM inserted i LEFT JOIN deleted d ON d.appointmentID=i.appointmentID
        WHERE i.isDeleted=0 AND i.appointmentStatus <> 'Cancelled'
          AND (d.appointmentID IS NULL OR i.appointmentDate<>d.appointmentDate OR i.appointmentTime<>d.appointmentTime OR i.doctorStaffID<>d.doctorStaffID OR i.patientID<>d.patientID OR d.appointmentStatus='Cancelled')
          AND (DATEDIFF(DAY,CONVERT(DATE,'19000107'),i.appointmentDate)%7=0
            OR i.appointmentDate>DATEADD(YEAR,1,CONVERT(DATE,GETDATE()))
            OR i.appointmentTime<CONVERT(TIME,'08:00')
            OR DATEPART(MINUTE,i.appointmentTime) NOT IN (0,30)
            OR DATEPART(SECOND,i.appointmentTime)<>0
            OR i.appointmentTime>CASE WHEN DATEDIFF(DAY,CONVERT(DATE,'19000107'),i.appointmentDate)%7=6 THEN CONVERT(TIME,'12:00') ELSE CONVERT(TIME,'16:00') END)
    ) THROW 50031,'Choose a slot within the clinic scheduling policy.',1;
    IF EXISTS
    (
        SELECT 1 FROM inserted i JOIN dbo.Appointment a WITH(UPDLOCK,HOLDLOCK)
          ON a.appointmentID<>i.appointmentID AND a.appointmentDate=i.appointmentDate
         AND (a.doctorStaffID=i.doctorStaffID OR a.patientID=i.patientID)
         AND ABS(DATEDIFF(SECOND,a.appointmentTime,i.appointmentTime))<3600
        WHERE i.isDeleted=0 AND a.isDeleted=0 AND i.appointmentStatus<>'Cancelled' AND a.appointmentStatus<>'Cancelled'
          AND NOT EXISTS (SELECT 1 FROM deleted d WHERE d.appointmentID=i.appointmentID AND d.appointmentDate=i.appointmentDate AND d.appointmentTime=i.appointmentTime AND d.doctorStaffID=i.doctorStaffID AND d.patientID=i.patientID AND d.appointmentStatus<>'Cancelled')
    ) THROW 50032,'The patient or doctor already has an overlapping appointment.',1;
END;
GO
