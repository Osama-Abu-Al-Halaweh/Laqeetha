using System.Text.RegularExpressions;

namespace Laqeetha.Tests.Integration;

// Finds the eye buttons (Views/Shared/_PasswordToggle.cshtml) in the HTML of a page.
// Only a button with type="button" is counted: another type would send the form.
public static class PasswordToggles
{
    public static IReadOnlyList<string> FindIn(string html)
    {
        return Regex.Matches(html, "<button type=\"button\"[^>]*data-password-toggle[^>]*aria-label=\"Show password\"")
            .Select(match => match.Value)
            .ToList();
    }
}
