/*
 GroupWst18: repair missing WEBSITE AUTHENTICATION / REGISTRATION prerequisites.
 Open this entire file in SQL Server Management Studio and Execute against the
 existing shared SQL Server. No SQLCMD mode or other files are required.

 Preserves Patient/Staff IDs, patient numbers, histories and password hashes.
 Adds nullable website columns, OTP/credential/identifier/lockout/audit tables,
 phone normalization and the existing contact uniqueness triggers.
 Existing accounts are NOT marked verified or activated by this script.
 Existing conflicting contacts are not deleted or rewritten. Future conflicting
 Patient/Staff inserts or contact changes are rejected (including desktop writes).
 The only data backfill touches legacy website OTP LastSentAtUtc metadata.
 Does not create/drop a database, delete records, seed accounts or change logins.
 Certificate trust / provider API configuration are separate from SQL schema.
 Run the full file; it commits all changes together or rolls them back on error.
*/
USE [GroupWst18];
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;

BEGIN TRY
    IF DB_NAME() <> N'GroupWst18'
        THROW 50100, 'Select the existing GroupWst18 database before running this repair.', 1;
    IF OBJECT_ID(N'dbo.Patient', N'U') IS NULL OR OBJECT_ID(N'dbo.Staff', N'U') IS NULL
        THROW 50101, 'The existing canonical dbo.Patient and dbo.Staff tables are required. No replacement identity tables will be created.', 1;
    IF COL_LENGTH(N'dbo.Patient', N'passwordHash') IS NULL OR COL_LENGTH(N'dbo.Staff', N'passwordHash') IS NULL
        THROW 50102, 'The shared credential columns are missing. Review the canonical desktop schema before continuing.', 1;

    BEGIN TRANSACTION;
    DECLARE @RepairLockResult INT;
    EXEC @RepairLockResult = sys.sp_getapplock
        @Resource=N'Clinic.WebsiteAuthenticationSchemaRepair',
        @LockMode=N'Exclusive', @LockOwner=N'Transaction', @LockTimeout=10000;
    IF @RepairLockResult < 0 THROW 50103, 'Another schema repair is running. Wait for it to finish.', 1;

    EXEC sys.sp_executesql N'/*
   Additive integration migration for the shared desktop + website database.
   It deliberately preserves the desktop application''s dbo.Staff and dbo.Patient
   records and adds website-access metadata only. Run this once against the
   shared database before deploying the unified login code.
*/
SET XACT_ABORT ON;
';

    EXEC sys.sp_executesql N'
/* Normalise commonly-entered South African mobile formats to +27XXXXXXXXX.
   The website uses this function for matching; the original phone number is
   never rewritten, so the desktop application remains independent. */
IF OBJECT_ID(N''dbo.NormalizeLoginPhone'', N''FN'') IS NULL
    EXEC(N''CREATE FUNCTION dbo.NormalizeLoginPhone(@value NVARCHAR(40)) RETURNS VARCHAR(16) AS BEGIN RETURN NULL END'');
';

    EXEC sys.sp_executesql N'
