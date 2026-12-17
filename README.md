# Netcentric Clinic System

A database-driven clinic management solution developed as a collaborative software project. This repository contains a C# Windows Forms application for clinic staff and an ASP.NET Web Forms portal for patient-facing and permitted staff workflows.

## Project components

- **Desktop application:** C# Windows Forms application for staff operations, including patient administration, appointment scheduling, check-in, consultations, prescriptions, staff administration and reporting.
- **Web portal:** ASP.NET Web Forms application built with C# and .NET Framework 4.7.2, supporting patient account access, appointment booking and management, permitted patient history access, staff dashboards and operational workflows.
- **Database:** Microsoft SQL Server, with shared clinic records and SQL migration scripts for compatible deployments.

## Technology stack

C#, .NET Framework 4.7.2, Windows Forms, ASP.NET Web Forms, Microsoft SQL Server, T-SQL, ADO.NET, Visual Studio 2022, HTML, CSS and JavaScript.

## Key functionality

- Patient registration and profile administration
- Appointment booking, scheduling, rescheduling and cancellation
- Appointment check-in and status tracking
- Patient files and medical history access according to role and assignment
- Consultation and prescription workflows
- Staff accounts, role permissions and account security
- Dashboards, operational tasks and reports
- Email/OTP notification integration points (provider credentials are not included)

## Contribution

This was a collaborative project. My contribution focused on appointment-management functionality, alongside database integration, testing and debugging activities. The wider codebase is included for project context; this should not be interpreted as sole authorship of every component.

## Repository structure

```text
DesktopApp/   C# Windows Forms staff application and supporting resources
WebPortal/    ASP.NET Web Forms portal, SQL migrations and project documentation
```

## Getting started

1. Use **Visual Studio 2022** on Windows with the .NET Framework 4.7.2 developer/targeting pack installed.
2. Open `DesktopApp/ISTN3AS Front-End Implementation.sln` for the Windows Forms application, or `WebPortal/clinic-management-web.sln` for the web portal.
3. Restore the NuGet dependencies referenced by each project (`packages.config` for the web project).
4. Configure a SQL Server database that you are authorised to use. Update the local `App.config` and `Web.config` connection strings for your environment; do not commit credentials.
5. Review the SQL migration documentation and apply only migrations appropriate to the database version. The web portal migrations assume a compatible existing clinic schema; this repository does not include a production database backup or live patient data.
6. Configure email/SMS providers only through local or deployment secret storage. Provider delivery is disabled in the committed development configuration.

> The desktop and web projects share a database model. Use a compatible schema and follow migration guidance before running either application. Never point test scripts at a live clinic database.

## Security and data handling

- Connection strings, API keys, machine keys and provider credentials are not included.
- Real patient records, database backups, runtime logs, Visual Studio user state and build output are excluded.
- Use synthetic data for local development and testing.
- Keep local configuration and secrets outside source control.

## Notes

This repository is a source-code portfolio snapshot of a collaborative academic project. Deployment, provider delivery and institutional database access require environment-specific configuration and are not represented as turnkey public services.
