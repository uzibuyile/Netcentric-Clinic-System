/* MANUAL USER-RUN SQL. Select the existing GroupWst18 database in SSMS.
   Adds only missing columns. Existing values and records are preserved.
   The supplied ERD already includes both columns, so normally no ALTER is needed.
   This file is not executed by the application. */
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'GroupWst18'
    THROW 50230, 'Select the existing GroupWst18 database.', 1;

IF OBJECT_ID(N'dbo.Person', N'U') IS NULL
    OR OBJECT_ID(N'dbo.Patient', N'U') IS NULL
    THROW 50231, 'Person and Patient must exist before checking gender and race.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    IF COL_LENGTH(N'dbo.Person', N'gender') IS NULL
        ALTER TABLE dbo.Person ADD gender NVARCHAR(20) NULL;

    IF COL_LENGTH(N'dbo.Patient', N'race') IS NULL
        ALTER TABLE dbo.Patient ADD race NVARCHAR(50) NULL;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

SELECT t.name AS TableName, c.name AS ColumnName,
       TYPE_NAME(c.user_type_id) AS DataType,
       c.max_length AS MaximumBytes, c.is_nullable AS IsNullable
FROM sys.tables AS t
JOIN sys.columns AS c ON c.object_id = t.object_id
WHERE (t.object_id = OBJECT_ID(N'dbo.Person') AND c.name = N'gender')
   OR (t.object_id = OBJECT_ID(N'dbo.Patient') AND c.name = N'race');
