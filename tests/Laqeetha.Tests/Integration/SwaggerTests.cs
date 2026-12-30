using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Laqeetha.Tests.Integration;

// LAQ-89: the Swagger page (/swagger) and its document, which is generated from the API controllers.
// No test starts the application in Development: that would run the migrations and add sample data.
public class SwaggerTests : IntegrationTestBase
{
    private const string DocumentUrl = "/swagger/v1/swagger.json";

    public SwaggerTests(LaqeethaWebApplicationFactory factory)
        : base(factory)
    {
    }

    [Theory]
    [InlineData("Testing")]
    [InlineData("Production")]
    public async Task PageAndDocument_OpenWithoutLogin(string environment)
    {
        await using var application = Factory.WithWebHostBuilder(builder => builder.UseEnvironment(environment));
        var client = application.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });

        var page = await client.GetAsync("/swagger/index.html");
        var document = await client.GetAsync(DocumentUrl);
        var script = await client.GetAsync("/js/swagger-antiforgery.js");

        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("/js/swagger-antiforgery.js", await page.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, document.StatusCode);
        Assert.Equal(HttpStatusCode.OK, script.StatusCode);
    }

    // Page routes such as /Claims/Review must not be in the document.
    [Fact]
    public async Task Document_HasExactly26Operations_AllUnderApi()
    {
        using var document = await GetDocumentAsync();

        var operations = GetOperations(document);

        Assert.Equal(26, operations.Count);
        Assert.All(operations, operation => Assert.StartsWith("/api/", operation.Path));
    }

    [Fact]
    public async Task Summaries_HaveEp01ToEp26_OnceEach()
    {
        using var document = await GetDocumentAsync();

        // "EP-05 Create a Lost Report (Student)" -> "EP-05"
        var numbers = GetOperations(document)
            .Select(operation => operation.Json.GetProperty("summary").GetString()!.Split(' ')[0])
            .Order();

        Assert.Equal(Enumerable.Range(1, 26).Select(number => $"EP-{number:00}"), numbers);
    }

    [Fact]
    public async Task Groups_AreTheSameAsInPostman()
    {
        using var document = await GetDocumentAsync();

        var groups = GetOperations(document)
            .Select(operation => operation.Json.GetProperty("tags").EnumerateArray().Single().GetString())
            .Distinct();

        Assert.Equal(
            new[] { "Accounts", "Lost Reports", "Found Items", "Claims", "Notifications", "Handovers" },
            groups);
    }

    // Every error is JSON with the ApiError body. ProblemDetails must not appear.
    [Fact]
    public async Task ErrorResponses_UseTheApiErrorSchema()
    {
        using var document = await GetDocumentAsync();

        foreach (var operation in GetOperations(document))
        {
            var errors = operation.Json.GetProperty("responses").EnumerateObject()
                .Where(response => response.Name.StartsWith('4'))
                .ToList();

            Assert.NotEmpty(errors);
            foreach (var error in errors)
            {
                var content = Assert.Single(error.Value.GetProperty("content").EnumerateObject());
                Assert.Equal("application/json", content.Name);
                Assert.Equal(
                    "#/components/schemas/ApiError",
                    content.Value.GetProperty("schema").GetProperty("$ref").GetString());
            }
        }
    }

    // The login is a cookie, so there is no Bearer button. The authorized Employee Numbers are not in the public page.
    [Fact]
    public async Task Document_HasNoSecurityScheme_AndNoEmployeeNumber()
    {
        using var document = await GetDocumentAsync();

        Assert.False(document.RootElement.GetProperty("components").TryGetProperty("securitySchemes", out _));
        Assert.DoesNotContain("EMP100", document.RootElement.GetRawText());
    }

    // The page adds the token. The API still refuses a request without it.
    [Fact]
    public async Task PostWithoutTheToken_StillGets400()
    {
        var client = AuthenticationHelper.CreateClient(Factory);

        var response = await client.PostAsJsonAsync(
            "/api/auth/login", new { email = "student@example.com", password = TestUsers.Password });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("INVALID_ANTIFORGERY_TOKEN", (await ApiErrorReader.ReadAsync(response)).Code);
    }

    private async Task<JsonDocument> GetDocumentAsync()
    {
        var client = AuthenticationHelper.CreateClient(Factory);
        return JsonDocument.Parse(await client.GetStringAsync(DocumentUrl));
    }

    // One row for each method of each path, in the order of the document.
    private static List<(string Path, JsonElement Json)> GetOperations(JsonDocument document)
    {
        return document.RootElement.GetProperty("paths").EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject().Select(method => (path.Name, method.Value)))
            .ToList();
    }
}
