# MPFT Clinic Space

A small internal web application that lets staff request clinical space, and lets administrators accept or reject those requests.

Built as the practical exercise for the Band 6 Applications Developer role at Midlands Partnership University NHS Foundation Trust.

> **Status:** work in progress. Stage 1 (data model, seed data, location API) and stage 2 (sign-in, request API, validation, email, automated tests) are complete. Sections marked _To be completed_ will be filled in as later stages are delivered.

---

## Technology

| Layer | Choice | Why |
|---|---|---|
| API | ASP.NET Core Web API (.NET 10, C#) | Matches the Trust's core stack; .NET 10 is the current LTS release |
| Data access | Entity Framework Core 10 | Code-first migrations keep the schema in source control |
| Database | SQL Server (LocalDB for development) | Matches the Trust's stack; LocalDB needs no separate server install |
| Front end | React + TypeScript | _To be completed_ |
| Tests | xUnit with in-memory SQLite | Fast, needs no installed database, but still a real relational engine (constraints and bulk updates behave as they would on SQL Server) |

---

## Running the application locally

### Prerequisites
- Visual Studio 2026 (ASP.NET and web development workload), or the .NET 10 SDK (`dotnet --list-sdks`)
- SQL Server Express LocalDB (`sqllocaldb info` should list `MSSQLLocalDB`)
- EF Core CLI: `dotnet tool install --global dotnet-ef`
- Node.js LTS (for the front end) — _to be completed_

### API
```powershell
cd backend\ClinicSpace.Api
dotnet restore
dotnet ef database update
dotnet run
```
The API runs at `http://localhost:5080`. `ClinicSpace.Api.http` contains ready-made requests that can be sent from Visual Studio or VS Code.

In Visual Studio, open `ClinicSpace.slnx` from the top folder to load both the API and the test project.

### Front end
_To be completed._

---

## Database setup, migrations and seed data

- The schema is defined in code (`Domain/Entities.cs`, `Data/AppDbContext.cs`) and created through EF Core migrations in `Migrations/`.
- In the Development environment, the API applies any pending migrations and seeds data automatically on start-up.
- Seed data comes from the spreadsheet supplied with the exercise, converted to `Data/seed-data.json`:
  - 11 regions, 22 sites, 44 buildings
  - 14 users (4 Admin, 10 Requester)
- Seeding only adds missing records, so restarting the app is safe.
- Passwords in the spreadsheet are plain text. They are hashed (ASP.NET Core Identity `PasswordHasher`, PBKDF2 with salt) before being saved; plain passwords are never stored.

To reset the database:
```powershell
dotnet ef database drop
dotnet ef database update
```

### Test accounts

| Role | Email | Password |
|---|---|---|
| Admin | pat.jones@example.nhs.uk | AdminPass!23 |
| Requester | riley.green@example.nhs.uk | Password123! |

All 14 accounts from the spreadsheet are available.

---

## Running the automated tests

From the top folder (`clinic-space`):
```powershell
dotnet test
```
Or in Visual Studio: **Test → Run All Tests** (Test Explorer).

The tests cover:
- **Validation:** required fields, invalid email and cost code, start in the past, end before start, Yes/No choices, terms not accepted.
- **Business rules:** a new request is saved as Submitted for the signed-in user; unknown buildings are rejected; requesters only see their own requests; admins see all; status filter.
- **Decisions:** accepting records the admin and sends an email; rejecting needs a reason; a request cannot be decided twice; a missing request returns not found; an email failure does not undo the decision.

Each test uses a fresh in-memory SQLite database and a fixed clock, so results do not depend on the date or on other tests.

---

## Email notifications

When an admin accepts or rejects a request, the requester is sent an email with the outcome, location, dates and any admin comments.

How it is sent depends on `Email:Mode` in `appsettings.json`:

| Mode | What happens | Use |
|---|---|---|
| `File` (default) | Each email is saved as an `.eml` file in `backend/ClinicSpace.Api/sent-emails/`, and the file path is written to the console log | Development: no mail server needed |
| `Smtp` | Sent through the SMTP server in `Email:Smtp` | A local test server such as smtp4dev, or the Trust's mail relay in a live setting |

**To see it working:** accept or reject a request, then open the newest file in `sent-emails` (double-click opens it in Outlook or Mail, or open it in Notepad). The console also shows a line such as `Email to riley.green@example.nhs.uk ('Clinical space request #1 accepted') saved to ...`.

The decision is saved before the email is sent. If the email fails, the error is logged and the decision still stands, because the status in My Requests is the record of truth. In a live service a retry queue would be added.

---

## Assumptions, design decisions and trade-offs

### Assumptions
- **Sign-in uses email address.** The supplied user data has no separate username, and email is unique per user.
- **Only Requesters create requests**, and only Admins accept or reject them.
- **Times are UK local time.** All sites are in England, so requested start and end times are stored as entered (UK wall-clock time). Audit timestamps are stored in UTC.
- **A request must start in the future** and end after it starts. No maximum length is enforced.
- **Cost code format:** letters, numbers and hyphens, up to 20 characters, saved in upper case. The Trust's real format is not given, so this is a sensible placeholder.
- **A rejection must include a reason**, so the requester knows why. Comments are optional when accepting.
- **Decisions are final.** An accepted or rejected request cannot be changed or decided again.
- **Budget holder email is not restricted to nhs.uk**, as budget holders may use other approved domains.

### Application structure
- **Endpoints** (`Endpoints/`) are a thin HTTP layer: they identify the user, call a service and map the result to an HTTP status code.
- **Services** (`Services/RequestService.cs`) hold the business rules and know nothing about HTTP, so they can be unit tested directly.
- **Validation** (`Validation/RequestValidator.cs`) is in one place. Error keys match the JSON field names so the front end can show each message beside its field.
- **DTOs** (`Contracts/`) are separate from database entities, so internal fields such as the password hash are never returned.
- **Email** (`Email/`) sits behind an `IEmailSender` interface, so the file and SMTP senders can be swapped by configuration, and a fake sender is used in tests.

### API endpoints

| Method | Route | Who | Purpose |
|---|---|---|---|
| POST | `/api/auth/login` | Anyone | Sign in |
| POST | `/api/auth/logout` | Signed in | Sign out |
| GET | `/api/auth/me` | Signed in | Current user's name, email and role |
| GET | `/api/locations/regions` | Signed in | Regions |
| GET | `/api/locations/regions/{id}/sites` | Signed in | Sites in a region |
| GET | `/api/locations/sites/{id}/buildings` | Signed in | Buildings on a site |
| POST | `/api/requests` | Requester | Create a request |
| GET | `/api/requests/mine` | Requester | My Requests |
| GET | `/api/requests/{id}` | Owner or Admin | Request details |
| GET | `/api/admin/requests?status=` | Admin | All requests, optional status filter |
| POST | `/api/admin/requests/{id}/decision` | Admin | Accept or reject |

Errors use the standard Problem Details JSON format: 400 for validation errors (with a message per field), 401 not signed in, 403 wrong role, 404 not found, 409 already decided, 429 too many sign-in attempts.

### Data model
- **A request stores only the building.** Site and region are reached through the building, so a request can never hold a building that belongs to a different site or region.
- **Status is an enum stored as text** (`Submitted`, `Accepted`, `Rejected`), so values are readable when querying the database directly.
- **Rules are enforced in the database as well as the application:** unique email, unique site name within a region, unique building name within a site, and a check constraint that the end date/time is after the start.
- **No cascade deletes** from users or buildings to requests, so request history is preserved.
- **Audit fields:** created and updated timestamps, plus who made the decision and when.

### Trade-offs
- **Cookie sign-in rather than JWT tokens.** The React app and API share one origin, so an HttpOnly cookie is simpler and keeps the session out of reach of JavaScript. JWTs would suit a mobile app or several separate APIs better.
- **Simple username/password instead of Microsoft Entra ID**, as the exercise asks. In a live service, sign-in would move to Entra ID and roles would come from Entra groups.
- **No double-booking check.** Requests are reviewed by an admin, who decides whether the space is available. Checking for overlapping accepted bookings would be a natural next step.
- **Minimal API endpoints rather than MVC controllers.** Less boilerplate for a small API; controllers would be reasonable for a larger one.

---

## Security

- **Passwords** are stored only as salted PBKDF2 hashes. A failed sign-in gives the same message whether the email or the password was wrong, so it does not reveal which accounts exist.
- **Secure by default:** a fallback policy means every endpoint needs a signed-in user unless explicitly marked otherwise. Admin and Requester policies protect role-specific endpoints.
- **Ownership checks:** a requester asking for someone else's request gets 404, not 403, so the API does not confirm the request exists.
- **Session cookie** is HttpOnly (not readable by JavaScript), SameSite=Strict (not sent on cross-site requests, which protects against CSRF) and expires after 8 hours of inactivity. In production it would be marked Secure (HTTPS only).
- **Sign-in rate limit:** 10 attempts per minute per IP address, to slow down password guessing.
- **Concurrency:** accepting or rejecting is a single conditional database update that only succeeds while the request is still Submitted, so two admins cannot both decide the same request.
- **Input handling:** all input is validated on the server; Entity Framework uses parameterised SQL, preventing SQL injection; field lengths are limited in both validation and the database.
- **Logging:** sign-ins, failed sign-ins, submissions and decisions are logged with user and request ids, but never passwords or request contents.

### Dependency vulnerability remediation
During development, NuGet audit flagged warning **NU1903**: a high-severity vulnerability ([GHSA-846f-f764-76mx](https://github.com/advisories/GHSA-846f-f764-76mx)) in `System.Security.Cryptography.Pkcs` 9.0.4.

- **Cause:** the application does not use this package directly. It is a transitive dependency brought in by the EF Core design-time tooling.
- **Risk:** a denial-of-service flaw (excessive CPU use when checking signatures on crafted input).
- **Fix:** added a direct package reference to the patched version, `10.0.13`, which overrides the vulnerable transitive version.
- **Verification:** rebuilt the project and confirmed the warning no longer appears.

In a live service, this kind of check would run automatically in the CI/CD pipeline (for example, `dotnet list package --vulnerable`), so new advisories are caught before release.

---

## Use of AI-assisted development tools
_To be completed._ (Summary of where AI assisted and how its output was reviewed, tested and adapted.)

---

## Screenshots
_To be completed._ (Login, creating a request, My Requests, admin review and accept/reject, email notification.)
