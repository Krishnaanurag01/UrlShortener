namespace UrlShortener.Application.Options;

public class UrlShortenerOptions
{
    public const string SectionName = "UrlShortener";

    public string BaseUrl { get; set; } = string.Empty;
}