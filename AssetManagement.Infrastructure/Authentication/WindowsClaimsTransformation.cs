using AssetManagement.Application.Authorization;
using AssetManagement.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AssetManagement.Infrastructure.Authentication;

public sealed class WindowsClaimsTransformation
    : IClaimsTransformation
{
    private readonly UserManager<ApplicationUser>
        _userManager;

    public WindowsClaimsTransformation(
        UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<ClaimsPrincipal> TransformAsync(
        ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true)
        {
            return principal;
        }

        var authenticationType =
            principal.Identity.AuthenticationType;

        var isWindowsAuthentication =
            string.Equals(
                authenticationType,
                "NTLM",
                StringComparison.OrdinalIgnoreCase)
            ||
            string.Equals(
                authenticationType,
                "Negotiate",
                StringComparison.OrdinalIgnoreCase)
            ||
            string.Equals(
                authenticationType,
                "Kerberos",
                StringComparison.OrdinalIgnoreCase);

        if (!isWindowsAuthentication)
        {
            // JWT users aren't changed here.
            return principal;
        }

        var windowsUserName =
            principal.Identity.Name;

        if (string.IsNullOrWhiteSpace(windowsUserName))
        {
            return principal;
        }

        var customIdentity =
            new ClaimsIdentity(
                "ApplicationClaims",
                ClaimTypes.Name,
                ClaimTypes.Role);

        AddClaimIfMissing(
            principal,
            customIdentity,
            AppClaimTypes.WindowsUserName,
            windowsUserName);

        var applicationUser =
            await _userManager.Users
                .AsNoTracking()
                .SingleOrDefaultAsync(user =>
                    user.WindowsUserName ==
                        windowsUserName);

        if (applicationUser is null ||
            !applicationUser.IsActive)
        {
            // Windows authenticated the person, but the person
            // isn't registered as an active application user.
            principal.AddIdentity(customIdentity);
            return principal;
        }

        // Add the AspNetUsers.Id value to the principal.
        //
        // The workflow uses this claim for:
        // RequestedByUserId
        // ApproverUserId
        // PerformedByUserId
        // Notification.UserId
        AddClaimIfMissing(
            principal,
            customIdentity,
            ClaimTypes.NameIdentifier,
            applicationUser.Id);

        if (!string.IsNullOrWhiteSpace(
                applicationUser.EmployeeId))
        {
            AddClaimIfMissing(
                principal,
                customIdentity,
                AppClaimTypes.EmployeeId,
                applicationUser.EmployeeId);
        }

        if (!string.IsNullOrWhiteSpace(
                applicationUser.Department))
        {
            AddClaimIfMissing(
                principal,
                customIdentity,
                AppClaimTypes.Department,
                applicationUser.Department);
        }

        var roles =
            await _userManager.GetRolesAsync(
                applicationUser);

        foreach (var role in roles)
        {
            AddClaimIfMissing(
                principal,
                customIdentity,
                ClaimTypes.Role,
                role);
        }

        var permissions =
            GetPermissionsForRoles(roles);

        foreach (var permission in permissions)
        {
            AddClaimIfMissing(
                principal,
                customIdentity,
                AppClaimTypes.Permission,
                permission);
        }

        principal.AddIdentity(customIdentity);

        return principal;
    }

    private static IReadOnlySet<string>
        GetPermissionsForRoles(
            IEnumerable<string> roles)
    {
        var permissions =
            new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

        foreach (var role in roles)
        {
            switch (role)
            {
                case AppRoles.Admin:
                    permissions.Add("assets.read");
                    permissions.Add("assets.manage");
                    permissions.Add("assets.delete");
                    permissions.Add("assets.audit");
                    break;

                case AppRoles.Manager:
                    permissions.Add("assets.read");
                    permissions.Add("assets.manage");
                    break;

                case AppRoles.Employee:
                    permissions.Add("assets.read");
                    break;

                case AppRoles.Auditor:
                    permissions.Add("assets.read");
                    permissions.Add("assets.audit");
                    break;
            }
        }

        return permissions;
    }

    private static void AddClaimIfMissing(
        ClaimsPrincipal principal,
        ClaimsIdentity identity,
        string claimType,
        string claimValue)
    {
        var existsInPrincipal =
            principal.HasClaim(
                claimType,
                claimValue);

        var existsInNewIdentity =
            identity.HasClaim(
                claimType,
                claimValue);

        if (!existsInPrincipal &&
            !existsInNewIdentity)
        {
            identity.AddClaim(
                new Claim(
                    claimType,
                    claimValue));
        }
    }
}