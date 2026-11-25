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
- 403 responses are surfaced as a readable error message by the page (`getErrorMessage`); no role-based menu hiding is implemented.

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

## Incomplete work
- Cases search text is still filtered client-side over the first 100 rows; the status filter is server-side. Full server-side search/debounce can be added later.
- Inventory transactions view is not a separate page; movements can be recorded via the "Adjust Stock" dialog and are not listed in the UI.
- Notification preferences switches are not persisted (no endpoint).
- No role-based UI gating; unauthorized actions return 403 from the API and are shown as errors.
