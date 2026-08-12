using AssetManagement.Application.Abstractions;
using AssetManagement.Application.Authorization;
using AssetManagement.Application.Exceptions;
using AssetManagement.Contracts.Assets;
using AssetManagement.Contracts.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace AssetManagement.Api.Controllers;

[ApiController]
[Route("api/assets")]
[Authorize(
    Policy = AppPolicies.HybridAuthenticated)]
public sealed class AssetsController : ControllerBase
{
    private readonly IAssetService _assetService;

    public AssetsController(IAssetService assetService)
    {
        _assetService = assetService;
    }

    [HttpGet]
    [Authorize(
    Policy = AppPolicies.AssetsRead)]
    [ProducesResponseType(
    typeof(PagedResult<AssetResponse>),
    StatusCodes.Status200OK)]
    [ProducesResponseType(
    StatusCodes.Status400BadRequest)]
    public async Task<
    ActionResult<PagedResult<AssetResponse>>>
    GetAll(
        [FromQuery] AssetQueryRequest request,
        CancellationToken cancellationToken)
    {
        PagedResult<AssetResponse> result =
            await _assetService.GetPagedAsync(
                request,
                cancellationToken);

        return Ok(result);
    }



    [HttpPost]
    [Authorize(Policy = AppPolicies.AssetsManage)]
    [ProducesResponseType(
     typeof(AssetResponse),
     StatusCodes.Status201Created)]
    [ProducesResponseType(
     StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
     StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AssetResponse>> Create(
     [FromBody] CreateAssetRequest request,
     CancellationToken cancellationToken)
    {
        var createdAsset = await _assetService.CreateAsync(
            request,
            cancellationToken);

        return Created(
            $"/api/assets/{createdAsset.Id}",
            createdAsset);
    }



    [HttpGet("{id:int}")]
    [Authorize]
    [ProducesResponseType(
    typeof(AssetResponse),
    StatusCodes.Status200OK)]
    [ProducesResponseType(
    StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AssetResponse>> GetById(
    int id,
    CancellationToken cancellationToken)
    {
        var asset = await _assetService.GetByIdAsync(
            id,
            cancellationToken);

        if (asset is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Asset not found",
                Detail = $"Asset with ID {id} was not found.",
                Status = StatusCodes.Status404NotFound
            });
        }

        return Ok(asset);
    }



    [Authorize(Policy = AppPolicies.AssetsManage)]
    [HttpPut("{id:int}")]
    [ProducesResponseType(
    typeof(AssetResponse),
    StatusCodes.Status200OK)]
    [ProducesResponseType(
    StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
    StatusCodes.Status404NotFound)]
    [ProducesResponseType(
    StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AssetResponse>> Update(
    int id,
    [FromBody] UpdateAssetRequest request,
    CancellationToken cancellationToken)
    {
        var updatedAsset = await _assetService.UpdateAsync(
            id,
            request,
            cancellationToken);

        if (updatedAsset is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Asset not found.",
                Detail = $"Asset with ID {id} was not found.",
                Status = StatusCodes.Status404NotFound
            });
        }

        return Ok(updatedAsset);
    }


    [Authorize(Policy = AppPolicies.AssetsDelete)]
    [HttpDelete("{id:int}")]
    [ProducesResponseType(
    StatusCodes.Status204NoContent)]
    [ProducesResponseType(
    StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
    int id,
    CancellationToken cancellationToken)
    {
        var deleted = await _assetService.DeleteAsync(
            id,
            cancellationToken);

        if (!deleted)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Asset not found",
                Detail = $"Asset with ID {id} was not found.",
                Status = StatusCodes.Status404NotFound
            });
        }

        return NoContent();
    }
}