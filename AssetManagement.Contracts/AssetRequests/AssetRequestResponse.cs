namespace AssetManagement.Contracts.AssetRequests;

/// <summary>
/// Represents an asset request returned by the API.
/// </summary>
public sealed record AssetRequestResponse(
    int Id,
    string RequestNumber,
    string RequestedByUserId,
    string EmployeeId,
    int DepartmentId,
    string DepartmentCode,
    string DepartmentName,
    int CategoryId,
    string Category,
    string? PreferredModel,
    string BusinessJustification,
    int PriorityId,
    string Priority,
    int StatusId,
    string Status,
    int? CurrentApprovalStageId,
    string? CurrentApprovalStage,
    DateTime? SubmittedAtUtc,
    int? AssignedAssetId,
    DateTime? AssignedAtUtc,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);