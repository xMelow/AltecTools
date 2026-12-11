using System.ComponentModel.DataAnnotations;
using Altec.Api.Services.NiceLabel;
using Microsoft.AspNetCore.Mvc;
using Altec.Api.Validation;

namespace Altec.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class NiceLabelController : ControllerBase
{
    private readonly INiceLabelService _niceLabelService;

    public NiceLabelController(INiceLabelService niceLabelClient)
    {   
        _niceLabelService = niceLabelClient;
    }

    [HttpPost("variables")]
    public async Task<IActionResult> Variables([Required, FileNotEmpty] IFormFile label)
    {
        var variables = await _niceLabelService.GetVariables(label);
        return Ok(variables);
    }
    
    [HttpPost("print")]
    public async Task<IActionResult> Print([Required, FileNotEmpty] IFormFile label, [Range(1, int.MaxValue)] [FromForm] int quantity, [FromForm] string? printerName)
    {
        await _niceLabelService.PrintLabel(label, quantity, printerName);
        return Ok("Printing label...");
    }

    [HttpPost("labelPreview")]
    public async Task<IActionResult> LabelPreview([Required, FileNotEmpty] IFormFile label, [Range(1, int.MaxValue)] [FromForm] int width, [Range(1, int.MaxValue)] [FromForm] int height)
    {
        var previewBytes = await _niceLabelService.GetLabelPreview(label, width, height);
        return Ok(previewBytes);
    }

    [HttpGet("printers")]
    public async Task<IActionResult> GetPrinters()
    {
        var printers = await _niceLabelService.GetPrinters();
        return Ok(printers);
    }

    [HttpPost("labelDetails")]
    public async Task<IActionResult> GetLabelDetails([Required, FileNotEmpty] IFormFile label)
    {
        var data = await _niceLabelService.GetLabelDetails(label);
        return Ok(data);
    }
}
