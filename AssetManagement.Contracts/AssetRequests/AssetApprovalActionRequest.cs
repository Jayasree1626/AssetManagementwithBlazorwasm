using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Contracts.AssetRequests;

/// <summary>
/// Contains the decision submitted by a Manager
/// or LAN Manager for an asset request.
/// </summary>
public sealed class AssetApprovalActionRequest
{
    /// <summary>
    /// Approval decision:
    ///
    /// 2 = Approved
    /// 3 = Returned
    /// 4 = Rejected
    ///
    /// Pending = 1 cannot be submitted as an action.
    /// </summary>
    [Range(
        2,
        4,
        ErrorMessage =
            "Decision must be Approved, Returned or Rejected.")]
    public int DecisionId { get; set; }

    /// <summary>
    /// Optional approval explanation.
    ///
    /// Comments will be required by the service
    /// when returning or rejecting a request.
    /// </summary>
    [StringLength(
        1000,
        ErrorMessage =
            "Comments cannot exceed 1000 characters.")]
    public string? Comments { get; set; }
}