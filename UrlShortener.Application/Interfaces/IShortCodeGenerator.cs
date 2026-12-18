namespace UrlShortener.Application.Interfaces;

public interface IShortCodeGenerator
{
    string Encode(long id);

    long Decode(string shortCode);
}