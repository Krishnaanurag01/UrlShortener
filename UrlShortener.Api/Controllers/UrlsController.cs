using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using UrlShortener.Application.DTOs;
using UrlShortener.Application.Interfaces;

namespace UrlShortner.Api.Controllers
{
    [ApiController]
    [Route("api/urls")]
    public class UrlsController(IUrlService urlService) : ControllerBase
    {
        private readonly IUrlService _urlService = urlService;

        [HttpPost]
        public async Task<ActionResult> Create([FromBody] CreateShortUrlRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var result = await this._urlService.CreateAsync(request, cancellationToken);

                return Created(result.ShortUrl, result);
            }
            catch (Exception ex) { 

                return BadRequest(ex.Message);
            
            }

        }

        [HttpDelete("{shortCode}")]
        public async Task<IActionResult> Deactivate(string shortCode, CancellationToken cancellationToken)
        {
            var updated = await _urlService.DeactivateAsync(
                shortCode,
                cancellationToken);

            if (!updated)
                return NotFound();

            return NoContent();
        }
    }
}
