-- Email delivery migration. Preserves all patient/staff and notification records.
-- Select GroupWst18 in SSMS. Test installation is allowed only in an owned test DB.
SET XACT_ABORT ON;
BEGIN TRY
 IF DB_NAME() <> N'GroupWst18' AND DB_NAME() NOT LIKE N'ClinicWebsiteTest[_]%'
    THROW 50200,'Select GroupWst18 or the isolated website test database.',1;
 IF OBJECT_ID(N'dbo.Notification',N'U') IS NULL OR OBJECT_ID(N'dbo.NotificationPreference',N'U') IS NULL
    THROW 50201,'The combined clinic notification schema must be installed first.',1;
 BEGIN TRANSACTION;
 DECLARE @Nullable BIT=(SELECT is_nullable FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.Notification') AND name=N'Recipient');
 IF @Nullable IS NULL THROW 50202,'Notification.Recipient is missing.',1;
 IF EXISTS(SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.Notification') AND name=N'Recipient' AND (TYPE_NAME(user_type_id)<>N'nvarchar' OR (max_length<>-1 AND max_length<508)))
 BEGIN
   IF @Nullable=1 EXEC(N'ALTER TABLE dbo.Notification ALTER COLUMN Recipient NVARCHAR(254) NULL');
   ELSE EXEC(N'ALTER TABLE dbo.Notification ALTER COLUMN Recipient NVARCHAR(254) NOT NULL');
 END;
 IF COL_LENGTH(N'dbo.NotificationPreference',N'AppointmentEmailEnabled') IS NULL
 BEGIN
   EXEC(N'ALTER TABLE dbo.NotificationPreference ADD AppointmentEmailEnabled BIT NOT NULL CONSTRAINT DF_NotificationPreference_Email DEFAULT(1) WITH VALUES');
   -- Preserve existing opt-outs; retain the historical SMS field for desktop compatibility.
   IF COL_LENGTH(N'dbo.NotificationPreference',N'AppointmentSmsEnabled') IS NOT NULL
     EXEC(N'UPDATE dbo.NotificationPreference SET AppointmentEmailEnabled=0 WHERE AppointmentSmsEnabled=0');
 END;
 COMMIT;
 SELECT N'Email delivery schema ready. No phone contacts were marked email-verified.' AS Result;
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK;
 THROW;
END CATCH;
