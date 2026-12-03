using Application.Common.Security;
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
                // Existing databases still need the permission claims for their roles.
                await EnsureRolePermissionsAsync(context);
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
                NewRole(UserRole.SysAdmin)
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

            var products = new[]
            {
                NewProduct(lab, categories[0], "CRN-ZIR", "Zirconia Crown", "Zirconia", 850, 4),
                NewProduct(lab, categories[0], "CRN-PFM", "PFM Crown", "Metal-Ceramic", 550, 5),
                NewProduct(lab, categories[0], "CRN-E-max", "E-max Crown", "Lithium Disilicate", 750, 4),
                NewProduct(lab, categories[1], "BRD-3U", "3-Unit Bridge", "Zirconia", 2100, 7),
                NewProduct(lab, categories[2], "DEN-FULL", "Full Denture", "Acrylic", 1200, 8),
                NewProduct(lab, categories[2], "DEN-PART", "Partial Denture", "Acrylic/Metal", 1500, 8),
                NewProduct(lab, categories[3], "IMP-ABT", "Implant Abutment", "Titanium", 950, 6),
                NewProduct(lab, categories[4], "ORT-ALN", "Clear Aligner", "Thermoplastic", 1800, 10)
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
                NewMaterial(lab, suppliers[0], "Zirconia Blank 98mm", MaterialType.Zirconia, "pcs", 18, 10, 5, 420, today.AddDays(-12)),
                NewMaterial(lab, suppliers[1], "E-max Press Ingot", MaterialType.Ceramic, "pcs", 24, 8, 5, 180, today.AddDays(-20)),
                NewMaterial(lab, suppliers[0], "Acrylic Resin Powder", MaterialType.Resin, "kg", 6, 8, 4, 95, today.AddDays(-30)),
                NewMaterial(lab, suppliers[0], "Impression Material", MaterialType.Impression, "box", 15, 5, 3, 120, today.AddDays(-5)),
                NewMaterial(lab, suppliers[1], "Casting Alloy", MaterialType.Metal, "g", 450, 100, 100, 2.5m, today.AddDays(-16)),
                NewMaterial(lab, suppliers[0], "Wax Blocks", MaterialType.Wax, "box", 2, 6, 4, 45, today.AddDays(-40))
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
        }

        /// <summary>
        /// Adds the default permission claims to every built-in role that has none yet.
        /// Existing customisations are never overwritten.
        /// </summary>
        public static async Task EnsureRolePermissionsAsync(ApplicationDbContext context)
        {
            var roles = await context.Roles.Where(r => !r.IsDeleted).ToListAsync();
            if (roles.Count == 0) return;

            var rolesWithClaims = (await context.RoleClaims
                    .Where(c => c.ClaimType == PermissionCatalog.ClaimType)
                    .Select(c => c.RoleId)
                    .Distinct()
                    .ToListAsync())
                .ToHashSet();

            var allPermissions = PermissionCatalog.AllKeys.ToArray();
            var defaults = new Dictionary<string, string[]>
            {
                ["SysAdmin"] = new[] { PermissionCatalog.FullAccess },
                ["LabAdmin"] = allPermissions,
                ["Receptionist"] = new[]
                {
                    "dashboard.view", "cases.view", "cases.create", "cases.update",
                    "clinics.view", "dentists.view", "patients.view", "patients.create", "patients.update",
                    "invoices.view", "invoices.create", "payments.view", "payments.create", "reports.view"
                },
                ["Technician"] = new[]
                {
                    "dashboard.view", "cases.view", "cases.update",
                    "materials.view", "inventory.view", "workStages.view"
                },
                ["ClinicPortal"] = new[] { "dashboard.view", "cases.view", "invoices.view", "payments.view" },
                ["DentistPortal"] = new[] { "dashboard.view", "cases.view" }
            };

            foreach (var role in roles)
            {
                if (rolesWithClaims.Contains(role.Id)) continue;
                if (!defaults.TryGetValue(role.Name ?? string.Empty, out var permissions)) continue;

                foreach (var permission in permissions.Distinct())
                {
                    context.RoleClaims.Add(new IdentityRoleClaim<int>
                    {
                        RoleId = role.Id,
                        ClaimType = PermissionCatalog.ClaimType,
                        ClaimValue = permission
                    });
                }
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

        private static Product NewProduct(Lab lab, ProductCategory category, string code, string name, string material, decimal price, byte days) => new()
        {
            Lab = lab,
            Category = category,
            ProductCode = code,
            ProductName = name,
            Material = material,
            BasePrice = price,
            TurnaroundDays = days,
            RequiresShade = true,
            IsActive = true
        };

        private static Material NewMaterial(Lab lab, Supplier supplier, string name, MaterialType type, string unit,
            decimal qty, decimal min, decimal reorder, decimal cost, DateTime restocked) => new()
        {
            Lab = lab,
            Supplier = supplier,
            MaterialName = name,
            MaterialType = type,
            Unit = unit,
            QtyOnHand = qty,
            MinStockLevel = min,
            ReorderQty = reorder,
            UnitCost = cost,
            LastRestockedAt = restocked,
            IsActive = true
        };
    }
}
