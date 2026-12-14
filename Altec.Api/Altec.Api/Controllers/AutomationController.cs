using System.ComponentModel.DataAnnotations;
using Altec.Api.Record.NiceLabel;
using Altec.Api.Services.Automation;
using Microsoft.AspNetCore.Mvc;
using Altec.Api.Validation;

namespace Altec.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AutomationController(IAutomationService automationService) : ControllerBase
{
    [HttpPost("serialNumbersNewPrinters")]
    public async Task<IActionResult> SerialNumbersNewPrinters([Required, FileNotEmpty] IFormFile csvFile, [Required] [FromForm] string printerType, [FromForm] string? printerName)
    {
        await automationService.PrintSerialNumbers(csvFile, printerType, printerName);
        return Ok("Labels printed");
    }

    [HttpPost("serialNumbersLabelPreview")]
    public async Task<IActionResult> SerialNumbersLabelPreview([Required, FileNotEmpty] IFormFile csvFile, [Required] [FromForm] string printerType)
    {
        var imageList = await automationService.PreviewSerialNumbers(csvFile, printerType);
        return Ok(imageList);
    }

    [HttpPost("sdCard")]
    public async Task<IActionResult> SdCard([Required] [FromForm] string orderNumber, [FromForm] string version, [Range(1, int.MaxValue)] [FromForm] int amount)
    {
        await automationService.PrintSdCardLabel(orderNumber, version, amount);
        return Ok("Labels printed");
    }

    [HttpPost("sdCardPreview")]
    public async Task<IActionResult> SdCardPreview([Required] [FromForm] string orderNumber, [FromForm] string version)
    {
        var labelPreview = await automationService.SdCardLabelPreview(orderNumber, version);
        return Ok(new { image = labelPreview });
    }

    [HttpPost("testRoom")]
    public async Task<IActionResult> PrintTestRoomLabel(
        [Required] [FromForm] string sensorType, 
        [FromForm] int speed, 
        [FromForm] int density, 
        [FromForm] bool cutter, 
        [FromForm] bool userLabel, 
        [FromForm] string printer
    ) {
        await automationService.PrintTestRoomLabel(sensorType, speed, density, cutter, userLabel, printer);
        return Ok("Labels printed");
    }

    [HttpPost("qlickPrintLicensie")]
    public async Task<IActionResult> PrintQlickPrintLicensie([Required, FileNotEmpty] IFormFile dataFile)
    {
        await automationService.PrintQlickPrintLicensie(dataFile);
        return Ok("Labels printed");
    }

    [HttpPost("generatePdf")]
    public async Task<IActionResult> GeneratePDF([FromForm] RmaLabelData data) 
    {
        await automationService.GeneratePDF(data);
        return Ok("PDF created");
    }
}
