using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Pharmacy_Warehouse_Application.Common.Mappings;
using Pharmacy_Warehouse_Application.DTO.notifications;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.Agent;
using Pharmacy_Warehouse_Application.Interfaces.Admin;
using Pharmacy_Warehouse_Application.Interfaces.Authentication;
using Pharmacy_Warehouse_Application.Interfaces.currentuser;
using Pharmacy_Warehouse_Application.Interfaces.imagestorage;
using Pharmacy_Warehouse_Application.Interfaces.notification;
using Pharmacy_Warehouse_Application.Interfaces.orders;
using Pharmacy_Warehouse_Application.Interfaces.support;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
using Pharmacy_Warehouse_Application.Interfaces.prescription;
using Pharmacy_Warehouse_Application.Interfaces.Security;
using Pharmacy_Warehouse_Application.Interfaces.whatsappclient;
using Pharmacy_Warehouse_Application.Services;
using pharmacy_warehouse_Domain.Models;
using pharmacy_warehouse_Infrastructure.Background;
using pharmacy_warehouse_Infrastructure.Options;
using pharmacy_warehouse_Infrastructure.Persistence;
using pharmacy_warehouse_Infrastructure.Persistence.Repositories;
using pharmacy_warehouse_Infrastructure.Services;
using pharmacy_warehouse_platform.Swagger;
using pharmacy_warehouse_platform.Services;
using pharmacy_warehouse_platform.Middleware;
using Pharmacy_Warehouse_Application.Interfaces.admin_warehouse;
using Pharmacy_Warehouse_Application.Interfaces.warehouse;
using Pharmacy_Warehouse_Application.Interfaces.returns;

