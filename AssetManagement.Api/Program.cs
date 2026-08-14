using AssetManagement.Api.ExceptionHandling;
using AssetManagement.Application.Abstractions;
using AssetManagement.Application.Authorization;
using AssetManagement.Application.Services;
using AssetManagement.Infrastructure.Authentication;
using AssetManagement.Infrastructure.Data;
using AssetManagement.Infrastructure.Data.Seed;
using AssetManagement.Infrastructure.Identity;
using AssetManagement.Infrastructure.Repositories;
using AssetManagement.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.Negotiate;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;

using AppAuthenticationService =
    AssetManagement.Application.Abstractions.IAuthenticationService;

using InfrastructureAuthenticationService =
    AssetManagement.Infrastructure.Authentication.AuthenticationService;

var builder =
    WebApplication.CreateBuilder(args);

const string HybridAuthenticationScheme =
    "Hybrid";

// ---------------------------------------------------------
// MVC controllers
// ---------------------------------------------------------

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen();

// ---------------------------------------------------------
// CORS
// Allows the Blazor WebAssembly client to call this API
// and send authentication cookies.
// ---------------------------------------------------------

builder.Services.AddCors(options =>
{
    options.AddPolicy(
        "BlazorClient",
        policy =>
        {
            policy
                .WithOrigins(
                    "https://localhost:7279")
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
        });
});

// ---------------------------------------------------------
// General services
// ---------------------------------------------------------

builder.Services.AddDataProtection();

builder.Services.AddSingleton(
    TimeProvider.System);

builder.Services.AddProblemDetails();

builder.Services.AddExceptionHandler<
    GlobalExceptionHandler>();

// ---------------------------------------------------------
// Database configuration
// ---------------------------------------------------------

var connectionString =
    builder.Configuration.GetConnectionString(
        "AssetManagementDatabase")
    ?? throw new InvalidOperationException(
        "Connection string " +
        "'AssetManagementDatabase' was not found.");

builder.Services.AddDbContext<
    AssetManagementDbContext>(
    options =>
    {
        options.UseSqlServer(
            connectionString);

        if (builder.Environment.IsDevelopment())
        {
            options.EnableDetailedErrors();

            options.EnableSensitiveDataLogging();
        }
    });

// ---------------------------------------------------------
// ASP.NET Core Identity
// ---------------------------------------------------------

builder.Services
    .AddIdentityCore<ApplicationUser>(
        options =>
        {
            options.User.RequireUniqueEmail =
                true;

            options.Password.RequiredLength =
                8;

            options.Password.RequireDigit =
                true;

            options.Password.RequireLowercase =
                true;

            options.Password.RequireUppercase =
                true;

            options.Password.RequireNonAlphanumeric =
                true;

            options.Lockout.AllowedForNewUsers =
                true;

            options.Lockout.MaxFailedAccessAttempts =
                5;

            options.Lockout.DefaultLockoutTimeSpan =
                TimeSpan.FromMinutes(15);
        })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<
        AssetManagementDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

// ---------------------------------------------------------
// Application and Infrastructure services
// ---------------------------------------------------------

builder.Services.AddScoped<
    IAssetRepository,
    AssetRepository>();

builder.Services.AddScoped<
    IDepartmentRepository,
    DepartmentRepository>();

builder.Services.AddScoped<
    IAssetService,
    AssetService>();


builder.Services.AddScoped<
    AppAuthenticationService,
    InfrastructureAuthenticationService>();

builder.Services.AddScoped<
    IdentitySeeder>();

builder.Services.AddScoped<
    IUserManagementService,
    UserManagementService>();

builder.Services.AddScoped<
    IAssetTransferService,
    AssetTransferService>();

builder.Services.AddScoped<
    IDepartmentService,
    DepartmentService>();
builder.Services.AddScoped<
    IAssetRequestRepository,
    AssetRequestRepository>();
builder.Services.AddScoped<
    IAssetRequestService,
    AssetRequestService>();

builder.Services.AddSingleton<
    IRefreshTokenGenerator,
    RefreshTokenGenerator>();

builder.Services.AddScoped<
    IJwtTokenGenerator,
    JwtTokenGenerator>();

// Runs after Windows Authentication creates
// the ClaimsPrincipal and adds application claims.
builder.Services.AddTransient<
    IClaimsTransformation,
    WindowsClaimsTransformation>();

// ---------------------------------------------------------
// JWT configuration
// ---------------------------------------------------------

builder.Services.Configure<JwtOptions>(
    builder.Configuration.GetSection(
        JwtOptions.SectionName));

var jwtOptions =
    builder.Configuration
        .GetSection(JwtOptions.SectionName)
        .Get<JwtOptions>()
    ?? throw new InvalidOperationException(
        "JWT configuration was not found.");

if (string.IsNullOrWhiteSpace(
        jwtOptions.Issuer))
{
    throw new InvalidOperationException(
        "JWT issuer was not configured.");
}

if (string.IsNullOrWhiteSpace(
        jwtOptions.Audience))
{
    throw new InvalidOperationException(
        "JWT audience was not configured.");
}

