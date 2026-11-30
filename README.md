# MPFT Clinic Space

A small internal web application that lets staff request clinical space, and lets administrators accept or reject those requests.

Built as the practical exercise for the Band 6 Applications Developer role at Midlands Partnership University NHS Foundation Trust.

## Quick start

1. Start the API: open `ClinicSpace.slnx` in Visual Studio 2026 and press F5 (or `cd backend\ClinicSpace.Api` then `dotnet run`). The database is created and seeded automatically.
2. Start the front end: `cd frontend`, `npm install`, `npm run dev`.
3. Open http://localhost:5173 and sign in as `riley.green@example.nhs.uk` / `Password123!` (requester) or `pat.jones@example.nhs.uk` / `AdminPass!23` (admin). Sections marked _To be completed_ will be filled in as later stages are delivered.

---

## Technology

| Layer | Choice | Why |
|---|---|---|
| API | ASP.NET Core Web API (.NET 10, C#) | Matches the Trust's core stack; .NET 10 is the current LTS release |
| Data access | Entity Framework Core 10 | Code-first migrations keep the schema in source control |
| Database | SQL Server (LocalDB for development) | Matches the Trust's stack; LocalDB needs no separate server install |
| Front end | React 19 + TypeScript, built with Vite | Matches the Trust's stack; TypeScript catches mistakes in API data shapes at build time |
| Styling | Tailwind CSS | Matches the Trust's stack; NHS blue used for familiarity |
| Routing | React Router | Separate pages and links for each screen, with role-based guards |
| Tests | xUnit with in-memory SQLite | Fast, needs no installed database, but still a real relational engine (constraints and bulk updates behave as they would on SQL Server) |

---

## Running the application locally

### Prerequisites
- Visual Studio 2026 (ASP.NET and web development workload), or the .NET 10 SDK (`dotnet --list-sdks`)
- SQL Server Express LocalDB (`sqllocaldb info` should list `MSSQLLocalDB`)
- EF Core CLI: `dotnet tool install --global dotnet-ef`
- Node.js LTS (`node --version`) for the front end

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
With the API running, open a second terminal:
```powershell
cd frontend
npm install
npm run dev
```
Then open **http://localhost:5173** and sign in with one of the test accounts below.

In development, Vite forwards every `/api` call to the API on port 5080 (see `frontend/vite.config.ts`). The browser sees a single address, so the sign-in cookie works without any CORS set-up.

To check the TypeScript and build a production version: `npm run build`.

> On Windows, if `npm` reports that running scripts is disabled, run
> `Set-ExecutionPolicy -Scope CurrentUser -ExecutionPolicy RemoteSigned` once, or use `npm.cmd` instead of `npm`.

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

### Front end
- **Pages:** Sign in · My requests · New request · Request details · All requests (admin). The request details page shows the Accept/Reject panel to admins while a request is Submitted.
- **Role-based navigation and route guards:** each role sees only its own menu items, and pages for the other role redirect away. This is for usability only; the API enforces the same rules.
- **Session:** the sign-in cookie cannot be read by JavaScript, so on load the app asks `/api/auth/me` who is signed in. If any call returns 401 (for example, the session expired), the app returns to the sign-in page.
- **Dependent dropdowns:** choosing a region loads its sites; choosing a site loads its buildings. Changing an earlier choice clears the later ones, so an invalid combination cannot be submitted.
- **Validation in two places:** the form checks the same rules as the API for instant feedback, but the API's answer is final. Errors from the API are shown beside the matching field.
- **Admin list:** filter by status (defaults to *Awaiting decision*, the admin's main job), held in the URL so it survives a refresh; plus a quick search by requester, location or reference. Column headings sort the list (click again to reverse); sorting by Status puts requests awaiting a decision first. The sort order is announced to screen readers with `aria-sort`, and keyboard focus stays on the heading after sorting.
- **Two admins at once:** if another admin has already decided a request, the app shows the message from the API and reloads the latest version.
- **Dates:** requested times are UK local times; audit timestamps from the API are UTC and are converted to the user's local time for display.
- **Code structure:** `api/` (typed API client and error handling), `auth/` (signed-in user and route guards), `components/` (shared layout, table and form pieces), `pages/` (one file per screen).

### Accessibility
Built with the NHS service manual and WCAG 2.2 AA in mind:
- every input has a visible label; hints and errors are linked with `aria-describedby`, and invalid fields are marked with `aria-invalid`
- on a failed submit, an error summary at the top receives focus and links to each field
- Yes/No choices are grouped radio buttons with a legend, with neither pre-selected
- status is shown as text as well as colour
- a "Skip to main content" link and a clear, high-contrast focus outline for keyboard users
- semantic HTML: headings, a table with column headers, a labelled navigation landmark

**Checked with Lighthouse** (Microsoft Edge DevTools): accessibility score **100/100** on My Requests and the New request form. Performance was measured against the development server, which is deliberately unoptimised; a production build (`npm run build`) is minified and bundled. Automated tools find only some accessibility issues, so a live service would also need manual testing with a screen reader and keyboard-only use.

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
- **React state and `fetch` rather than extra libraries** (such as React Query or a form library). Fewer dependencies for a small app; a larger app would benefit from them.
- **No front-end automated tests.** The business rules are tested in the API, where they are enforced. Component tests (Vitest and React Testing Library) would be the next addition.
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

I used **Claude** (Anthropic) as an AI assistant during this exercise, working in a human-in-the-loop way: AI proposed, I reviewed, ran, tested and decided.

**Where it helped**
- Discussing the technology choice and overall design before starting.
- Drafting the initial code for the data model, API, automated tests and React screens, which I then built and ran in stages.
- Drafting this README, which I reviewed and edited to reflect my own decisions.
- Troubleshooting environment set-up (Visual Studio, Git, Node.js and PowerShell settings).

**How I checked and adapted the output**
- Built and ran each stage locally before moving on, rather than accepting code in one large piece.
- Ran the 25 automated tests, and manually tested every user journey for both roles, including error cases (empty form, invalid values, wrong password, rejecting without a reason).
- Found and fixed issues through testing: a malformed request returned 500 instead of 400 (traced through the log using the trace ID), and a request in the `.http` test file was malformed.
- Acted on a NuGet security warning by pinning a patched package version.
- Reviewed each file so I can explain the code, and confirmed design decisions and assumptions (for example, requiring a reason when rejecting) before keeping them.

**Information governance:** only the dummy data supplied with the exercise was shared with the AI tool. No real patient, staff or Trust data was used.

---

## Screenshots

### Sign in
![Sign-in page](docs/screenshots/01-login.jpeg)

### Creating a request
Validation when the form is submitted incomplete: an error summary links to each field, and keyboard focus moves to it.

![Form validation errors](docs/screenshots/02-error-form.jpeg)

A completed request form, with Region → Site → Building selections.

![Completed request form](docs/screenshots/03-new-request.jpeg)

### My Requests and request statuses
After submitting, the request appears in My Requests with a confirmation message.

![My Requests showing Submitted, Accepted and Rejected](docs/screenshots/04-my-requests.jpeg)

The requester can see the decision and the administrator's reason.

![Rejected request seen by the requester](docs/screenshots/05-request-detail.jpeg)

### Administrator view, accept and reject
![All requests with status filter and search](docs/screenshots/06-admin-list.jpeg)

![Admin reviewing a submitted request](docs/screenshots/07-admin-review.jpeg)

![Request accepted, decision recorded and email sent](docs/screenshots/07b-admin-accepted.jpeg)

### Email notification (development file output)
![Generated acceptance email](docs/screenshots/08-email.png)

### Automated tests
![25 tests passing](docs/screenshots/09-tests.png)

### Accessibility check (Lighthouse)
![Lighthouse accessibility 100 on the New request form](docs/screenshots/10-lighthouse-new-request.png)

![Lighthouse accessibility 100 on My Requests](docs/screenshots/10-lighthouse-my-requests.png)

### API start-up (database created and seeded automatically)
![API console showing seed complete](docs/screenshots/11-api-running.png)
