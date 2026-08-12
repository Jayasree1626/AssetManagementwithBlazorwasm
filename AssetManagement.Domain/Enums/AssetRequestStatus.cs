namespace AssetManagement.Domain.Enums;

/// Represents the current position of an asset request
/// in the approval and assignment workflow.

public enum AssetRequestStatus
{
    /// The employee created the request but has not submitted it.
    
    Draft = 1,
    
    /// The employee submitted the request.
    /// It is waiting for the reporting manager.
  
    PendingManagerApproval = 2,
    
    /// The reporting manager approved the request.
    /// It is waiting for the LAN manager.
   
    PendingLanApproval = 3,

    /// All required approvals are complete.
    /// The Asset Admin can now assign an available asset.
   
    ReadyToAssign = 4,
  
    /// A physical asset was assigned to the employee.
   
    Assigned = 5, 
    /// An approver returned the request for corrections.
    
    ReturnedForCorrection = 6,
    
    /// An approver permanently rejected the request.
    
    Rejected = 7,   
    /// The employee cancelled the request.
    Cancelled = 8
}