if (string.IsNullOrWhiteSpace(
        jwtOptions.SigningKey))
{
    throw new InvalidOperationException(
        "JWT signing key was not configured.");
}

byte[] signingKeyBytes;

try
{
    signingKeyBytes =
        Convert.FromBase64String(
            jwtOptions.SigningKey);
}
catch (FormatException exception)
{
    throw new InvalidOperationException(
        "JWT signing key must be a valid Base64 string.",
        exception);
}

var signingKey =
    new SymmetricSecurityKey(
        signingKeyBytes);

// ---------------------------------------------------------
// Authentication
//
// Default authentication remains JWT for existing endpoints.
//
// The Hybrid scheme decides:
// access_token cookie exists -> JWT
// no access_token cookie     -> Windows Authentication
// ---------------------------------------------------------

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddPolicyScheme(
        HybridAuthenticationScheme,
        "JWT or Windows Authentication",
        options =>
        {
            options.ForwardDefaultSelector =
                context =>
                {
                    var hasAccessToken =
                        context.Request.Cookies
                            .ContainsKey(
                                "access_token");

                    return hasAccessToken
                        ? JwtBearerDefaults
                            .AuthenticationScheme
                        : NegotiateDefaults
                            .AuthenticationScheme;
                };
        })
    .AddJwtBearer(
        JwtBearerDefaults.AuthenticationScheme,
        options =>
        {
            options.TokenValidationParameters =
                new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer =
                        jwtOptions.Issuer,

                    ValidateAudience = true,
                    ValidAudience =
                        jwtOptions.Audience,

                    ValidateIssuerSigningKey =
                        true,

                    IssuerSigningKey =
                        signingKey,

                    ValidateLifetime = true,

                    ClockSkew =
                        TimeSpan.Zero,

                    NameClaimType =
                        ClaimTypes.Name,

                    RoleClaimType =
                        ClaimTypes.Role
                };

            options.Events =
                new JwtBearerEvents
                {
                    OnMessageReceived =
                        context =>
                        {
                            // Read JWT from the secure
                            // HttpOnly cookie.
                            context.Token =
                                context.Request.Cookies[
                                    "access_token"];

                            return Task.CompletedTask;
                        }
                };
        })
    .AddNegotiate();

// ---------------------------------------------------------
// Authorization policies
// ---------------------------------------------------------

builder.Services.AddAuthorization(options =>
{
    // Allows a protected controller to use either
    // JWT authentication or Windows Authentication.
    options.AddPolicy(
        AppPolicies.HybridAuthenticated,
        policy =>
        {
            policy.AddAuthenticationSchemes(
                HybridAuthenticationScheme);

            policy.RequireAuthenticatedUser();
        });

    options.AddPolicy(
        AppPolicies.AssetsRead,
        policy =>
        {
            policy.RequireRole(
                AppRoles.Admin,
                AppRoles.Manager,
                AppRoles.Employee,
                AppRoles.Auditor);
        });

    options.AddPolicy(
        AppPolicies.AssetsManage,
        policy =>
        {
            policy.RequireRole(
                AppRoles.Admin,
                AppRoles.Manager);
        });

    options.AddPolicy(
        AppPolicies.AssetsDelete,
        policy =>
        {
            policy.RequireRole(
                AppRoles.Admin);
        });

    options.AddPolicy(
        AppPolicies.AssetsAudit,
        policy =>
        {
            policy.RequireRole(
                AppRoles.Admin,
                AppRoles.Auditor);
        });
});

// ---------------------------------------------------------
// Build application
// ---------------------------------------------------------

var app =
    builder.Build();

// ---------------------------------------------------------
// Global exception handling
// ---------------------------------------------------------

app.UseExceptionHandler();

// ---------------------------------------------------------
// Startup data seeding
//
// A DI scope is required because DbContext and
// IdentitySeeder are scoped services.
// ---------------------------------------------------------

using (var scope =
    app.Services.CreateScope())
{
    var services =
        scope.ServiceProvider;

    // Seed the application roles.
    var identitySeeder =
        services.GetRequiredService<
            IdentitySeeder>();

    await identitySeeder.SeedRolesAsync();

    // Assign the configured development user
    // to the Admin role.
    if (app.Environment.IsDevelopment())
    {
        var adminEmail =
            app.Configuration[
                "DevelopmentAdmin:Email"];

        if (!string.IsNullOrWhiteSpace(
                adminEmail))
        {
            await identitySeeder.AssignRoleAsync(
                adminEmail,
                AppRoles.Admin);
        }
    }

    // Seed Development, HR, Finance and IT
    // when the Departments table is empty.
    var dbContext =
        services.GetRequiredService<
            AssetManagementDbContext>();

    await DepartmentSeeder.SeedAsync(
        dbContext);
}

// ---------------------------------------------------------
// HTTP request pipeline
// ---------------------------------------------------------

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();

    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseCors(
    "BlazorClient");

// Authentication must run before authorization.
app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();