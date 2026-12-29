namespace Laqeetha.Tests.Integration;

// LAQ-88: the scripts of the lists and details pages use the two shared helpers of api.js.
public class ListScriptsTests : IntegrationTestBase
{
    public ListScriptsTests(LaqeethaWebApplicationFactory factory)
        : base(factory)
    {
    }

    // Without this call, the cards on a phone have no column titles.
    [Theory]
    [InlineData("found-items-catalog")]
    [InlineData("found-items-manage")]
    [InlineData("my-lost-reports")]
    [InlineData("officer-lost-reports")]
    [InlineData("my-claims")]
    [InlineData("claims-review")]
    public async Task EveryListScript_LabelsTheCellsWithTheColumnTitles(string name)
    {
        var script = await GetScriptAsync(name);

        Assert.Contains("api.labelCells(table);", script);
    }

    // The label with its color and text is made in one place only (api.js).
    [Theory]
    [InlineData("found-items-manage")]
    [InlineData("my-lost-reports")]
    [InlineData("officer-lost-reports")]
    [InlineData("my-claims")]
    [InlineData("claims-review")]
    [InlineData("found-item-details")]
    [InlineData("claim-review-details")]
    [InlineData("handover-create")]
    public async Task EveryScriptWithAStatus_UsesTheSharedStatusLabel(string name)
    {
        var script = await GetScriptAsync(name);

        Assert.Contains("api.showStatus(", script);
        Assert.DoesNotContain("status-", script);
    }

    private async Task<string> GetScriptAsync(string name)
    {
        var client = AuthenticationHelper.CreateClient(Factory);
        return await client.GetStringAsync($"/js/{name}.js");
    }
}
