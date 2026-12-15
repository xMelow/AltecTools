
namespace Altec.Api.Exceptions;

public class UpstreamPrinterUnreachableException(string address, Exception innerException) 
            : Exception($"Printer unreachable: {address}", innerException)
{
    public string Address { get; } = address;
}
