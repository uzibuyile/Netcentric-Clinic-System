/* =============================================================================
   Canonical stored procedures

   Apply after schema.sql.  These procedures operate only on the additive,
   plural canonical tables; current Web Forms repositories continue to use their
   existing parameterized SQL against the singular legacy tables.

   Grant application roles EXECUTE on the required procedures instead of broad
   table write permissions where practical.
   ============================================================================= */
USE ClinicManagementDB;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/* Public service catalogue: values are parameterized and only active offerings
   are returned.  Do not use dynamic SQL for catalogue filtering. */
CREATE OR ALTER PROCEDURE dbo.GetActiveClinicServices
    @DepartmentCode NVARCHAR(30) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SET @DepartmentCode = NULLIF(LTRIM(RTRIM(@DepartmentCode)), N'');

    SELECT
        cs.ClinicServiceId,
        cs.ServiceCode,
        cs.ServiceName,
        cs.Description,
        cs.DurationMinutes,
        cs.SlotCapacity,
        cs.RequiresDoctor,
        d.DepartmentId,
        d.DepartmentCode,
        d.DepartmentName
    FROM dbo.ClinicServices AS cs
    INNER JOIN dbo.Departments AS d
        ON d.DepartmentId = cs.DepartmentId
    WHERE cs.IsActive = 1
      AND d.IsActive = 1
      AND (@DepartmentCode IS NULL OR d.DepartmentCode = @DepartmentCode)
    ORDER BY d.DepartmentName, cs.ServiceName;
END;
GO

/* Safe public-contact insert.  The web layer must still rate-limit requests,
   validate anti-forgery tokens, and pass a salted/secret-keyed IP hash rather
   than a raw IP address. */
CREATE OR ALTER PROCEDURE dbo.CreateContactMessage
    @SenderName      NVARCHAR(160),
    @EmailAddress    NVARCHAR(256) = NULL,
    @PhoneE164       VARCHAR(16) = NULL,
    @Subject         NVARCHAR(200) = NULL,
    @Message         NVARCHAR(4000),
    @Honeypot        NVARCHAR(256) = NULL,
    @UserId          BIGINT = NULL,
    @SourceIpHash    VARBINARY(32) = NULL,
    @UserAgent       NVARCHAR(512) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @CleanSenderName NVARCHAR(160) = NULLIF(LTRIM(RTRIM(@SenderName)), N'');
    DECLARE @CleanEmailAddress NVARCHAR(256) = NULLIF(LOWER(LTRIM(RTRIM(@EmailAddress))), N'');
    DECLARE @CleanPhoneE164 VARCHAR(16) = NULLIF(LTRIM(RTRIM(@PhoneE164)), '');
    DECLARE @CleanSubject NVARCHAR(200) = NULLIF(LTRIM(RTRIM(@Subject)), N'');
    DECLARE @CleanMessage NVARCHAR(4000) = NULLIF(LTRIM(RTRIM(@Message)), N'');

    IF NULLIF(LTRIM(RTRIM(@Honeypot)), N'') IS NOT NULL
        THROW 50010, 'Unable to submit the contact message.', 1;

    IF @CleanSenderName IS NULL
        THROW 50011, 'A sender name is required.', 1;

    IF @CleanMessage IS NULL
        THROW 50012, 'A message is required.', 1;

    IF @CleanEmailAddress IS NOT NULL
       AND @CleanEmailAddress NOT LIKE N'%_@_%._%'
        THROW 50013, 'The email address format is invalid.', 1;

    IF @CleanPhoneE164 IS NOT NULL
       AND
       (
           LEN(@CleanPhoneE164) NOT BETWEEN 8 AND 16
           OR @CleanPhoneE164 NOT LIKE '+[1-9]%'
           OR @CleanPhoneE164 LIKE '%[^0-9+]%'
           OR CHARINDEX('+', @CleanPhoneE164) <> 1
       )
        THROW 50014, 'The phone number must use E.164 format.', 1;

    IF @SourceIpHash IS NOT NULL AND DATALENGTH(@SourceIpHash) <> 32
        THROW 50015, 'The source IP hash format is invalid.', 1;

    INSERT INTO dbo.ContactMessages
    (
        UserId,
        SenderName,
        EmailAddress,
        PhoneE164,
        Subject,
        Message,
        SourceIpHash,
        UserAgent
    )
    OUTPUT INSERTED.ContactMessageId, INSERTED.SubmittedAtUtc
    VALUES
    (
        @UserId,
        @CleanSenderName,
        @CleanEmailAddress,
        @CleanPhoneE164,
        @CleanSubject,
        @CleanMessage,
        @SourceIpHash,
        @UserAgent
    );
END;
GO

/* Staff-only review read.  Authorize the caller in the application/service
   layer before execution; the procedure intentionally avoids dynamic SQL. */
CREATE OR ALTER PROCEDURE dbo.GetContactMessagesForReview
    @SpamStatus NVARCHAR(16) = N'Pending',
    @Take INT = 50
AS
BEGIN
    SET NOCOUNT ON;

    SET @SpamStatus = NULLIF(LTRIM(RTRIM(@SpamStatus)), N'');

    IF @Take NOT BETWEEN 1 AND 200
        THROW 50016, 'Take must be between 1 and 200.', 1;

    IF @SpamStatus IS NOT NULL
       AND @SpamStatus NOT IN (N'Pending', N'Accepted', N'Spam', N'Closed')
        THROW 50017, 'The spam status is invalid.', 1;

    SELECT TOP (@Take)
        cm.ContactMessageId,
        cm.SenderName,
        cm.EmailAddress,
        cm.PhoneE164,
        cm.Subject,
        cm.Message,
        cm.SpamStatus,
        cm.SubmittedAtUtc,
        cm.ReviewedAtUtc,
        reviewer.DisplayName AS ReviewedByDisplayName
    FROM dbo.ContactMessages AS cm
    LEFT JOIN dbo.Users AS reviewer
        ON reviewer.UserId = cm.ReviewedByUserId
    WHERE @SpamStatus IS NULL OR cm.SpamStatus = @SpamStatus
    ORDER BY cm.SubmittedAtUtc DESC, cm.ContactMessageId DESC;
END;
GO

/* Run every 15 minutes via SQL Server Agent, Task Scheduler, or another
   persistent worker.  OTP verification must still reject expired/used values
   atomically before this maintenance procedure runs. */
CREATE OR ALTER PROCEDURE dbo.CleanupExpiredOTPs
AS
BEGIN
    SET NOCOUNT ON;

    DELETE FROM dbo.OtpVerifications
    WHERE ExpiresAtUtc < SYSUTCDATETIME()
       OR IsUsed = 1
       OR InvalidatedAtUtc IS NOT NULL;
END;
GO
