using System.ComponentModel.DataAnnotations;

namespace UrlShortener.Application.DTOs;

public class CreateShortUrlRequest
{
    [Required]
    [MaxLength(2048)]
    public string OriginalUrl { get; set; } = string.Empty;

    public DateTime? ExpiresAt { get; set; }
}