using Microsoft.AspNetCore.Mvc;
using UrlShortener.Application.Interfaces;

namespace UrlShortener.Api.Controllers;

[ApiController]
public class RedirectController(IUrlService urlService) : ControllerBase
{
    private readonly IUrlService _urlService = urlService;

    [HttpGet("/{shortCode}")]
    public async Task<IActionResult> RedirectToOriginalUrl(
        string shortCode,
        CancellationToken cancellationToken)
    {
        Response.Headers["Cache-Control"] = "no-store";

        var originalUrl =
            await _urlService.GetOriginalUrlAsync(
                shortCode,
                cancellationToken);

        if (originalUrl is null)
        {
            return NotFound(new
            {
                Message = "Short URL not found or expired."
            });
        }

        return Redirect(originalUrl);
    }
}