using System.Net;
using Laqeetha.Web.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Laqeetha.Tests.Integration;

// LAQ-86: the account menu in the navigation bar. It shows the caller's own data from the login cookie.
public class UserMenuTests : IntegrationTestBase
{
    private const string MenuButton = "aria-label=\"Account menu\"";

    public UserMenuTests(LaqeethaWebApplicationFactory factory)
        : base(factory)
    {
    }

    [Fact]
    public async Task Student_SeesOwnDataAndInitials()
    {
        var student = await AuthenticationHelper.LoginAsStudentAsync(Factory);

        var html = await student.GetStringAsync("/");

        Assert.Contains(MenuButton, html);
        Assert.Contains("<span dir=\"auto\">SH</span>", html);
        Assert.Contains("<span dir=\"auto\">Sara Haddad</span>", html);
        Assert.Contains("<p class=\"user-role\">Student</p>", html);
        Assert.Contains("</span> student@test.ppu.edu</p>", html);
        Assert.Contains("<span class=\"user-label\">Student ID</span>", html);
        Assert.Contains("</span> S1001</p>", html);
        Assert.DoesNotContain("<span class=\"user-label\">Employee Number</span>", html);
    }

    [Fact]
    public async Task Officer_SeesOwnDataAndInitials()
    {
        var officer = await AuthenticationHelper.LoginAsOfficerAsync(Factory);

        var html = await officer.GetStringAsync("/");

        Assert.Contains(MenuButton, html);
        Assert.Contains("<span dir=\"auto\">KN</span>", html);
        Assert.Contains("<span dir=\"auto\">Khaled Nasser</span>", html);
        Assert.Contains("<p class=\"user-role\">Security Officer</p>", html);
        Assert.Contains("</span> officer@test.ppu.edu</p>", html);
        Assert.Contains("<span class=\"user-label\">Employee Number</span>", html);
        Assert.Contains("</span> EMP1004</p>", html);
        Assert.DoesNotContain("<span class=\"user-label\">Student ID</span>", html);
    }

    [Fact]
    public async Task Anonymous_SeesNoMenu()
    {
        var html = await AuthenticationHelper.CreateClient(Factory).GetStringAsync("/");

        Assert.DoesNotContain(MenuButton, html);
        Assert.DoesNotContain("id=\"account-panel\"", html);
    }

    // The Logout button moved into the panel: there is only one on the page.
    [Fact]
    public async Task LogoutButton_IsInThePanel_AndOnlyOnce()
    {
        var student = await AuthenticationHelper.LoginAsStudentAsync(Factory);

        var html = await student.GetStringAsync("/");

        var parts = html.Split("id=\"logout-button\"");
        Assert.Equal(2, parts.Length);
        Assert.Contains("id=\"account-panel\"", parts[0]);
    }

    // NFR-04: a name that looks like HTML is shown as text.
    [Fact]
    public async Task NameWithScript_IsShownEncoded()
    {
        var client = AuthenticationHelper.CreateClient(Factory);
        await AntiforgeryHelper.PostJsonAsync(client, "/api/auth/register/student", new
        {
            firstName = "<script>alert(1)</script>",
            lastName = "Saleh",
            studentId = "S2001",
            email = "lina@test.ppu.edu",
            password = TestUsers.Password
        });
        var student = await AuthenticationHelper.CreateAuthenticatedClientAsync(Factory, "lina@test.ppu.edu", TestUsers.Password);

        var html = await student.GetStringAsync("/");

        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt; Saleh", html);
        Assert.DoesNotContain("<script>alert(1)", html);
    }

    // Users who logged in before the deployment have a cookie without the new claims.
    // The first application makes such a cookie, because it uses the standard Identity class.
    [Fact]
    public async Task OldLoginCookie_WithoutTheNewClaims_StillGetsThePage()
    {
        var user = await TestUsers.CreateStudentAsync(Factory);
        await using var oldApplication = Factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddScoped<IUserClaimsPrincipalFactory<User>, UserClaimsPrincipalFactory<User, AppRole>>()));
        var login = await AntiforgeryHelper.PostJsonAsync(
            oldApplication.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") }),
            "/api/auth/login",
            new { email = user.Email, password = TestUsers.Password });
        var oldCookie = login.Headers.GetValues("Set-Cookie")
            .Single(c => c.StartsWith("Laqeetha.Auth=", StringComparison.Ordinal))
            .Split(';')[0];

        var client = Factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            HandleCookies = false,
            BaseAddress = new Uri("https://localhost")
        });
        client.DefaultRequestHeaders.Add("Cookie", oldCookie);
        var response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("<span dir=\"auto\">S</span>", html);               // the first letter of the email
        Assert.Contains("</span> student@test.ppu.edu</p>", html);
        Assert.DoesNotContain("class=\"user-name\"", html);
        Assert.DoesNotContain("<span class=\"user-label\">Student ID</span>", html);
        Assert.Contains("id=\"logout-button\"", html);
    }
}
