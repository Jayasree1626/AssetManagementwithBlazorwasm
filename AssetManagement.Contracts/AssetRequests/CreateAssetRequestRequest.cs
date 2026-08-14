using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Contracts.AssetRequests;


/// Contains the information entered by an employee
/// when creating a new asset request.

public sealed class CreateAssetRequestRequest
{
   
    /// Selected department ID from the department dropdown.
    
    [Range(
        1,
        int.MaxValue,
        ErrorMessage =
            "Please select a department.")]
    public int DepartmentId { get; set; }

   
    /// Numeric value of the selected asset category.
    /// Example: Laptop, Desktop or Monitor.
   
    [Range(
        1,
        int.MaxValue,
        ErrorMessage =
            "Please select an asset category.")]
    public int CategoryId { get; set; }

   
    /// Optional preferred asset model.
    /// Example: Dell Latitude 5550.
  
    [StringLength(
        150,
        ErrorMessage =
            "Preferred model cannot exceed 150 characters.")]
    public string? PreferredModel { get; set; }

   
    /// Business reason explaining why the asset is required.
    
    [Required(
        ErrorMessage =
            "Business justification is required.")]
    [StringLength(
        1000,
        MinimumLength = 10,
        ErrorMessage =
            "Business justification must be between " +
            "10 and 1000 characters.")]
    public string BusinessJustification { get; set; } =
        string.Empty;

    
    /// Numeric value of Low, Normal, High or Critical.
    
    [Range(
        1,
        4,
        ErrorMessage =
            "Please select a valid priority.")]
    public int PriorityId { get; set; } = 2;

    
    /// Determines whether the request should immediately
    /// enter the approval workflow.
    ///
    /// false = save as Draft
    /// true  = submit for Manager approval
    
    public bool SubmitForApproval { get; set; }
}