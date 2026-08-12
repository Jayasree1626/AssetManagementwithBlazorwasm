namespace AssetManagement.Domain.Enums;


/// Identifies which approval stage is responsible
/// for processing the asset request.
public enum ApprovalStage
{
    /// The employee's reporting manager verifies
    /// whether the requested asset is required.
 
    ReportingManager = 1,

    
    /// The LAN manager verifies technical requirements
    /// such as network, VPN and system access.
   
    LanManager = 2,

    
    /// The Asset Administrator verifies availability
    /// and assigns a physical asset.
 
    AssetAdministrator = 3
}