# Frontend–Backend Integration Report

## Summary
The React frontend in `app/` is wired to the ASP.NET Core API in
`DentalLabSaaS_Backend/`. Every screen loads and mutates real data through the API;
the mock layer (`app/src/data/mock.ts`, `app/src/data/api.ts`) and the hardcoded JWT
(`app/src/services/api.ts`) have been removed. A full CRUD smoke test now passes for
every module (see "Build / test results").

## Backend changes (minimal, architecture-consistent)
- `UserConfiguration.ToTable("Users")` → `ToTable("AspNetUsers")` to match the migration/DB.
- `Domain/Entities/InvoiceLine.cs`: `LineTotal` is now application-maintained (was `[DatabaseGenerated(Computed)]`) to match the non-computed column in the migration.
- `Application/Features/Invoices/Commands/CreateInvoiceCommand.cs`: sets `LineTotal` explicitly.
- `Application/DTOs/CaseDto.cs`: added a parameterless constructor to `UpdateCaseStatusCommand` so it can be bound from JSON; the parameterized constructor now also sets `CaseID`/`Status`.
- `API/Controllers/CasesController.cs`: `UpdateStatus` sends `Application.Features.Cases.Commands.UpdateCaseStatusCommand` instead of the non-`IRequest` DTO.
- `API/Controllers/ClinicsController.cs`: `Update` now sends `Application.Features.Clinics.Commands.UpdateClinicCommand` (the previous `Application.DTOs.UpdateClinicCommand` did not implement `IRequest`, so every clinic PUT returned 500).
- `Application/DTOs/ProductDto.cs` + `Application/Features/Products/Queries/GetProductsListQuery.cs`: added `CategoryID`, populate `CategoryID` and resolve `CategoryName` from the `ProductCategories` table. Previously `CategoryName` was always `null` because the navigation property was never loaded, and edit forms could not preserve the category.
- `Application/DTOs/InventoryDto.cs` + `GetMaterialsListQuery.cs`: added `SupplierID` to the material DTO so editing a material no longer clears its supplier.
- Added `Infrastructure/Persistence/Seeds/DemoDataSeeder.cs` (idempotent, Development-only) and hooked `Database.MigrateAsync()` + `SeedAsync()` into `API/Program.cs` for Development.
- Removed unused legacy command DTOs from `Application/DTOs/{DentistDto,PatientDto,LookupDto}.cs` (compile errors).
- Dev DB `DentalLabSaaS4` was dropped and recreated; migration + seed succeed.

## Frontend integration layer added
- `app/src/api/client.ts` — axios instance with base URL, bearer token interceptor, 401 logout handling, normalized errors (`ApiError`).
- `app/src/api/types.ts` — PascalCase DTO/command types matching the API (numeric enum payload fields).
- `app/src/api/mappers.ts` — DTO ↔ UI model mappers and numeric enum maps.
- `app/src/api/services.ts` — module services for Auth, Cases, Clinics, Dentists, Patients, Technicians, Products, Inventory, Invoices, Payments, WorkStages, Reports, Labs.
- `app/src/auth/AuthContext.tsx` + `ProtectedRoute.tsx` + `app/src/pages/Login.tsx` — real login, token storage, logout, protected routes. The login form no longer ships pre-filled credentials.
- `app/src/components/common/AsyncState.tsx`, `ConfirmDialog.tsx`, `EntityFormDialog.tsx` — loading/empty/error states, confirmation dialogs, reusable CRUD forms.
- `app/src/hooks/useAsyncData.ts` — shared async data hook.

## Screens connected (all use real CRUD, no mock fallback)
- Dashboard — `Reports/dashboard/{labId}` + `Reports/revenue/{labId}`; stats, status breakdown, monthly revenue, recent activity derived from real data.
- Cases — server-side paginated list (status filter sent to the API), create, update status, delete, detail view with steps.
- Clinics — list, create, update, delete.
- Dentists — list, create, update, delete.
- Patients — list, create, update, delete.
- Products — list, categories, create, update, delete.
- Materials — list, suppliers, create, update, delete.
- Inventory — stock summary + record movement dialog.
- Invoices — list, detail, create, delete.
- Payments — list + record payment dialog (only invoices with an outstanding balance are selectable).
- Technicians — list, create, update, delete.
- Work Stages — list, create, update, delete.
- Settings — load/update lab info, change password.

