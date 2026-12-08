using Application.Common.Security;
using Application.Common.Shades;
using Domain.Entities;
using Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Seeds
{
    /// <summary>
    /// Idempotent development-only seed data so the UI can be exercised against the real API.
    /// It never overwrites existing tenant data and is only invoked in the Development environment.
    /// </summary>
    public static class DemoDataSeeder
    {
        public const string AdminUserName = "admin";
        public const string AdminPassword = "Admin@123";

        public static async Task SeedAsync(ApplicationDbContext context)
        {
            if (await context.Labs.AnyAsync())
            {
                // Existing databases still need the built-in roles, permission claims, lookups and portal users.
                await EnsureBuiltInRolesAsync(context);
                await EnsureRolePermissionsAsync(context);
                await EnsureShadesAsync(context);
                await EnsureUnitsAsync(context);
                await EnsureCashAccountsAsync(context);
                await EnsureExpenseCategoriesAsync(context);
                await MigratePaymentsToCashAsync(context);
                await EnsureClinicBalancesAsync(context);
                await EnsurePortalUsersAsync(context);
                await EnsureCaseTypesAndPricingAsync(context);
                await EnsureNotificationRulesAsync(context);
                return; // Never seed an already-used database.
            }

            var now = DateTime.UtcNow;
            var today = DateTime.Today;

            var roles = new[]
            {
                NewRole(UserRole.LabAdmin),
                NewRole(UserRole.Technician),
                NewRole(UserRole.Receptionist),
                NewRole(UserRole.ClinicPortal),
                NewRole(UserRole.DentistPortal),
                NewRole(UserRole.SysAdmin),
                NewRole(UserRole.QualityControl),
                NewRole(UserRole.Accountant),
                NewRole(UserRole.Storekeeper),
                NewRole(UserRole.DeliveryDriver)
            };
            context.Roles.AddRange(roles);

            var lab = new Lab
            {
                LabCode = "DEMO001",
                LabName = "Zamzami Dental Lab",
                OwnerName = "Dr. Zamzami",
                Phone = "+966 11 234 5678",
                Email = "info@zamzamidental.example",
                Address = "King Fahd Road, Riyadh",
                Country = "Saudi Arabia",
                City = "Riyadh",
                SubscriptionPlan = SubscriptionPlan.Pro,
                SubscriptionExpiry = today.AddMonths(12),
                IsActive = true
            };
            context.Labs.Add(lab);
            await context.SaveChangesAsync(); // Roles use identity ids; read them back before creating users.

            await EnsureRolePermissionsAsync(context);

            var passwordHash = BCrypt.Net.BCrypt.HashPassword(AdminPassword);
            var users = new[]
            {
                NewUser(lab, roles[0], AdminUserName, "Lab Administrator", "admin@zamzamidental.example", passwordHash, now),
                NewUser(lab, roles[1], "technician", "Lab Technician", "tech@zamzamidental.example", passwordHash, now),
                NewUser(lab, roles[2], "reception", "Receptionist", "reception@zamzamidental.example", passwordHash, now)
            };
            context.Users.AddRange(users);

            var clinics = new[]
            {
                new Clinic { Lab = lab, ClinicName = "Al Noor Dental Clinic", ContactPerson = "Dr. Sarah Ali", Phone = "+966 11 111 1111", Email = "contact@alnoor.example", Address = "Olaya St, Riyadh", PaymentTerms = PaymentTerms.Net30, CreditLimit = 20000, IsActive = true },
                new Clinic { Lab = lab, ClinicName = "City Dental Center", ContactPerson = "Dr. Ahmed Khan", Phone = "+966 11 222 2222", Email = "contact@citydental.example", Address = "Tahlia St, Jeddah", PaymentTerms = PaymentTerms.Net15, CreditLimit = 15000, IsActive = true },
                new Clinic { Lab = lab, ClinicName = "Family Dental Care", ContactPerson = "Dr. Mona Hassan", Phone = "+966 11 333 3333", Email = "contact@familydental.example", Address = "King Abdullah St, Dammam", PaymentTerms = PaymentTerms.Net60, CreditLimit = 10000, IsActive = true }
            };
            context.Clinics.AddRange(clinics);

            var dentists = new[]
            {
                new Dentist { Lab = lab, Clinic = clinics[0], FirstName = "Sarah", LastName = "Ali", Specialty = "Prosthodontics", Phone = "+966 50 111 1111", Email = "sarah@alnoor.example", LicenseNumber = "DEN-1001", IsActive = true },
                new Dentist { Lab = lab, Clinic = clinics[1], FirstName = "Ahmed", LastName = "Khan", Specialty = "General Dentistry", Phone = "+966 50 222 2222", Email = "ahmed@citydental.example", LicenseNumber = "DEN-1002", IsActive = true },
                new Dentist { Lab = lab, Clinic = clinics[2], FirstName = "Mona", LastName = "Hassan", Specialty = "Endodontics", Phone = "+966 50 333 3333", Email = "mona@familydental.example", LicenseNumber = "DEN-1003", IsActive = true },
                new Dentist { Lab = lab, Clinic = clinics[0], FirstName = "Omar", LastName = "Nasser", Specialty = "Oral Surgery", Phone = "+966 50 444 4444", Email = "omar@alnoor.example", LicenseNumber = "DEN-1004", IsActive = true }
            };
            context.Dentists.AddRange(dentists);
            await context.SaveChangesAsync();

            var patients = new[]
            {
                NewPatient(lab, clinics[0], "Noura", "Al-Salem", Gender.F, today.AddYears(-32), "+966 55 100 1000"),
                NewPatient(lab, clinics[0], "Khalid", "Al-Otaibi", Gender.M, today.AddYears(-45), "+966 55 200 2000"),
                NewPatient(lab, clinics[1], "Layla", "Mansour", Gender.F, today.AddYears(-27), "+966 55 300 3000"),
                NewPatient(lab, clinics[1], "Yousef", "Al-Harbi", Gender.M, today.AddYears(-51), "+966 55 400 4000"),
                NewPatient(lab, clinics[2], "Hana", "Qureshi", Gender.F, today.AddYears(-38), "+966 55 500 5000"),
                NewPatient(lab, clinics[2], "Faisal", "Al-Dosari", Gender.M, today.AddYears(-29), "+966 55 600 6000")
            };
            context.Patients.AddRange(patients);

            var categories = new[]
            {
                new ProductCategory { Lab = lab, CategoryName = "Crowns", Description = "Single unit crowns" },
                new ProductCategory { Lab = lab, CategoryName = "Bridges", Description = "Fixed partial dentures" },
                new ProductCategory { Lab = lab, CategoryName = "Dentures", Description = "Removable prosthetics" },
                new ProductCategory { Lab = lab, CategoryName = "Implants", Description = "Implant abutments and crowns" },
                new ProductCategory { Lab = lab, CategoryName = "Orthodontics", Description = "Aligners and retainers" }
            };
            context.ProductCategories.AddRange(categories);

            var units = DefaultUnits(lab);
            context.Units.AddRange(units);

            var products = new[]
            {
                NewProduct(lab, categories[0], units[0], "CRN-ZIR", "Zirconia Crown", "Zirconia", 850, 4),
                NewProduct(lab, categories[0], units[0], "CRN-PFM", "PFM Crown", "Metal-Ceramic", 550, 5),
                NewProduct(lab, categories[0], units[0], "CRN-E-max", "E-max Crown", "Lithium Disilicate", 750, 4),
                NewProduct(lab, categories[1], units[0], "BRD-3U", "3-Unit Bridge", "Zirconia", 2100, 7),
                NewProduct(lab, categories[2], units[0], "DEN-FULL", "Full Denture", "Acrylic", 1200, 8),
                NewProduct(lab, categories[2], units[0], "DEN-PART", "Partial Denture", "Acrylic/Metal", 1500, 8),
                NewProduct(lab, categories[3], units[0], "IMP-ABT", "Implant Abutment", "Titanium", 950, 6),
                NewProduct(lab, categories[4], units[0], "ORT-ALN", "Clear Aligner", "Thermoplastic", 1800, 10)
            };
            context.Products.AddRange(products);

            var suppliers = new[]
            {
                new Supplier { Lab = lab, SupplierName = "Dental Materials Co.", ContactPerson = "Mr. Rashed", Phone = "+966 11 444 4444", Email = "sales@dentalmat.example", IsActive = true },
                new Supplier { Lab = lab, SupplierName = "Ceramics International", ContactPerson = "Ms. Lina", Phone = "+966 11 555 5555", Email = "info@ceramics.example", IsActive = true }
            };
            context.Suppliers.AddRange(suppliers);

            var materials = new[]
            {
                NewMaterial(lab, suppliers[0], "Zirconia Blank 98mm", MaterialType.Zirconia, units[0], 18, 10, 5, 420, today.AddDays(-12)),
                NewMaterial(lab, suppliers[1], "E-max Press Ingot", MaterialType.Ceramic, units[0], 24, 8, 5, 180, today.AddDays(-20)),
                NewMaterial(lab, suppliers[0], "Acrylic Resin Powder", MaterialType.Resin, units[1], 6, 8, 4, 95, today.AddDays(-30)),
                NewMaterial(lab, suppliers[0], "Impression Material", MaterialType.Impression, units[5], 15, 5, 3, 120, today.AddDays(-5)),
                NewMaterial(lab, suppliers[1], "Casting Alloy", MaterialType.Metal, units[2], 450, 100, 100, 2.5m, today.AddDays(-16)),
                NewMaterial(lab, suppliers[0], "Wax Blocks", MaterialType.Wax, units[5], 2, 6, 4, 45, today.AddDays(-40))
            };
            context.Materials.AddRange(materials);

            var technicians = new[]
            {
                new Technician { Lab = lab, FirstName = "Mohammed", LastName = "Al-Farsi", Specialization = "Zirconia & Milling", HourlyRate = 45, Phone = "+966 55 700 7000", IsActive = true, HiredAt = today.AddYears(-4) },
                new Technician { Lab = lab, FirstName = "Priya", LastName = "Sharma", Specialization = "Ceramics & Finishing", HourlyRate = 40, Phone = "+966 55 800 8000", IsActive = true, HiredAt = today.AddYears(-3) },
                new Technician { Lab = lab, FirstName = "Ibrahim", LastName = "Al-Sayed", Specialization = "Removable Prosthetics", HourlyRate = 35, Phone = "+966 55 900 9000", IsActive = true, HiredAt = today.AddYears(-2) }
            };
            context.Technicians.AddRange(technicians);

            var stages = new[]
            {
                new WorkStageType { Lab = lab, StageName = "Model & Die", DefaultDuration = 45, SortOrder = 1 },
                new WorkStageType { Lab = lab, StageName = "Wax-up", DefaultDuration = 60, SortOrder = 2 },
                new WorkStageType { Lab = lab, StageName = "Milling / Casting", DefaultDuration = 120, SortOrder = 3 },
                new WorkStageType { Lab = lab, StageName = "Finishing & Polishing", DefaultDuration = 90, SortOrder = 4 },
                new WorkStageType { Lab = lab, StageName = "Quality Control", DefaultDuration = 30, SortOrder = 5, IsQCStage = true },
                new WorkStageType { Lab = lab, StageName = "Packing & Delivery", DefaultDuration = 15, SortOrder = 6 }
            };
            context.WorkStageTypes.AddRange(stages);
            await context.SaveChangesAsync();

            await EnsureCaseTypesAndPricingAsync(context);
            var seedCaseTypes = await context.CaseTypes
                .Where(t => t.LabID == lab.LabID && !t.IsDeleted)
                .OrderBy(t => t.CaseTypeID)
                .ToListAsync();

            var caseStatuses = new[]
            {
                CaseStatus.Received, CaseStatus.InProgress, CaseStatus.InProgress, CaseStatus.QC,
                CaseStatus.Ready, CaseStatus.Delivered, CaseStatus.Delivered, CaseStatus.Rework,
                CaseStatus.InProgress, CaseStatus.Cancelled
            };
            var priorities = new[] { Priority.Normal, Priority.High, Priority.Normal, Priority.Urgent, Priority.Normal, Priority.Low, Priority.Normal, Priority.High, Priority.Normal, Priority.Low };

            for (var i = 0; i < caseStatuses.Length; i++)
            {
                var clinic = clinics[i % clinics.Length];
                var dentist = dentists[i % dentists.Length];
                var patient = patients[i % patients.Length];
                var product = products[i % products.Length];
                var received = today.AddDays(-18 + i * 2);
                var dueDate = received.AddDays(product.TurnaroundDays);
                var status = caseStatuses[i];

                var labCase = new Case
                {
                    Lab = lab,
                    Clinic = clinic,
                    Dentist = dentist,
                    Patient = patient,
                    CaseNumber = $"CASE-2026-{i + 1:000}",
                    ReceivedDate = received,
                    DueDate = dueDate,
                    DeliveredDate = status == CaseStatus.Delivered ? dueDate.AddDays(-1) : null,
                    Priority = priorities[i],
                    Status = status,
                    ClinicalNotes = $"Clinical notes for {patient.FirstName} {patient.LastName}.",
                    SpecialInstructions = i % 3 == 0 ? "Please match the shade carefully." : null,
                    ImpressionType = i % 2 == 0 ? "Digital Scan" : "Alginate",
                    CaseTypeID = seedCaseTypes.Count > 0
                        ? seedCaseTypes[i % seedCaseTypes.Count].CaseTypeID
                        : null,
                    TechnicianWageCap = i % 4 == 0 ? 300 : null,
                    CreatedByUser = users[2],
                    TotalPrice = product.BasePrice,
                    TotalCost = Math.Round(product.BasePrice * 0.4m, 2)
                };
                context.Cases.Add(labCase);

                var item = new CaseItem
                {
                    Case = labCase,
                    Product = product,
                    ToothNumbers = i % 2 == 0 ? "16" : "24,25",
                    ShadeNote = i % 3 == 0 ? "A2" : null,
                    Quantity = (byte)(i % 4 == 0 ? 2 : 1),
                    UnitPrice = product.BasePrice,
                    SortOrder = 1
                };
                context.CaseItems.Add(item);

                var completedThrough = status switch
                {
                    CaseStatus.Received => 0,
                    CaseStatus.InProgress => 2,
                    CaseStatus.QC => 4,
                    CaseStatus.Ready => 5,
                    CaseStatus.Delivered => 6,
                    CaseStatus.Rework => 3,
                    _ => 1
                };

                for (var s = 0; s < stages.Length; s++)
                {
                    var done = s < completedThrough;
                    var step = new CaseStep
                    {
                        Case = labCase,
                        CaseItem = item,
                        StageType = stages[s],
                        Technician = done ? technicians[s % technicians.Length] : null,
                        Status = done ? StepStatus.Done : StepStatus.Pending,
                        StartedAt = done ? received.AddHours(s * 3) : null,
                        CompletedAt = done ? received.AddHours(s * 3 + (stages[s].DefaultDuration ?? 60) / 60.0) : null,
                        QCPassed = stages[s].IsQCStage && done ? true : null,
                        Remarks = done && stages[s].IsQCStage ? "Shade and fit verified." : null
                    };
                    context.CaseSteps.Add(step);
                }
            }
            await context.SaveChangesAsync();

            var invoiceSpecs = new[]
            {
                (0, InvoiceStatus.Paid, 1m),
                (1, InvoiceStatus.PartiallyPaid, 0.5m),
                (2, InvoiceStatus.Sent, 0m),
                (4, InvoiceStatus.Paid, 1m),
                (5, InvoiceStatus.Overdue, 0m)
            };
            var cases = await context.Cases.OrderBy(c => c.CaseID).ToListAsync();

            for (var i = 0; i < invoiceSpecs.Length; i++)
            {
                var (caseIndex, status, paidRatio) = invoiceSpecs[i];
                var labCase = cases[caseIndex];
                var clinic = clinics[i % clinics.Length];
                var subTotal = labCase.TotalPrice;
                var tax = Math.Round(subTotal * 0.15m, 2);
                var paid = Math.Round((subTotal + tax) * paidRatio, 2);

                var invoice = new Invoice
                {
                    Lab = lab,
                    Clinic = clinic,
                    InvoiceNumber = $"INV-2026-{i + 1:000}",
                    InvoiceDate = today.AddDays(-15 + i * 3),
                    DueDate = today.AddDays(15 + i * 3),
                    PeriodStart = today.AddDays(-30),
                    PeriodEnd = today,
                    SubTotal = subTotal,
                    TaxAmount = tax,
                    AmountPaid = paid,
                    Status = status,
                    Notes = status == InvoiceStatus.Overdue ? "Follow-up required." : null,
                    SentAt = status == InvoiceStatus.Draft ? null : today.AddDays(-14 + i * 3),
                    CreatedByUser = users[2]
                };
                context.Invoices.Add(invoice);

                context.InvoiceLines.Add(new InvoiceLine
                {
                    Invoice = invoice,
                    Case = labCase,
                    Description = $"{labCase.CaseNumber} - {products[caseIndex % products.Length].ProductName}",
                    Quantity = 1,
                    UnitPrice = subTotal,
                    DiscountPct = 0,
                    LineTotal = subTotal,
                    SortOrder = 1
                });

                if (paid > 0)
                {
                    context.Payments.Add(new Payment
                    {
                        Lab = lab,
                        Invoice = invoice,
                        PaymentDate = invoice.InvoiceDate.AddDays(3),
                        Amount = paid,
                        Method = i % 2 == 0 ? PaymentMethod.BankTransfer : PaymentMethod.Cash,
                        Reference = $"PAY-REF-{i + 1:000}",
                        ReceivedByUser = users[2]
                    });
                }
            }

            context.StockAlerts.AddRange(
                new StockAlert { Lab = lab, Material = materials[2], AlertType = AlertType.LowStock, IsResolved = false },
                new StockAlert { Lab = lab, Material = materials[5], AlertType = AlertType.LowStock, IsResolved = false });

            foreach (var clinic in clinics)
                clinic.BalanceDue = await context.Invoices
                    .Where(v => v.ClinicID == clinic.ClinicID)
                    .SumAsync(v => v.AmountPaid < v.SubTotal + v.TaxAmount - v.DiscountAmount
                        ? v.SubTotal + v.TaxAmount - v.DiscountAmount - v.AmountPaid
                        : 0);

            await context.SaveChangesAsync();

            // Lookups and portal accounts are also created for older databases by the
            // early-return path above; here we ensure they exist before demo requests.
            await EnsureShadesAsync(context);
            await EnsurePortalUsersAsync(context);
            await EnsureCashAccountsAsync(context);
            await EnsureExpenseCategoriesAsync(context);
            await MigratePaymentsToCashAsync(context);
            await EnsureNotificationRulesAsync(context);
            await SeedCaseRequestsAsync(context, lab, clinics, dentists, patients, products, cases, users);
        }

        /// <summary>Creates a small set of demo requests covering every request status.</summary>
        private static async Task SeedCaseRequestsAsync(
            ApplicationDbContext context,
            Lab lab,
            Clinic[] clinics,
            Dentist[] dentists,
            Patient[] patients,
            Product[] products,
            List<Case> cases,
            User[] staffUsers)
        {
            if (await context.CaseRequests.AnyAsync()) return;

            var shades = await context.ShadeGuides.OrderBy(s => s.ShadeID).ToListAsync();
            if (shades.Count == 0) return;

            var dentistUser = await context.Users.FirstOrDefaultAsync(u => u.UserName == "dentist");
            var clinicUser = await context.Users.FirstOrDefaultAsync(u => u.UserName == "clinic");
            var admin = staffUsers[0];
            var today = DateTime.Today;
            var year = today.Year;

            var requests = new List<CaseRequest>
            {
                new()
                {
                    Lab = lab,
                    RequestNumber = $"REQ-{lab.LabID:D3}-{year}-00001",
                    Clinic = clinics[0],
                    Dentist = dentists[0],
                    Patient = patients[0],
                    RequestedByUser = dentistUser ?? admin,
                    SubmittedAt = DateTime.Now.AddDays(-2),
                    DueDate = today.AddDays(5),
                    Priority = Priority.High,
                    ImpressionType = "Digital Scan",
                    ClinicalNotes = "Patient prefers a natural shade. Please match the adjacent teeth.",
                    SpecialInstructions = "Deliver before the weekend if possible.",
                    Status = CaseRequestStatus.Submitted,
                    Items =
                    {
                        new CaseRequestItem
                        {
                            Product = products[0],
                            ToothNumbers = "16",
                            Shade = shades.First(s => s.ShadeCode == "A2"),
                            ShadeNote = "A2",
                            Quantity = 1,
                            UnitPrice = products[0].BasePrice,
                            SortOrder = 1
                        },
                        new CaseRequestItem
                        {
                            Product = products[1],
                            ToothNumbers = "24,25",
                            Shade = shades.First(s => s.ShadeCode == "A3"),
                            ShadeNote = "A3",
                            Quantity = 1,
                            UnitPrice = products[1].BasePrice,
                            SortOrder = 2
                        }
                    }
                },
                new()
                {
                    Lab = lab,
                    RequestNumber = $"REQ-{lab.LabID:D3}-{year}-00002",
                    Clinic = clinics[1],
                    Dentist = dentists[1],
                    Patient = patients[2],
                    RequestedByUser = clinicUser ?? admin,
                    SubmittedAt = DateTime.Now.AddDays(-1),
                    DueDate = today.AddDays(3),
                    Priority = Priority.Urgent,
                    ImpressionType = "Alginate",
                    ClinicalNotes = "Three-unit bridge, please verify bite registration.",
                    Status = CaseRequestStatus.Submitted,
                    Items =
                    {
                        new CaseRequestItem
                        {
                            Product = products[3],
                            ToothNumbers = "14,15,16",
                            Shade = shades.First(s => s.ShadeCode == "A3.5"),
                            ShadeNote = "A3.5",
                            Quantity = 1,
                            UnitPrice = products[3].BasePrice,
                            SortOrder = 1
                        }
                    }
                },
                new()
                {
                    Lab = lab,
                    RequestNumber = $"REQ-{lab.LabID:D3}-{year}-00003",
                    Clinic = clinics[2],
                    Dentist = dentists[2],
                    Patient = patients[4],
                    RequestedByUser = clinicUser ?? admin,
                    SubmittedAt = DateTime.Now.AddDays(-6),
                    DueDate = today.AddDays(-1),
                    Priority = Priority.Normal,
                    ImpressionType = "Silicone",
                    Status = CaseRequestStatus.Rejected,
                    RejectionReason = "The impression is incomplete and the shade photo is missing. Please resubmit.",
                    ReviewedByUser = admin,
                    ReviewedAt = DateTime.Now.AddDays(-5),
                    Items =
                    {
                        new CaseRequestItem
                        {
                            Product = products[4],
                            ToothNumbers = "all",
                            Shade = shades.First(s => s.ShadeCode == "B2"),
                            ShadeNote = "B2",
                            Quantity = 1,
                            UnitPrice = products[4].BasePrice,
                            SortOrder = 1
                        }
                    }
                },
                new()
                {
                    Lab = lab,
                    RequestNumber = $"REQ-{lab.LabID:D3}-{year}-00004",
                    Clinic = clinics[0],
                    Dentist = dentists[0],
                    Patient = patients[1],
                    RequestedByUser = dentistUser ?? admin,
                    SubmittedAt = DateTime.Now.AddDays(-10),
                    DueDate = today.AddDays(2),
                    Priority = Priority.Normal,
                    ImpressionType = "Digital Scan",
                    Status = CaseRequestStatus.Accepted,
                    ReviewedByUser = admin,
                    ReviewedAt = DateTime.Now.AddDays(-9),
                    CaseID = cases[0].CaseID,
                    Items =
                    {
                        new CaseRequestItem
                        {
                            Product = products[0],
                            ToothNumbers = "11",
                            Shade = shades.First(s => s.ShadeCode == "A1"),
                            ShadeNote = "A1",
                            Quantity = 1,
                            UnitPrice = products[0].BasePrice,
                            SortOrder = 1
                        }
                    }
                }
            };

            context.CaseRequests.AddRange(requests);
            await context.SaveChangesAsync();
        }

        /// <summary>
        /// Creates any built-in role that is missing from the database. Older installations
        /// were seeded before the QC, Accountant, Storekeeper and Delivery roles existed, so
        /// this keeps the role list aligned with <see cref="UserRole"/> without touching
        /// existing or customised roles.
        /// </summary>
        public static async Task EnsureBuiltInRolesAsync(ApplicationDbContext context)
        {
            var existingNames = (await context.Roles
                    .Where(r => !r.IsDeleted)
                    .Select(r => r.Name)
                    .ToListAsync())
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => name!)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var now = DateTime.UtcNow;
            var added = false;

            foreach (var role in Enum.GetValues<UserRole>())
            {
                var name = role.ToString();
                if (existingNames.Contains(name)) continue;

                context.Roles.Add(new Role
                {
                    Name = name,
                    NormalizedName = name.ToUpperInvariant(),
                    ConcurrencyStamp = Guid.NewGuid().ToString(),
                    IsActive = true,
                    CreatedAt = now,
                    UpdatedAt = now
                });
                added = true;
            }

            if (added) await context.SaveChangesAsync();
        }

        /// <summary>
        /// Adds the default permission claims to every built-in role. Missing permissions are
        /// merged in, so databases created by older versions receive the new module claims.
        /// Existing customisations are never removed.
        /// </summary>
        public static async Task EnsureRolePermissionsAsync(ApplicationDbContext context)
        {
            var roles = await context.Roles.Where(r => !r.IsDeleted).ToListAsync();
            if (roles.Count == 0) return;

            var existingClaims = await context.RoleClaims
                .Where(c => c.ClaimType == PermissionCatalog.ClaimType)
                .Select(c => new { c.RoleId, c.ClaimValue })
                .ToListAsync();

            var existing = existingClaims
                .Select(c => (c.RoleId, c.ClaimValue))
                .ToHashSet();

            var allPermissions = PermissionCatalog.AllKeys.ToArray();
            var defaults = new Dictionary<string, string[]>
            {
                ["SysAdmin"] = new[] { PermissionCatalog.FullAccess },
                ["LabAdmin"] = allPermissions,
                ["Receptionist"] = new[]
                {
                    // Case entry, clinic communication and intake — deliberately no pricing,
                    // invoicing, payments or financial reports (see role matrix).
                    "dashboard.view", "cases.view", "cases.create", "cases.update",
                    "requests.view", "requests.create", "requests.update", "requests.review",
                    "clinics.view", "dentists.view", "patients.view", "patients.create", "patients.update",
                    "caseTypes.view", "workStages.view", "products.view", "delivery.update",
                    "notifications.view", "notifications.update"
                },
                ["Technician"] = new[]
                {
                    "dashboard.view", "cases.view", "cases.update", "cases.steps",
                    "materials.view", "inventory.view", "workStages.view",
                    "caseTypes.view", "notifications.view", "notifications.update"
                },
                ["QualityControl"] = new[]
                {
                    "dashboard.view", "cases.view", "cases.update", "cases.steps", "qc.approve",
                    "workStages.view", "caseTypes.view",
                    "notifications.view", "notifications.update"
                },
                ["Accountant"] = new[]
                {
                    "dashboard.view", "cases.view",
                    "clinics.view", "dentists.view", "patients.view",
                    // Needed to price invoices and review technician commissions.
                    "pricing.view", "technicians.view", "workStages.view",
                    "invoices.view", "invoices.create", "invoices.update", "invoices.delete",
                    "payments.view", "payments.create",
                    "cash.view", "cash.create", "cash.update",
                    "vouchers.view", "vouchers.create", "vouchers.update", "vouchers.delete", "vouchers.post",
                    "expenses.view", "expenses.create", "expenses.update", "expenses.delete",
                    "salaries.view", "salaries.pay",
                    "custody.view", "custody.create", "custody.update", "custody.settle",
                    "purchases.view", "materials.view", "inventory.view",
                    "balances.view", "reports.view", "reports.financial",
                    "notifications.view", "notifications.update"
                },
                ["Storekeeper"] = new[]
                {
                    "dashboard.view",
                    "materials.view", "materials.create", "materials.update", "materials.delete",
                    "inventory.view", "inventory.update",
                    "suppliers.view", "suppliers.create", "suppliers.update", "suppliers.delete",
                    "purchases.view", "purchases.create", "purchases.update", "purchases.delete",
                    "purchases.receive", "purchases.pay",
                    "products.view", "units.view", "workStages.view",
                    "notifications.view", "notifications.update"
                },
                ["DeliveryDriver"] = new[]
                {
                    "dashboard.view", "cases.view", "delivery.update",
                    "notifications.view", "notifications.update"
                },
                ["ClinicPortal"] = new[]
                {
                    "dashboard.view", "cases.view", "invoices.view", "payments.view",
                    "requests.view", "requests.create", "requests.update",
                    "clinics.view", "dentists.view", "patients.view", "products.view"
                },
                ["DentistPortal"] = new[]
                {
                    "dashboard.view", "cases.view",
                    "requests.view", "requests.create", "requests.update",
                    "clinics.view", "dentists.view", "patients.view", "products.view"
                }
            };

            foreach (var role in roles)
            {
                if (!defaults.TryGetValue(role.Name ?? string.Empty, out var permissions)) continue;

                foreach (var permission in permissions.Distinct())
                {
                    if (existing.Contains((role.Id, permission))) continue;

                    context.RoleClaims.Add(new IdentityRoleClaim<int>
                    {
                        RoleId = role.Id,
                        ClaimType = PermissionCatalog.ClaimType,
                        ClaimValue = permission
                    });
                }
            }

            await context.SaveChangesAsync();

            // Older databases were seeded when technicians could see pricing and reception
            // could see invoices/payments. Those grants contradict the role matrix, so drop
            // just those specific legacy claims. Everything else (including custom grants)
            // is preserved.
            await RestrictLegacyRolePermissionsAsync(context);
        }

        /// <summary>
        /// Removes a small, explicit set of legacy claims that leak financial data to roles
        /// the role matrix forbids from seeing it. This is not a full reset: only the listed
        /// permission values are removed from the listed roles.
        /// </summary>
        private static async Task RestrictLegacyRolePermissionsAsync(ApplicationDbContext context)
        {
            // Run this corrective migration only once per database so that an administrator
            // who later re-grants a permission from the Roles screen does not lose it on the
            // next restart.
            const string markerType = "System.Migration";
            const string markerValue = "role-matrix-v1";

            if (await context.RoleClaims.AnyAsync(c =>
                    c.ClaimType == markerType && c.ClaimValue == markerValue))
                return;

            var restrictions = new Dictionary<string, string[]>
            {
                ["Technician"] = new[] { "pricing.view", "requests.view" },
                ["Receptionist"] = new[]
                {
                    "pricing.view", "invoices.view", "invoices.create", "invoices.update",
                    "invoices.delete", "payments.view", "payments.create",
                    "reports.view", "reports.financial"
                }
            };

            var roleIds = await context.Roles
                .Where(r => !r.IsDeleted && r.Name != null)
                .Select(r => new { r.Id, r.Name })
                .ToListAsync();

            var claimsToRemove = new List<IdentityRoleClaim<int>>();

            foreach (var role in roleIds)
            {
                if (role.Name == null ||
                    !restrictions.TryGetValue(role.Name, out var disallowed))
                    continue;

                var blocked = disallowed.ToHashSet(StringComparer.OrdinalIgnoreCase);
                var claims = await context.RoleClaims
                    .Where(c => c.RoleId == role.Id &&
                                c.ClaimType == PermissionCatalog.ClaimType &&
                                c.ClaimValue != null)
                    .ToListAsync();

                claimsToRemove.AddRange(claims.Where(c => blocked.Contains(c.ClaimValue!)));
            }

            if (claimsToRemove.Count > 0)
                context.RoleClaims.RemoveRange(claimsToRemove);

            var markerRole = roleIds
                .FirstOrDefault(r => string.Equals(r.Name, "SysAdmin", StringComparison.OrdinalIgnoreCase))
                ?? roleIds.FirstOrDefault();

            if (markerRole != null)
            {
                context.RoleClaims.Add(new IdentityRoleClaim<int>
                {
                    RoleId = markerRole.Id,
                    ClaimType = markerType,
                    ClaimValue = markerValue
                });
            }

            await context.SaveChangesAsync();
        }

        /// <summary>
        /// Seeds the four-pillar pricing foundation: case types plus default workflow-stage
        /// policies for every lab, and one technician-specific policy to demonstrate the
        /// hierarchy (technician + case type + stage → technician + stage → stage default).
        /// Idempotent: existing rows are never modified.
        /// </summary>
        public static async Task EnsureCaseTypesAndPricingAsync(ApplicationDbContext context)
        {
            var labs = await context.Labs.Where(l => l.IsActive).ToListAsync();
            foreach (var lab in labs)
            {
                if (!await context.CaseTypes.AnyAsync(t => t.LabID == lab.LabID && !t.IsDeleted))
                {
                    context.CaseTypes.AddRange(
                        new CaseType { LabID = lab.LabID, Name = "Zirconia", Code = "ZR", Description = "Monolithic zirconia restorations" },
                        new CaseType { LabID = lab.LabID, Name = "PFM", Code = "PFM", Description = "Porcelain fused to metal" },
                        new CaseType { LabID = lab.LabID, Name = "E-max", Code = "EM", Description = "Lithium disilicate restorations" },
                        new CaseType { LabID = lab.LabID, Name = "Full Denture", Code = "FD", Description = "Complete removable dentures" },
                        new CaseType { LabID = lab.LabID, Name = "3-Unit Bridge", Code = "BR3", Description = "Three-unit fixed bridge" });
                    await context.SaveChangesAsync();
                }

                if (await context.TechnicianPricingPolicies
                        .AnyAsync(p => p.LabID == lab.LabID && !p.IsDeleted))
                    continue;

                var stages = await context.WorkStageTypes
                    .Where(s => s.LabID == lab.LabID)
                    .OrderBy(s => s.SortOrder)
                    .ToListAsync();
                if (stages.Count == 0) continue;

                // Default stage price: a percentage of the net invoice (after discount),
                // accrued once per case, summed across all stages.
                var stageRates = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
                {
                    ["Model & Die"] = 5m,
                    ["Wax-up"] = 8m,
                    ["Milling / Casting"] = 12m,
                    ["Finishing & Polishing"] = 8m,
                    ["Quality Control"] = 3m,
                    ["Packing & Delivery"] = 2m
                };

                foreach (var stage in stages)
                {
                    var rate = stageRates.TryGetValue(stage.StageName, out var configured)
                        ? configured
                        : 5m;
                    context.TechnicianPricingPolicies.Add(new TechnicianPricingPolicy
                    {
                        LabID = lab.LabID,
                        StageTypeID = stage.StageTypeID,
                        WageType = WageType.Percentage,
                        Unit = PricingUnit.PerCase,
                        Basis = PricingBasis.NetInvoice,
                        Rate = rate,
                        IsActive = true,
                        Notes = "Default workflow-stage policy (seeded)."
                    });
                }

                // Specialist override: fixed amount per case for a technician on zirconia milling.
                var technician = await context.Technicians
                    .Where(t => t.LabID == lab.LabID && !t.IsDeleted)
                    .OrderBy(t => t.TechnicianID)
                    .FirstOrDefaultAsync();
                var zirconiaProduct = await context.Products
                    .FirstOrDefaultAsync(p => (p.LabID == lab.LabID || p.LabID == null) &&
                                              !p.IsDeleted &&
                                              p.ProductName.Contains("Zirconia"));
                var milling = stages.FirstOrDefault(s =>
                    s.StageName.Contains("Milling", StringComparison.OrdinalIgnoreCase));

                if (technician != null && zirconiaProduct != null && milling != null)
                {
                    context.TechnicianPricingPolicies.Add(new TechnicianPricingPolicy
                    {
                        LabID = lab.LabID,
                        TechnicianID = technician.TechnicianID,
                        ProductID = zirconiaProduct.ProductID,
                        StageTypeID = milling.StageTypeID,
                        WageType = WageType.FixedAmount,
                        Unit = PricingUnit.PerCase,
                        Basis = PricingBasis.ListPrice,
                        Rate = 150m,
                        IsActive = true,
                        Notes = "Seeded specialist rate (technician + product + stage)."
                    });
                }

                await context.SaveChangesAsync();
            }
        }

        /// <summary>
        /// Seeds the standard shade guides used by the request and case forms.
        /// Existing databases are topped up with any missing VITA 3D-MASTER shades
        /// (26 natural + 3 bleached) so the drop-down always shows the full guide.
        /// </summary>
        public static async Task EnsureShadesAsync(ApplicationDbContext context)
        {
            var defaults = new List<(string System, string Code, string? Description)>
            {
                ("VITA Classical", "A1", "Reddish-brownish"),
                ("VITA Classical", "A2", "Reddish-brownish"),
                ("VITA Classical", "A3", "Reddish-brownish"),
                ("VITA Classical", "A3.5", "Reddish-brownish"),
                ("VITA Classical", "A4", "Reddish-brownish"),
                ("VITA Classical", "B1", "Reddish-yellowish"),
                ("VITA Classical", "B2", "Reddish-yellowish"),
                ("VITA Classical", "B3", "Reddish-yellowish"),
                ("VITA Classical", "B4", "Reddish-yellowish"),
                ("VITA Classical", "C1", "Greyish"),
                ("VITA Classical", "C2", "Greyish"),
                ("VITA Classical", "C3", "Greyish"),
                ("VITA Classical", "C4", "Greyish"),
                ("VITA Classical", "D2", "Reddish-greyish"),
                ("VITA Classical", "D3", "Reddish-greyish"),
                ("VITA Classical", "D4", "Reddish-greyish"),
                ("Chromascop", "110", "Very light"),
                ("Chromascop", "120", "Light"),
                ("Chromascop", "210", "Light yellow")
            };

            defaults.AddRange(Vita3DMasterShades.All
                .Select(shade => (Vita3DMasterShades.SystemName, shade.Code, (string?)shade.Description)));

            defaults.AddRange(Vita3DMasterShades.Bleached
                .Select(shade => (Vita3DMasterShades.BleachedSystemName, shade.Code, (string?)shade.Description)));

            var existing = await context.ShadeGuides.ToListAsync();
            var managedSystems = defaults
                .Select(item => item.System)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            foreach (var shade in defaults)
            {
                // Match management-managed rows by code so legacy system names/spellings
                // ("Vita 3D-Master") are normalised instead of duplicated.
                var row = existing.FirstOrDefault(item =>
                    string.Equals(item.ShadeCode, shade.Code, StringComparison.OrdinalIgnoreCase) &&
                    managedSystems.Any(system => string.Equals(item.System, system, StringComparison.OrdinalIgnoreCase)));

                if (row == null)
                {
                    var created = new ShadeGuide
                    {
                        System = shade.System,
                        ShadeCode = shade.Code,
                        Description = shade.Description
                    };
                    existing.Add(created);
                    context.ShadeGuides.Add(created);
                    continue;
                }

                // Keep the catalogue authoritative (name, ordering data and descriptions).
                if (!string.Equals(row.ShadeCode, shade.Code, StringComparison.Ordinal)) row.ShadeCode = shade.Code;
                if (!string.Equals(row.System, shade.System, StringComparison.Ordinal)) row.System = shade.System;
                if (row.Description != shade.Description) row.Description = shade.Description;
            }

            await context.SaveChangesAsync();
        }

        /// <summary>Creates demo dentist/clinic portal users for an existing database.</summary>
        /// <summary>
        /// Seeds one default in-app notification rule per event for every active lab.
        /// Idempotent: a lab that already has rules is left untouched.
        /// </summary>
        public static async Task EnsureNotificationRulesAsync(ApplicationDbContext context)
        {
            var labs = await context.Labs
                .Where(l => l.IsActive && !l.IsDeleted)
                .ToListAsync();

            var defaults = new (NotificationType Type, string Name, string[] Permissions, bool Critical)[]
            {
                (NotificationType.CaseReady, "Case ready", new[] { "cases.view" }, true),
                (NotificationType.CaseDue, "Case due", new[] { "cases.view" }, false),
                (NotificationType.StockLow, "Low stock", new[] { "inventory.view" }, false),
                (NotificationType.PaymentReceived, "Payment received", new[] { "invoices.view", "payments.view" }, false),
                (NotificationType.InvoiceOverdue, "Invoice overdue", new[] { "invoices.view" }, false),
                (NotificationType.ReworkRequest, "Rework request", new[] { "cases.update" }, true),
                (NotificationType.SystemAlert, "System alert", new[] { "notifications.view" }, false)
            };

            foreach (var lab in labs)
            {
                if (await context.NotificationRules.AnyAsync(r => r.LabID == lab.LabID))
                    continue;

                foreach (var item in defaults)
                {
                    context.NotificationRules.Add(new NotificationRule
                    {
                        LabID = lab.LabID,
                        Type = item.Type,
                        Name = item.Name,
                        IsActive = true,
                        InAppEnabled = true,
                        IsCritical = item.Critical,
                        Targets = item.Permissions
                            .Select(permission => new NotificationRuleTarget
                            {
                                TargetType = NotificationAudienceType.Permission,
                                PermissionKey = permission
                            })
                            .ToList()
                    });
                }
            }

            await context.SaveChangesAsync();
        }

        public static async Task EnsurePortalUsersAsync(ApplicationDbContext context)
        {
            var lab = await context.Labs.OrderBy(l => l.LabID).FirstOrDefaultAsync();
            if (lab == null) return;

            var dentistRole = await context.Roles.FirstOrDefaultAsync(r => r.Name == UserRole.DentistPortal.ToString());
            var clinicRole = await context.Roles.FirstOrDefaultAsync(r => r.Name == UserRole.ClinicPortal.ToString());
            if (dentistRole == null || clinicRole == null) return;

            var dentist = await context.Dentists
                .Where(d => d.LabID == lab.LabID && !d.IsDeleted)
                .OrderBy(d => d.DentistID)
                .FirstOrDefaultAsync();
            var clinic = await context.Clinics
                .Where(c => c.LabID == lab.LabID && !c.IsDeleted)
                .OrderBy(c => c.ClinicID)
                .FirstOrDefaultAsync();

            var passwordHash = BCrypt.Net.BCrypt.HashPassword(AdminPassword);
            var now = DateTime.UtcNow;

            if (dentist != null && !await context.Users.AnyAsync(u => u.UserName == "dentist"))
            {
                var user = NewUser(lab, dentistRole, "dentist", "Dr. Sarah Ali", "dentist@zamzamidental.example", passwordHash, now);
                user.LinkedEntityID = dentist.DentistID;
                user.LinkedEntityType = "Dentist";
                context.Users.Add(user);
            }

            if (clinic != null && !await context.Users.AnyAsync(u => u.UserName == "clinic"))
            {
                var user = NewUser(lab, clinicRole, "clinic", "Al Noor Dental Clinic", "clinic@zamzamidental.example", passwordHash, now);
                user.LinkedEntityID = clinic.ClinicID;
                user.LinkedEntityType = "Clinic";
                context.Users.Add(user);
            }

            await context.SaveChangesAsync();
        }

        private static Role NewRole(UserRole role) => new()
        {
            Name = role.ToString(),
            NormalizedName = role.ToString().ToUpperInvariant(),
            ConcurrencyStamp = Guid.NewGuid().ToString(),
            IsActive = true
        };

        private static User NewUser(Lab lab, Role role, string userName, string fullName, string email, string passwordHash, DateTime now) => new()
        {
            Lab = lab,
            Role = role,
            RoleId = role.Id,
            UserName = userName,
            NormalizedUserName = userName.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            EmailConfirmed = true,
            FullName = fullName,
            PasswordHash = passwordHash,
            SecurityStamp = Guid.NewGuid().ToString(),
            ConcurrencyStamp = Guid.NewGuid().ToString(),
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };

        private static Patient NewPatient(Lab lab, Clinic clinic, string first, string last, Gender gender, DateTime dob, string phone) => new()
        {
            Lab = lab,
            Clinic = clinic,
            FirstName = first,
            LastName = last,
            Gender = gender,
            DateOfBirth = dob,
            Phone = phone
        };

        private static Product NewProduct(Lab lab, ProductCategory category, MeasurementUnit unit, string code, string name, string material, decimal price, byte days) => new()
        {
            Lab = lab,
            Category = category,
            UnitEntity = unit,
            ProductCode = code,
            ProductName = name,
            Material = material,
            BasePrice = price,
            TurnaroundDays = days,
            RequiresShade = true,
            IsActive = true
        };

        private static Material NewMaterial(Lab lab, Supplier supplier, string name, MaterialType type, MeasurementUnit unit,
            decimal qty, decimal min, decimal reorder, decimal cost, DateTime restocked) => new()
        {
            Lab = lab,
            Supplier = supplier,
            UnitEntity = unit,
            MaterialName = name,
            MaterialType = type,
            Unit = unit.Name,
            QtyOnHand = qty,
            MinStockLevel = min,
            ReorderQty = reorder,
            UnitCost = cost,
            LastRestockedAt = restocked,
            IsActive = true
        };

        private static MeasurementUnit[] DefaultUnits(Lab lab) => new[]
        {
            new MeasurementUnit { Lab = lab, Name = "Piece", Symbol = "pcs", IsActive = true },
            new MeasurementUnit { Lab = lab, Name = "Kilogram", Symbol = "kg", IsActive = true },
            new MeasurementUnit { Lab = lab, Name = "Gram", Symbol = "g", IsActive = true },
            new MeasurementUnit { Lab = lab, Name = "Milliliter", Symbol = "ml", IsActive = true },
            new MeasurementUnit { Lab = lab, Name = "Liter", Symbol = "L", IsActive = true },
            new MeasurementUnit { Lab = lab, Name = "Box", Symbol = "box", IsActive = true },
            new MeasurementUnit { Lab = lab, Name = "Pack", Symbol = "pack", IsActive = true },
            new MeasurementUnit { Lab = lab, Name = "Meter", Symbol = "m", IsActive = true }
        };

        /// <summary>
        /// Ensures every lab has the default units and backfills Material.UnitID for legacy
        /// rows whose free-text unit matches a unit name or symbol.
        /// </summary>
        public static async Task EnsureUnitsAsync(ApplicationDbContext context)
        {
            var labs = await context.Labs.Where(l => !l.IsDeleted).ToListAsync();
            foreach (var lab in labs)
            {
                if (await context.Units.AnyAsync(u => u.LabID == lab.LabID)) continue;
                context.Units.AddRange(DefaultUnits(lab));
            }

            await context.SaveChangesAsync();

            var units = await context.Units.ToListAsync();
            var materials = await context.Materials
                .Where(m => m.UnitID == null && !m.IsDeleted)
                .ToListAsync();

            foreach (var material in materials)
            {
                var unit = units.FirstOrDefault(u =>
                    u.LabID == material.LabID
                    && (string.Equals(u.Name, material.Unit, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(u.Symbol, material.Unit, StringComparison.OrdinalIgnoreCase)));
                if (unit == null) continue;

                material.UnitID = unit.UnitID;
                if (string.IsNullOrWhiteSpace(material.Unit))
                    material.Unit = unit.Name;
            }

            await context.SaveChangesAsync();
        }

        /// <summary>Recomputes Clinic.BalanceDue from the clinic's non-cancelled invoices.</summary>
        public static async Task EnsureClinicBalancesAsync(ApplicationDbContext context)
        {
            var clinics = await context.Clinics.Where(c => !c.IsDeleted).ToListAsync();
            var invoices = await context.Invoices
                .Where(i => !i.IsDeleted && i.Status != InvoiceStatus.Cancelled)
                .ToListAsync();

            foreach (var clinic in clinics)
                clinic.BalanceDue = invoices
                    .Where(i => i.ClinicID == clinic.ClinicID)
                    .Sum(i => i.Balance);

            await context.SaveChangesAsync();
        }

        /// <summary>
        /// Ensures every lab has the default "Main Cash" and "Main Bank" accounts. The cash
        /// ledger derives balances from these accounts, so they must exist before any payment
        /// can be mirrored into it.
        /// </summary>
        public static async Task EnsureCashAccountsAsync(ApplicationDbContext context)
        {
            var labs = await context.Labs.Where(l => !l.IsDeleted).ToListAsync();
            var labIdsWithAccounts = await context.CashAccounts
                .Select(a => a.LabID)
                .Distinct()
                .ToListAsync();

            foreach (var lab in labs)
            {
                if (labIdsWithAccounts.Contains(lab.LabID)) continue;

                context.CashAccounts.AddRange(
                    new CashAccount
                    {
                        LabID = lab.LabID,
                        Name = "Main Cash",
                        Type = CashAccountType.Cash,
                        OpeningBalance = 0,
                        IsActive = true
                    },
                    new CashAccount
                    {
                        LabID = lab.LabID,
                        Name = "Main Bank",
                        Type = CashAccountType.Bank,
                        OpeningBalance = 0,
                        IsActive = true
                    });
            }

            await context.SaveChangesAsync();
        }

        /// <summary>
        /// Ensures each lab has the default expense categories. Custody settlement requires a
        /// category whenever cash is spent, and a brand-new lab would otherwise have none.
        /// </summary>
        public static async Task EnsureExpenseCategoriesAsync(ApplicationDbContext context)
        {
            var labs = await context.Labs.Where(l => !l.IsDeleted).ToListAsync();
            var labIdsWithCategories = await context.ExpenseCategories
                .Select(c => c.LabID)
                .Distinct()
                .ToListAsync();

            var defaults = new (string Name, ExpenseCategoryType Type)[]
            {
                ("Rent", ExpenseCategoryType.Rent),
                ("Utilities", ExpenseCategoryType.Utilities),
                ("Supplies", ExpenseCategoryType.Supplies),
                ("Travel", ExpenseCategoryType.Travel),
                ("Equipment", ExpenseCategoryType.Equipment),
                ("Other", ExpenseCategoryType.Other)
            };

            foreach (var lab in labs)
            {
                if (labIdsWithCategories.Contains(lab.LabID)) continue;

                foreach (var (name, type) in defaults)
                {
                    context.ExpenseCategories.Add(new ExpenseCategory
                    {
                        LabID = lab.LabID,
                        Name = name,
                        Type = type,
                        DefaultAmount = 0,
                        IsActive = true
                    });
                }
            }

            await context.SaveChangesAsync();
        }

        /// <summary>
        /// Backfills the cash ledger for payments created before the ledger existed. Each legacy
        /// payment is mirrored exactly once: cash methods map to the lab's cash account and every
        /// other method maps to the bank account. Idempotent via (SourceType = "Payment", SourceID).
        /// </summary>
        public static async Task MigratePaymentsToCashAsync(ApplicationDbContext context)
        {
            await EnsureCashAccountsAsync(context);

            var accounts = await context.CashAccounts
                .Where(a => !a.IsDeleted)
                .ToListAsync();
            if (accounts.Count == 0) return;

            var invoices = await context.Invoices
                .Select(i => new { i.InvoiceID, i.ClinicID })
                .ToListAsync();
            var invoiceClinic = invoices.ToDictionary(i => i.InvoiceID, i => i.ClinicID);

            var clinicNames = await context.Clinics
                .Select(c => new { c.ClinicID, c.ClinicName })
                .ToDictionaryAsync(c => c.ClinicID, c => c.ClinicName);

            var migratedPaymentIds = await context.CashTransactions
                .Where(t => t.SourceType == "Payment" && t.SourceID != null)
                .Select(t => t.SourceID!.Value)
                .ToListAsync();
            var migrated = migratedPaymentIds.ToHashSet();

            var payments = await context.Payments.ToListAsync();
            foreach (var payment in payments)
            {
                var labAccounts = accounts.Where(a => a.LabID == payment.LabID).ToList();
                if (labAccounts.Count == 0) continue;

                var account = payment.Method == PaymentMethod.Cash
                    ? labAccounts.FirstOrDefault(a => a.Type == CashAccountType.Cash) ?? labAccounts.First()
                    : labAccounts.FirstOrDefault(a => a.Type == CashAccountType.Bank) ?? labAccounts.First();

                if (payment.CashAccountID != account.CashAccountID)
                    payment.CashAccountID = account.CashAccountID;

                if (migrated.Contains(payment.PaymentID)) continue;

                int? clinicId = payment.InvoiceID.HasValue && invoiceClinic.TryGetValue(payment.InvoiceID.Value, out var cid)
                    ? cid
                    : null;
                string? clinicName = clinicId.HasValue && clinicNames.TryGetValue(clinicId.Value, out var name)
                    ? name
                    : null;

                context.CashTransactions.Add(new CashTransaction
                {
                    LabID = payment.LabID,
                    CashAccountID = account.CashAccountID,
                    TransactionDate = payment.PaymentDate,
                    Direction = CashDirection.In,
                    Amount = payment.Amount,
                    Category = CashTransactionCategory.InvoicePayment,
                    PartyType = clinicId.HasValue ? PartyType.Clinic : null,
                    PartyID = clinicId,
                    PartyName = clinicName,
                    Reference = payment.Reference,
                    Description = "Migrated payment",
                    SourceType = "Payment",
                    SourceID = payment.PaymentID,
                    CreatedByUserID = payment.ReceivedByUserID
                });
                migrated.Add(payment.PaymentID);
            }

            await context.SaveChangesAsync();
        }
    }
}
