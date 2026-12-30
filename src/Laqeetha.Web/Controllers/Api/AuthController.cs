using Laqeetha.Web.Business.DTOs;
using Laqeetha.Web.Business.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Laqeetha.Web.Controllers.Api;

// Account endpoints. Thin controller: the rules are in AuthService.
// Anti-forgery is checked for every POST by the global filter (Program.cs).
[ApiController]
[Route("api/auth")]
[Tags("Accounts")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    // EP-01: POST /api/auth/register/student -> 201 { userId, role }. No automatic login (API-D10).
    [HttpPost("register/student")]
    [AllowAnonymous]
    [AnonymousOnly]
    [EndpointSummary("EP-01 Register a Student (not logged in)")]
    [EndpointDescription("Creates a Student account. It does not log the user in. Every field is required: `firstName` and `lastName` at most 50 characters, `studentId` at most 20 and unique, `email` at most 256 (English letters, digits and - . _ @ +), `password` at least 8 characters with a letter and a digit.")]
    [ProducesResponseType<RegisterResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest, Description = ApiDocs.InvalidFieldsOrToken)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden, Description = ApiDocs.AlreadyLoggedIn)]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict, Description = "`DUPLICATE_VALUE`: the Student ID or the email is already registered. `errors` names the field.")]
    public async Task<IActionResult> RegisterStudent(RegisterStudentRequest request)
    {
        var response = await _authService.RegisterStudentAsync(request);
        return StatusCode(StatusCodes.Status201Created, response);
    }

    // EP-02: POST /api/auth/register/officer -> 201 { userId, role }. No automatic login (API-D10).
    [HttpPost("register/officer")]
    [AllowAnonymous]
    [AnonymousOnly]
    [EndpointSummary("EP-02 Register a Security Officer (not logged in)")]
    [EndpointDescription("Creates a Security Officer account. It does not log the user in. Each authorized Employee Number works only once. Every field is required: `firstName` and `lastName` at most 50 characters, `email` at most 256 (English letters, digits and - . _ @ +), `employeeNumber` at most 20, `password` at least 8 characters with a letter and a digit.")]
    [ProducesResponseType<RegisterResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest, Description = "`REGISTRATION_REJECTED`: the Employee Number is unknown or already used (the same answer on purpose). " + ApiDocs.InvalidFieldsOrToken)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden, Description = ApiDocs.AlreadyLoggedIn)]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict, Description = "`DUPLICATE_VALUE`: the email is already registered.")]
    public async Task<IActionResult> RegisterOfficer(RegisterOfficerRequest request)
    {
        var response = await _authService.RegisterOfficerAsync(request);
        return StatusCode(StatusCodes.Status201Created, response);
    }

    // EP-03: POST /api/auth/login -> 200 { userId, firstName, lastName, role } + the authentication cookie.
    [HttpPost("login")]
    [AllowAnonymous]
    [AnonymousOnly]
    [EndpointSummary("EP-03 Log in (not logged in)")]
    [EndpointDescription("Logs the user in. The response sets the cookie `Laqeetha.Auth` (HttpOnly, Secure). There is no token in the body. A logged-in user gets 403 on login and on both registrations, so log out with EP-04 first.")]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest, Description = ApiDocs.InvalidFieldsOrToken)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized, Description = "`INVALID_CREDENTIALS`: wrong email or wrong password. The message never says which one.")]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden, Description = ApiDocs.AlreadyLoggedIn)]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var response = await _authService.LoginAsync(request);
        return Ok(response);
    }

    // EP-04: POST /api/auth/logout -> 204 No Content, and the cookie is cleared. No body.
    [HttpPost("logout")]
    [Authorize(Policy = Policies.Authenticated)]
    [EndpointSummary("EP-04 Log out (Student or Security Officer)")]
    [EndpointDescription("Ends the session and deletes the authentication cookie. No body.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest, Description = ApiDocs.InvalidToken)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized, Description = ApiDocs.NotLoggedIn)]
    public async Task<IActionResult> Logout()
    {
        await _authService.LogoutAsync();
        return NoContent();
    }
}