## Auth
- Login at `/login` posts to `/Auth/login`; stores token + user in `localStorage`.
- `AppNavbar` shows the logged-in user's full name and wires logout.
- 401 responses clear the session and redirect to `/login` (refresh endpoint is a 501 stub, so no refresh is attempted).
- 403 responses are surfaced as a readable error message by the page (`getErrorMessage`).
- The JWT now carries the role name plus one `permission` claim per role permission (and `*` for full access); `AuthContext` stores the user with `roleName` and `permissions`.
- Admin-only navigation (`Users`, `Roles`, `Permissions`) is hidden in the sidebar for non-admins and additionally guarded by `AdminRoute`, so a direct URL shows an access-denied panel instead of the page.

## Endpoints used
- `Auth/login`, `Auth/change-password`
- `Cases`, `Cases/{id}` (GET/DELETE), `Cases/{id}/status` (PUT)
- `Clinics`, `Clinics/{id}` (GET/PUT/DELETE)
- `Dentists`, `Dentists/{id}` (PUT/DELETE)
- `Patients`, `Patients/{id}` (PUT/DELETE)
- `Products`, `Products/{id}` (PUT/DELETE), `Products/categories`
- `Inventory/materials`, `Inventory/materials/{id}` (PUT/DELETE), `Inventory/movements`, `Inventory/alerts`, `Inventory/suppliers`
- `Invoices`, `Invoices/{id}`, `Invoices/payments`, `Invoices/{id}` (DELETE)
- `Payments`
- `Technicians`, `Technicians/{id}` (PUT/DELETE)
- `WorkStages`, `WorkStages/{id}` (PUT/DELETE)
- `Reports/dashboard/{labId}`, `Reports/revenue/{labId}`
- `Labs/current` (GET/PUT)
- `Users` (GET with `search`, POST), `Users/{id}` (PUT/DELETE)
- `Roles` (GET/POST), `Roles/{id}` (PUT/DELETE)
- `Permissions` (GET permission catalog)

## Missing / not implemented endpoints
- Notifications: no backend endpoint; the navbar notification badge shows 0 and the dropdown shows "No data found".
- Refresh token: `/Auth/refresh` returns 501; frontend logs out on 401 instead.
- Payments/invoices have no delete/cancel endpoint for recorded payments; an invoice with payments cannot be deleted (backend rule). The UI disables the delete button for such invoices.
- Patient has no email/address/dentist relation in the API; `dentistName` is mapped from `clinicName`, and email/address are not editable.
- WorkStage has no description/color columns; both are derived client-side.
- Notification preferences in Settings are UI-only (no persistence endpoint).
- No endpoint for dashboard "activity log"; the feed is derived from dashboard `recentCases`/`overdueInvoices`/`stockAlerts`.

## Compatibility fixes
- All enum payloads are sent as **numeric values** (System.Text.Json in this backend binds enums by number; sending member names returns HTTP 400): case `priority`, case `status`, clinic `paymentTerms`, patient `gender`, material `materialType`, inventory `movementType`, payment `method`.
- Case statuses are mapped between frontend (`received`/`inProgress`/`onHold`/`qc`/`completed`/`delivered`/`cancelled`) and backend (`Received`/`InProgress`/`Rework`/`QC`/`Ready`/`Delivered`/`Cancelled`).
- Invoice statuses include `PartiallyPaid` → `partial`; payment methods include `BankTransfer`/`Cheque`/`CreditCard`.
- Gender `M/F/U` → `male/female/other`; unknown/missing gender maps to `other`.
- `mapCase` no longer duplicates `shadeCode` into the `material` field (the case DTO has no material).
- `EntityFormDialog` only seeds its fields on the closed→open transition; previously a parent re-render reset user input mid-edit.
- Edit dialogs now preserve real values for Dentist (`licenseNumber`, `isActive`), Patient (`clinicId`, `dateOfBirth`, `notes`), Product (`productCode`, `categoryID`, `turnaroundDays`, `requiresShade`), Material (`supplierID`, `unit`, `reorderQty`, `isActive`), Technician (`hourlyRate`, `hiredAt`), Clinic (`taxNumber`, `paymentTerms`, `creditLimit`) and Work Stage (`defaultDuration`, `isQCStage`).
- Case list status tabs now call the API with a numeric `status` filter instead of filtering only the first 100 rows locally.
- `app/.env` and `app/src/.env` both set to `http://localhost:5001/api`.

