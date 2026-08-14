using AssetManagement.Contracts.AssetRequests;

namespace AssetManagement.Application.Abstractions;


/// Defines the business operations available
/// for asset requests.

public interface IAssetRequestService
{
   
    /// Creates an asset request as a draft or submits it
    /// immediately into the approval workflow.
   
    /// currentUserId comes from the NameIdentifier claim.
    /// employeeId comes from the employee_id claim.
   
    Task<AssetRequestResponse> CreateAsync(
        CreateAssetRequestRequest request,
        string currentUserId,
        string employeeId,
        CancellationToken cancellationToken = default);

    
    /// Processes an approval, return or rejection
    /// for the request's current approval stage.
    Task<AssetRequestResponse> ProcessApprovalAsync(
        int assetRequestId,
        AssetApprovalActionRequest action,
        string currentUserId,
        CancellationToken cancellationToken = default);
}