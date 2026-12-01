# Aradhya Motor – second-hand auto & three-wheeler website

React (Vite) + ASP.NET Core 10 Web API + PostgreSQL (managed with pgAdmin 4).

```
aradhyaMoter/
├─ backend/
│  ├─ AradhyaMotor.Api/          ASP.NET Core Web API (EF Core + Npgsql)
│  │  ├─ Controllers/            Public + Admin REST endpoints
│  │  ├─ Data/                   DbContext, seeder, EF migrations
│  │  ├─ Domain/                 Entities & enums
│  │  ├─ Dtos/                   Request/response DTOs with validation
│  │  ├─ Infrastructure/         Error handling, health check, claims helpers
│  │  ├─ Services/               Vehicle, image storage, enquiry, settings, auth, activity log
│  │  └─ uploads/                Uploaded vehicle photos (created at runtime)
│  └─ AradhyaMotor.Tests/        Integration tests (real API + real PostgreSQL)
├─ frontend/                     React app (public site + /admin dashboard)
└─ database/                     SQL scripts for pgAdmin 4
```

## 1. Prerequisites
* .NET SDK 10, Node.js 20+, PostgreSQL 14+ and pgAdmin 4.

## 2. Configuration (no secrets in source files)
`appsettings.json` contains a placeholder password only. Real values go into **user-secrets** (development) or **environment variables** (production):

```powershell
cd backend/AradhyaMotor.Api
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=LionMoter;Username=postgres;Password=<db password>"
dotnet user-secrets set "SeedAdmin:UserName" "chirag"
dotnet user-secrets set "SeedAdmin:Email"    "owner@example.com"
dotnet user-secrets set "SeedAdmin:Password" "<strong password, 10+ chars>"
```
Environment-variable form: `ConnectionStrings__Default`, `SeedAdmin__Password`, etc.

`SeedAdmin:*` is used only when **no admin exists yet**. You can also create/reset an admin any time:
```powershell
dotnet run -- create-admin <username> <email> <password>
```

## 3. Database
**Automatic (recommended):** the API applies EF Core migrations on start-up and creates the `LionMoter` database if missing, then seeds business settings and the first admin.

**Manual in pgAdmin 4:**
1. Query Tool on `postgres` → run `database/01_create_database.sql`.
2. Query Tool on `LionMoter` → run `database/02_schema.sql` (generated from the EF migrations; idempotent).
3. Run `database/03_seed.sql`, then create the admin with `dotnet run -- create-admin …`.

Tables: `AdminUsers`, `VehicleListings`, `VehicleImages`, `Enquiries`, `BusinessSettings`, `ListingStatusHistory`, `ActivityLogs`. Prices are `numeric(12,2)`, with check constraints (price/km ≥ 0, year ranges) and indexes on status, type, price, year, created date and all foreign keys.

After model changes: `dotnet ef migrations add <Name> -o Data/Migrations` and regenerate the script with
`dotnet ef migrations script --idempotent -o ../../database/02_schema.sql`.

## 4. Run in development
```powershell
# Terminal 1 – API on http://localhost:5208
cd backend/AradhyaMotor.Api
dotnet run --launch-profile http

# Terminal 2 – React on http://localhost:5173 (proxies /api and /uploads to the API)
cd frontend
npm install
npm run dev
```
* Website: http://localhost:5173  ·  Admin: http://localhost:5173/admin
* Development seeds 5 demo listings (`Seed:DemoData` in `appsettings.Development.json`) – set it to `false` or delete them from the admin UI.

## 5. Tests
```powershell
dotnet test backend/AradhyaMotor.Tests
```
Uses a separate database `LionMoter_Test` (dropped and recreated each run; override with `AM_TEST_CONNECTION`). Covers: admin endpoints reject anonymous calls, login/logout & cookie flags, CSRF header, draft → publish → sold → reactivate → archive → restore → soft delete (sold items disappear publicly, dashboard counts update, history recorded), reserved visibility setting, search/filter/sort/pagination, validation errors, image upload sniffing/cover/reorder/delete, enquiry validation + honeypot, public settings, health.

### Manual test checklist
- [ ] Browse `/vehicles` without login; filters, sort and pagination work on a phone.
- [ ] Detail page: gallery, thumbnails, full-screen zoom, Call and WhatsApp (message contains title + ref).
- [ ] Admin: add vehicle with several photos, choose cover, reorder, Save as draft / Publish.
- [ ] Mark as sold → vehicle disappears from the public list; dashboard "Sold" increases.
- [ ] Reactivate, archive, restore, delete – each asks for confirmation.
- [ ] Settings: change phone/hours/home text → visible on the website immediately.
- [ ] Change password → other devices are signed out.
- [ ] Calling `/api/admin/vehicles` without signing in returns 401.

## 6. Security summary
* HttpOnly, SameSite=Strict, Secure (production) auth cookie; PBKDF2-hashed passwords (ASP.NET Core Identity `PasswordHasher`); sessions invalidated on password change.
* Every `/api/admin/*` endpoint has `[Authorize(Roles = "Admin")]` on the server; React route guards are only for UX.
* Unsafe admin requests must carry `X-Requested-With` (CSRF defence in depth).
* Rate limits: login 5/min/IP, enquiries 5 per 10 min/IP; honeypot field on the enquiry form.
* Uploads: extension allow-list + magic-byte sniffing (JPG/PNG/WEBP), 5 MB/file, 20 photos/listing, server-generated file names; photos are resized in the browser before upload.
* All errors are RFC 7807 ProblemDetails; unexpected exceptions are logged, never leaked.
* Internal notes and audit fields are never returned by public endpoints.

## 7. Production deployment
1. `cd frontend && npm run build` – outputs to `backend/AradhyaMotor.Api/wwwroot`, so the API serves the website (one site, one origin).
2. `cd backend/AradhyaMotor.Api && dotnet publish -c Release -o ./publish`
3. Host on IIS / Linux + Nginx (reverse proxy, HTTPS via Let's Encrypt). Set environment variables:
   `ASPNETCORE_ENVIRONMENT=Production`, `ConnectionStrings__Default=…`, `Site__PublicBaseUrl=https://your-domain`, `DataProtection__KeysPath=<persistent folder>`, `Storage__UploadsPath=<persistent folder>`.
4. Use a dedicated PostgreSQL user with rights only on `LionMoter` (not `postgres`).
5. Monitor `GET /health` (checks database connectivity).

## 8. Backup & restore
Back up **both** the database and the `uploads` folder.

pgAdmin: right-click `LionMoter` → **Backup…** → Format *Custom* → save `LionMoter_YYYYMMDD.backup`.
Restore: create an empty database → right-click → **Restore…** → choose the file.

Command line:
```powershell
pg_dump -h localhost -U postgres -F c -f LionMoter_20261201.backup LionMoter
# restore into an empty database:
createdb -h localhost -U postgres LionMoter
pg_restore -h localhost -U postgres -d LionMoter --clean --if-exists LionMoter_20261201.backup
```
Copy `backend/AradhyaMotor.Api/uploads` (or your `Storage:UploadsPath`) alongside each backup. Schedule a daily backup (Windows Task Scheduler / cron) and keep copies off the server.
