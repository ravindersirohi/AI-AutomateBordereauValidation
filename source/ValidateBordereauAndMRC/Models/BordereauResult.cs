
namespace ValidateBordereauAndMRC.Models;

public class BordereauResult
{
    public bool IsValid { get; set; }
    public List<RowError> Errors { get; set; } = new();
    public List<RowWarning> Warnings { get; set; } = new();
    public string Summary { get; set; }
}
