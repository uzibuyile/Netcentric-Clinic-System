# Netcentric Clinic System

A collaborative clinic-management software project containing a Windows desktop application and an ASP.NET Web Forms portal, backed by Microsoft SQL Server. The repository is organised into two independently maintained application areas.

## Applications

- **DesktopApp** — C# Windows Forms application for clinic staff workflows.
- **WebPortal** — ASP.NET Web Forms application for public-facing and authenticated clinic portal workflows.

## Technology

- C# and .NET Framework
- Windows Forms and ASP.NET Web Forms
- Microsoft SQL Server and T-SQL
- Visual Studio

## Project contribution

This was a collaborative academic project. My contribution focused on appointment-management functionality, database integration and supporting testing/debugging activities. The repository contains the wider team project for context; it should not be interpreted as sole authorship of every component.

## Getting started

1. Open the relevant `.sln` file in Visual Studio on Windows.
2. Restore the NuGet packages required by the project.
3. Create a local SQL Server database using the reviewed schema and migration scripts in `WebPortal/Database`. Do not use production or personal data.
4. Configure a local connection string in your development environment. The checked-in configuration uses a safe placeholder and will not connect until configured.
5. Configure email/SMS integrations only with credentials stored outside source control (for example, environment variables or a local secrets store).

## Security and data handling

Credentials, local database backups, runtime logs, generated build output, and test artefacts are intentionally excluded. Database seed/test-data scripts are also excluded from this initial source snapshot. Never commit real patient information or live credentials. If any credential previously present in local project files has been used, rotate it before deployment.

## Notes

The two applications may have different setup requirements and database migration histories. Review the relevant project configuration and migration scripts before running either application. This repository snapshot has been filtered for source-control safety; it has not yet been independently built or tested from a clean clone.
