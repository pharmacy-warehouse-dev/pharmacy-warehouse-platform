using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.Common.Mappings;
using Pharmacy_Warehouse_Application.DTO.notification;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces;
using Pharmacy_Warehouse_Application.InterfacesRepo;
 using Pharmacy_Warehouse_Application.services.interfaces;
using Pharmacy_Warehouse_Application.Services;
 using Pharmacy_Warehouse_Application.Services.Interfaces;
using pharmacy_warehouse_Domain.Models;
using pharmacy_warehouse_Infrastructure.backgroundservice;
using pharmacy_warehouse_Infrastructure.Persistence;
using pharmacy_warehouse_Infrastructure.Persistence.Repositories;
using pharmacy_warehouse_Infrastructure.Services;

namespace pharmacy_warehouse_platform
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            var connectionString =
                builder.Configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Connection string 'DefaultConnection' was not configured. " +
                    "Please configure ConnectionStrings__DefaultConnection environment variable.");
            }

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseNpgsql(
                    connectionString,
                    npgsqlOptions => npgsqlOptions.UseNetTopologySuite()));

            builder.Services
                .AddIdentityCore<User>(options =>
                {
                    options.User.RequireUniqueEmail = true;

                    options.Password.RequiredLength = 8;
                    options.Password.RequireDigit = false;
                    options.Password.RequireLowercase = false;
                    options.Password.RequireUppercase = false;
                    options.Password.RequireNonAlphanumeric = false;

                    options.Lockout.AllowedForNewUsers = true;
                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.DefaultLockoutTimeSpan =
                        TimeSpan.FromMinutes(15);
                })
                .AddEntityFrameworkStores<ApplicationDbContext>();

            builder.Services.Configure<JwtOptions>(
                builder.Configuration.GetSection("Jwt"));

            builder.Services.AddAutoMapper(
                _ => { },
                typeof(MappingProfile).Assembly);

            builder.Services.AddScoped<IAuthService, AuthService>();

            builder.Services.AddScoped<
                IRefreshTokenRepository,
                RefreshTokenRepository>();

            builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

            builder.Services.AddScoped<ICancellableUnitOfWork>(sp =>
                (ICancellableUnitOfWork)sp.GetRequiredService<IUnitOfWork>());

            builder.Services.AddScoped<ITokenService, TokenService>();

            builder.Services.AddScoped(
                typeof(IRepository<>),
                typeof(Repository<>));

            builder.Services.AddScoped(
                typeof(ICancellableRepository<>),
                typeof(Repository<>));

            builder.Services.AddScoped<
                IWarehouseConnectionRepo,
                WarehouseConnectionRepo>();

            builder.Services.AddScoped<
                IAgentHeartbeatMonitorRepository,
                AgentHeartbeatMonitorRepository>();

            builder.Services.AddScoped<
                IAgentConnectionInitializationService,
                AgentConnectionInitializationService>();

            builder.Services.AddScoped<
                IAgentHeartbeatService,
                AgentHeartbeatService>();

            builder.Services.AddScoped<
                IAgentHeartbeatMonitorService,
                AgentHeartbeatMonitorService>();

            builder.Services.Configure<WhatsAppOptions>(
                builder.Configuration.GetSection("WhatsApp"));

            builder.Services.AddHttpClient<IWhatsAppClient, WhatsAppClient>();
            builder.Services.AddHttpContextAccessor();

            builder.Services.Configure<FileStorageOptions>(
                builder.Configuration.GetSection("FileStorage"));

            builder.Services.AddScoped<
                IPrescriptionRequestRepository,
                PrescriptionRequestRepository>();

            builder.Services.AddScoped<
                IPrescriptionRequestService,
                PrescriptionRequestService>();

            builder.Services.AddScoped<
                ICurrentUserService,
                CurrentUserService>();

            builder.Services.AddScoped<
                IImageStorageService,
                LocalImageStorageService>();

            builder.Services.AddHostedService<AgentHeartbeatMonitorWorker>();
            builder.Services.AddHostedService<WhatsAppNotificationWorker>();

            var jwtOptions =
                builder.Configuration.GetSection("Jwt").Get<JwtOptions>();

            if (jwtOptions is null ||
                string.IsNullOrWhiteSpace(jwtOptions.SecretKey))
            {
                throw new InvalidOperationException(
                    "Jwt configuration was not configured. " +
                    "Please configure Jwt__SecretKey, Jwt__Issuer and Jwt__Audience.");
            }

            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme =
                    JwtBearerDefaults.AuthenticationScheme;

                options.DefaultChallengeScheme =
                    JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters =
                    new Microsoft.IdentityModel.Tokens.TokenValidationParameters
                    {
                        ValidateIssuer = false,
                        ValidateAudience = false,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = jwtOptions.Issuer,
                        ValidAudience = jwtOptions.Audience,
                        IssuerSigningKey =
                            new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(
                                System.Text.Encoding.UTF8.GetBytes(
                                    jwtOptions.SecretKey)),
                        ClockSkew = TimeSpan.Zero
                    };
            });

            builder.Services.AddAuthorization();

            builder.Services
                .AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.Converters.Add(
                        new System.Text.Json.Serialization.JsonStringEnumConverter());
                })
                .ConfigureApiBehaviorOptions(options =>
                {
                    options.SuppressModelStateInvalidFilter = true;
                });

            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            var app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();
            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllers();

            app.Run();
        }
    }
}