## Changed files (high level)
- **Frontend new:** `app/src/api/{client,types,mappers,services}.ts`, `app/src/auth/{AuthContext,ProtectedRoute}.tsx`, `app/src/components/common/{AsyncState,ConfirmDialog,EntityFormDialog}.tsx`, `app/src/hooks/useAsyncData.ts`, `app/.env`.
- **Frontend modified:** `app/src/{App,main}.tsx`, `app/src/components/layout/AppNavbar.tsx`, all 13 pages under `app/src/pages/`, `app/src/types/index.ts`, `app/src/i18n/locales/{en,ar}.json`, `app/src/.env`.
- **Frontend removed:** `app/src/data/{mock,api}.ts`, `app/src/services/{api,caseService,productService}.ts`.
- **Backend modified:** `API/Controllers/{Auth,Cases,Clinics,Inventory,Invoices,Products}Controller.cs`, `API/Program.cs`, `Application/DTOs/{Case,Dentist,Inventory,Patient,Product,Report,Technician}Dto.cs`, `Application/Features/{Auth,Cases,Inventory,Invoices,Products,Reports}/**`, `Domain/Entities/InvoiceLine.cs`, `Domain/Interfaces/Repositories/{ICase,IInvoice}Repository.cs`, `Infrastructure/Persistence/Configurations/UserConfiguration.cs`, `Infrastructure/Repositories/{Case,Invoice}Repository.cs`, `Infrastructure/Services/JwtService.cs`.
- **Backend new:** `API/Controllers/{Dentists,Labs,Patients,Payments,Technicians,WorkStages}Controller.cs`, `Application/DTOs/LookupDto.cs`, `Application/Features/{Auth/Commands/ChangePasswordCommand,Clinics/Commands/DeleteClinicCommand,Dentists,Inventory/Commands/InventoryMaintenanceCommands,Invoices/Commands/DeleteInvoiceCommand,Labs,Patients,Payments,Products/Commands/ProductMaintenanceCommands,Technicians,WorkStages}/**`, `Infrastructure/Persistence/Seeds/DemoDataSeeder.cs`.
- `FINAL_REPORT.md` (this file).
- All changes are currently uncommitted on `main`.

## Second pass — bug discovery & fixes

Backend:
- `ClinicsController.Update` sent `Application.DTOs.UpdateClinicCommand` (not an `IRequest`) → every clinic PUT returned 500; corrected to `Application.Features.Clinics.Commands.UpdateClinicCommand`.
- `ProductDto` lacked `CategoryID` and `GetProductsListQuery` never populated `CategoryName` (navigation not loaded); added `CategoryID`, populate it, and resolve `CategoryName` from `ProductCategories` (switched to `AsEnumerable()` projection so `TryGetValue` is allowed in the expression tree).
- `MaterialDto` lacked `SupplierID` and `GetMaterialsListQuery` never returned `MinStockLevel`, `ReorderQty`, `UnitCost`; added `SupplierID` to the DTO and populated all fields so the UI no longer shows zeros and edit no longer clears the supplier.

