using Altec.Api.Interface;
using Altec.Api.Records;
using Microsoft.AspNetCore.Mvc;

namespace Altec.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TsplController(ITsplService tsplService) : ControllerBase
{

    [HttpPost("preview")]
    public IActionResult Preview([FromBody] TsplPreviewRequest request)
    {
        var (imageBytes, imageWidth, imageHeight) = tsplService.RenderPreview(request.Tspl, request.ShowBlockOutlines, request.Images);
        return Ok(new TsplPreviewResponse(imageBytes, imageWidth, imageHeight));
    }

    [HttpPost("parse")]
    public IActionResult Parse([FromBody] TsplRequest request)
    {
        var commands = tsplService.Parse(request.Tspl);
        return Ok(new TsplParseResponse(commands));
    }

    [HttpPost("validate")]
    public IActionResult Validate([FromBody] TsplRequest request)
    {
        var result = tsplService.Validate(request.Tspl);
        return Ok(new TsplValidateResponse(result.IsValid, result.Error));
    }
}
