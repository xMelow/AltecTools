namespace Altec.Api.Exceptions;

public class UpstreamServiceTimeoutException : Exception
{

    public UpstreamServiceTimeoutException(string endpoint, Exception innerException)
        : base($"Timeout trying to reach upstream service endpoint: {endpoint}", innerException)
    {
       
    }
}
