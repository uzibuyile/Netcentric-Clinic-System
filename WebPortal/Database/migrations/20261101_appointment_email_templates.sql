-- Select the existing GroupWst18 database in SSMS before executing this file.
-- Additive only: no historical missed appointments are backfilled or emailed.
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
BEGIN TRY
 IF DB_NAME()<>N'GroupWst18' AND DB_NAME() NOT LIKE N'ClinicWebsiteTest[_]%'
   THROW 50210,'Select GroupWst18 or an isolated website test database.',1;
 IF OBJECT_ID(N'dbo.Notification',N'U') IS NULL OR COL_LENGTH(N'dbo.NotificationPreference',N'AppointmentEmailEnabled') IS NULL
   THROW 50211,'Apply the combined schema and the email-delivery migration first.',1;
 IF COL_LENGTH(N'dbo.Appointment',N'websiteRevision') IS NULL
   THROW 50212,'The existing appointment revision column is required.',1;
 BEGIN TRANSACTION;
 IF COL_LENGTH(N'dbo.Notification',N'EmailSubject') IS NULL
   ALTER TABLE dbo.Notification ADD EmailSubject NVARCHAR(200) NULL;
 IF COL_LENGTH(N'dbo.Notification',N'NoticeKind') IS NULL
   ALTER TABLE dbo.Notification ADD NoticeKind NVARCHAR(24) NULL;
 IF COL_LENGTH(N'dbo.Notification',N'AppointmentStartAtLocal') IS NULL
   ALTER TABLE dbo.Notification ADD AppointmentStartAtLocal DATETIME2(0) NULL;

 IF OBJECT_ID(N'dbo.WebsiteMissedAppointmentEvent',N'U') IS NULL
 BEGIN
   CREATE TABLE dbo.WebsiteMissedAppointmentEvent
   (
     EventId BIGINT IDENTITY PRIMARY KEY,
     AppointmentId INT NOT NULL REFERENCES dbo.Appointment(appointmentID),
     PatientId INT NOT NULL REFERENCES dbo.Patient(patientID),
     AppointmentDate DATE NOT NULL,
     AppointmentTime TIME(0) NOT NULL,
     AppointmentRevision BINARY(8) NOT NULL,
     CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
     HandledAtUtc DATETIME2(3) NULL,
     Outcome NVARCHAR(32) NULL,
     CONSTRAINT UX_WebsiteMissedAppointmentEvent_Revision UNIQUE(AppointmentId,AppointmentRevision)
   );
   CREATE INDEX IX_WebsiteMissedAppointmentEvent_Pending ON dbo.WebsiteMissedAppointmentEvent(EventId) WHERE HandledAtUtc IS NULL;
 END;
 EXEC sys.sp_executesql N'
 CREATE OR ALTER TRIGGER dbo.TR_Appointment_WebsiteMissedEmail
 ON dbo.Appointment AFTER UPDATE
 AS
 BEGIN
   SET NOCOUNT ON;
   IF NOT UPDATE(appointmentStatus) RETURN;
   INSERT dbo.WebsiteMissedAppointmentEvent
     (AppointmentId,PatientId,AppointmentDate,AppointmentTime,AppointmentRevision)
   SELECT i.appointmentID,i.patientID,i.appointmentDate,i.appointmentTime,i.websiteRevision
   FROM inserted i JOIN deleted d ON d.appointmentID=i.appointmentID
   WHERE i.appointmentStatus=N''Missed'' AND ISNULL(d.appointmentStatus,N'''')<>N''Missed''
     AND i.isDeleted=0 AND i.appointmentDate IS NOT NULL AND i.appointmentTime IS NOT NULL
     AND NOT EXISTS(SELECT 1 FROM dbo.WebsiteMissedAppointmentEvent e
       WHERE e.AppointmentId=i.appointmentID AND e.AppointmentRevision=i.websiteRevision);
 END;';
 COMMIT;
 SELECT N'Appointment email templates and future missed-event capture are ready. No historical notices were queued.' AS Result;
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK;
 THROW;
END CATCH;
