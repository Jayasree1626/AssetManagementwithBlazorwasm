using AssetManagement.Application.Abstractions;
using AssetManagement.Application.Authorization;
using AssetManagement.Contracts.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.Api.Controllers;

[ApiController]
[Route("api/asset-assignees")]
[Authorize(
    Policy = AppPolicies.AssetsManage)]
public sealed class AssetAssigneesController
    : ControllerBase
{
    private readonly IUserManagementService
        _userManagementService;

    public AssetAssigneesController(
        IUserManagementService userManagementService)
    {
        _userManagementService =
            userManagementService;
    }

    [HttpGet]
    [ProducesResponseType(
        typeof(IReadOnlyList<
            AssignableUserResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(
        StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<
        IReadOnlyList<AssignableUserResponse>>>
        GetAll(
            CancellationToken cancellationToken)
    {
        var users =
            await _userManagementService
                .GetAssignableUsersAsync(
                    cancellationToken);

        return Ok(users);
    }
}