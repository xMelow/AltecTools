using Altec.Api.Domain.Printers.Communication;
using Altec.Api.Record.Printers;
using Altec.Api.Services.Printers;
using Microsoft.AspNetCore.Mvc;

namespace Altec.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PrinterController(IPrinterService printerService) : ControllerBase
{
    [HttpGet("discover")]
    public async Task<IActionResult> Discover([FromQuery] PrinterConnectionType connectionType, [FromQuery] List<string>? subnets)
    {
        var printers = await printerService.GetPrinters(connectionType, subnets);
        return Ok(new PrinterResponse(printers));
    }
    
    [HttpGet("getPrinterInfo/{address}")]
    public async Task<IActionResult> GetPrinterInfo(string address, [FromQuery] PrinterConnectionType connectionType)
    {
        var info = await printerService.GetPrinterInfo(connectionType, address);
        return Ok(info);
    }

    [HttpPost("command/{address}")]
    public async Task<IActionResult> SendCommand(string address, [FromBody] PrinterCommandRequest request, [FromQuery] PrinterConnectionType connectionType)
    {
        var response = await printerService.SendCommand(connectionType, address, request.Command);
        return Ok(new PrinterCommandResponse(response));
    }

    [HttpPost("file/{address}")]
    public async Task<IActionResult> SendFile(string address, [FromForm] SendFileRequest sendFileRequest, [FromQuery] PrinterConnectionType connectionType)
    {   
        var fileBundle = sendFileRequest.Files.Select((file, index) => new PrinterFile { 
            FileName = sendFileRequest.FileNames[index], 
            Memory = sendFileRequest.Memories[index], 
            Stream = file.OpenReadStream() 
        }).ToList();

        await printerService.SendFiles(connectionType, address, fileBundle);
        return Ok("Files send to printer");
    }
}
