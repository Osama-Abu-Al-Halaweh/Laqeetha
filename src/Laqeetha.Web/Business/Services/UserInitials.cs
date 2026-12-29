using System.Globalization;

namespace Laqeetha.Web.Business.Services;

// The initials in the round button of the navigation bar: "Osama" + "Abu Al-Halaweh" = "OA".
public static class UserInitials
{
    // An invisible character that stops two Arabic letters from joining into one shape.
    private const string ZeroWidthNonJoiner = "\u200C";

    // The first character of the first name and of the last name. Without names: the first character of the email.
    public static string From(string? firstName, string? lastName, string? email)
    {
        var first = FirstCharacter(firstName);
        var last = FirstCharacter(lastName);

        if (first == string.Empty && last == string.Empty)
        {
            return FirstCharacter(email);
        }

        return IsArabic(first) && IsArabic(last)
            ? first + ZeroWidthNonJoiner + last
            : first + last;
    }

    // GetNextTextElement and not text[0]: some characters need two char values in C#.
    private static string FirstCharacter(string? text)
    {
        var trimmed = (text ?? string.Empty).Trim();
        return StringInfo.GetNextTextElement(trimmed).ToUpperInvariant();
    }

    // The Arabic block of Unicode is U+0600 to U+06FF.
    private static bool IsArabic(string character)
    {
        return character.Length > 0 && character[0] >= '\u0600' && character[0] <= '\u06FF';
    }
}
