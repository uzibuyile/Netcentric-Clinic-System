/* Public catalogue and general enquiries; no patient/staff identity tables. */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
GO
IF OBJECT_ID('dbo.Departments','U') IS NULL
CREATE TABLE dbo.Departments(DepartmentId INT IDENTITY PRIMARY KEY,DepartmentCode NVARCHAR(30) NOT NULL UNIQUE,DepartmentName NVARCHAR(160) NOT NULL,IsActive BIT NOT NULL DEFAULT 1);
IF OBJECT_ID('dbo.ClinicServices','U') IS NULL
CREATE TABLE dbo.ClinicServices(ClinicServiceId INT IDENTITY PRIMARY KEY,DepartmentId INT NULL REFERENCES dbo.Departments(DepartmentId),ServiceCode NVARCHAR(30) NOT NULL UNIQUE,ServiceName NVARCHAR(160) NOT NULL,Description NVARCHAR(2000) NULL,DurationMinutes SMALLINT NOT NULL DEFAULT 60,SlotCapacity SMALLINT NOT NULL DEFAULT 1,RequiresDoctor BIT NOT NULL DEFAULT 1,IsActive BIT NOT NULL DEFAULT 1);
IF OBJECT_ID('dbo.ContactMessages','U') IS NULL
CREATE TABLE dbo.ContactMessages(ContactMessageId BIGINT IDENTITY PRIMARY KEY,UserId BIGINT NULL,SenderName NVARCHAR(160) NOT NULL,EmailAddress NVARCHAR(256) NULL,PhoneE164 VARCHAR(16) NULL,Subject NVARCHAR(200) NULL,Message NVARCHAR(4000) NOT NULL,SourceIpHash VARBINARY(32) NULL,UserAgent NVARCHAR(512) NULL,SpamStatus NVARCHAR(16) NOT NULL DEFAULT N'Pending',SubmittedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),ReviewedAtUtc DATETIME2(3) NULL,ReviewedByUserId BIGINT NULL);
GO
CREATE OR ALTER PROCEDURE dbo.CreateContactMessage
 @SenderName NVARCHAR(160),@EmailAddress NVARCHAR(256)=NULL,@PhoneE164 VARCHAR(16)=NULL,@Subject NVARCHAR(200)=NULL,@Message NVARCHAR(4000),@Honeypot NVARCHAR(256)=NULL,@UserId BIGINT=NULL,@SourceIpHash VARBINARY(32)=NULL,@UserAgent NVARCHAR(512)=NULL
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 SET @SenderName=NULLIF(LTRIM(RTRIM(@SenderName)),'');SET @EmailAddress=NULLIF(LOWER(LTRIM(RTRIM(@EmailAddress))),'');SET @Message=NULLIF(LTRIM(RTRIM(@Message)),'');
 IF @SenderName IS NULL OR @Message IS NULL OR @EmailAddress IS NULL OR @EmailAddress NOT LIKE '%_@_%._%' OR NULLIF(LTRIM(RTRIM(@Honeypot)),'') IS NOT NULL THROW 50060,'The general enquiry could not be accepted.',1;
 BEGIN TRANSACTION;
 DECLARE @LockResult INT,@Resource NVARCHAR(255)=N'WebsiteContact:'+CONVERT(VARCHAR(64),HASHBYTES('SHA2_256',@EmailAddress),2);
 EXEC @LockResult=sys.sp_getapplock @Resource=@Resource,@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
 IF @LockResult<0 THROW 50060,'Enquiry service busy. Try again shortly.',1;
 DECLARE @Existing BIGINT;
 SELECT TOP(1) @Existing=ContactMessageId FROM dbo.ContactMessages WHERE EmailAddress=@EmailAddress AND Message=@Message AND ISNULL(Subject,'')=ISNULL(@Subject,'') AND SubmittedAtUtc>DATEADD(MINUTE,-2,SYSUTCDATETIME()) ORDER BY ContactMessageId DESC;
 IF @Existing IS NOT NULL BEGIN COMMIT; SELECT @Existing; RETURN; END;
 IF (SELECT COUNT(*) FROM dbo.ContactMessages WHERE EmailAddress=@EmailAddress AND SubmittedAtUtc>DATEADD(HOUR,-1,SYSUTCDATETIME()))>=5 THROW 50060,'Please contact reception for further assistance.',1;
 DECLARE @Inserted TABLE(Id BIGINT);
 INSERT dbo.ContactMessages(UserId,SenderName,EmailAddress,PhoneE164,Subject,Message,SourceIpHash,UserAgent) OUTPUT inserted.ContactMessageId INTO @Inserted VALUES(@UserId,@SenderName,@EmailAddress,@PhoneE164,@Subject,@Message,@SourceIpHash,@UserAgent);
 COMMIT;SELECT Id FROM @Inserted;
END;
GO
