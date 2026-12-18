using System.Text;
using UrlShortener.Application.Interfaces;

namespace UrlShortener.Application.Services;

public class Base62Encoder : IShortCodeGenerator
{
    private const string Characters =
        "0123456789abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ";

    private const int Base = 62;

    public string Encode(long id)
    {
        if (id < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(id));
        }

        if (id == 0)
            return "0";

        var result = new StringBuilder();

        while (id > 0) // loop until this id becomes 0 or lesser
        {
            int remainder = (int)(id % Base);

            result.Append(Characters[remainder]);

            id /= Base;
        }

        var characters = result.ToString().ToCharArray();

        Array.Reverse(characters);

        return new string(characters);
    }

    public long Decode(string shortCode)
    {
        if (string.IsNullOrEmpty(shortCode))
        {
            throw new ArgumentException(
                "Short code cannot be empty.",
                nameof(shortCode));
        }

        long result = 0;

        foreach (char character in shortCode)
        {
            int value = Characters.IndexOf(character);

            if (value == -1)
            {
                throw new ArgumentException(
                    $"Invalid Base62 character: {character}");
            }

            result = checked(result * Base + value);
        }

        return result;
    }
}