ALTER FUNCTION dbo.NormalizeLoginPhone(@value NVARCHAR(40))
RETURNS VARCHAR(16)
AS
BEGIN
    DECLARE @digits VARCHAR(40) = REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(ISNULL(@value, N''''))), N'' '', N''''), N''-'', N''''), N''('', N''''), N'')'', N''''), N''+'', N'''');
    IF @digits LIKE ''0%'' AND LEN(@digits) = 10 SET @digits = ''27'' + SUBSTRING(@digits, 2, 9);
    IF @digits LIKE ''27%'' AND LEN(@digits) = 11 SET @digits = ''+'' + @digits;
    IF @digits LIKE ''+27%'' AND LEN(@digits) = 12 RETURN @digits;
    RETURN NULL;
END;
';

    EXEC sys.sp_executesql N'
IF COL_LENGTH(N''dbo.Staff'', N''emailVerifiedAtUtc'') IS NULL
    ALTER TABLE dbo.Staff ADD emailVerifiedAtUtc DATETIME2(3) NULL;
';

    EXEC sys.sp_executesql N'
IF COL_LENGTH(N''dbo.Patient'', N''emailVerifiedAtUtc'') IS NULL
    ALTER TABLE dbo.Patient ADD emailVerifiedAtUtc DATETIME2(3) NULL;
IF COL_LENGTH(N''dbo.Patient'', N''websiteAccessActivatedAtUtc'') IS NULL
    ALTER TABLE dbo.Patient ADD websiteAccessActivatedAtUtc DATETIME2(3) NULL;
IF COL_LENGTH(N''dbo.Patient'', N''websitePhoneVerifiedAtUtc'') IS NULL
    ALTER TABLE dbo.Patient ADD websitePhoneVerifiedAtUtc DATETIME2(3) NULL;
IF COL_LENGTH(N''dbo.Patient'', N''websitePhoneNormalized'') IS NULL
    ALTER TABLE dbo.Patient ADD websitePhoneNormalized VARCHAR(16) NULL;
';

    EXEC sys.sp_executesql N'
/* Exactly one active verification challenge is allowed per patient and purpose.
   Codes are stored only as hashes and are consumed atomically by the website. */
IF OBJECT_ID(N''dbo.WebsitePhoneOtpChallenge'', N''U'') IS NULL
BEGIN
    CREATE TABLE dbo.WebsitePhoneOtpChallenge
    (
        WebsitePhoneOtpChallengeId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_WebsitePhoneOtpChallenge PRIMARY KEY,
        PatientId INT NOT NULL CONSTRAINT FK_WebsitePhoneOtpChallenge_Patient REFERENCES dbo.Patient(patientID),
        PhoneNormalized VARCHAR(16) NOT NULL,
        Purpose NVARCHAR(40) NOT NULL,
        CodeHash VARBINARY(32) NOT NULL,
        ExpiresAtUtc DATETIME2(3) NOT NULL,
        FailedAttempts SMALLINT NOT NULL CONSTRAINT DF_WebsitePhoneOtpChallenge_FailedAttempts DEFAULT (0),
        SentCount SMALLINT NOT NULL CONSTRAINT DF_WebsitePhoneOtpChallenge_SentCount DEFAULT (1),
        CreatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_WebsitePhoneOtpChallenge_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UsedAtUtc DATETIME2(3) NULL,
        CONSTRAINT CK_WebsitePhoneOtpChallenge_Purpose CHECK (Purpose IN (N''PatientWebsiteActivation'', N''PatientPhoneChange'')),
        CONSTRAINT CK_WebsitePhoneOtpChallenge_FailedAttempts CHECK (FailedAttempts BETWEEN 0 AND 5),
        CONSTRAINT CK_WebsitePhoneOtpChallenge_SentCount CHECK (SentCount BETWEEN 1 AND 10)
    );
    CREATE UNIQUE INDEX UX_WebsitePhoneOtpChallenge_Active
        ON dbo.WebsitePhoneOtpChallenge(PatientId, Purpose)
        WHERE UsedAtUtc IS NULL;
END;
';

    EXEC sys.sp_executesql N'
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N''dbo.Patient'') AND name = N''UX_Patient_WebsitePhoneNormalized'')
    CREATE UNIQUE INDEX UX_Patient_WebsitePhoneNormalized
        ON dbo.Patient(websitePhoneNormalized)
        WHERE websitePhoneNormalized IS NOT NULL AND isDeleted = 0;
';

    EXEC sys.sp_executesql N'
/* This is a verification directory, not a second patient/staff directory. It
   records only login identifiers proven through a password or OTP and prevents
   one verified phone/email from being attached to two clinic identities. */