Frontend (edit-form data preservation):
- `EntityFormDialog` reset the form on every parent re-render (because `initialValues` is a fresh object each render); now seeds only on the closed→open transition via a `wasOpen` ref. Added `required` to `<select>`.
- Edit dialogs now seed real values for Dentist (`licenseNumber`, `isActive`), Patient (`clinicId`, `dateOfBirth`, `notes`), Product (`productCode`, `categoryID`, `turnaroundDays`, `requiresShade`), Material (`supplierID`, `unit`, `reorderQty`, `isActive`), Technician (`hourlyRate`, `hiredAt`), Clinic (`taxNumber`, `paymentTerms`, `creditLimit`) and Work Stage (`defaultDuration`, `isQCStage`).
- `mapCase` no longer duplicates `shadeCode` into `material`; patient gender maps `M/F/U` → `male/female/other` (unknown → other); added `patients.other` and `workStages.editStage` locale keys.
- Case list status filter is now sent to the API as a numeric `status` param; client-side search remains over the first 100 rows.
- Payments invoice dropdown now only shows invoices with `balance > 0`; Invoices delete button is disabled when `paid > 0` with an explanatory tooltip.
- All enum payloads are numeric (`priority`, `status`, `paymentTerms`, `gender`, `materialType`, `movementType`, `method`); removed the obsolete string `toBackend*` helpers.

Localization:
- Fully localized Settings, Login, Materials status/type labels, Products status, and field labels across all CRUD dialogs; localized confirm dialogs and async states; added ~30 new locale keys to both `en.json` and `ar.json`. `common.actions`/`common.description`/`common.notifications` keys added.
- Login form no longer ships pre-filled credentials.

## Build / test results (second pass)
- Backend: `dotnet build` succeeds with **0 errors** (AutoMapper `NU1903` and nullable warnings remain).
- Frontend: `npm run build` (`tsc -b && vite build`) succeeds with **0 errors**; bundle ~1.07 MB.
- Dev servers: backend on `http://localhost:5001`, frontend on `http://localhost:3000`.
- Live CRUD smoke test (login + authenticated HTTP against the running API) — all passed:
  - Lists: clinics, dentists, patients, products, materials, work stages, technicians, invoices, payments, lab settings.
  - Clinics: create → update → get → delete.
  - Dentists: create → update → delete.
  - Patients: create → update → delete.
  - Products: create → update → delete (category id/name verified).
  - Materials: create → update → movement IN → delete.
  - Work stages: create → update → delete.
  - Technicians: create → update → delete.
  - Cases: create → get → status update → delete.
  - Invoices: create → get → record payment → get (balance/status updated) → delete blocked by the "invoice has payments" rule (expected).
  - Labs: update current lab.
  - Reports: dashboard + monthly revenue.
- List projections verified: materials now return real `minStockLevel`/`reorderQty`/`unitCost`/`supplierID`; products return `categoryID` + `categoryName`; dentists/technicians return status, license, hourly rate and hire date.

## Third pass — user, role & permission management

### Backend
- `Application/Common/Security/PermissionCatalog.cs` (new) — single source of truth for permissions (`module.action`, 16 modules / 52 keys) plus the `*` full-access wildcard. `Normalize` drops unknown keys and collapses a set containing `*` to just `*`.
- `Application/DTOs/UserManagementDto.cs` (new) — `UserListDto`, `RoleDto`, `PermissionDto`, `PermissionGroupDto`.
- `Application/Features/Users/UserFeatures.cs` (new) — list (lab-scoped, optional search), create, update (optional password reset) and soft delete, with guards:
  - usernames unique per lab; role must exist and be active;
  - a `LabAdmin` cannot assign the `SysAdmin` role;
  - users cannot deactivate/delete their own account;
  - the last active administrator cannot be demoted or deleted.
- `Application/Features/Roles/RoleFeatures.cs` (new) — role list with user counts + permissions, permission catalog, create/update/delete. Built-in roles cannot be renamed or deleted; a role assigned to users cannot be deleted; `SysAdmin` is always forced to `["*"]`.
- `API/Controllers/{Users,Roles,Permissions}Controller.cs` (new) — `LabAdmin,SysAdmin` only, each action additionally guarded by `[Permission("...")]`.
- `Domain/Interfaces/Repositories/IUserRepository.cs` + `Infrastructure/Repositories/UserRepository.cs` — added `GetByLabAsync`, `GetByIdWithRoleAsync`, and role-permission helpers that read/write `AspNetRoleClaims` with `ClaimType = "permission"` (no schema migration).
- `LoginCommand` — returns `RoleName`, the real permission list, and updates `LastLogin`; rejects inactive users/roles.
- `JwtService` — emits the DB role name and one `permission` claim per permission (including `*`); `CurrentUserService` honours `*`.
- `DemoDataSeeder.EnsureRolePermissionsAsync` — idempotently seeds default permission claims for existing databases without overwriting customised roles (SysAdmin `*`, LabAdmin all, Receptionist 14, Technician 6, ClinicPortal 4, DentistPortal 2).
- `AuthDto.UserDto` — added `RoleName`.

