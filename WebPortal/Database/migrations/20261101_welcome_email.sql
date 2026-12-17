-- Compatibility check for transactional account messages with no appointment.
-- No new table, deletion, or historical welcome-email backfill.
SET XACT_ABORT ON;
BEGIN TRY
 IF DB_NAME()<>N'GroupWst18' AND DB_NAME() NOT LIKE N'ClinicWebsiteTest[_]%'
   THROW 50220,'Select GroupWst18 or the isolated website test database.',1;
 IF COL_LENGTH(N'dbo.Notification',N'EmailSubject') IS NULL OR COL_LENGTH(N'dbo.Notification',N'NoticeKind') IS NULL
   THROW 50221,'Apply the appointment-email metadata migration first.',1;
 IF NOT EXISTS(SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.Notification') AND name=N'AppointmentId' AND TYPE_NAME(user_type_id)=N'int')
   THROW 50222,'Review Notification.AppointmentId in the installed shared schema before continuing.',1;
 BEGIN TRANSACTION;
 IF EXISTS(SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.Notification') AND name=N'AppointmentId' AND is_nullable=0)
   EXEC(N'ALTER TABLE dbo.Notification ALTER COLUMN AppointmentId INT NULL');
 COMMIT;
 SELECT N'Notification queue supports welcome emails without an appointment. Existing records retained.' AS Result;
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK;
 THROW;
END CATCH;
