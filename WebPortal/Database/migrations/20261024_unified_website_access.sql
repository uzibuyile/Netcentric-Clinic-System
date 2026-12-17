/*
   Additive integration migration for the shared desktop + website database.
   It deliberately preserves the desktop application's dbo.Staff and dbo.Patient
   records and adds website-access metadata only. Run this once against the
   shared database before deploying the unified login code.
*/
SET XACT_ABORT ON;
GO

/* Normalise commonly-entered South African mobile formats to +27XXXXXXXXX.
   The website uses this function for matching; the original phone number is
   never rewritten, so the desktop application remains independent. */
IF OBJECT_ID(N'dbo.NormalizeLoginPhone', N'FN') IS NULL
    EXEC(N'CREATE FUNCTION dbo.NormalizeLoginPhone(@value NVARCHAR(40)) RETURNS VARCHAR(16) AS BEGIN RETURN NULL END');
GO
ALTER FUNCTION dbo.NormalizeLoginPhone(@value NVARCHAR(40))
RETURNS VARCHAR(16)
AS
BEGIN
    DECLARE @digits VARCHAR(40) = REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(ISNULL(@value, N''))), N' ', N''), N'-', N''), N'(', N''), N')', N''), N'+', N'');
    IF @digits LIKE '0%' AND LEN(@digits) = 10 SET @digits = '27' + SUBSTRING(@digits, 2, 9);
    IF @digits LIKE '27%' AND LEN(@digits) = 11 SET @digits = '+' + @digits;
    IF @digits LIKE '+27%' AND LEN(@digits) = 12 RETURN @digits;
    RETURN NULL;
END;
GO

IF COL_LENGTH(N'dbo.Staff', N'emailVerifiedAtUtc') IS NULL
    ALTER TABLE dbo.Staff ADD emailVerifiedAtUtc DATETIME2(3) NULL;
GO

IF COL_LENGTH(N'dbo.Patient', N'emailVerifiedAtUtc') IS NULL
    ALTER TABLE dbo.Patient ADD emailVerifiedAtUtc DATETIME2(3) NULL;
IF COL_LENGTH(N'dbo.Patient', N'websiteAccessActivatedAtUtc') IS NULL
    ALTER TABLE dbo.Patient ADD websiteAccessActivatedAtUtc DATETIME2(3) NULL;
IF COL_LENGTH(N'dbo.Patient', N'websitePhoneVerifiedAtUtc') IS NULL
    ALTER TABLE dbo.Patient ADD websitePhoneVerifiedAtUtc DATETIME2(3) NULL;
IF COL_LENGTH(N'dbo.Patient', N'websitePhoneNormalized') IS NULL
    ALTER TABLE dbo.Patient ADD websitePhoneNormalized VARCHAR(16) NULL;
GO

/* Exactly one active verification challenge is allowed per patient and purpose.
   Codes are stored only as hashes and are consumed atomically by the website. */
IF OBJECT_ID(N'dbo.WebsitePhoneOtpChallenge', N'U') IS NULL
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
        CONSTRAINT CK_WebsitePhoneOtpChallenge_Purpose CHECK (Purpose IN (N'PatientWebsiteActivation', N'PatientPhoneChange')),
        CONSTRAINT CK_WebsitePhoneOtpChallenge_FailedAttempts CHECK (FailedAttempts BETWEEN 0 AND 5),
        CONSTRAINT CK_WebsitePhoneOtpChallenge_SentCount CHECK (SentCount BETWEEN 1 AND 10)
    );
    CREATE UNIQUE INDEX UX_WebsitePhoneOtpChallenge_Active
        ON dbo.WebsitePhoneOtpChallenge(PatientId, Purpose)
        WHERE UsedAtUtc IS NULL;
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Patient') AND name = N'UX_Patient_WebsitePhoneNormalized')
    CREATE UNIQUE INDEX UX_Patient_WebsitePhoneNormalized
        ON dbo.Patient(websitePhoneNormalized)
        WHERE websitePhoneNormalized IS NOT NULL AND isDeleted = 0;
GO

/* This is a verification directory, not a second patient/staff directory. It
   records only login identifiers proven through a password or OTP and prevents
   one verified phone/email from being attached to two clinic identities. */
IF OBJECT_ID(N'dbo.WebsiteVerifiedLoginIdentifier', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WebsiteVerifiedLoginIdentifier
    (
        WebsiteVerifiedLoginIdentifierId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_WebsiteVerifiedLoginIdentifier PRIMARY KEY,
        IdentifierType NVARCHAR(10) NOT NULL,
        IdentifierNormalized NVARCHAR(256) NOT NULL,
        PatientId INT NULL CONSTRAINT FK_WebsiteVerifiedLoginIdentifier_Patient REFERENCES dbo.Patient(patientID),
        StaffId INT NULL CONSTRAINT FK_WebsiteVerifiedLoginIdentifier_Staff REFERENCES dbo.Staff(staffID),
        VerifiedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_WebsiteVerifiedLoginIdentifier_VerifiedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT CK_WebsiteVerifiedLoginIdentifier_Type CHECK (IdentifierType IN (N'Phone', N'Email')),
        CONSTRAINT CK_WebsiteVerifiedLoginIdentifier_Owner CHECK
            ((PatientId IS NOT NULL AND StaffId IS NULL) OR (PatientId IS NULL AND StaffId IS NOT NULL))
    );
    CREATE UNIQUE INDEX UX_WebsiteVerifiedLoginIdentifier_Value
        ON dbo.WebsiteVerifiedLoginIdentifier(IdentifierType, IdentifierNormalized);
END;
GO