namespace pharmacy_warehouse_platform
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            var connectionString =
       builder.Configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Connection string 'DefaultConnection' was not configured. " +
                    "Please configure ConnectionStrings__DefaultConnection environment variable.");
            }

            // AddDbContext registers ApplicationDbContext with a scoped lifetime by default.
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseNpgsql(
                    connectionString,
                    npgsqlOptions => npgsqlOptions.UseNetTopologySuite()));

            builder.Services
                .AddIdentityCore<User>(options =>
                {
                    options.User.RequireUniqueEmail = true;
                    options.User.AllowedUserNameCharacters =
                        "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+!#$%&'*?/=`{|}~^";

                    options.Password.RequiredLength = 8;
                    options.Password.RequireDigit = false;
                    options.Password.RequireLowercase = false;
                    options.Password.RequireUppercase = false;
                    options.Password.RequireNonAlphanumeric = false;

                    options.Lockout.AllowedForNewUsers = true;
                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                })
                .AddRoles<IdentityRole<Guid>>()
                .AddEntityFrameworkStores<ApplicationDbContext>();

            builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
            builder.Services.AddAutoMapper(_ => { }, typeof(MappingProfile).Assembly);

            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
            builder.Services.AddScoped<IAuthService, AuthService>();
            builder.Services.AddScoped<IAdminService, AdminService>();
            builder.Services.AddScoped<IAdminPharmacyBranchService, AdminPharmacyBranchService>();
            builder.Services.AddScoped<IIdentityUserService, IdentityUserService>();
            builder.Services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
            builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
            builder.Services.AddScoped<ICancellableUnitOfWork, UnitOfWork>();

            builder.Services.AddScoped<ITokenService, TokenService>();
            // Generic repositories
            builder.Services.AddScoped(
                typeof(ICancellableRepository<>),
                typeof(Repository<>));

            builder.Services.AddScoped(
                typeof(IRepository<>),
                typeof(Repository<>));

            // Agent heartbeat
            builder.Services.AddScoped<IAgentHeartbeatService, AgentHeartbeatService>();
            builder.Services.AddScoped<
                IAgentConnectionInitializationService,
                AgentConnectionInitializationService>();
            builder.Services.AddScoped<
                IAgentHeartbeatMonitorService,
                AgentHeartbeatMonitorService>();
            builder.Services.AddScoped<
                IAgentHeartbeatMonitorRepository,
                AgentHearthbeatMointerRepo>();

            // Prescription requests
            builder.Services.AddScoped<
                IPrescriptionRequestService,
                PrescriptionRequestService>();
            builder.Services.AddScoped<
                IPharmacyPrescriptionRequestService,
                PharmacyPrescriptionRequestService>();
            builder.Services.AddScoped<IPharmacyAccessService, PharmacyAccessService>();
            builder.Services.AddScoped<IPharmacyBranchService, PharmacyBranchService>();
            builder.Services.AddScoped<IPharmacyBranchEmployeeService, PharmacyBranchEmployeeService>();
            builder.Services.AddScoped<IPharmacyWarehouseService, PharmacyWarehouseService>();
            builder.Services.AddScoped<IPharmacyCartService, PharmacyCartService>();
            builder.Services.AddScoped<IShortageImportService, ShortageImportService>();
            builder.Services.AddScoped<IPharmacyOrderService, PharmacyOrderService>();
            builder.Services.AddScoped<IWarehouseOrderService, WarehouseOrderService>();
            builder.Services.AddScoped<IAdminOrderService, AdminOrderService>();
            builder.Services.AddScoped<ISupportTicketService, SupportTicketService>();
            builder.Services.AddScoped<IAdminSupportTicketService, AdminSupportTicketService>();
            builder.Services.AddScoped<
                IPrescriptionRequestExpirationService,
                PrescriptionRequestExpirationService>();
            builder.Services.AddScoped<
                IPrescriptionRequestImageService,
                PrescriptionRequestImageService>();
            builder.Services.AddScoped<
                IPrescriptionRequestRepository,
                PrescriptionRequestRepository>();
            builder.Services.AddScoped<IImageStorageService, LocalImageStorageService>();
            builder.Services.AddScoped<
    INotificationRepository,
    NotificationRepository>();

            builder.Services.AddScoped<
                INotificationService,
                NotificationService>();
            // Options
            builder.Services.Configure<FileStorageOptions>(
                builder.Configuration.GetSection("FileStorage"));
            builder.Services.Configure<WhatsAppOptions>(
                builder.Configuration.GetSection("WhatsApp"));

            // WhatsApp client
            builder.Services.AddHttpClient<IWhatsAppClient, WhatsAppClient>();
            builder.Services.AddScoped<IAdminWarehouseService,AdminWarehouseService>();
            builder.Services.AddScoped<IAdminWarehouseRepository, AdminWarehouseRepository>();
            builder.Services.AddScoped<IWarehouseConnectionRepo, WarehouseConnectionRepo>();
            builder.Services.AddHostedService<AgentHeartbeatMonitorWorker>();
            if (builder.Environment.IsDevelopment()
                && !string.IsNullOrWhiteSpace(builder.Configuration["SeedData:WarehousePassword"]))
            {
                builder.Services.AddHostedService<DemoWarehouseHeartbeatWorker>();
            }
            builder.Services.AddHostedService<WhatsAppNotificationWorker>();
            builder.Services.AddHostedService<PrescriptionRequestExpirationWorker>();
            builder.Services.AddHostedService<ReturnOverdueNotificationWorker>();
            builder.Services.AddScoped<IAdminDrugRepository, AdminDrugRepository>();
            builder.Services.AddScoped<IAdminDrugService, AdminDrugService>();
            builder.Services.AddScoped<IAgentCatalogueRepository, AgentCatalogueRepository>();
            builder.Services.AddScoped<IAgentCatalogueSyncService, AgentCatalogueSyncService>();
            builder.Services.AddScoped<IAdminWarehouseControlService, AdminWarehouseControlService>();
            builder.Services.AddScoped<IWarehousePortalService,WarehousePortalService>();
            builder.Services.AddScoped<IWarehousePortalRepository, WarehousePortalRepository>();   
            builder.Services.AddScoped<IWarehousePricingService, WarehousePricingService>();
            builder.Services.AddScoped<IWarehousePricingRepository, Warehousepricingrepository>();
            builder.Services.AddScoped<IPharmacySearchService, PharmacySearchService>();
            builder.Services.AddScoped<IPharmacySearchRepository, PharmacySearchRepository>();
            builder.Services.AddScoped<ICoveringWarehouseService, CoveringWarehouseService>();
            builder.Services.AddScoped<ICommissionService,CommissionService>();
            builder.Services.AddScoped<IRatingService,RatingService>();
            builder.Services.AddScoped<IReportService,ReportService>();
            builder.Services.AddScoped<IReturnService,ReturnService>();
            builder.Services.AddScoped<IReturnRepository, ReturnsRepo>();
            builder.Services.AddScoped<IReportRepository,ReportRepository>();
            builder.Services.AddScoped<IRatingRepository, Ratingrepository>();
            builder.Services.AddScoped<ICommissionRepository, commissionRepository>();


            var jwtOptions = builder.Configuration.GetSection("Jwt").Get<JwtOptions>();

            if (jwtOptions is null || string.IsNullOrWhiteSpace(jwtOptions.SecretKey))
            {
                throw new InvalidOperationException(
                    "Jwt configuration was not configured. Please configure Jwt__SecretKey, Jwt__Issuer and Jwt__Audience.");
            }

            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            }).AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
                {
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidAudience = jwtOptions.Audience,
                    IssuerSigningKey = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(
                        System.Text.Encoding.UTF8.GetBytes(jwtOptions.SecretKey)),
                    ClockSkew = TimeSpan.Zero
                }; 
                options.Events = new JwtBearerEvents
                {
                    OnChallenge = async context =>
                    {
                        context.HandleResponse();

                        if (context.Response.HasStarted)
                            return;

                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        await context.Response.WriteAsJsonAsync(
                            ApiResponse.Failure(
                                StatusCodes.Status401Unauthorized,
                                "Authentication is required."));
                    },

                    OnForbidden = async context =>
                    {
                        if (context.Response.HasStarted)
                            return;

                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        await context.Response.WriteAsJsonAsync(
                            ApiResponse.Failure(
                                StatusCodes.Status403Forbidden,
                                "You do not have permission to access this resource."));
                    }
                };
            });
            builder.Services.AddAuthorization();

            builder.Services.AddControllers().AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
            }).ConfigureApiBehaviorOptions(options =>
            {
                options.SuppressModelStateInvalidFilter = true;
            });

            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(options =>
            {
                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Paste the access token returned by POST /api/auth/login. Do not include the 'Bearer ' prefix."
                });

                options.OperationFilter<AuthorizeOperationFilter>();
            });

            var app = builder.Build();
            await using (var scope = app.Services.CreateAsyncScope())
            {
                // 1. Create Identity roles
                await DatabaseSeeder.SeedRolesOnlyAsync(
                    scope.ServiceProvider);

                // 2. Create the first production SuperAdmin if enabled
                await DatabaseSeeder.BootstrapFirstSuperAdminAsync(
                    scope.ServiceProvider,
                    builder.Configuration);

                // 3. Seed demo accounts only in Development
                if (app.Environment.IsDevelopment())
                {
                    await DatabaseSeeder.SeedAsync(
                        scope.ServiceProvider,
                        seedDemoPharmacies: true,
                        demoPharmacyPassword:
                            builder.Configuration["SeedData:PharmacyPassword"],
                        demoPatientPassword:
                            builder.Configuration["SeedData:PatientPassword"],
                        demoAdminPassword:
                            builder.Configuration["SeedData:AdminPassword"],
                        demoWarehousePassword:
                            builder.Configuration["SeedData:WarehousePassword"]);
                }
            }

            // Configure the HTTP request pipeline.
            //if (app.Environment.IsDevelopment())
            //{
                app.UseSwagger();
                app.UseSwaggerUI();
            //}

            app.UseHttpsRedirection();
            app.UseAuthentication();
            app.UseMiddleware<AccountApprovalMiddleware>();
            app.UseAuthorization();

            app.MapControllers();

            await app.RunAsync();
        }
    }
}
