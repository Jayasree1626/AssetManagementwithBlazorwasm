namespace AssetManagement.Domain.Enums;


/// Represents the decision made by an approver
/// during an asset-request approval stage.

public enum ApprovalDecision
{
    
    /// No decision has been made yet.
    
    Pending = 1,
    
    /// The approver accepted the request.
    /// The request can move to the next stage.
   
    Approved = 2,
    
    /// The approver found missing or incorrect information
    /// and returned the request for correction.
    
    Returned = 3,
    
    /// The approver permanently declined the request.
    Rejected = 4
}