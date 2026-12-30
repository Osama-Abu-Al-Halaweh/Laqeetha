// Used only by the Swagger page (/swagger). Swagger UI calls this function before every request.
// - POST, PUT and DELETE to this site get the RequestVerificationToken header, like in api.js.
// - Every other request (GET, the Swagger document, another site) is returned unchanged.
// The token is read again before each request, because it changes after login and logout.
async function addAntiforgeryToken(request) {
    const method = (request.method || "GET").toUpperCase();
    const isWrite = method === "POST" || method === "PUT" || method === "DELETE";
    const isThisSite = new URL(request.url, window.location.href).origin === window.location.origin;
    if (!isWrite || !isThisSite) {
        return request;
    }

    // The home page has the token in <meta name="RequestVerificationToken"> (_Layout.cshtml).
    const response = await fetch("/", { credentials: "same-origin", cache: "no-store" });
    const page = new DOMParser().parseFromString(await response.text(), "text/html");
    const meta = page.querySelector('meta[name="RequestVerificationToken"]');

    // Without a token the request is still sent, and the server answers 400 INVALID_ANTIFORGERY_TOKEN.
    if (meta) {
        request.headers["RequestVerificationToken"] = meta.content;
    }

    return request;
}
