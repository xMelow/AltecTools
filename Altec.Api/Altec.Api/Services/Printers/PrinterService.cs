using Altec.Api.Domain.Printers.Communication;
using Altec.Api.Domain.Printers.Connections;
using Altec.Api.Domain.Printers.Discovery;
using Altec.Api.Domain.Printers.Parsing;
using Altec.Api.Record.Printers;

namespace Altec.Api.Services.Printers;

public class PrinterService(UsbDiscovery usbDiscovery, NetworkDiscovery wifiDiscovery, PrinterResponseParser parser, ILogger<PrinterService> logger) : IPrinterService
{
    private readonly UsbDiscovery _usbDiscovery = usbDiscovery;
    private readonly NetworkDiscovery _networkDiscovery = wifiDiscovery;
    private readonly PrinterResponseParser _parser = parser;
    private readonly ILogger<PrinterService> _logger = logger;

    public async Task<IReadOnlyList<Printer>> GetPrinters(PrinterConnectionType connectionType, List<string>? subnets)
    {
        IReadOnlyList<Printer> result = connectionType switch
        {
            PrinterConnectionType.Usb => await _usbDiscovery.Discover(),
            PrinterConnectionType.Wifi => await _networkDiscovery.Discover(subnets),
            _ => throw new ArgumentException("Unknown connection type")
        };
        
        _logger.LogInformation(
            "Got printers from connectionType: {connectionType}",
            connectionType
        );

        return result;
    }

    public async Task<PrinterInfo> GetPrinterInfo(PrinterConnectionType connectionType, string address)
    {
        var connection = CreateConnection(connectionType, address);
        using var client = new PrinterClient(connection);
        var result = await client.SendCommand(PrinterCommands.GetAllSettings(), "END\r\n");
        var parsedSettings = _parser.ParseSettings(result);

        _logger.LogInformation(
            "Retrieved printer settings from printer with address: {address} and connectionType: {connectionType}",
            address,
            connectionType
        );

        return parsedSettings;
    }

    public async Task<string> SendCommand(PrinterConnectionType connectionType, string address, string command)
    {
        var connection = CreateConnection(connectionType, address);
        using var client = new PrinterClient(connection);
        var result = await client.SendCommand(command);

        _logger.LogInformation(
            "Sent command to printer with address: {address} and connectionType: {connectionType}",
            address,
            connectionType
        );

        return result;
    }

    public async Task SendFiles(PrinterConnectionType connectionType, string address, IEnumerable<PrinterFile> files)
    {
        var connection = CreateConnection(connectionType, address);
        using var client = new PrinterClient(connection);
        await client.SendFile(files);

        _logger.LogInformation(
            "Sent {fileCount} file(s) to printer with address: {address} and connectionType: {connectionType}",
            files.Count(),
            address,
            connectionType
        );
    }

    private IPrinterConnection CreateConnection(PrinterConnectionType connectionType, string address)
    {
        IPrinterConnection connection = connectionType switch
        {
            PrinterConnectionType.Wifi => new WifiConnector(address),
            PrinterConnectionType.Usb => new UsbConnector(address),
            _ => throw new ArgumentException("Unknown connection type")
        };

        return connection;
    }
}
