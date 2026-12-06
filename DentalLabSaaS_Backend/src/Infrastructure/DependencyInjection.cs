using Application.Common.Interfaces;
using Application.Features.Auth.Commands;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using Infrastructure.Identity;
using Infrastructure.Persistence;
using Infrastructure.Repositories;
using Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            // Database
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(configuration.GetConnectionString("DefaultConnection"),
                    b => b.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName)));

            services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<ApplicationDbContext>());

            // Repositories
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
            services.AddScoped<ILabRepository, LabRepository>();
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<ICaseRepository, CaseRepository>();
            services.AddScoped<ICaseRequestRepository, CaseRequestRepository>();
            services.AddScoped<IClinicRepository, ClinicRepository>();
            services.AddScoped<IInvoiceRepository, InvoiceRepository>();
            services.AddScoped<IMaterialRepository, MaterialRepository>();
            services.AddScoped<ITechnicianRepository, TechnicianRepository>();

            // Services
            services.AddScoped<IDateTimeService, DateTimeService>();
            services.AddScoped<ICurrentUserService, CurrentUserService>();
            services.AddScoped<INotificationService, NotificationService>();
            services.AddScoped<IJwtService, JwtService>();
            services.AddScoped<IBackupService, SqlBackupService>();

            // Email Service (configured from settings)
            services.AddScoped<IEmailService>(provider =>
            {
                var logger = provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<EmailService>>();
                return new EmailService(
                    configuration["Email:SmtpServer"]!,
                    int.Parse(configuration["Email:SmtpPort"]!),
                    configuration["Email:From"]!,
                    configuration["Email:Password"]!,
                    logger);
            });

            // HttpContextAccessor
            services.AddHttpContextAccessor();

            return services;
        }
    }
}