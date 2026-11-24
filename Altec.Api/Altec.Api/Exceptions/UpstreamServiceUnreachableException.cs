namespace Altec.Api.Exceptions;

public class UpstreamServiceUnreachableException : Exception
{

    public UpstreamServiceUnreachableException(string endpoint, Exception innerException)
        : base($"Unable to reach upstream service endpoint: {endpoint}", innerException)
    {
        
    }
}
