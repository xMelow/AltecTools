
public class EmptyFileAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        if (value is IFormFile file)
            if (file.stream == 0)
                throw new InvalidInputException("File can't be empty.");
            else 
                return true;
        
    }
}