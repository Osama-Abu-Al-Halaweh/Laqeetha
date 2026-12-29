using System.Text.RegularExpressions;

namespace Laqeetha.Tests.Integration;

// TT-10: the navigation bar in _Layout shows the links of the caller's role.
public class LayoutNavigationTests : IntegrationTestBase
{
    private static readonly string[] StudentLinks =
        { "href=\"/FoundItems\"", "href=\"/LostReports/My\"", "href=\"/Claims/My\"", "href=\"/Notifications\"" };

    private static readonly string[] OfficerLinks =
        { "href=\"/FoundItems/Manage\"", "href=\"/LostReports/All\"", "href=\"/Claims/Review\"" };

    private static readonly string[] AnonymousLinks =
        { "href=\"/Account/Login\"", "href=\"/Account/Register\"" };

    private const string LogoutControl = "id=\"logout-button\"";

    public LayoutNavigationTests(LaqeethaWebApplicationFactory factory)
        : base(factory)
    {
    }

    [Fact]
    public async Task Anonymous_SeesLoginAndRegisterOnly()
    {
        var client = AuthenticationHelper.CreateClient(Factory);

        var html = await client.GetStringAsync("/");

        AssertContainsAll(html, AnonymousLinks);
        AssertContainsNone(html, StudentLinks);
        AssertContainsNone(html, OfficerLinks);
        Assert.DoesNotContain(LogoutControl, html);
    }

    [Fact]
    public async Task Student_SeesStudentLinksAndLogout()
    {
        var client = await AuthenticationHelper.LoginAsStudentAsync(Factory);

        var html = await client.GetStringAsync("/");

        AssertContainsAll(html, StudentLinks);
        Assert.Contains("id=\"unread-count\"", html);
        Assert.Contains(LogoutControl, html);
        AssertContainsNone(html, OfficerLinks);
        AssertContainsNone(html, AnonymousLinks);
    }

    [Fact]
    public async Task Officer_SeesOfficerLinksAndLogout()
    {
        var client = await AuthenticationHelper.LoginAsOfficerAsync(Factory);

        var html = await client.GetStringAsync("/");

        AssertContainsAll(html, OfficerLinks);
        Assert.Contains(LogoutControl, html);
        AssertContainsNone(html, StudentLinks);
        AssertContainsNone(html, AnonymousLinks);
    }

    [Fact]
    public async Task EveryPage_HasTheAntiforgeryTokenAndTheFetchHelper()
    {
        var client = AuthenticationHelper.CreateClient(Factory);

        var html = await client.GetStringAsync("/");

        Assert.NotNull(AntiforgeryHelper.ExtractToken(html));
        Assert.Contains("src=\"/js/api.js", html);
    }

    // LAQ-87: only the link of the open page is marked.
    [Fact]
    public async Task OpenPage_IsMarkedInTheNavigation()
    {
        var student = await AuthenticationHelper.LoginAsStudentAsync(Factory);

        var claimsPage = await student.GetStringAsync("/Claims/My");
        var homePage = await student.GetStringAsync("/");

        Assert.Contains("<a href=\"/Claims/My\" aria-current=\"page\">", claimsPage);
        Assert.Single(Regex.Matches(claimsPage, "aria-current="));
        Assert.DoesNotContain("aria-current=", homePage);
    }

    // LAQ-87: on a narrow screen the links are behind a menu button. The counter stays unique on the page,
    // and only a Student has the sign for unread notifications.
    [Fact]
    public async Task MenuButton_OpensTheNavigation_WithTheUnreadSignForStudentsOnly()
    {
        const string unreadSign = "id=\"unread-dot\" hidden";
        var anonymous = AuthenticationHelper.CreateClient(Factory);
        var student = await AuthenticationHelper.LoginAsStudentAsync(Factory);
        var officer = await AuthenticationHelper.LoginAsOfficerAsync(Factory);

        var anonymousHtml = await anonymous.GetStringAsync("/");
        var studentHtml = await student.GetStringAsync("/");
        var officerHtml = await officer.GetStringAsync("/");

        AssertHasMenuButton(anonymousHtml);
        AssertHasMenuButton(studentHtml);
        AssertHasMenuButton(officerHtml);
        Assert.Single(Regex.Matches(studentHtml, "id=\"unread-count\""));
        Assert.Contains(unreadSign, studentHtml);
        Assert.DoesNotContain(unreadSign, officerHtml);
        Assert.DoesNotContain(unreadSign, anonymousHtml);
    }

    private static void AssertHasMenuButton(string html)
    {
        Assert.Contains("aria-expanded=\"false\" aria-controls=\"site-nav\"", html);
        Assert.Contains("id=\"site-nav\"", html);
        Assert.Contains("src=\"/js/menu.js", html);
    }

    private static void AssertContainsAll(string html, IEnumerable<string> links)
    {
        foreach (var link in links)
        {
            Assert.Contains(link, html);
        }
    }

    private static void AssertContainsNone(string html, IEnumerable<string> links)
    {
        foreach (var link in links)
        {
            Assert.DoesNotContain(link, html);
        }
    }
}
