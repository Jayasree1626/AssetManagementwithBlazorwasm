using System.Security.Claims;
using AssetManagement.Application.Abstractions;
using AssetManagement.Application.Authorization;
using AssetManagement.Contracts.AssetTransfers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.Api.Controllers;

[ApiController]
[Route("api/assets/{assetId:int}/transfers")]
[Authorize]
public sealed class AssetTransfersController
    : ControllerBase
{
    private readonly IAssetTransferService
        _assetTransferService;

    public AssetTransfersController(
        IAssetTransferService assetTransferService)
    {
        _assetTransferService =
            assetTransferService;
    }

    [HttpPost]
    [Authorize(
        Policy = AppPolicies.AssetsManage)]
    [ProducesResponseType(
        typeof(AssetTransferResponse),
        StatusCodes.Status201Created)]
    [ProducesResponseType(
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(
        StatusCodes.Status403Forbidden)]
    [ProducesResponseType(
        StatusCodes.Status404NotFound)]
    [ProducesResponseType(
        StatusCodes.Status409Conflict)]
    public async Task<
        ActionResult<AssetTransferResponse>>
        Transfer(
            int assetId,
            [FromBody] TransferAssetRequest request,
            CancellationToken cancellationToken)
    {
        string? transferredByUserId =
            User.FindFirstValue(
                ClaimTypes.NameIdentifier)
            ??
            User.FindFirstValue("sub");

        if (string.IsNullOrWhiteSpace(
                transferredByUserId))
        {
            return Unauthorized();
        }

        AssetTransferResponse result =
            await _assetTransferService
                .TransferAsync(
                    assetId,
                    request,
                    transferredByUserId,
                    cancellationToken);

        return CreatedAtAction(
            nameof(GetHistory),
            new
            {
                assetId
            },
            result);
    }

    [HttpGet]
    [Authorize(
        Policy = AppPolicies.AssetsAudit)]
    [ProducesResponseType(
        typeof(IReadOnlyList<
            AssetTransferResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(
        StatusCodes.Status403Forbidden)]
    [ProducesResponseType(
        StatusCodes.Status404NotFound)]
    public async Task<ActionResult<
        IReadOnlyList<AssetTransferResponse>>>
        GetHistory(
            int assetId,
            CancellationToken cancellationToken)
    {
        var history =
            await _assetTransferService
                .GetHistoryAsync(
                    assetId,
                    cancellationToken);

        return Ok(history);
    }
}