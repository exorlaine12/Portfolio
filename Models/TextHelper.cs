using System.Globalization;

namespace portfolio.Models;

public static class TextHelper
{
    // The first letter (or emoji) of a name in capitals, for the round avatar.
    // Takes a whole "text element", so an emoji or an accented letter is never cut in half.
    // Returns "?" when there is no name.
    public static string Initial(string? name)
    {
        var text = name?.Trim();

        if (string.IsNullOrEmpty(text))
            return "?";

        return StringInfo.GetNextTextElement(text).ToUpperInvariant();
    }
}
