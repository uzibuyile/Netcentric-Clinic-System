# Reservoir Hills Clinic website

ASP.NET Web Forms, C# and .NET Framework 4.7.2. The operational Windows Forms application and website use the same singular SQL Server identities and clinic records while keeping independent backends.

## Run

Open clinic-management-web.sln in Visual Studio 2022. Build the website, tests and notification worker. Set the approved SQL connection in local configuration and apply the additive migrations with Database/Apply-WebsiteMigrations.ps1.

The script requires the existing singular clinic schema. It never creates a competing patient directory or resets clinic records. Archived schema.sql and seed.sql are execution-disabled and retained solely for historical reference and synthetic schema extraction.

## Website workflows

- Shared /sign-in for patients and all four staff roles.
- New patient registration and email verification; existing patient activation preserves identity.
- Compatible existing staff credentials; secure supplemental website activation where necessary.
- Verified-email recovery, keyed SQL OTPs, verified contact updates and own password changes.
- Patient-owned booking, history, reschedule/cancel and email preferences.
- Receptionist minimal patient lookup and schedule read access.
- Assigned-doctor schedule, consultation and prescription read access.
- Hospital Administrator operational reports, staff overview and task progress.
- System Administrator account, lockout, security and notification metadata.
- Shared appointment overlap protection, audit events and transactional notification outbox.

Staff patient registration, staff account mutations, task mutations, clinical authoring and prescribing are desktop-only. These website mutations are rejected on the server.

## Verification

Build the solution, run Tests/Prepare-TestEnvironment.ps1 and then Tests/artifacts/Clinic.Tests.exe.

The preparation script creates a uniquely named synthetic-only LocalDB database and test site. The .NET test runner refuses to run against a normal clinic database. See Tests/README.md for IIS/HTTP tests and cleanup, and docs/testing/TEST_RESULTS.md for executed evidence.

## Documentation

Start with docs/DEVELOPMENT_GAP_ANALYSIS.md, docs/WEBSITE_ARCHITECTURE.md, docs/ROLE_PERMISSION_MATRIX.md and docs/DEPLOYMENT_GUIDE.md.

Production provider delivery, Windows Forms UI acceptance and approved staging deployment require their actual configurations and institutional access. Local test evidence is recorded without treating those external checks as passed.
