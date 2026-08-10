using AssetManagement.Application.Authorization;
using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;

namespace AssetManagement.Infrastructure.Authentication;

public sealed class WindowsClaimsTransformation
    : IClaimsTransformation
{
    public Task<ClaimsPrincipal> TransformAsync(
        ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true)
        {
            return Task.FromResult(principal);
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
            // Don't add Windows claims to JWT users.
            return Task.FromResult(principal);
        }

        var customIdentity =
            new ClaimsIdentity("CustomClaims");

        AddClaimIfMissing(
            principal,
            customIdentity,
            AppClaimTypes.WindowsUserName,
            principal.Identity.Name ?? string.Empty);

        AddClaimIfMissing(
            principal,
            customIdentity,
            AppClaimTypes.EmployeeId,
            "EMP-1001");

        AddClaimIfMissing(
            principal,
            customIdentity,
            AppClaimTypes.Department,
            "IT");

        AddClaimIfMissing(
            principal,
            customIdentity,
            AppClaimTypes.Permission,
            "assets.read");

        AddClaimIfMissing(
            principal,
            customIdentity,
            AppClaimTypes.Permission,
            "assets.manage");

        if (customIdentity.Claims.Any())
        {
            principal.AddIdentity(customIdentity);
        }

        return Task.FromResult(principal);
    }

    private static void AddClaimIfMissing(
        ClaimsPrincipal principal,
        ClaimsIdentity identity,
        string claimType,
        string claimValue)
    {
        var alreadyExists =
            principal.HasClaim(
                claimType,
                claimValue);

        if (!alreadyExists)
        {
            identity.AddClaim(
                new Claim(
                    claimType,
                    claimValue));
        }
    }
}