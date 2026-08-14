using AssetManagement.Application.Abstractions;
using AssetManagement.Application.Authorization;
using AssetManagement.Contracts.AssetRequests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AssetManagement.Api.Controllers;

/// <summary>
/// Handles asset-request creation and workflow operations.
/// </summary>
[ApiController]
[Route("api/asset-requests")]
[Authorize(
    Policy = AppPolicies.HybridAuthenticated)]
public sealed class AssetRequestsController
    : ControllerBase
{
    private readonly IAssetRequestService
        _assetRequestService;

    public AssetRequestsController(
        IAssetRequestService assetRequestService)
    {
        _assetRequestService =
            assetRequestService;
    }

    /// <summary>
    /// Creates an asset request as a draft or submits it
    /// immediately for Reporting Manager approval.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(
        typeof(AssetRequestResponse),
        StatusCodes.Status201Created)]
    [ProducesResponseType(
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(
        StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AssetRequestResponse>>
        Create(
            [FromBody] CreateAssetRequestRequest request,
            CancellationToken cancellationToken)
    {
        // This is ApplicationUser.Id from AspNetUsers.
        // It must come from authentication—not the request body.
        var currentUserId =
            User.FindFirstValue(
                ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(
                currentUserId))
        {
            return Unauthorized(
                new ProblemDetails
                {
                    Title =
                        "Application user ID is missing.",

                    Detail =
                        "The authenticated identity does not " +
                        "contain a NameIdentifier claim.",

                    Status =
                        StatusCodes.Status401Unauthorized
                });
        }

        // This is the business employee number,
        // such as EMP-1001.
        var employeeId =
            User.FindFirstValue(
                AppClaimTypes.EmployeeId);

        if (string.IsNullOrWhiteSpace(
                employeeId))
        {
            return BadRequest(
                new ProblemDetails
                {
                    Title =
                        "Employee ID is missing.",

                    Detail =
                        "The authenticated user does not have " +
                        "an employee_id claim.",

                    Status =
                        StatusCodes.Status400BadRequest
                });
        }

        var createdRequest =
            await _assetRequestService.CreateAsync(
                request,
                currentUserId,
                employeeId,
                cancellationToken);

        // We will add GET by ID shortly.
        // For now, return the created object and its location.
        return Created(
            $"/api/asset-requests/{createdRequest.Id}",
            createdRequest);
    }

    /// <summary>
    /// Approves, returns, or rejects the request at its
    /// current approval stage.
    /// </summary>
    [HttpPost("{id:int}/approval")]
    [ProducesResponseType(
        typeof(AssetRequestResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(
        StatusCodes.Status403Forbidden)]
    [ProducesResponseType(
        StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AssetRequestResponse>>
        ProcessApproval(
            int id,
            [FromBody] AssetApprovalActionRequest action,
            CancellationToken cancellationToken)
    {
        // Get the current approver's ApplicationUser.Id
        // from the authenticated user's claims.
        var currentUserId =
            User.FindFirstValue(
                ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(
                currentUserId))
        {
            return Unauthorized(
                new ProblemDetails
                {
                    Title =
                        "Application user ID is missing.",

                    Detail =
                        "The authenticated identity does not " +
                        "contain a NameIdentifier claim.",

                    Status =
                        StatusCodes.Status401Unauthorized
                });
        }

        // The service verifies:
        // 1. The request is waiting for approval.
        // 2. This user is the assigned approver.
        // 3. The user is not approving their own request.
        // 4. The requested status transition is valid.
        var updatedRequest =
            await _assetRequestService
                .ProcessApprovalAsync(
                    id,
                    action,
                    currentUserId,
                    cancellationToken);

        return Ok(updatedRequest);
    }
}