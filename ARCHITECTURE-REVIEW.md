# Senior Architecture Review — Task Management

**Review scope:** the published `main` implementation at commit `3cb776c` and the subsequent architecture hardening in the working tree. Findings below identify what has been addressed and what remains a production consideration. Severity describes risk if the app is deployed beyond a local interview demo.

## Executive summary

This is a good, understandable interview-sized vertical slice: dependency direction is mostly inward, controllers are thin, task lookups are scoped to the current user, passwords are hashed, request validation exists, SQL migrations are checked in, and tests cover representative domain, application, repository, and HTTP behavior. The highest-priority findings from the initial review have been applied in the current branch; remaining caveats are called out explicitly below.

The original implementation seeded the public demo account in every environment and persisted JWTs in `localStorage`. The refactor now gates demo seeding and automatic migrations to explicit Development settings, keeps browser access tokens in memory, rate-limits authentication endpoints, bounds passwords, handles concurrent duplicate-email inserts, uses paged task queries, and models due dates as calendar dates. Refresh/revocation, production migration pipelines, and additional operational controls remain deliberate follow-up work.

The code is a credible exercise implementation; it is not yet a production identity or deployment platform. Be explicit about that distinction in the presentation.

## System map and dependency direction

```text
React + TypeScript frontend
  └── HTTP/JSON + bearer JWT
	   └── TaskManagement.Api (controllers, middleware, composition root)
			├── TaskManagement.Application (use cases, DTOs, validators, abstractions)
			├── TaskManagement.Infrastructure (EF Core, SQL Server, password/JWT services)
			└── TaskManagement.Domain (entities, enum, domain exceptions)

TaskManagement.Tests ── exercises domain/application/infrastructure/API
```

- **Domain** defines `TaskItem`, `AppUser`, `TaskStatus`, and domain exceptions. It has no EF Core or ASP.NET dependency.
- **Application** defines service/repository/security interfaces and implements `TaskService` and `UserService`. It coordinates validation, persistence contracts, and mapping.
- **Infrastructure** implements repository contracts using `TaskManagementDbContext` and supplies password hashing, token issuance, and the seeder.
- **API** is the composition root. It wires dependencies, HTTP authentication, Swagger, CORS, error handling, startup database work, and controllers. The API referencing Infrastructure for composition is normal; keep business rules out of this project.
- **Frontend** calls the API and owns presentation/form state. The API, not the browser, remains the authority for authentication and task ownership.

### Presentation-ready explanation

> “I used Clean Architecture to keep business rules independent from SQL Server and HTTP. The Domain owns task invariants; Application coordinates use cases through interfaces; Infrastructure implements persistence and security; the API is the composition root and translates HTTP into application calls. The frontend is a separate client. Task reads and mutations include the authenticated user ID, so a client cannot access another user's task merely by changing an ID.”

> “For a small exercise, service classes plus repository interfaces are intentionally simpler than introducing a mediator or a generic repository. The tests verify important behaviors at more than one boundary. Before a public deployment, I would add a managed migration pipeline, refresh/revocation or BFF session strategy, distributed rate limiting/monitoring, and production-grade secret rotation.”

## Findings — prioritized

