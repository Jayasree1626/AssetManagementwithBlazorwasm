using System.Security.Claims;
using AssetManagement.Application.Abstractions;
using AssetManagement.Application.Authorization;
using AssetManagement.Contracts.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = AppRoles.Admin)]
public sealed class UsersController : ControllerBase
{
    private readonly IUserManagementService
        _userManagementService;

    public UsersController(
        IUserManagementService userManagementService)
    {
        _userManagementService =
            userManagementService;
    }

    [HttpGet]
    [ProducesResponseType(
        typeof(IReadOnlyList<UserResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(
        StatusCodes.Status403Forbidden)]
    public async Task<
        ActionResult<IReadOnlyList<UserResponse>>>
        GetAll(
            CancellationToken cancellationToken)
    {
        var users =
            await _userManagementService
                .GetAllAsync(cancellationToken);

        return Ok(users);
    }

    [HttpPut("{userId}/roles")]
    [ProducesResponseType(
        typeof(UserResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(
        StatusCodes.Status403Forbidden)]
    [ProducesResponseType(
        StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponse>>
        UpdateRoles(
            string userId,
            [FromBody] UpdateUserRolesRequest request,
            CancellationToken cancellationToken)
    {
        string? currentUserId =
            User.FindFirstValue(
                ClaimTypes.NameIdentifier)
            ??
            User.FindFirstValue("sub");

        bool removingOwnAdminRole =
            string.Equals(
                currentUserId,
                userId,
                StringComparison.Ordinal)
            &&
            !request.Roles.Contains(
                AppRoles.Admin,
                StringComparer.OrdinalIgnoreCase);

        if (removingOwnAdminRole)
        {
            return BadRequest(new
            {
                message =
                    "You cannot remove your own Admin role."
            });
        }

        var updatedUser =
            await _userManagementService
                .UpdateRolesAsync(
                    userId,
                    request,
                    cancellationToken);

        return Ok(updatedUser);
    }
}