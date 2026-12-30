using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Laqeetha.Web.Controllers.Api;

// The API reads and writes JSON only, but the generated document also lists formats such as "text/plain".
// This filter keeps only "application/json". It changes the Swagger document, never a real response.
public class JsonOnlyOperationFilter : IOperationFilter
{
    private const string Json = "application/json";

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        KeepJson(operation.RequestBody?.Content);

        foreach (var response in operation.Responses!.Values)
        {
            KeepJson(response.Content);
        }
    }

    private static void KeepJson(IDictionary<string, IOpenApiMediaType>? content)
    {
        if (content == null)
        {
            return;     // no body, for example 204
        }

        foreach (var format in content.Keys.Where(key => key != Json).ToList())
        {
            content.Remove(format);
        }
    }
}