IF OBJECT_ID(N''dbo.WebsiteVerifiedLoginIdentifier'', N''U'') IS NULL
BEGIN
    CREATE TABLE dbo.WebsiteVerifiedLoginIdentifier
    (
        WebsiteVerifiedLoginIdentifierId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_WebsiteVerifiedLoginIdentifier PRIMARY KEY,
        IdentifierType NVARCHAR(10) NOT NULL,
        IdentifierNormalized NVARCHAR(256) NOT NULL,
        PatientId INT NULL CONSTRAINT FK_WebsiteVerifiedLoginIdentifier_Patient REFERENCES dbo.Patient(patientID),
        StaffId INT NULL CONSTRAINT FK_WebsiteVerifiedLoginIdentifier_Staff REFERENCES dbo.Staff(staffID),
        VerifiedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_WebsiteVerifiedLoginIdentifier_VerifiedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT CK_WebsiteVerifiedLoginIdentifier_Type CHECK (IdentifierType IN (N''Phone'', N''Email'')),
        CONSTRAINT CK_WebsiteVerifiedLoginIdentifier_Owner CHECK
            ((PatientId IS NOT NULL AND StaffId IS NULL) OR (PatientId IS NULL AND StaffId IS NOT NULL))
    );
    CREATE UNIQUE INDEX UX_WebsiteVerifiedLoginIdentifier_Value
        ON dbo.WebsiteVerifiedLoginIdentifier(IdentifierType, IdentifierNormalized);
END;
';

    EXEC sys.sp_executesql N'/*
   Additive website-authentication hardening.  This migration does not alter
   the desktop application tables'' existing credentials.  A staff member who
   activates website access receives a supplemental website credential linked
   to their existing Staff row.
*/
SET XACT_ABORT ON;
';

    EXEC sys.sp_executesql N'
/* A South African ID number is the source of truth for birth date. Do not
   duplicate it in Patient: the application derives age when required. */
/* Preserve any desktop-owned dateOfBirth column. The website derives age
   from a valid SA identity number and does not alter that desktop contract. */
IF COL_LENGTH(N''dbo.Patient'', N''race'') IS NULL
    ALTER TABLE dbo.Patient ADD race NVARCHAR(50) NULL;
';

    EXEC sys.sp_executesql N'
IF COL_LENGTH(N''dbo.Staff'', N''websiteAccessActivatedAtUtc'') IS NULL
    ALTER TABLE dbo.Staff ADD websiteAccessActivatedAtUtc DATETIME2(3) NULL;
';

    EXEC sys.sp_executesql N'
IF COL_LENGTH(N''dbo.WebsitePhoneOtpChallenge'', N''LastSentAtUtc'') IS NULL
    ALTER TABLE dbo.WebsitePhoneOtpChallenge ADD LastSentAtUtc DATETIME2(3) NULL;
';

    EXEC sys.sp_executesql N'
UPDATE dbo.WebsitePhoneOtpChallenge SET LastSentAtUtc = CreatedAtUtc WHERE LastSentAtUtc IS NULL;
';

    EXEC sys.sp_executesql N'
/* A website-only staff password protects desktop credentials from being
   overwritten during activation or web password recovery. */
IF OBJECT_ID(N''dbo.WebsiteStaffCredential'', N''U'') IS NULL
BEGIN
    CREATE TABLE dbo.WebsiteStaffCredential
    (
        StaffId INT NOT NULL CONSTRAINT PK_WebsiteStaffCredential PRIMARY KEY
            CONSTRAINT FK_WebsiteStaffCredential_Staff REFERENCES dbo.Staff(staffID),
        PasswordHash NVARCHAR(512) NOT NULL,
        ActivatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_WebsiteStaffCredential_ActivatedAtUtc DEFAULT (SYSUTCDATETIME()),
        PasswordChangedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_WebsiteStaffCredential_PasswordChangedAtUtc DEFAULT (SYSUTCDATETIME())
    );
END;
';

    EXEC sys.sp_executesql N'
/* Email OTPs are persisted so they survive application restarts and work
   consistently across IIS workers. Codes are hashes, expire after ten
   minutes, allow five attempts, and may be resent only once per minute. */
