using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pricing.Api.Auth;
using Pricing.Api.Errors;
using Pricing.Application;
using Pricing.Application.Models;

namespace Pricing.Api.Controllers;

[ApiController]
[Route("api/auth")]
[ApiExceptionFilter]
public class AuthController : ControllerBase
{
    private readonly AuthService _authService;
    private readonly TokenIssuer _tokenIssuer;

    public AuthController(AuthService authService, TokenIssuer tokenIssuer)
    {
        _authService = authService;
        _tokenIssuer = tokenIssuer;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public ActionResult<LoginResponse> Login([FromBody] LoginRequest request)
    {
        UserAccount user = _authService.Login(request.Username, request.Password);
        return Ok(_tokenIssuer.Issue(user));
    }
}