### Frontend
- `app/src/pages/Users.tsx` (new) — searchable lab user table with create/edit dialogs (username, password, full name, email, role, active), optional password reset on edit, self-delete protection, confirm dialog, success/error banners.
- `app/src/pages/Roles.tsx` (new) — role cards (built-in badge, user count, permission count) and a create/edit dialog with a full permission matrix grouped by module plus a "Full access" wildcard toggle.
- `app/src/pages/Permissions.tsx` (new) — read-only roles × permissions matrix (16 groups, 52 permissions, 6 role columns, `*` shown as full access).
- `app/src/auth/access.ts` (new) — `isAdmin` (role name with a role-id fallback) and `hasPermission` helpers.
- `app/src/auth/AdminRoute.tsx` (new) — blocks direct access to the admin pages for non-admins.
- `AppSidebar` hides the admin links for non-admins; `App.tsx` registers `/users`, `/roles`, `/permissions` under `AdminRoute`.
- `app/src/api/{types,services}.ts` — user/role/permission DTOs and `usersService`, `rolesService`, `permissionsService`.
- `EntityFormDialog` — added a `password` field type and a localized empty-select placeholder.
- `en.json` / `ar.json` — ~70 new keys for the three screens, permission modules/actions and the access-denied panel.

### Endpoints added
- `GET /api/Users?search=`, `POST /api/Users`, `PUT /api/Users/{id}`, `DELETE /api/Users/{id}`
- `GET /api/Roles`, `POST /api/Roles`, `PUT /api/Roles/{id}`, `DELETE /api/Roles/{id}`
- `GET /api/Permissions`

### Design notes
- Permissions reuse Identity's existing `AspNetRoleClaims` table (`ClaimType = "permission"`), so no migration was needed.
- Roles are global (no `LabID`); users are scoped to the current user's lab from the JWT.
- Dev login remains `admin` / `Admin@123` / lab `1`; the login form starts empty.
- Sessions issued before this feature lack `permission` claims and receive 403 on the new controllers; a fresh login is required.

### Build / test results (third pass)
- Backend: `dotnet build` succeeds with **0 errors**.
- Frontend: `npm run build` succeeds with **0 errors**.
- Live API smoke test: login returns `roleName=LabAdmin` with 52 permissions; Users = 3, Roles = 6, permission catalog = 16 groups / 52 permissions.
- API CRUD round-trip: role create → user create → search → login as the new user (role + permissions verified) → user update + password reset → role rename + permission update → user delete → role delete; state restored to 3 users / 6 roles.
- Negative tests: self-delete → 400, built-in role delete → 400, LabAdmin assigning SysAdmin → 403.
- Browser checks: fresh login; `/users` lists users and shows a real `lastLogin` date after login; `/roles` cards + edit dialog (54 checkboxes, 16 groups); `/permissions` matrix (68 rows, 6 role columns) with **0 console errors**.
- UI round-trip: role create → edit → user create → user edit → user delete → role delete all succeeded. This exposed and fixed a bug where unchecking "Full access" left the `*` permission in the payload (the dialog now removes `*` when the toggle is cleared, and the backend collapses any set containing `*` to just `*`).

## Fourth pass — frontend & backend validation

### Frontend
- `app/src/components/common/EntityFormDialog.tsx` — added a reusable validation engine:
  - per-field rules: `required`, `min`, `max`, `minLength`, `maxLength`, `email`, `phone`, `pattern`/`patternMessage`, `dateNotPast`, `dateNotFuture`, `dateAfterToday`, and a custom `validate` callback;
  - validation runs on submit, on blur (once touched) and on change after the first error; the first invalid field receives focus;
  - localized field errors rendered under each input, with `aria-invalid`/`aria-describedby`; forms use `noValidate` so the browser does not pre-empt the localized messages.
