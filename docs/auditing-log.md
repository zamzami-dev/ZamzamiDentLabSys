# Auditing Log

## Purpose

The audit log records business-data changes with **who**, **what**, **when**, **which lab**, **which record**, and **before/after values**. It is an append-only trail for investigation, accountability, correction, and compliance checks; it is separate from ordinary application logs (errors, performance, request tracing).

## Backend

### Data capture

`Infrastructure.Persistence.ApplicationDbContext.SaveChangesAsync` captures changes automatically. No controller or feature handler needs to create routine audit entries.

Covered entities:

- Every `AuditableEntity`, including cases, clinics, patients, products, inventory, invoices, payments, purchases, expenses, salaries, vouchers, custody, pricing, notifications, and other lab records.
- `User` and `Role` account changes.
- `RolePermissions` permission grants/revocations; `Infrastructure.Repositories.UserRepository.ReplaceRolePermissionsAsync` records old and new permission arrays because Identity role claims are not ordinary domain entities.
- `ISoftDelete` conversions. A hard `.Remove()` on a soft-deletable entity becomes a tombstone; an `IsDeleted` transition is recorded as `DELETE`. Soft-deleted rows are not erased by the audit pipeline.

Actions:

| `AuditAction` | `AuditLogs.Action` | Meaning |
|---|---:|---|
| `INSERT` | `1` | A record was created. |
| `UPDATE` | `2` | One or more persisted fields changed. |
| `DELETE` | `3` | A record was deleted, or soft-deleted. |

For `INSERT`, `OldValues` is `{}`, `NewValues` contains persisted fields, and a database-generated primary key is excluded from the JSON payload because `AuditLog.RecordID` stores it. For `UPDATE`, `OldValues` and `NewValues` contain only fields whose persisted value changed. For `DELETE`, `OldValues` contains the last persisted snapshot and `NewValues` is `{}`. JSON fields are sorted for deterministic output.

Other fields:

- `LogID`: database-generated monotonically increasing log key. Audit logs themselves are never recursively audited.
- `LabID`: tenant id resolved from the entity, current user, or newly generated tenant key.
- `TableName`: EF Core table name (`RolePermissions` for explicit Identity permission changes).
- `RecordID`: integer primary key; `RolePermissions.RecordID` is `RoleId`.
- `ChangedByUserID`: authenticated `ICurrentUserService.UserId`; `null` means no authenticated user (for example, a trusted migration/seeder).
- `ChangedAt`: UTC `IDateTimeService.UtcNow`.
- `OldValues`, `NewValues`: JSON object payloads.

### Sensitive data

Secret-bearing properties are replaced with `***REDACTED***`, not copied into old/new JSON. Current redactions include `Password`, `PasswordHash`, `PasswordSalt`, `CurrentPassword`, `NewPassword`, `SecurityStamp`, `TwoFactorRecoveryCodes`, `Token`, `TokenHash`, `RefreshToken`, `RefreshTokenHash`, `ReplacedByTokenHash`, `AccessToken`, `Secret`, `SecretKey`, `PrivateKey`, `ApiKey`, and secret-looking aliases. Binary values are replaced with `***BINARY***`.

A redacted placeholder proves that a secret field was supplied/changed; it does not reveal its value. Ordinary business PII (for example patient contact details) can appear in old/new JSON. Access to `audit.view`, retention policy, backups, and database read permissions must account for that.

### Transactions

Business changes and generated audit rows are written in one transaction. `SaveChangesAsync` uses the ambient transaction when MediatR `TransactionBehavior`, a repository, or a caller already started one. Otherwise it creates a transaction. Audit insertion failure rolls back the business change. The second EF Core `SaveChangesAsync` saves only audit rows after generated keys have been read.

### Query API

Read-only controller: `API.Controllers.AuditLogsController`.

```http
GET /api/AuditLogs
GET /api/AuditLogs/{id}
```

Required permission: `audit.view`. An authenticated user with a valid positive `LabId` can query only `AuditLogs.LabID == currentLabId`. The API exposes no create, update, delete, truncate, or restore operation.

List query parameters:

| Parameter | Type | Notes |
|---|---|---|
| `page` | integer | 1-based; values below 1 are clamped to 1. |
| `pageSize` | integer | Default 25; clamped to 1–100. |
| `tableName` | string | Exact table/entity name. |
| `action` | `INSERT` / `UPDATE` / `DELETE` | Numeric `1` / `2` / `3` may also bind. |
| `changedByUserID` | integer | Filter by actor. |
| `recordID` | integer | Filter by entity key. |
| `search` | string | Contains-search in table name and old/new JSON. |
| `from` | UTC date-time | Inclusive lower bound on `ChangedAt`. |
| `to` | UTC date-time | Inclusive upper bound on `ChangedAt`. `from > to` returns validation error. |

Results are ordered by `ChangedAt` descending, then `LogID` descending. `PaginatedList<T>` returns `items`, `page`, `pageSize`, `totalCount`, `totalPages`, `hasPreviousPage`, `hasNextPage`. `AuditLogDto.changedByUserName` is resolved from `Users.FullName`, falling back to `Users.UserName`; it is `null` for system changes or a removed user. Historical payloads are returned unchanged; current user names are resolved at read time.

### Permissions and tenancy

`Application.Common.Security.PermissionCatalog` defines `audit.view`. `LabAdmin`, `SysAdmin`, and `*` holders can receive it. `SysAdmin` seeded by `DemoDataSeeder` has wildcard access.

