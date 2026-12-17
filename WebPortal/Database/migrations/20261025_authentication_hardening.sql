/*
   Additive website-authentication hardening.  This migration does not alter
   the desktop application tables' existing credentials.  A staff member who
   activates website access receives a supplemental website credential linked
   to their existing Staff row.
*/
SET XACT_ABORT ON;
GO

/* A South African ID number is the source of truth for birth date. Do not
   duplicate it in Patient: the application derives age when required. */
/* Preserve any desktop-owned dateOfBirth column. The website derives age
   from a valid SA identity number and does not alter that desktop contract. */
IF COL_LENGTH(N'dbo.Patient', N'race') IS NULL
    ALTER TABLE dbo.Patient ADD race NVARCHAR(50) NULL;
GO

IF COL_LENGTH(N'dbo.Staff', N'websiteAccessActivatedAtUtc') IS NULL
    ALTER TABLE dbo.Staff ADD websiteAccessActivatedAtUtc DATETIME2(3) NULL;
GO

IF COL_LENGTH(N'dbo.WebsitePhoneOtpChallenge', N'LastSentAtUtc') IS NULL
    ALTER TABLE dbo.WebsitePhoneOtpChallenge ADD LastSentAtUtc DATETIME2(3) NULL;
GO
UPDATE dbo.WebsitePhoneOtpChallenge SET LastSentAtUtc = CreatedAtUtc WHERE LastSentAtUtc IS NULL;
GO

/* A website-only staff password protects desktop credentials from being
   overwritten during activation or web password recovery. */
IF OBJECT_ID(N'dbo.WebsiteStaffCredential', N'U') IS NULL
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
GO

/* Email OTPs are persisted so they survive application restarts and work
   consistently across IIS workers. Codes are hashes, expire after ten
   minutes, allow five attempts, and may be resent only once per minute. */
IF OBJECT_ID(N'dbo.WebsiteEmailOtpChallenge', N'U') IS NULL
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
        CONSTRAINT CK_WebsiteEmailOtpChallenge_AccountType CHECK (AccountType IN (N'Patient', N'Staff')),
        CONSTRAINT CK_WebsiteEmailOtpChallenge_Purpose CHECK (Purpose IN (N'Registration', N'Login', N'PasswordReset', N'StaffActivation')),
        CONSTRAINT CK_WebsiteEmailOtpChallenge_FailedAttempts CHECK (FailedAttempts BETWEEN 0 AND 5)
    );
    CREATE UNIQUE INDEX UX_WebsiteEmailOtpChallenge_Active
        ON dbo.WebsiteEmailOtpChallenge(AccountType, AccountId, Purpose)
        WHERE UsedAtUtc IS NULL;
END;
GO

/* Lockout state is intentionally supplementary and does not affect desktop
   sign-in. Five failed website attempts lock one clinic identity for 15 min. */
IF OBJECT_ID(N'dbo.WebsiteAuthenticationLockout', N'U') IS NULL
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
        CONSTRAINT CK_WebsiteAuthenticationLockout_AccountType CHECK (AccountType IN (N'Patient', N'Staff')),
        CONSTRAINT CK_WebsiteAuthenticationLockout_FailedAttemptCount CHECK (FailedAttemptCount BETWEEN 0 AND 100)
    );
END;
GO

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
                AND ISNULL(LOWER(LTRIM(RTRIM(d.emailAddress))), N'') = ISNULL(LOWER(LTRIM(RTRIM(i.emailAddress))), N'')
                AND ISNULL(dbo.NormalizeLoginPhone(d.phoneNumber), '') = ISNULL(dbo.NormalizeLoginPhone(i.phoneNumber), '')
          )
          AND ((NULLIF(LTRIM(RTRIM(i.emailAddress)), N'') IS NOT NULL AND LOWER(LTRIM(RTRIM(p.emailAddress))) = LOWER(LTRIM(RTRIM(i.emailAddress))))
               OR (dbo.NormalizeLoginPhone(i.phoneNumber) IS NOT NULL AND dbo.NormalizeLoginPhone(p.phoneNumber) = dbo.NormalizeLoginPhone(i.phoneNumber)))
    ) OR EXISTS
    (
        SELECT 1 FROM inserted i
        JOIN dbo.Staff s ON s.isDeleted = 0
        WHERE i.isDeleted = 0
          AND NOT EXISTS
          (
              SELECT 1 FROM deleted d WHERE d.patientID = i.patientID
                AND ISNULL(LOWER(LTRIM(RTRIM(d.emailAddress))), N'') = ISNULL(LOWER(LTRIM(RTRIM(i.emailAddress))), N'')
                AND ISNULL(dbo.NormalizeLoginPhone(d.phoneNumber), '') = ISNULL(dbo.NormalizeLoginPhone(i.phoneNumber), '')
          )
          AND ((NULLIF(LTRIM(RTRIM(i.emailAddress)), N'') IS NOT NULL AND LOWER(LTRIM(RTRIM(s.emailAddress))) = LOWER(LTRIM(RTRIM(i.emailAddress))))
               OR (dbo.NormalizeLoginPhone(i.phoneNumber) IS NOT NULL AND dbo.NormalizeLoginPhone(s.phoneNumber) = dbo.NormalizeLoginPhone(i.phoneNumber)))
    )
        THROW 50020, 'A patient or staff record already uses this email address or cellphone number.', 1;
END;
GO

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
                AND ISNULL(LOWER(LTRIM(RTRIM(d.emailAddress))), N'') = ISNULL(LOWER(LTRIM(RTRIM(i.emailAddress))), N'')
                AND ISNULL(dbo.NormalizeLoginPhone(d.phoneNumber), '') = ISNULL(dbo.NormalizeLoginPhone(i.phoneNumber), '')
          )
          AND ((NULLIF(LTRIM(RTRIM(i.emailAddress)), N'') IS NOT NULL AND LOWER(LTRIM(RTRIM(s.emailAddress))) = LOWER(LTRIM(RTRIM(i.emailAddress))))
               OR (dbo.NormalizeLoginPhone(i.phoneNumber) IS NOT NULL AND dbo.NormalizeLoginPhone(s.phoneNumber) = dbo.NormalizeLoginPhone(i.phoneNumber)))
    ) OR EXISTS
    (
        SELECT 1 FROM inserted i
        JOIN dbo.Patient p ON p.isDeleted = 0
        WHERE i.isDeleted = 0
          AND NOT EXISTS
          (
              SELECT 1 FROM deleted d WHERE d.staffID = i.staffID
                AND ISNULL(LOWER(LTRIM(RTRIM(d.emailAddress))), N'') = ISNULL(LOWER(LTRIM(RTRIM(i.emailAddress))), N'')
                AND ISNULL(dbo.NormalizeLoginPhone(d.phoneNumber), '') = ISNULL(dbo.NormalizeLoginPhone(i.phoneNumber), '')
          )
          AND ((NULLIF(LTRIM(RTRIM(i.emailAddress)), N'') IS NOT NULL AND LOWER(LTRIM(RTRIM(p.emailAddress))) = LOWER(LTRIM(RTRIM(i.emailAddress))))
               OR (dbo.NormalizeLoginPhone(i.phoneNumber) IS NOT NULL AND dbo.NormalizeLoginPhone(p.phoneNumber) = dbo.NormalizeLoginPhone(i.phoneNumber)))
    )
        THROW 50020, 'A patient or staff record already uses this email address or cellphone number.', 1;
END;
GO