IF OBJECT_ID(N''dbo.WebsiteEmailOtpChallenge'', N''U'') IS NULL
BEGIN
    CREATE TABLE dbo.WebsiteEmailOtpChallenge
    (
        WebsiteEmailOtpChallengeId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_WebsiteEmailOtpChallenge PRIMARY KEY,
        AccountType NVARCHAR(10) NOT NULL,
        AccountId INT NOT NULL,
        EmailNormalized NVARCHAR(256) NOT NULL,
        Purpose NVARCHAR(40) NOT NULL,
        CodeHash VARBINARY(32) NOT NULL,
        ExpiresAtUtc DATETIME2(3) NOT NULL,
        FailedAttempts SMALLINT NOT NULL CONSTRAINT DF_WebsiteEmailOtpChallenge_FailedAttempts DEFAULT (0),
        LastSentAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_WebsiteEmailOtpChallenge_LastSentAtUtc DEFAULT (SYSUTCDATETIME()),
        CreatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_WebsiteEmailOtpChallenge_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UsedAtUtc DATETIME2(3) NULL,
        CONSTRAINT CK_WebsiteEmailOtpChallenge_AccountType CHECK (AccountType IN (N''Patient'', N''Staff'')),
        CONSTRAINT CK_WebsiteEmailOtpChallenge_Purpose CHECK (Purpose IN (N''Registration'', N''Login'', N''PasswordReset'', N''StaffActivation'')),
        CONSTRAINT CK_WebsiteEmailOtpChallenge_FailedAttempts CHECK (FailedAttempts BETWEEN 0 AND 5)
    );
    CREATE UNIQUE INDEX UX_WebsiteEmailOtpChallenge_Active
        ON dbo.WebsiteEmailOtpChallenge(AccountType, AccountId, Purpose)
        WHERE UsedAtUtc IS NULL;
END;
';

    EXEC sys.sp_executesql N'
/* Lockout state is intentionally supplementary and does not affect desktop
   sign-in. Five failed website attempts lock one clinic identity for 15 min. */
IF OBJECT_ID(N''dbo.WebsiteAuthenticationLockout'', N''U'') IS NULL
BEGIN
    CREATE TABLE dbo.WebsiteAuthenticationLockout
    (
        AccountType NVARCHAR(10) NOT NULL,
        AccountId INT NOT NULL,
        FailedAttemptCount SMALLINT NOT NULL CONSTRAINT DF_WebsiteAuthenticationLockout_FailedAttemptCount DEFAULT (0),
        FirstFailedAtUtc DATETIME2(3) NULL,
        LastFailedAtUtc DATETIME2(3) NULL,
        LockedUntilUtc DATETIME2(3) NULL,
        CONSTRAINT PK_WebsiteAuthenticationLockout PRIMARY KEY (AccountType, AccountId),
        CONSTRAINT CK_WebsiteAuthenticationLockout_AccountType CHECK (AccountType IN (N''Patient'', N''Staff'')),
        CONSTRAINT CK_WebsiteAuthenticationLockout_FailedAttemptCount CHECK (FailedAttemptCount BETWEEN 0 AND 100)
    );
END;
';

    EXEC sys.sp_executesql N'
/* Enforce one active email and one normalized SA mobile number across the
   shared Patient and Staff identity tables, including desktop writes. Existing
   data is preserved; only a conflicting insert/update is rejected. */
