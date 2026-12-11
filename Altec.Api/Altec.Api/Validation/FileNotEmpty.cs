using System.ComponentModel.DataAnnotations;

namespace Altec.Api.Validation;

public class FileNotEmpty : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        if (value is IFormFile file && file.Length == 0)
            return false;
        
        return true;
    }
}