- Field rules applied across Clinics, Dentists, Patients, Products, Materials, Technicians, Work Stages, Inventory movements, Invoices, Payments, Cases and Users (names, emails, phones, lengths, non-negative amounts, positive quantities, due dates strictly after today, dates of birth/hire dates not in the future).
- `Roles.tsx` — role name is validated (required, 2–100 chars) with inline error; `Settings.tsx` — lab profile fields (required name/owner, email, phone, lengths) and the password-change form (required fields, minimum 6 chars, confirmation match) now show field-level errors; `Login.tsx` — username/password required and lab id must be a positive number, with inline errors.
- `en.json` / `ar.json` — new `validation.*` keys (`required`, `email`, `phone`, `number`, `min`, `max`, `minLength`, `maxLength`, `pattern`, `invalidDate`, `afterToday`, `pastDate`, `futureDate`, `passwordMismatch`, `invalidLab`).

### Backend
- Added FluentValidation validators under `Application/Validators/` for: clinics (create/update), dentists, patients, technicians, products, materials, work stages, inventory movements, payments, lab settings, users (create/update), roles (create/update), change password, and case status updates.
- Rules cover required/trimmed text, minimum/maximum lengths, valid email, non-negative money/stock values, positive quantities, valid enum values, future-only due dates and non-future birth/hire dates.
- `API/Middlewares/ExceptionMiddleware.cs` — now maps FluentValidation's `ValidationException` (thrown by the MediatR pipeline) to a `400 ProblemDetails` response with an `errors` dictionary, matching the existing custom validation exception shape. This also fixes the pre-existing case where validation failures surfaced as `500`.

### Build / test results (fourth pass)
- Backend: `dotnet build` succeeds with **0 errors**.
- Frontend: `npm run build` succeeds with **0 errors**.
- API negative tests (15 requests): empty/invalid payloads for clinics, dentists, patients, technicians, products, materials, work stages, inventory movements, payments, lab settings, users, roles, change-password, invalid case status and invalid email/negative credit limit all return **400** with an `errors` field.
- API positive tests: clinic create → update → delete, product create → delete, work stage create → delete and role create → delete all still succeed.
- Browser checks: empty login submit shows the Arabic required-field messages; the new-clinic dialog blocks an empty name and shows email/phone format errors; **0 console errors**.

## Incomplete work
- Cases search text is still filtered client-side over the first 100 rows; the status filter is server-side. Full server-side search/debounce can be added later.
- Inventory transactions view is not a separate page; movements can be recorded via the "Adjust Stock" dialog and are not listed in the UI.
- Notification preferences switches are not persisted (no endpoint).
- Permission claims are enforced on the new admin controllers, but the rest of the API still relies on role checks; broader per-endpoint `[Permission]` gating and permission-based UI hiding for non-admin modules can be extended later.

## Fifth pass - pricing, notifications, refresh tokens, backups, quick wins (commit 25defb8)

### Technician pricing (4 entities)
- `CaseType`, `TechnicianPricingPolicy`, `CaseStageLog`, and the reused `WorkStageType` (documented as the "WorkflowStages" entity) implement the pricing structure; `Case` gained optional `CaseTypeID` and `TechnicianWageCap`, `CaseStep` gained rework fields.
- `TechnicianPricingService` resolves policy priority: technician + case type + stage, then technician + stage, then the stage default. Supports percentage or fixed wages, per-tooth or per-case units, net-invoice-after-discount or list-price bases, per-case wage caps, and a rework factor (lab fault = 0, clinic/patient fault = 1, unknown = 0.5, optional manual override).
- The calculated amount is snapshotted into `CaseStageLog` when a step is completed, and accrued only when the case reaches `Ready` or `Delivered`; later policy changes do not affect prior cases.
- API: `api/CaseTypes` (CRUD) and `api/Pricing` (policy CRUD, preview, per-case wage summary), guarded by `caseTypes.*` / `pricing.*` permissions. UI: new `/pricing` page plus case type / wage cap fields on case creation and a rework/fault selector on steps.

### Notifications
- Persisted `NotificationPreference` per user and notification type, with list, unread count, mark-read, mark-all-read and preferences GET/PUT endpoints in `api/Notifications`.
- `NotificationService` skips persistence when the target user disabled in-app notifications for that type. The navbar has a notification dropdown; Settings now persists preferences.