| Priority | Finding | Evidence | Impact and recommendation |
|---|---|---|---|
| **Addressed** | Demo seed and automatic migrations are Development-only and opt-in by config. | [`Program.cs`](TaskManagement.Api/Program.cs#L95); [`appsettings.Development.json`](TaskManagement.Api/appsettings.Development.json) | Development settings explicitly enable migrations and demo data for local setup. Testing uses an isolated in-memory database. Production does not execute migrations or seed the public demo user at API startup; production migrations and account bootstrap must be controlled deployment operations. |
| **Addressed with an explicit trade-off** | SPA access token now lives in memory, not `localStorage`. | [`AuthContext.tsx`](frontend/src/auth/AuthContext.tsx); [`api.ts`](frontend/src/api.ts) | This reduces persistent token exposure but does not prevent an active XSS from using the in-memory token. Reloading the SPA requires signing in again. A production first-party app may choose a BFF with `HttpOnly`, `Secure`, appropriately `SameSite` cookies and CSRF protection. |
| **Addressed; monitor at deployment** | Authentication rate limiting and 128-character password bound added. | [`Program.cs`](TaskManagement.Api/Program.cs); [`UserValidators.cs`](TaskManagement.Application/Validators/UserValidators.cs); [`Pbkdf2PasswordService.cs`](TaskManagement.Infrastructure/Security/Pbkdf2PasswordService.cs) | Register and login share a per-IP fixed-window limit of ten requests per minute. Validation and the password service reject overlong inputs rather than truncate. Distributed production deployments should use a shared rate-limit store/gateway and monitor rejected requests. |
| **Addressed** | Concurrent duplicate registration maps the named unique-index violation to HTTP 409. | [`UserRepository`](TaskManagement.Infrastructure/Persistence/Repositories.cs); [`TaskManagementDbContext`](TaskManagement.Infrastructure/Persistence/TaskManagementDbContext.cs) | The pre-check remains for the common path; the unique SQL Server index remains authoritative. Infrastructure translates only SQL Server 2601/2627 violations naming `IX_Users_NormalizedEmail`; unrelated failures remain visible as server errors. |
| **Addressed for app startup; deployment task remains** | Schema migrations are no longer automatic in Production. | [`Program.cs`](TaskManagement.Api/Program.cs); [`appsettings.Development.json`](TaskManagement.Api/appsettings.Development.json) | Development startup applies migrations only with an explicit setting. Production must apply the checked-in migrations through a migration bundle/script or a single deployment job, then run the app with a least-privilege database identity. |
| **Addressed; projection remains an optimization** | `GET /api/tasks` uses owner-scoped pagination with a 100-item maximum and stable ordering. | [`Repositories.cs`](TaskManagement.Infrastructure/Persistence/Repositories.cs); [`TasksController`](TaskManagement.Api/Controllers/TasksController.cs) | The SQL query counts and returns only the requested page with `UserId` filtering and a stable due-date/ID sort. Mapping is still performed after materialization; SQL projection can be considered if profiling shows it matters. |
| **P2 — API resilience** | JWT has a 60-minute lifetime, but no refresh/revocation model; logout only removes browser state. | [`JwtTokenService.cs`](TaskManagement.Infrastructure/Security/JwtTokenService.cs#L20); [`AuthContext.tsx`](frontend/src/auth/AuthContext.tsx#L35) | A stolen token remains valid until expiry; signing out does not invalidate it on the server. For production, choose and document a session model: short-lived access token plus rotating, revocable refresh token, or an `HttpOnly` session cookie/BFF. Add `jti`/session tracking only if revocation is required. Token revocation has storage and availability costs; it is not needed to claim that this demo's stateless access token works. |
| **Addressed** | Due dates use `DateOnly` in the API/domain and SQL `date` in persistence. | [`TaskItem`](TaskManagement.Domain/Entities/TaskItem.cs); [`TaskManagementDbContext`](TaskManagement.Infrastructure/Persistence/TaskManagementDbContext.cs); [`DashboardPage`](frontend/src/pages/DashboardPage.tsx) | Calendar dates are serialized as `YYYY-MM-DD` and rendered without UTC-midnight conversion, removing the previous-day timezone shift. A schema migration converts existing data to SQL `date`. |
| **Addressed** | Every API integration test owns a fresh factory and uniquely named in-memory database. | [`ApiIntegrationTests`](TaskManagement.Tests/Api/ApiIntegrationTests.cs) | Test state cannot leak across test methods; assertions cover unauthenticated access, registration/task CRUD, pagination validation, and cross-user task isolation. |
| **P3 — coupling and maintainability** | Startup remains a large composition/configuration method. | [`Program.cs`](TaskManagement.Api/Program.cs#L17) | This is still a valid composition root, not a Clean Architecture violation, and JWT configuration now has one authoritative validation predicate. Middleware, JWT configuration, rate limiting, and database initialization still make startup harder to scan; focused API configuration extensions are a future maintainability improvement. |
| **P3 — domain boundary** | `AppUser` constructor itself accepts an unchecked email and password hash. | [`AppUser.cs`](TaskManagement.Domain/Entities/AppUser.cs#L7) | Current public workflows validate the email in Application, but any future creation path can instantiate an invalid user. Either make the domain invariant explicit with value objects/guarded factories or clearly define user profile validation as an Application boundary. Do not put password hashing or EF concerns in the Domain. |
| **Addressed** | InMemory provider is selected only when the Testing composition root explicitly requests it. | [`DependencyInjection`](TaskManagement.Infrastructure/DependencyInjection.cs) | A non-Testing environment configured with `Database:Provider=InMemory` fails startup instead of silently running with ephemeral data. |
| **Partially addressed** | Registration now returns 201 Created; API fallback and sample URL both use port 7077. | [`AuthController`](TaskManagement.Api/Controllers/AuthController.cs); [`api.ts`](frontend/src/api.ts); [`.env.example`](frontend/.env.example) | The frontend still displays server validation messages in a global alert rather than mapping them to individual fields; per-field API error integration remains a UX improvement. |

### JWT assessment

**Already done well:** the API validates issuer, audience, signature, and lifetime; uses HTTPS in the documented local profile; uses HMAC-SHA256 with a signing key checked for minimum byte length; sets a bounded token lifetime; and the browser sends a bearer token only to its configured API base URL.

**Improvements to discuss:**

1. The API now pins `ValidAlgorithms` to HMAC-SHA256. Keep signing and validation algorithm choices centralized and avoid accepting an algorithm from untrusted input without an allow-list.
2. Load keys from a managed secret store in deployment, support rotation/key identifiers (`kid`) if multiple signing keys are active, and never reuse the committed test key outside tests.
3. Decide how user disablement/password changes affect already-issued tokens. Stateless JWTs do not automatically re-check the user on every request.
4. Local per-IP rate limiting is in place for login/register; production should add monitoring and consider a shared limiter for multi-instance deployments.
5. Keep authentication failure details generic, as the login service currently does. Evaluate whether registration's 409 duplicate-email response is acceptable account-enumeration behavior for the product; a public registration API may choose a less revealing response.
6. If a BFF and cookies replace the in-memory bearer token, explicitly add CSRF defenses and configure CORS/cookie policy together. Cookies are not a free security upgrade without that design.

Example algorithm allow-list (adapt to the installed IdentityModel version):

```csharp
options.TokenValidationParameters = new TokenValidationParameters
{
	ValidateIssuer = true,
	ValidIssuer = jwt.Issuer,
	ValidateAudience = true,
	ValidAudience = jwt.Audience,
	ValidateIssuerSigningKey = true,
	IssuerSigningKey = signingKey,
	ValidateLifetime = true,
	ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
	ClockSkew = TimeSpan.FromSeconds(30)
};
```

## Clean Architecture and SOLID assessment

### What is sound

- Controllers depend on Application interfaces rather than EF Core repositories.
- Repository abstractions are owned by Application; Infrastructure implements them. This is the dependency inversion principle.
- Domain does not reference API, EF Core, or the database.
- `TaskItem` enforces core task rules as a second line of defense after request validation.
- `TaskService`, `UserService`, controllers, and repository implementations have recognizable responsibilities.
- API composition in `Program.cs` referencing Infrastructure is expected: the outermost layer assembles implementations.
- The task repository filters by both task ID and owner ID. A missing or foreign-owned task is returned as 404, avoiding disclosure that another user's task exists.

### What to improve without overengineering

- **Single Responsibility:** split startup wiring into small extensions such as `AddApiAuthentication`, `AddApiPresentation`, and `InitializeDatabaseAsync`. Avoid moving HTTP concerns into Application.
- **Open/Closed:** use configuration/options for production seed behavior and API origins, rather than editing code for each environment.
- **Liskov/Substitution:** repository and service interfaces are small and implemented by production/test providers. Add contract tests if more providers appear.
- **Interface Segregation:** current repository contracts are modest; keep them use-case oriented. Do not introduce a generic CRUD repository merely to have one.
- **Dependency Inversion:** keep Application abstractions free from EF Core types, HTTP types, and concrete infrastructure classes. Consider an Application `IClock` only if deterministic time rules are important across multiple use cases; otherwise .NET's `TimeProvider` is sufficient.
- **Coupling:** `TaskService` accepts request validators and AutoMapper directly. This is acceptable at this scale. If orchestration grows, make use cases explicit and move validation registration close to the use cases; avoid a second mapping framework or mediator unless it removes real complexity.
- **Infrastructure option:** avoid an Infrastructure API that invites accidental InMemory use outside tests. Represent provider selection in the composition root and reject incompatible environment/configuration combinations.

## Refactoring examples

These examples capture the original review recommendations. The current implementation applies the main safeguards with adaptations noted below; remaining trade-offs are identified as follow-up work.

### 1. Gate demo seeding and production migrations

```csharp
var applyMigrationsAtStartup =
	app.Environment.IsDevelopment() &&
	builder.Configuration.GetValue<bool>("Database:ApplyMigrationsAtStartup");

if (applyMigrationsAtStartup)
{
	await using var scope = app.Services.CreateAsyncScope();
	var db = scope.ServiceProvider.GetRequiredService<TaskManagementDbContext>();
	await db.Database.MigrateAsync();

	if (builder.Configuration.GetValue<bool>("DemoSeed:Enabled"))
	{
		await DatabaseSeeder.SeedAsync(
			db,
			scope.ServiceProvider.GetRequiredService<Pbkdf2PasswordService>());
	}
}
```

For local Development, set both flags explicitly. For production, apply migrations in a controlled deployment step and use a deliberate, secret-backed bootstrap-user process rather than a known demo credential. Avoid running demo seed logic merely because the database is empty.

### 2. Handle the unique-email race safely

Keep the unique index. The existence check improves the common path but is not a concurrency guarantee. Translate only the specific SQL Server duplicate-key error around `SaveChangesAsync`:

```csharp
try
{
	await users.AddAsync(user, cancellationToken);
	await users.SaveChangesAsync(cancellationToken);
}
catch (DbUpdateException exception) when (IsNormalizedEmailUniqueViolation(exception))
{
	throw new ConflictException("An account with this email already exists.");
}
```

`IsNormalizedEmailUniqueViolation` should inspect the provider error number and, where needed, the known unique index name. Put provider-specific detection in Infrastructure or an infrastructure exception translator; do not make Application reference `SqlException`.

### 3. Inject time for deterministic rules

The implementation registers `TimeProvider.System` in Application and injects it into task services and validators. Because due dates are calendar dates, compare `DateOnly` values rather than converting instants:

```csharp
RuleFor(x => x.DueDate)
	.Must(date => date >= DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime))
	.WithMessage("Due date cannot be in the past.");
```

Inject a controllable `TimeProvider` in tests when deterministic boundary-date behavior needs coverage.

### 4. Page and project task reads

A small request/response contract can bound database work and payload size:

```csharp
public sealed record TaskPageRequest(int Page = 1, int PageSize = 25);
public sealed record TaskPage<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
```

```csharp
var page = Math.Max(1, request.Page);
var size = Math.Clamp(request.PageSize, 1, 100);
var query = db.Tasks.AsNoTracking().Where(task => task.UserId == userId);
var total = await query.CountAsync(cancellationToken);
var items = await query.OrderBy(task => task.DueDate).ThenBy(task => task.Id)
	.Skip((page - 1) * size)
	.Take(size)
	.Select(task => new TaskResponse(
		task.Id, task.Title, task.Description, task.Status, task.DueDate,
		task.UserId, task.CreatedAt, task.UpdatedAt))
	.ToListAsync(cancellationToken);
```

Keep filtering, ordering, pagination, and projection in SQL. The stable secondary ordering avoids rows shifting unpredictably when due dates match. For very large datasets, consider keyset pagination instead of large offsets.

### 5. Move API startup wiring into focused extensions

```csharp
builder.Services
	.AddApplication()
	.AddInfrastructure(builder.Configuration, useInMemoryDatabase: builder.Environment.IsEnvironment("Testing"))
	.AddApiAuthentication(builder.Configuration)
	.AddApiPresentation();
```

Keep the composition root visible and straightforward. Each extension should configure one concern; do not turn this into a generic plugin framework. Validate options once with `ValidateOnStart` and make the validation and token-validation settings derive from the same bound options instance.

### 6. Return field-level validation messages to the UI

The API's standard error envelope is useful. On the client, model the validation shape instead of discarding it:

```ts
type ApiError = {
  message?: string
  data?: { errors?: Record<string, string[]> }
}

function getValidationErrors(error: unknown): Record<string, string[]> {
  if (!axios.isAxiosError<ApiError>(error)) return {}
  return error.response?.data.data?.errors ?? {}
}
```

Map server field names to React Hook Form's `setError`. Continue validating in the API; browser checks improve usability but are not a security boundary.

## Validation and domain-rule recommendations

- Keep API DTO validation (FluentValidation) for user-friendly input errors and domain invariants for valid state. They serve different boundaries; avoid allowing invalid state through internal use cases.
- Add `MaximumLength` to passwords as an explicit operational limit. Do not silently truncate passwords because that creates surprising credential equivalence.
- Normalize email in one canonical place and test casing/whitespace behavior. The database unique index remains authoritative.
- Consider a small email value object only if email semantics spread across the Domain; it is unnecessary for one field in this exercise.
- Use `DateOnly` for due dates to remove ambiguous timezone behavior.
- Inject `TimeProvider` to test yesterday/today/tomorrow boundaries without timing flakiness.
- Return consistent machine-readable error codes in addition to human-readable messages if clients need localization or stable behavior.
- Add a `CancellationToken` path to every asynchronous database operation; the current main service/repository flows generally do this well.

## Test gaps and recommended additions

The current suite has **16 passing tests** at the reviewed revision. It is a useful start, not comprehensive coverage. Existing API integration tests verify unauthenticated access and register → token → create/list. They use EF Core InMemory, which is not a relational SQL Server substitute.

### High-value additions

1. **Domain:** title exactly 100/101 characters; description exactly 1000/1001; whitespace normalization; same-day due date accepted; yesterday rejected; all enum values accepted; invalid enum rejected; update timestamp changes; original creation timestamp and owner cannot change.
2. **Task application:** valid update; invalid update; get all for only the current owner; get-by-ID not found; update/delete foreign-owned ID as not found; cancellation propagation; repository save invoked only after a valid mutation.
3. **User application/security:** successful registration; normalized email; password hashed rather than stored raw; token issued after persistence; duplicate email; invalid email/password; successful login; wrong password and unknown user both return identical public errors; malformed stored hash does not authenticate.
4. **Infrastructure:** PBKDF2 hash differs for same password due to random salt; correct password verifies; wrong password and malformed/version/iteration/hash inputs fail safely; JWT claims, issuer, audience, expiry, signature, and algorithm are verified.
5. **API:** invalid model binding uses the standard envelope; FluentValidation failure is HTTP 400; registration status and duplicate behavior; login success/failure; `/me`; get/update/delete; cross-user task access never succeeds; enum strings are accepted but numeric/unknown values fail; ownership cannot be overridden by request JSON.
6. **Persistence:** use a relational test provider (SQLite in-memory is often useful) for uniqueness, foreign keys, query translation, migration startup, and transaction behavior. Keep the fast EF InMemory tests for unit-level repository behavior if useful.
7. **Frontend:** unauthenticated route redirect; login/register validation and errors; expired/401 token handling; create/edit/delete refresh; status filtering; local-date display near UTC boundaries; keyboard-accessible dialog and delete confirmation.
8. **Isolation:** ensure each integration test gets a clean database. Add a test proving seeding is disabled in Production and enabled only when the intended development option is set.

Test names should describe behavior and avoid relying on execution order. Add targeted cases first; do not chase a coverage percentage without asserting observable behavior.

## Performance and operational improvements

- Page task lists and add a sensible maximum page size.
- Project directly to DTOs in SQL to avoid materializing full entities when no domain behavior is needed.
- Add a cancellation-aware query path and preserve `AsNoTracking` for read-only access (already used in list and user-by-ID queries).
- Keep the `(UserId, DueDate)` and normalized-email indexes; inspect actual execution plans before adding more indexes.
- Add structured request logging, correlation IDs, health/readiness endpoints, and metrics for auth failures/database latency before a public deployment.
- Use connection-string secrets from environment/secret storage and least-privilege database credentials.
- Apply migrations once as part of deployment, not independently from every production replica.
- Consider optimistic concurrency (`rowversion`) only if simultaneous edits are a real business requirement; otherwise it is premature complexity.
- Keep the current lightweight architecture until additional use cases justify more layers or frameworks.

## Suggested presentation outline (5–7 minutes)

1. **User story and boundaries:** private task management per account; UI, HTTP API, application, domain, and persistence responsibilities.
2. **One request end-to-end:** React submits a task with bearer JWT → `[Authorize]` controller reads the user claim → application validates the request → domain constructs/updates the entity → owner-scoped repository queries EF Core → SQL Server persists → API wraps the response.
3. **Security choices:** PBKDF2 with per-password salt and constant-time comparison; validated JWT issuer/audience/signature/lifetime/algorithm; task queries always include owner ID; development-only demo seeding; in-memory SPA token; per-IP authentication rate limits. Refresh/revocation remains a consciously deferred production feature.
4. **Persistence and repeatability:** migrations, unique normalized-email index, startup demo data for local exercise, InMemory-based tests, and why production uses controlled migrations/relational integration tests.
5. **Testing strategy:** domain edge rules, mocked application workflows, repository persistence, and HTTP integration. Mention which gaps you would close next.
6. **Trade-offs and next steps:** keep the implementation simple for the exercise; prioritize seed gating and auth controls, then paging/date correctness, relational tests, and observability for a real deployment.

### Likely review-panel questions

- **Why repository pattern?** Application depends on a testable persistence contract. For a small app, EF Core itself is already a unit-of-work/repository abstraction; I used a focused repository because the exercise explicitly asks for it, not a generic CRUD wrapper.
- **Why enforce validation twice?** Request validators provide consistent user-facing errors. Domain methods still protect entity invariants if called outside HTTP. Future versions should define one canonical implementation for shared rules, not let the two drift.
- **Why hide a foreign user's task as 404?** It prevents the endpoint revealing that an ID exists. A 403 policy can be chosen instead if the product intentionally exposes existence.
- **Why JWT?** It is a simple stateless API credential for this exercise. A production browser app should compare bearer-token SPA and BFF/cookie trade-offs and provide a clear expiry/revocation story.
- **Would you put EF Core in Application?** Not for this repository-oriented design. If choosing a query-handler/CQRS design, a narrowly scoped read abstraction can be evaluated; keep the Domain unaware of EF.
- **Is InMemory enough to test SQL Server?** No. It is fast, but does not reproduce SQL Server constraints, transaction semantics, or provider query translation. Add relational integration tests for those guarantees.

## Overall recommendation

**Good interview foundation; not production-ready as-is.** Before public deployment, first disable automatic demo-account seeding outside Development, protect authentication endpoints with rate limits and bounded request/password sizes, choose a safer browser session/token-storage model, and move production migrations to a controlled deployment step. Next, close ownership/auth/date/integration-test gaps, handle duplicate-email races, and page task reads. The existing Clean Architecture boundaries are a useful base for those changes; a rewrite is not warranted.
