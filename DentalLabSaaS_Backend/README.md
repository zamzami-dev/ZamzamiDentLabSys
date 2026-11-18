# DentalLab SaaS - نظام إدارة مختبرات الأسنان

## 🏗️ Architecture - Clean Architecture + CQRS

```
DentalLabSaaS/
├── src/
│   ├── Domain/              # Entities, Enums, Interfaces (No dependencies)
│   ├── Application/         # DTOs, CQRS Handlers, Validators, Mappings
│   ├── Infrastructure/      # DbContext, Repositories, Services, Identity
│   └── API/                 # Controllers, Middleware, Program.cs
├── tests/
│   ├── Domain.Tests/
│   ├── Application.Tests/
│   ├── Infrastructure.Tests/
│   └── API.IntegrationTests/
└── dental-lab-frontend/     # React Frontend
```

## 🚀 Getting Started

### Backend
```bash
cd src/API
dotnet restore
dotnet ef migrations add InitialCreate --project ../Infrastructure
dotnet run
```

### Frontend
```bash
cd dental-lab-frontend
npm install
npm start
```

## 📋 Features
- ✅ Multi-tenancy (Labs)
- ✅ Cases & Job Orders Management
- ✅ Inventory & Materials Tracking
- ✅ Invoicing & Payments
- ✅ Technician Performance Reports
- ✅ Stock Alerts
- ✅ Multi-language (Arabic/English)
- ✅ JWT Authentication & Authorization
- ✅ Audit Logging
- ✅ Notifications

## 🔐 Authentication
- JWT Bearer tokens
- Role-based access control
- Lab-level isolation

## 🌐 API Documentation
- Swagger UI: `/swagger`
- JWT Authentication support in Swagger