### Refresh tokens
- Refresh tokens are persisted and rotated on refresh; logout/revoke endpoint added. The frontend uses a single-flight refresh interceptor and updates stored credentials on rotation.

### Backups
- `SqlBackupService` runs SQL Server native backups (`BACKUP DATABASE ... WITH INIT`), lists/deletes files, and enforces retention. `BackupBackgroundService` runs it on `Backup:IntervalMinutes`; `api/Backups` exposes list/run/delete under `backups.*` permissions. See `docs/backup-restore.md`.

### Quick wins
- Removed the unused AutoMapper package (16.2.0 carried high-severity advisories) and deleted its empty profile; deleted the stale duplicate `DentalLabSaaS_Backend/dental-lab-frontend` folder; added an SVG favicon; split the frontend bundle with lazy routes and Vite `manualChunks` (charts 338 kB, react 230 kB, vendor 207 kB, index 98 kB).
- Added EF migration `20261206223828_Phase8_Pricing_Notifications_Backups` and idempotent demo seeding for case types, pricing policies and permissions.

### Build / test results (fifth pass)
- Backend: `dotnet build` succeeds with **0 errors** (remaining warnings are pre-existing plus `NU1900` because nuget.org was unreachable offline).
- Frontend: `npm run build` succeeds with code splitting.
- API smoke tests: login (104 permissions), 5 case types, 7 policies (priority 3:1, 1:6), notifications/unread/preferences, refresh rotation, backup run, preview 12% x 850 = 102, lab-fault rework = 0, step completion creates a pending 42.50 log, and `Ready` accrues it.
- Browser smoke: Arabic login, `/pricing` renders policies and case types, Settings shows 7 notification types, navbar dropdown lists notifications and clears the badge on mark-all-read; **0 console errors**.

### Still incomplete
- Automated tests and CI were not added in this pass.
- The seeder does not backfill `CaseTypeID` on pre-existing cases, so historical cases keep using technician/stage/default policies.

## Sixth pass - realtime notifications and audience rules (phase 9)

### Realtime delivery
- Added a SignalR hub at `/hubs/notifications` with JWT authentication (token passed through the `access_token` query string for WebSocket transports). Each connection joins its lab and role groups; personal events are sent with `Clients.User(userId)`.
- `INotificationRealtimePublisher` / `SignalRNotificationPublisher` publish `notification`, `notificationRead` and `allRead` events from the domain service, so the API keeps working even when no client is connected.
- The frontend now has a `NotificationProvider` (in `app/src/notifications/NotificationProvider.tsx`) that connects with `@microsoft/signalr`, reconnects automatically, updates the bell badge and dropdown from events, shows a toast for every new notification, and keeps the previous 60-second poll as a fallback while disconnected.
- `AppNavbar` was refactored to consume the provider instead of polling; `<Toaster />` is mounted once in `main.tsx`.

### Per-user notifications
- Notifications are now stored per user (`UserID` is required by every query). Existing lab-wide rows (`UserID = NULL`) are fanned out to each active lab user by the `Phase9_Notification_Rules` migration, preserving each user's independent read state.
- Notification templates: `TemplateKey` + `TemplateData` (JSON) were added; producers for case ready, case due, low stock/out of stock, payment received, rework request and invoice overdue send structured data. The UI translates the templates into Arabic/English, with the stored title/body as a fallback.
- `NotificationScanWorker` periodically emits `CaseDue` and `InvoiceOverdue` notifications with a daily `DedupeKey` (`case-due:{id}:{yyyyMMdd}`, `invoice-overdue:{id}:{yyyyMMdd}`) and a filtered unique index prevents duplicates.

