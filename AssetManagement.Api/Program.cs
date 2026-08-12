using AssetManagement.Api.ExceptionHandling;
using AssetManagement.Application.Abstractions;
using AssetManagement.Application.Authorization;
using AssetManagement.Application.Services;
using AssetManagement.Infrastructure.Authentication;
using AssetManagement.Infrastructure.Data;
using AssetManagement.Infrastructure.Identity;
using AssetManagement.Infrastructure.Repositories;
using AssetManagement.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.Negotiate;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using AppAuthenticationService = AssetManagement.Application.Abstractions.IAuthenticationService;
using InfrastructureAuthenticationService = AssetManagement.Infrastructure.Authentication.AuthenticationService;


var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddCors(options =>
{
    options.AddPolicy("BlazorClient", policy =>
    {
        policy
            .WithOrigins("https://localhost:7279")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddDataProtection();
builder.Services.AddSingleton(TimeProvider.System);
var connectionString =
    builder.Configuration.GetConnectionString(
        "AssetManagementDatabase")
    ?? throw new InvalidOperationException(
        "Connection string 'AssetManagementDatabase' was not found.");

builder.Services.AddDbContext<AssetManagementDbContext>(
    options =>
    {
        options.UseSqlServer(connectionString);

        if (builder.Environment.IsDevelopment())
        {
            options.EnableDetailedErrors();
            options.EnableSensitiveDataLogging();
        }
    });
builder.Services.AddScoped<IAssetRepository, AssetRepository>();

builder.Services.AddScoped<IAssetService, AssetService>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services
    .AddIdentityCore<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;

        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;

        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan =
            TimeSpan.FromMinutes(15);
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AssetManagementDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

builder.Services.AddProblemDetails();
builder.Services.AddScoped<
    AppAuthenticationService,
    InfrastructureAuthenticationService>();
builder.Services.AddScoped<IdentitySeeder>();
builder.Services.Configure<JwtOptions>(
    builder.Configuration.GetSection(
        JwtOptions.SectionName));

builder.Services.AddScoped<
    IJwtTokenGenerator,
    JwtTokenGenerator>();
var jwtOptions =
    builder.Configuration
        .GetSection(JwtOptions.SectionName)
        .Get<JwtOptions>()
    ?? throw new InvalidOperationException(
        "JWT configuration was not found.");

if (string.IsNullOrWhiteSpace(jwtOptions.Issuer))
{
    throw new InvalidOperationException(
        "JWT issuer was not configured.");
}

if (string.IsNullOrWhiteSpace(jwtOptions.Audience))
{
    throw new InvalidOperationException(
        "JWT audience was not configured.");
}

if (string.IsNullOrWhiteSpace(jwtOptions.SigningKey))
{
    throw new InvalidOperationException(
        "JWT signing key was not configured.");
}

var signingKeyBytes =
    Convert.FromBase64String(
        jwtOptions.SigningKey);

var signingKey =
    new SymmetricSecurityKey(
        signingKeyBytes);
const string HybridAuthenticationScheme =
    "Hybrid";

builder.Services
    .AddAuthentication(options =>
{
    // Normal API requests continue using the JWT cookie.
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
                            .ContainsKey("access_token");

                    return hasAccessToken
                        ? JwtBearerDefaults.AuthenticationScheme
                        : NegotiateDefaults.AuthenticationScheme;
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
                ValidIssuer = jwtOptions.Issuer,

                ValidateAudience = true,
                ValidAudience = jwtOptions.Audience,

                ValidateIssuerSigningKey = true,
                IssuerSigningKey = signingKey,

                ValidateLifetime = true,

                ClockSkew = TimeSpan.Zero,

                NameClaimType = ClaimTypes.Name,
                RoleClaimType = ClaimTypes.Role
            };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                context.Token =
                    context.Request.Cookies[
                        "access_token"];

                return Task.CompletedTask;
            }
        };
    })
    .AddNegotiate();

builder.Services.AddAuthorization(options =>
{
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
builder.Services.AddSingleton<
    IRefreshTokenGenerator,
    RefreshTokenGenerator>();
builder.Services.AddScoped<
    IUserManagementService,
    UserManagementService>();
builder.Services.AddScoped<
    IAssetTransferService,
    AssetTransferService>();
builder.Services.AddTransient<
    IClaimsTransformation,
    WindowsClaimsTransformation>();

var app = builder.Build();
app.UseExceptionHandler();
using (var scope = app.Services.CreateScope())
{
    var identitySeeder =
        scope.ServiceProvider
            .GetRequiredService<IdentitySeeder>();

    await identitySeeder.SeedRolesAsync();

    if (app.Environment.IsDevelopment())
    {
        string? adminEmail =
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
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("BlazorClient");
app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();