CREATE OR ALTER TRIGGER dbo.TR_Patient_EnforceUniqueContacts
ON dbo.Patient
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS
    (
        SELECT 1 FROM inserted i
        JOIN dbo.Patient p ON p.patientID <> i.patientID AND p.isDeleted = 0
        WHERE i.isDeleted = 0
          AND NOT EXISTS
          (
              SELECT 1 FROM deleted d WHERE d.patientID = i.patientID
                AND ISNULL(LOWER(LTRIM(RTRIM(d.emailAddress))), N'''') = ISNULL(LOWER(LTRIM(RTRIM(i.emailAddress))), N'''')
                AND ISNULL(dbo.NormalizeLoginPhone(d.phoneNumber), '''') = ISNULL(dbo.NormalizeLoginPhone(i.phoneNumber), '''')
          )
          AND ((NULLIF(LTRIM(RTRIM(i.emailAddress)), N'''') IS NOT NULL AND LOWER(LTRIM(RTRIM(p.emailAddress))) = LOWER(LTRIM(RTRIM(i.emailAddress))))
               OR (dbo.NormalizeLoginPhone(i.phoneNumber) IS NOT NULL AND dbo.NormalizeLoginPhone(p.phoneNumber) = dbo.NormalizeLoginPhone(i.phoneNumber)))
    ) OR EXISTS
    (
        SELECT 1 FROM inserted i
        JOIN dbo.Staff s ON s.isDeleted = 0
        WHERE i.isDeleted = 0
          AND NOT EXISTS
          (
              SELECT 1 FROM deleted d WHERE d.patientID = i.patientID
                AND ISNULL(LOWER(LTRIM(RTRIM(d.emailAddress))), N'''') = ISNULL(LOWER(LTRIM(RTRIM(i.emailAddress))), N'''')
                AND ISNULL(dbo.NormalizeLoginPhone(d.phoneNumber), '''') = ISNULL(dbo.NormalizeLoginPhone(i.phoneNumber), '''')
          )
          AND ((NULLIF(LTRIM(RTRIM(i.emailAddress)), N'''') IS NOT NULL AND LOWER(LTRIM(RTRIM(s.emailAddress))) = LOWER(LTRIM(RTRIM(i.emailAddress))))
               OR (dbo.NormalizeLoginPhone(i.phoneNumber) IS NOT NULL AND dbo.NormalizeLoginPhone(s.phoneNumber) = dbo.NormalizeLoginPhone(i.phoneNumber)))
    )
        THROW 50020, ''A patient or staff record already uses this email address or cellphone number.'', 1;
END;
';

    EXEC sys.sp_executesql N'
CREATE OR ALTER TRIGGER dbo.TR_Staff_EnforceUniqueContacts
ON dbo.Staff
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS
    (
        SELECT 1 FROM inserted i
        JOIN dbo.Staff s ON s.staffID <> i.staffID AND s.isDeleted = 0
        WHERE i.isDeleted = 0
          AND NOT EXISTS
          (
              SELECT 1 FROM deleted d WHERE d.staffID = i.staffID
                AND ISNULL(LOWER(LTRIM(RTRIM(d.emailAddress))), N'''') = ISNULL(LOWER(LTRIM(RTRIM(i.emailAddress))), N'''')
                AND ISNULL(dbo.NormalizeLoginPhone(d.phoneNumber), '''') = ISNULL(dbo.NormalizeLoginPhone(i.phoneNumber), '''')
          )
          AND ((NULLIF(LTRIM(RTRIM(i.emailAddress)), N'''') IS NOT NULL AND LOWER(LTRIM(RTRIM(s.emailAddress))) = LOWER(LTRIM(RTRIM(i.emailAddress))))
               OR (dbo.NormalizeLoginPhone(i.phoneNumber) IS NOT NULL AND dbo.NormalizeLoginPhone(s.phoneNumber) = dbo.NormalizeLoginPhone(i.phoneNumber)))
    ) OR EXISTS
    (
        SELECT 1 FROM inserted i
        JOIN dbo.Patient p ON p.isDeleted = 0
        WHERE i.isDeleted = 0
          AND NOT EXISTS
          (
              SELECT 1 FROM deleted d WHERE d.staffID = i.staffID
                AND ISNULL(LOWER(LTRIM(RTRIM(d.emailAddress))), N'''') = ISNULL(LOWER(LTRIM(RTRIM(i.emailAddress))), N'''')
                AND ISNULL(dbo.NormalizeLoginPhone(d.phoneNumber), '''') = ISNULL(dbo.NormalizeLoginPhone(i.phoneNumber), '''')
          )
          AND ((NULLIF(LTRIM(RTRIM(i.emailAddress)), N'''') IS NOT NULL AND LOWER(LTRIM(RTRIM(p.emailAddress))) = LOWER(LTRIM(RTRIM(i.emailAddress))))
               OR (dbo.NormalizeLoginPhone(i.phoneNumber) IS NOT NULL AND dbo.NormalizeLoginPhone(p.phoneNumber) = dbo.NormalizeLoginPhone(i.phoneNumber)))
    )
        THROW 50020, ''A patient or staff record already uses this email address or cellphone number.'', 1;
END;
';

    EXEC sys.sp_executesql N'
IF OBJECT_ID(''dbo.WebsiteSecurityEvent'',''U'') IS NULL
CREATE TABLE dbo.WebsiteSecurityEvent
(
    SecurityEventId BIGINT IDENTITY PRIMARY KEY,
    EventType NVARCHAR(50) NOT NULL,
    AccountType NVARCHAR(10) NULL,
    AccountId INT NULL,
    OccurredAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    Outcome NVARCHAR(20) NOT NULL
);
';

    EXEC sys.sp_executesql N'
IF OBJECT_ID(''dbo.WebsiteOtpChallenge'',''U'') IS NULL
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
    CONSTRAINT CK_WebsiteOtpChallenge_Account CHECK(AccountType IN (''Patient'',''Staff'')),
    CONSTRAINT CK_WebsiteOtpChallenge_Channel CHECK(Channel IN (''Phone'',''Email'')),
    CONSTRAINT CK_WebsiteOtpChallenge_Attempts CHECK(FailedAttempts BETWEEN 0 AND 5)
);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(''dbo.WebsiteOtpChallenge'') AND name=''IX_WebsiteOtpChallenge_Account'')
    CREATE INDEX IX_WebsiteOtpChallenge_Account ON dbo.WebsiteOtpChallenge(AccountType,AccountId,Purpose,CreatedAtUtc);
';

    EXEC sys.sp_executesql N'
        IF COL_LENGTH(N''dbo.Patient'', N''privacyAcknowledgedAtUtc'') IS NULL
            ALTER TABLE dbo.Patient ADD privacyAcknowledgedAtUtc DATETIME2(3) NULL;
    ';

    IF OBJECT_ID(N'dbo.NormalizeLoginPhone', N'FN') IS NULL
       OR COL_LENGTH(N'dbo.Patient', N'emailVerifiedAtUtc') IS NULL
       OR COL_LENGTH(N'dbo.Staff', N'emailVerifiedAtUtc') IS NULL
       OR COL_LENGTH(N'dbo.Patient', N'privacyAcknowledgedAtUtc') IS NULL
       OR OBJECT_ID(N'dbo.WebsiteOtpChallenge', N'U') IS NULL
       OR OBJECT_ID(N'dbo.WebsiteStaffCredential', N'U') IS NULL
       OR OBJECT_ID(N'dbo.WebsiteVerifiedLoginIdentifier', N'U') IS NULL
       OR OBJECT_ID(N'dbo.WebsiteAuthenticationLockout', N'U') IS NULL
       OR OBJECT_ID(N'dbo.WebsiteSecurityEvent', N'U') IS NULL
        THROW 50104, 'Authentication prerequisite validation failed. The repair will be rolled back.', 1;

    EXEC sys.sp_executesql N'
        IF dbo.NormalizeLoginPhone(N''082 123 4567'') <> ''+27821234567''
           OR dbo.NormalizeLoginPhone(N''+27 82 123 4567'') <> ''+27821234567''
           OR dbo.NormalizeLoginPhone(N''not-a-phone'') IS NOT NULL
            THROW 50105, ''Phone normalization verification failed.'', 1;
    ';

    COMMIT TRANSACTION;
    SELECT N'COMPLETED: website authentication schema repair committed in GroupWst18.' AS Result;
    SELECT name AS WebsiteTable FROM sys.tables
    WHERE schema_id=SCHEMA_ID(N'dbo') AND name IN
      (N'WebsiteOtpChallenge', N'WebsitePhoneOtpChallenge', N'WebsiteEmailOtpChallenge',
       N'WebsiteStaffCredential', N'WebsiteVerifiedLoginIdentifier',
       N'WebsiteAuthenticationLockout', N'WebsiteSecurityEvent')
    ORDER BY name;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