### Notification rules
- New entities `NotificationRule` and `NotificationRuleTarget` select an audience per event: all users, a role, a specific user, or a permission. Rules can be active/inactive, critical (bypasses a user's in-app mute), and expose channel flags; email/SMS/WhatsApp sending is intentionally deferred to the next release.
- `api/NotificationRules` provides list, metadata (roles/users/permissions), create, update and delete under the new `notifications.manage` permission. LabAdmin receives the permission automatically through the existing role-claim merge.
- Default rules are seeded idempotently for every lab (7 events, permission-based audiences). When a lab has no rules, `NotificationService` falls back to the same permission map.
- New admin page `/notification-rules` with create/edit dialog, multi-target audience editor, delete confirmation, and a "Send test" action; the sidebar entry is hidden unless the user has `notifications.manage` (or is an admin), and `PermissionRoute` blocks direct URL access.

### Build / test results (sixth pass)
- Backend: `dotnet build` succeeds with **0 errors** (only pre-existing warnings and `NU1900` while nuget.org is unreachable).
- Frontend: `npm run build` succeeds with the new `NotificationRules` chunk.
- Migration `20261207004333_Phase9_Notification_Rules` applied to `DentalLabSaaS5`; the backfill left **0** `UserID = NULL` rows.
- API smoke tests: login returns `notifications.manage`; 7 default rules and 105 permissions are exposed; rule create/update/delete works and resolves display names; SignalR negotiate succeeds with WebSockets/SSE/long polling.
- Fan-out check: 6 overdue cases produced 6 rows for each of the 6 lab users.
- Browser smoke: login, `/notification-rules` renders the 7 rules in Arabic, "Send test" produces both the success toast and the realtime toast, the bell dropdown shows translated template text, mark-all-read clears the badge, and the database shows 0 unread for the admin.
- Remaining console noise: React StrictMode stops the first SignalR connection during negotiation on mount (`The connection was stopped during negotiation`); the second mount connects normally and realtime delivery works.

## Seventh pass - product-based pricing and per-item routing (phase 10)

### Pricing model
- `TechnicianPricingPolicy` now targets `ProductCategoryID` or `ProductID` (mutually exclusive) instead of `CaseTypeID`. `CaseType` remains an administrative label on the case and no longer participates in wage calculation.
- Resolution priority: technician + product (12), technician + category (10), technician (8), product (4), category (2), stage default (0), still honoring active flag, effective dates and overlap validation.
- `TechnicianPricingService` resolves the policy per case item (through `CaseStep.ItemID`) and computes the base from that item's list price or its invoice line (proportional allocation when no dedicated line). Per-tooth quantity uses the item's tooth numbers.
- `PricingPreviewRequest` accepts `CaseItemID` and the preview returns the resolved item, product, category and policy level.

### Per-product routing
- New `ProductStage` entity with `GET/PUT /api/Products/{id}/stages` and a "Stages" dialog on the Products page. Products without a route keep using every lab stage.
- Case creation (manual or accepted request) generates `CaseStep` rows per `CaseItem` from the product route, each linked to its item.
- Fixed the legacy `CaseSteps` shadow foreign key (`CaseItemItemID` → `ItemID`) and linked `CaseStageLogs` to `CaseItemID`.

### Migration
- `Phase10_Product_Routing_Pricing`: backfills `CaseSteps.ItemID` from `CaseItemItemID` before dropping the shadow column, links existing wage logs to their items, maps legacy case-type policies to matching products by name, and deactivates unmatched or duplicate policies. `CaseStageLogs.CaseTypeID` stays as historical data only.
- Applied to `DentalLabSaaS5`: 60/60 steps linked, 1/1 wage log linked, policy 7 mapped to Zirconia Crown.

### Verification
- Backend build succeeds with **0 errors**; frontend build succeeds.
- API: a two-item case produced 2 steps for the routed product and 6 for the default product; preview resolved Technician+Product+Stage (fixed 150) for Zirconia and Category+Stage (20%) over StageDefault (12%) for PFM; completing a step wrote a `CaseStageLog` with `CaseItemID` and `PolicyID`.
- Browser: the pricing page renders product scopes in Arabic, the policy dialog shows/hides the category or product field by scope, and the product stages dialog lists and saves a route.

### Case screens
- Case details now group production steps by product (case item), so each product's workflow and technician assignment is shown separately.
- The new-case dialog edits multiple product items in one case (product, teeth, shade, quantity, unit price); every item generates its own steps from its product route.
- Verified in the browser: a two-product case was created from the UI and stored with one item row and six steps per product.

