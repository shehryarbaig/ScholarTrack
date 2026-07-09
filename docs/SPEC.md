# ScholarTrack API — Technical Spec

**Status:** living document — update this alongside every layer, before implementation starts on the next one.
**Origin:** derived from the ".NET Enterprise Architecture Assignment: ScholarTrack API" brief.
**Working model:** spec first → implement against spec → human review against spec → spec updated to match reality. Every layer below is only marked "Done" after it was reviewed and, where it has a runtime surface, exercised against a running instance (not just compiled).

---

## 1. Scope

An ASP.NET Core Web API for schools to track daily student attendance, built to demonstrate N-Tier architecture, DI, a Service layer for business rules, a Repository layer for data access, and enterprise cross-cutting concerns (security, validation, global error handling, compression, multi-tenancy).

## 2. Tech Stack

| Concern | Choice | Why |
|---|---|---|
| Runtime | .NET 10.0 | Latest SDK installed (10.0.301); assignment allows .NET 8+ |
| Database | Microsoft SQL Server 2022 Developer Edition (Code-First, EF Core), local instance | Switched from SQLite at the team lead's explicit request — SQLite's single-writer model isn't suitable once real concurrent users (the client) are on the system. Windows Authentication used locally (`Trusted_Connection=True`) rather than Mixed Mode/SQL auth, since neither SQL Server, EF Core, nor this codebase cares which auth mode is used — it's purely a connection-string concern, decided per-environment. Production auth mode depends on the client's actual server topology, not yet known. |
| Project layout | 5 separate class libraries, not folders-in-one-project | Compile-time enforced layer boundaries (Api can't accidentally take a dependency shortcut around Application) |
| Solution format | `ScholarTrack.slnx` | Default for this SDK version; functionally equivalent to `.sln` |
| Entity IDs | `Guid` | Avoids sequential-ID enumeration; better fit once multi-tenancy is added |

## 3. Project & Dependency Graph

```
ScholarTrack.Domain            — entities, enums, custom exceptions. No package/project references.
   ^
ScholarTrack.Application       — DTOs, repository interfaces, service interfaces + implementations.
   ^                             References Domain only.
ScholarTrack.Infrastructure    — DbContext, EF config, migrations, repository implementations.
   ^                             References Domain + Application (implements Application's interfaces).
ScholarTrack.Api               — Controllers, Program.cs (composition root), appsettings.
                                  References Application + Infrastructure.
ScholarTrack.Tests             — xUnit + Moq, tests the Application layer in isolation.
                                  References Domain + Application.
```

Rule: dependencies only point inward, toward Domain. Domain and Application must never reference EF Core, ASP.NET Core, or any other Infrastructure/Api concern.

## 4. Domain Model

### Student
| Property | Type | Rule |
|---|---|---|
| Id | Guid | PK, server-generated |
| FirstName | string | required, max 50 |
| LastName | string | required, max 50 |
| RollNumber | string | required, unique (DB unique index), format `STU-{Year}-{4 digits}` (FluentValidation, pending) |
| GradeLevel | string | required, max 50, must be from a predefined list (FluentValidation, pending) |

### AttendanceRecord
| Property | Type | Rule |
|---|---|---|
| Id | Guid | PK, server-generated |
| StudentId | Guid | FK → Student, cascade delete |
| Date | DateOnly | cannot be in the future (FluentValidation, pending) |
| Status | AttendanceStatus enum | Present / Absent / Late / Excused |
| Remarks | string? | nullable, max 500 |

Unique DB index on `(StudentId, Date)` — defense-in-depth against the duplicate-attendance rule, closes the race-condition gap a service-level check alone can't.

## 5. Layer Responsibilities (the contract)

- **Repositories** (`Infrastructure`): CRUD only, via EF Core. No business rules, no HTTP awareness. Read-only queries use `AsNoTracking()`.
- **Services** (`Application`): all business rules live here. On rule violation, throw a `DomainException` subtype — never return an HTTP status or touch `HttpContext`.
- **Controllers** (`Api`): thin. Call a service, map its result or its exception to an HTTP response. No business logic.
- **Custom exceptions** (`Domain`): `DomainException` (abstract base) → `DuplicateAttendanceException`, `DuplicateRollNumberException`, `RecordNotFoundException`.
- Every method from Controller down to Repository is `async` and accepts a `CancellationToken`, threaded all the way to the EF Core call.

## 6. API Contract

All routes are versioned via URL segment (`Asp.Versioning.Mvc`, package added post-assignment at the team lead's request) — current version is `v1`, e.g. `/api/v1/students`. Every controller carries `[ApiVersion("1.0")]`; adding a `v2` action means adding `[ApiVersion("2.0")]` to a new/updated action without touching v1's behavior. Successful responses include an `api-supported-versions: 1.0` header. Known nuance: requesting a genuinely unsupported version (e.g. `/api/v2/students`, not declared on any controller) currently returns a plain `404`, not a more descriptive `400 Unsupported API version` — functionally correct but a less informative error than ideal; not yet root-caused.

| Method | Route | Auth (planned) | Success | Failure |
|---|---|---|---|---|
| POST | `/api/v1/students` | Admin only | 201 + `StudentResponse` | 409 `DuplicateRollNumberException`, 401 no/invalid token, 403 wrong role |
| GET | `/api/v1/students` | Admin only | 200 + `StudentResponse[]` | 401, 403 |
| POST | `/api/v1/attendance/mark` | Admin, Teacher | 201 + `AttendanceRecordResponse` | 404 student not found, 409 duplicate, 401, 403 |
| PUT | `/api/v1/attendance/{id}` | Admin, Teacher | 200 + `AttendanceRecordResponse` | 404 record not found, 401, 403 |
| GET | `/api/v1/attendance/student/{studentId}?startDate=&endDate=` | Admin, Teacher | 200 + `AttendanceRecordResponse[]` | 404 student not found, 401, 403 |
| GET | `/api/v1/attendance/daily-summary?date=` | Admin, Teacher | 200 + `DailyAttendanceSummaryResponse` | 401, 403 |
| POST | `/api/v1/attendance/notify-absentees?date=` | Admin, Teacher | 200 + `NotifyAbsenteesResponse` | 401, 403 |
| POST | `/api/v1/auth/login` | none (`[AllowAnonymous]`) | 200 + `LoginResponse` (JWT) | 401 `InvalidCredentialsException` |

All routes except `/api/v1/auth/login` require a valid Bearer token by default, via a global `FallbackPolicy` (`RequireAuthenticatedUser()`) — new controllers are protected automatically unless explicitly marked `[AllowAnonymous]`. `StudentsController` carries `[Authorize(Roles = "Admin")]`; `AttendanceController` carries `[Authorize(Roles = "Admin,Teacher")]`. Note this fallback policy applies even to requests with no matched endpoint at all (e.g. hitting a route/version that doesn't exist) — an unauthenticated request to a nonexistent route returns `401`, not `404`; only once a valid token is presented does routing get to report a genuine `404` for a route that truly doesn't exist.

### DTOs (records, in `Application/DTOs`)
- `CreateStudentRequest(FirstName, LastName, RollNumber, GradeLevel)` → `StudentResponse(Id, FirstName, LastName, RollNumber, GradeLevel)`
- `MarkAttendanceRequest(StudentId, Date, Status, Remarks)` / `UpdateAttendanceRequest(Status, Remarks)` → `AttendanceRecordResponse(Id, StudentId, Date, Status, Remarks)`
- `DailyAttendanceSummaryResponse(Date, TotalPresent, TotalAbsent, TotalLate, TotalExcused)`
- `NotifyAbsenteesResponse(Date, TotalAbsent, NotifiedSuccessfully, Failed, Results: GuardianNotificationResult[])` — `GuardianNotificationResult(StudentId, StudentName, Success, ErrorMessage)`
- `LoginRequest(Username, Password)` → `LoginResponse(Token, ExpiresAtUtc, Username, Role)`

## 7. Business Rules (acceptance criteria)

1. Registering a student with an already-used `RollNumber` → `DuplicateRollNumberException` → HTTP 409. **Verified** against a running instance.
2. Marking attendance for a `StudentId` that doesn't exist → `RecordNotFoundException` → HTTP 404. **Verified.**
3. Marking attendance twice for the same student + date → `DuplicateAttendanceException` → HTTP 409. **Verified.**
4. Updating a non-existent `AttendanceRecord` id → `RecordNotFoundException` → HTTP 404. **Verified.**
4a. Exception-to-status-code mapping (rules 1–4) is now owned entirely by `GlobalExceptionHandler` (`Api/Middleware/GlobalExceptionHandler.cs`), registered via `AddExceptionHandler<T>()` + `app.UseExceptionHandler()`. Controllers no longer contain `try`/`catch` — they call the service and return its result, nothing else. Any exception not explicitly mapped (i.e. not one of our 3 domain exceptions) returns a generic 500 `ProblemDetails` with no exception details leaked to the client; the real exception (type, message, stack trace) is still logged server-side via `ILogger`. **Verified**: triggered a real unhandled `SqliteException` (broken connection string) and confirmed the client received only a generic message while the full exception appeared in the server log.
5. Updating an existing record changes `Status`/`Remarks` only. **Verified.**
6. Daily summary counts must match the actual per-status record counts for that date. **Verified.**
7. `RollNumber` must match `^STU-\d{4}-\d{4}$`; `GradeLevel` must be one of `GradeLevels.Allowed` (`Application/Constants/GradeLevels.cs`); attendance `Date` must not be in the future — enforced by FluentValidation via a global `ValidationFilter` (`Api/Filters/ValidationFilter.cs`), returns 400 `ValidationProblemDetails`. **Verified** against a running instance (bad roll number format, bad grade level, empty required fields, future-dated attendance, and empty `StudentId` all rejected with 400; valid payloads still pass).
8. Only `Admin` can register/list students (`StudentsController` requires role `Admin`); `Teacher` can view/mark/update attendance but has no access to `StudentsController` at all (`AttendanceController` requires role `Admin` or `Teacher`). Missing/invalid token → 401 (global fallback policy). Valid token, wrong role → 403. **Verified** against a running instance: no-token request → 401; bad login credentials → 401 `InvalidCredentialsException`; Teacher registering a student → 403; Teacher listing students → 403; Admin registering a student → 201; Teacher marking/viewing attendance → 201/200; Admin also succeeding on Attendance endpoints → 201.

## 8. Non-Functional Requirements

- **Concurrency:** two independent async calls must never run against the same `DbContext` instance concurrently (it's Scoped — shared per request, not thread-safe). Sequential `await` is correct here, not a missed optimization.
- **TPL (lead-requested, beyond original assignment):** `AttendanceService.NotifyAbsenteesAsync` (`Application/Services/AttendanceService.cs`) demonstrates the opposite case — calling an independent external service concurrently is safe and beneficial, since a third-party notification call doesn't share the DbContext. All DB access (fetch absent records, batch-fetch students via `IStudentRepository.GetByIdsAsync`) happens sequentially first; only then does `Parallel.ForEachAsync` (capped at `MaxConcurrentNotifications = 5`) call `IGuardianNotificationService.NotifyAbsenceAsync` concurrently, one call per absent student. `IGuardianNotificationService`'s only implementation, `Infrastructure/Notifications/MockGuardianNotificationService.cs`, is an explicitly-labeled mock (no real third-party service was specified) that simulates 200–800ms latency and a ~10% random failure, so both the success and failure aggregation paths are exercisable; swapping in a real HTTP-based provider later means writing one new class behind the same interface, no change to `AttendanceService`. Results collected into a `ConcurrentBag<T>` (not a plain `List<T>`, which isn't thread-safe under concurrent `Add` calls from multiple parallel branches). **Verified** against a running instance: 8 absent students notified via `POST /api/v1/attendance/notify-absentees`, completing in ~0.8–1.4s across three runs — below the 1.6s floor that 8 sequential 200ms-minimum calls would require, empirically proving concurrent execution rather than assuming it from the code alone. One run also produced a real failure (7 succeeded, 1 failed), confirming the failure-aggregation path fires correctly, not just the happy path.
- **JSON:** camelCase (explicit in `AddJsonOptions`, though it was already the framework default), nulls omitted on write (`JsonIgnoreCondition.WhenWritingNull`), enums serialized as strings (`JsonStringEnumConverter`). **Verified**: `"status":"Present"` instead of `0`; a `null` `Remarks` is entirely absent from the response body, not `"remarks":null`.
- **Compression:** Brotli + Gzip via `AddResponseCompression`/`UseResponseCompression`, scoped to `application/json` and `application/problem+json` (the latter added because `ProblemDetails`/`ValidationProblemDetails` error responses use that content type, not plain `application/json` — scoping to only `application/json` as the assignment literally says would silently exclude every error response). `EnableForHttps = true` is deliberate: the historical BREACH-attack concern about compressing HTTPS responses applies when a response reflects attacker-controlled input alongside a secret in the same compressed body (e.g. a CSRF token echoed next to a search query) — this API doesn't do that, so enabling it is standard practice here. **Verified**: `Accept-Encoding: gzip` → `Content-Encoding: gzip`; `Accept-Encoding: br` → `Content-Encoding: br`; no `Accept-Encoding` header → no `Content-Encoding` (not forced).
- **Multi-tenancy (bonus):** `SchoolId` (`Guid`) on `Student` and `AttendanceRecord`. `TenantResolutionMiddleware` (`Api/Middleware/TenantResolutionMiddleware.cs`) reads the `X-School-Id` header and calls `ITenantService.SetSchoolId(...)` (Scoped, implemented by `Infrastructure/Tenancy/TenantService.cs`); throws `InvalidTenantHeaderException` → 400 if missing (unless the matched endpoint is `[AllowAnonymous]`, e.g. `/api/auth/login`) or not a valid GUID. `ScholarTrackDbContext` takes `ITenantService` in its constructor and applies `HasQueryFilter(x => x.SchoolId == _tenantService.SchoolId)` on both entities in `OnModelCreating` — this is the actual enforcement mechanism, applied to every query against those `DbSet`s including primary-key lookups. `StudentService`/`AttendanceService` stamp `SchoolId = _tenantService.SchoolId` on every newly created entity (the tenant ID is *never* accepted from a request body — only ever from the header — so a client cannot spoof another school's ID even if they know it). The `RollNumber` unique index changed from a single-column global constraint to a composite `(SchoolId, RollNumber)` index, since uniqueness is per-school, not global. **Verified** against a running instance: two schools independently registered a student with the identical roll number `STU-2026-0001` (both `201`, not a `409`); each school's student list excluded the other's students; School B referencing School A's exact `studentId` GUID in both `mark` and an existing `attendanceId` in `update` both returned `404` (invisible, not merely forbidden); missing header → `400`; malformed header → `400`; `/api/v1/auth/login` still works with no header at all.

## 9. Layer Status

| # | Layer | Status |
|---|---|---|
| 1 | Solution scaffolding (5 projects, references, packages) | Done |
| 2 | Domain (entities, enum, exceptions) | Done |
| 3 | Infrastructure (DbContext, EF config, migration, repositories) | Done |
| 4 | Application (services, DTOs, business rules) | Done |
| 5 | API (controllers, DI wiring in Program.cs) | Done — end-to-end tested against running instance + real database (SQLite at the time; since migrated to SQL Server, see §2 and §11) |
| 6 | FluentValidation | Done — end-to-end tested against running instance |
| 7 | Global exception handling middleware (replaces per-controller try/catch) | Done — end-to-end tested including a genuine unhandled exception |
| 8 | JWT auth + RBAC | Done — full RBAC matrix (no-token, wrong-role, correct-role for both roles) verified against a running instance |
| 9 | JSON serialization config + response compression | Done — verified enum-as-string, null-omission, and gzip/br negotiation against a running instance |
| 10 | Multi-tenancy (bonus) | Done — cross-tenant isolation (reads and writes) and per-tenant uniqueness verified against a running instance |
| 11 | xUnit + Moq unit tests (Service layer) | Done — 17 tests, 0 failures. Sanity-checked: deliberately inverted the duplicate-attendance check and confirmed exactly the 2 relevant tests failed, then reverted and reconfirmed all 17 pass |
| 12 | API versioning (`Asp.Versioning.Mvc`, lead-requested, beyond original assignment) | Done — URL-segment versioning (`/api/v1/...`) on all 3 controllers, verified against a running instance |
| 13 | TPL — concurrent third-party calls (lead-requested) | Done — `AttendanceService.NotifyAbsenteesAsync`, `Parallel.ForEachAsync` capped at 5 concurrent, verified against a running instance (timing + a real failure case) |

## 11. Lead-Requested Items (beyond the original assignment)

Raised by the team lead after the original 11 layers were complete; tracked here as they're addressed.

| Item | Status |
|---|---|
| API versioning | Done (see §9 row 12, §6) |
| CancellationToken — demonstrate an actual mid-flight cancellation, and fix `GlobalExceptionHandler` treating a cancelled request as a 500 | Pending |
| TPL — concurrent calls to a third-party service for multiple users at once | Done (see §9 row 13, §8). No real third-party service was specified — implemented against an explicitly-labeled mock (`MockGuardianNotificationService`) behind an interface, so a real provider can be swapped in later with no change to `AttendanceService`. Flag to the lead if a specific real service should replace it. |
| Switch database provider from SQLite to MSSQL (SQL Server, not LocalDB — client will run this for real) | Done — SQL Server 2022 Developer Edition installed locally, `Microsoft.EntityFrameworkCore.SqlServer` package, `ScholarTrackDb` database, Windows Authentication connection string, migrations regenerated fresh (SQLite's migration files couldn't be reused — different provider-specific type mappings, e.g. `TEXT`→`nvarchar`, `uniqueidentifier` for `Guid`, native `date` for `DateOnly`). **Verified** against a running instance: login, student registration, duplicate-roll-number 409, attendance marking, and the no-token 401 case all re-confirmed working against the real SQL Server database — and the resulting rows were independently queried via `sqlcmd` to confirm the data genuinely landed in SQL Server, not just that the API returned success. |
| DI lifetime audit (Singleton/Scoped/Transient) | Done — `ITokenService`/`JwtTokenGenerator` moved from Scoped to Singleton in `Program.cs` (fully stateless: `GenerateToken` never mutates instance state, so nothing is unsafe to share across requests). **Verified**: app starts cleanly (ASP.NET Core validates scope correctness at startup in Development — a bad captive-dependency registration would fail fast here), and two separate login requests (admin, teacher) both still returned correct, distinct tokens. All other lifetimes reviewed and left as-is (see conversation for the full audit, especially why `ITenantService` must stay Scoped — a correctness requirement, not a preference). |
| Centralized logging alongside the global exception handler | Pending; needs the lead to confirm whether the existing `ILogger`-based centralized catch point is sufficient or a structured logging provider (e.g. Serilog) is wanted |
| Attribute-based filters (as opposed to the existing global `ValidationFilter`) | Pending; needs the lead to confirm what specific behavior should be implemented as an attribute-based filter |

## 10. Open Decisions (revisit when their layer comes up)

- Whether `AttendanceStatus` is stored as `int` (current, EF Core default) or converted to `string` in the DB — currently int; no strong reason to change since JSON-level enum-as-string (§8) is independent of DB storage.
- Roll-number/grade-level "predefined lists" landed as a hardcoded constant (`GradeLevels.Allowed`) rather than config-driven — revisit only if the assignment later implies grade levels should differ per school/tenant.
- Multi-tenancy resolved: `SchoolId` was backfilled via `HasDefaultValue(Guid.Empty)` in the migration (non-destructive to pre-tenancy test rows, which are now effectively their own "no school" tenant). The mock JWT login does **not** associate a user with a school — `X-School-Id` is a fully separate, per-request header, independent of which mock user is logged in. A real system would likely derive the tenant from the authenticated user's own claims instead of a client-supplied header; that's a reasonable follow-up if this were extended past the assignment's explicit design.
- Mock users (`admin`/`Admin@123`, `teacher`/`Teacher@123`) are hardcoded in `AuthService`, and the JWT signing key is a plaintext dev-only value in `appsettings.json` — both are explicitly *not* production-safe (no real user store, no hashed passwords, no secrets manager) and are acceptable only because the assignment calls for a "mock login endpoint." Flag this if the assignment is ever extended toward real user management.
