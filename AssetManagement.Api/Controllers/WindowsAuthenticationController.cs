using Microsoft.AspNetCore.Authentication.Negotiate;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AssetManagement.Application.Authorization;

namespace AssetManagement.Api.Controllers;

[ApiController]
[Route("api/windows-auth")]
public sealed class WindowsAuthenticationController
    : ControllerBase
{
    [HttpGet("me")]
    [Authorize(
        AuthenticationSchemes =
            NegotiateDefaults.AuthenticationScheme)]
    [HttpGet("me")]
    [Authorize(
    AuthenticationSchemes =
        NegotiateDefaults.AuthenticationScheme)]
    public IActionResult GetCurrentWindowsUser()
    {
        var customClaimTypes = new[]
        {
        AppClaimTypes.WindowsUserName,
        AppClaimTypes.EmployeeId,
        AppClaimTypes.Department,
        AppClaimTypes.Permission
    };

        var customClaims = User.Claims
            .Where(claim =>
                customClaimTypes.Contains(claim.Type))
            .Select(claim => new
            {
                Type = claim.Type,
                Value = claim.Value
            })
            .ToList();

        return Ok(new
        {
            IsAuthenticated =
                User.Identity?.IsAuthenticated ?? false,

            UserName =
                User.Identity?.Name,

            AuthenticationType =
                User.Identity?.AuthenticationType,

            CustomClaims = customClaims
        });
    }
}