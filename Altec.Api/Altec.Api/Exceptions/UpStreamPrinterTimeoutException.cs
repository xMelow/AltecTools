
namespace Altec.Api.Exceptions;

public class UpstreamPrinterTimeoutException(string address, Exception innerException) 
            : Exception($"Printer timeout: {address}", innerException)
{
    public string Address { get; } = address;
}
