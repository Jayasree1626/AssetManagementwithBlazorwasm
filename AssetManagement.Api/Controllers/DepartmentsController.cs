using AssetManagement.Application.Abstractions;
using AssetManagement.Application.Authorization;
using AssetManagement.Contracts.Departments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.Api.Controllers;


/// Provides department lookup data for request forms
/// and filtering controls.

[ApiController]
[Route("api/departments")]
[Authorize(
    Policy = AppPolicies.HybridAuthenticated)]
public sealed class DepartmentsController
    : ControllerBase
{
    private readonly IDepartmentService
        _departmentService;

    public DepartmentsController(
        IDepartmentService departmentService)
    {
        _departmentService =
            departmentService;
    }

    
    /// Returns active departments ordered by name.
    
    [HttpGet]
    [ProducesResponseType(
        typeof(IReadOnlyList<DepartmentResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<
        IReadOnlyList<DepartmentResponse>>> GetActive(
            CancellationToken cancellationToken)
    {
        var departments =
            await _departmentService.GetActiveAsync(
                cancellationToken);

        return Ok(departments);
    }
}