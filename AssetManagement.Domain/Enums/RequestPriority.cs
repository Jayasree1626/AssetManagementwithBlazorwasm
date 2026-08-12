namespace AssetManagement.Domain.Enums;


/// Indicates how urgently the employee needs the asset.

public enum RequestPriority
{
    
    /// The asset is not immediately required.
   
    Low = 1,
   
    /// Standard business request.
   
    Normal = 2,
   
    /// The employee needs the asset soon.
  
    High = 3,
  
    /// Work is blocked until the asset is provided.
    
    Critical = 4
}