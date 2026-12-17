-- Read-only diagnosis; no patient details, passwords or clinical notes returned.
USE [GroupWst18];
GO
SELECT t.name AS TableName, c.name AS ColumnName, TYPE_NAME(c.user_type_id) AS DataType,
       c.is_nullable AS AllowsNull, c.is_computed AS IsComputed
FROM sys.tables t
JOIN sys.columns c ON c.object_id=t.object_id
WHERE t.schema_id=SCHEMA_ID(N'dbo')
  AND t.name IN (N'Appointment', N'Doctor')
ORDER BY t.name, c.column_id;

SELECT N'Appointment.websiteRevision' AS Requirement,
       CASE WHEN COL_LENGTH(N'dbo.Appointment', N'websiteRevision') IS NULL
            THEN N'MISSING: required by the website history reader' ELSE N'Present' END AS Result;

SELECT OBJECT_NAME(object_id) AS WebsiteTable
FROM sys.tables
WHERE name IN (N'WebsiteAppointmentEvent', N'WebsiteNotification', N'WebsiteNotificationPreference');

-- Separate batches so absent desktop columns do not prevent the metadata report.
GO
SELECT COUNT_BIG(*) AS AppointmentsWithoutPatient
FROM dbo.Appointment a LEFT JOIN dbo.Patient p ON p.patientID=a.patientID
WHERE p.patientID IS NULL;

SELECT COUNT_BIG(*) AS AppointmentsWithoutDoctorStaff
FROM dbo.Appointment a LEFT JOIN dbo.Staff s ON s.staffID=a.doctorStaffID
WHERE s.staffID IS NULL;

SELECT COUNT_BIG(*) AS AppointmentsWithoutDateOrTime
FROM dbo.Appointment WHERE appointmentDate IS NULL OR appointmentTime IS NULL;
