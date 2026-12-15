using System.ComponentModel.DataAnnotations;
using Altec.Api.Domain.Printers.Communication;

namespace Altec.Api.Record.Printers;

public class SendFileRequest : IValidatableObject
{
    [Required]
    public List<IFormFile> Files { get; set; }
    
    [Required]
    public List<string> FileNames { get; set; }
    
    [Required]
    public List<PrinterMemory> Memories { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Files.Count != FileNames.Count || Files.Count != Memories.Count)
            yield return new ValidationResult("Files, FileNames and memories must be the same size");
    }
}