Migration `20261208000000_AddAuditLogPermissions` idempotently grants `audit.view` to built-in `LabAdmin` and `SysAdmin` roles. Existing customisations are not removed. Custom roles must be granted `audit.view` explicitly.

The migration uses the existing `AuditLogs` table created by `20261112202614_initDB`; no audit payload schema migration is required. Apply migrations with:

```bash
cd DentalLabSaaS_Backend/src/API
dotnet ef database update --project ../Infrastructure --startup-project .
```

### Operational hardening (deployment)

The application blocks editing/deleting through its API; it cannot by itself stop a database administrator. For production, additionally:

1. Give the runtime SQL principal only `SELECT` + `INSERT` on `AuditLogs` (plus rights needed by other application tables); deny `UPDATE`, `DELETE`, `TRUNCATE`, schema changes, and ownership of `AuditLogs`. Apply migrations as a separate privileged identity.
2. Separate audit readers from ordinary users; grant `audit.view` sparingly. Consider a read-only reporting principal for offline review.
3. Keep secrets outside application data and logs. Do not enable EF Core `EnableSensitiveDataLogging`. Structured request logging must not log request/response bodies or tokens.
4. Synchronize server clocks. Store and query UTC. Preserve monotonic `LogID` ordering when timestamps are equal.
5. Back up `AuditLogs`; protect backups because payloads can contain PII. Consider SQL Server immutable ledger/table-level controls or a SIEM/event sink if tamper evidence is required. Application-level append-only is not a cryptographic hash chain.
6. Define retention/archive and PII erasure policy. Never purge records merely to satisfy a user request without checking legal/compliance requirements. A retention job should run as a separate reviewed privileged process, not through `audit.view`.
7. Monitor audit insertion failures, failed logins, permission changes, deletion activity, and gaps in `LogID`. Add database-native auditing as defense in depth if changes can be made outside EF Core.

### Current scope

This audit log records EF Core `SaveChangesAsync` data changes; it does not record every read, failed validation attempt, failed login, raw SQL statement, or change made directly in SQL Server. `SaveChanges` (synchronous) is not used by this application. Role permission claims are represented by `RolePermissions`, not independently logged; other Identity tables are outside this audit pipeline. `RefreshToken` churn is intentionally excluded because it is security-token state, not business-data auditing.

## Frontend

Route: `/audit-logs`

Sidebar location: **Administration → Audit Logs** (`nav.auditLogs`). Arabic and English translations are included. Navigation and route guards both require `audit.view`; server authorization remains authoritative.

`app/src/pages/AuditLogs.tsx` (`AuditLogs` component) provides:

- Server-side pagination (10/25/50/100 rows) and total counts.
- Filters for text search, table/entity, action, record id, and local from/to dates. Local dates are converted to inclusive UTC start/end bounds before sending.
- Sortable-by-server newest-first results (the API returns `ChangedAt` + `LogID` ordering).
- Action badges (`Created`, `Updated`, `Deleted` / Arabic equivalents).
- Actor display name or numeric actor id, table, record id, changed-field preview, timestamps in the user's locale, and source-language field names.
- A read-only detail dialog. `OldValues` / `NewValues` are parsed safely; malformed JSON falls back to raw display. Field-level before/after rows show `—` for fields absent on one side, JSON rendering for nested values, and `***REDACTED***` for redacted secrets. Raw JSON remains available in a collapsible section.
- Loading, empty, error/retry, no-results, accessible labels, keyboard-capable controls, horizontal scrolling for wide tables, RTL-compatible layout, and no edit/delete actions.
- Reload + reset-filter actions.

API client: `auditLogsService.list`, `auditLogsService.getById`. `AuditLogDto`, `AuditLogQuery`, `AuditLogAction` are exported from `app/src/api/types.ts`.

## Tests and verification

`DentalLabSaaS_Backend/tests/Infrastructure.Tests/AuditTrailTests.cs` exercises the EF Core audit pipeline against throw-away SQL Server LocalDB databases. Coverage includes insert, changed-field updates, soft delete, secret redaction, recursion prevention, and generated tenant/record keys. Its generated-key test uses `Clinic`; temporary-key handling for other generated integer keys follows the same EF Core post-save key read.

```bash
cd DentalLabSaaS_Backend
dotnet test DentalLabSaaS.sln

cd ../app
npm run build
npm run lint
```

Focused audit test run:

```bash
dotnet test tests/Infrastructure.Tests/Infrastructure.Tests.csproj --filter FullyQualifiedName~AuditTrailTests
```

Recommended additional test coverage before production:

1. `INSERT`, field-limited `UPDATE`, `UPDATE` with no actual changes (no event), `DELETE`, and `ISoftDelete` hard delete; generated keys; child entities; `RolePermissions`; nulls; enums; UTC; original/current values.
2. Sensitive fields on insert/update/delete are absent in raw database payloads; sensitive JSON substrings are not logged.
3. `AuditLog` itself is not recursively audited.
4. Audit + business changes commit together; forced audit failure rolls back business data; ambient transactions are not committed by `SaveChangesAsync`.
5. Tenant isolation, `audit.view`, no anonymous access, `LabAdmin`/`SysAdmin` seeding, pagination bounds, all filters, `from/to`, `from > to`, actor-name fallback, removed user, unknown action, malformed JSON display.
6. Verify SQL Server permissions deny runtime `UPDATE`/`DELETE`, migration idempotency, backup/restore, retention/archive, and append-only DB triggers if added.
