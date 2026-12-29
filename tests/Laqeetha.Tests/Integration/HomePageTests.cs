using System.Net;

namespace Laqeetha.Tests.Integration;

public class HomePageTests : IntegrationTestBase
{
    public HomePageTests(LaqeethaWebApplicationFactory factory)
        : base(factory)
    {
    }

    [Fact]
    public async Task GetHomePage_ReturnsOk()
    {
        var client = AuthenticationHelper.CreateClient(Factory);

        var response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("Laqeetha", html);
    }

    // LAQ-87: the home page has buttons that fit the visitor.
    [Fact]
    public async Task HomePage_HasTheButtonsOfTheVisitor()
    {
        var anonymous = AuthenticationHelper.CreateClient(Factory);
        var student = await AuthenticationHelper.LoginAsStudentAsync(Factory);
        var officer = await AuthenticationHelper.LoginAsOfficerAsync(Factory);

        await AssertHasButtonsAsync(anonymous, "/Account/Login", "/Account/Register");
        await AssertHasButtonsAsync(student, "/FoundItems", "/LostReports/Create");
        await AssertHasButtonsAsync(officer, "/FoundItems/Manage", "/Claims/Review");
    }

    private static async Task AssertHasButtonsAsync(HttpClient client, string mainUrl, string secondUrl)
    {
        var html = await client.GetStringAsync("/");

        Assert.Contains($"<a class=\"btn\" href=\"{mainUrl}\">", html);
        Assert.Contains($"<a class=\"btn btn-secondary\" href=\"{secondUrl}\">", html);
    }
}
