using AssetManagement.Application.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace AssetManagement.Infrastructure.Identity;

public sealed class IdentitySeeder
{
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<IdentitySeeder> _logger;

    public IdentitySeeder(
        RoleManager<IdentityRole> roleManager,
        UserManager<ApplicationUser> userManager,
        ILogger<IdentitySeeder> logger)
    {
        _roleManager = roleManager;
        _userManager = userManager;
        _logger = logger;
    }

    public async Task SeedRolesAsync()
    {
        foreach (var roleName in AppRoles.All)
        {
            var roleExists =
                await _roleManager.RoleExistsAsync(
                    roleName);

            if (roleExists)
            {
                continue;
            }

            var result =
                await _roleManager.CreateAsync(
                    new IdentityRole(roleName));

            if (!result.Succeeded)
            {
                var errors = string.Join(
                    "; ",
                    result.Errors.Select(
                        error => error.Description));

                throw new InvalidOperationException(
                    $"Unable to create role '{roleName}': {errors}");
            }

            _logger.LogInformation(
                "Created Identity role {RoleName}.",
                roleName);
        }
    }
        public async Task AssignRoleAsync(
    string email,
    string roleName)
    {
        var user =
            await _userManager.FindByEmailAsync(
                email.Trim());

        if (user is null)
        {
            throw new InvalidOperationException(
                $"User '{email}' was not found.");
        }

        bool roleExists =
            await _roleManager.RoleExistsAsync(
                roleName);

        if (!roleExists)
        {
            throw new InvalidOperationException(
                $"Role '{roleName}' does not exist.");
        }

        bool alreadyHasRole =
            await _userManager.IsInRoleAsync(
                user,
                roleName);

        if (alreadyHasRole)
        {
            return;
        }

        var result =
            await _userManager.AddToRoleAsync(
                user,
                roleName);

        if (!result.Succeeded)
        {
            string errors = string.Join(
                "; ",
                result.Errors.Select(
                    error => error.Description));

            throw new InvalidOperationException(
                $"Unable to assign role: {errors}");
        }

        _logger.LogInformation(
            "Assigned role {RoleName} to {Email}.",
            roleName,
            email);
    }
}
