namespace Laqeetha.Web.Controllers.Api;

// Texts of the Swagger page (/swagger): the introduction, and the texts that many endpoints share.
// They only describe the API. Changing a text here never changes what an endpoint does.
public static class ApiDocs
{
    public const string Description = """
        API of **Laqeetha**, the Campus Lost & Found system of Palestine Polytechnic University.

        ## Try a request
        1. Open **EP-03 Log in**, choose **Try it out**, enter the email and the password, then **Execute**.
        2. Try any endpoint of your role in the same way.
        3. Log out with **EP-04**. A logged-in user gets 403 on login and registration, so log out before you change the account.

        The requests are real: they change the data of this site.

        ## Authentication
        Cookie authentication. EP-03 sets the cookie `Laqeetha.Auth` and the browser sends it back by itself. There is no Bearer token. The cookie is **Secure**: use an https address. The session ends after 30 minutes without a request.

        ## Anti-forgery token
        Every POST, PUT and DELETE needs the header `RequestVerificationToken`. This page reads the token from the `<meta>` tag of the home page before each of these requests, because the token changes after login and logout.

        ## Errors
        Every error has the same body: `{ "code": "...", "message": "...", "errors": { "field": ["..."] } }`. `errors` is `null` when the problem is not about a field.

        Check order: 401 not logged in → 400 anti-forgery token → 403 wrong role → 404 not found → 403 another Student's record → 400 validation → 409 business rule.

        Any endpoint can answer 500 `INTERNAL_ERROR` when something unexpected happens on the server.

        ## Formats
        JSON with camelCase names. Dates are `YYYY-MM-DD`, timestamps are ISO 8601 in UTC. Lists are `{ "items": [ ... ] }`.
        """;

    // 400
    public const string InvalidToken = "`INVALID_ANTIFORGERY_TOKEN`: the anti-forgery token is missing or invalid.";
    public const string InvalidFieldsOrToken = "`VALIDATION_FAILED`: a field is empty, too long or not valid. " + InvalidToken;

    // 401
    public const string NotLoggedIn = "`UNAUTHENTICATED`: not logged in, or the session ended (30 minutes without a request).";

    // 403
    public const string AlreadyLoggedIn = "`FORBIDDEN`: the caller is already logged in. Log out with EP-04 first.";
    public const string WrongRole = "`FORBIDDEN`: the wrong role.";
    public const string WrongRoleOrNotOwner = "`FORBIDDEN`: the wrong role, or the record belongs to another Student.";

    // The rules of the request bodies that two endpoints share.
    public const string LostReportFields =
        " Every field is required: `itemName` and `location` at most 100 characters, `description` at most 1000, "
        + "`dateLost` as `YYYY-MM-DD` and not in the future (date in Palestine).";
    public const string FoundItemFields =
        " Every field is required: `itemName` and `location` at most 100 characters, `description` at most 1000, "
        + "`dateFound` as `YYYY-MM-DD` and not in the future (date in Palestine).";
}
