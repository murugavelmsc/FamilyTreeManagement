using Asp.Versioning;
using FamilyTree.Application.Commands;
using FamilyTree.Application.DTOs;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FamilyTree.API.Controllers;

[Route("api/v{version:apiVersion}/[controller]")]
[ApiController]
[ApiVersion("1.0")]
public class AuthController : ControllerBase
{
    private const string RefreshCookieName = "family-tree-refresh";
    private readonly IMediator _mediator;

    public AuthController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] CreateUserDto dto)
    {
        var command = new RegisterUserCommand
        {
            Email = dto.Email,
            Password = dto.Password,
            FirstName = dto.FirstName,
            LastName = dto.LastName
        };
        var result = await _mediator.Send(command);
        return CreatedAtAction(nameof(Register), result);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginDto dto, CancellationToken cancellationToken)
    {
        var command = new LoginCommand
        {
            Email = dto.Email,
            Password = dto.Password
        };
        var result = await _mediator.Send(command, cancellationToken);
        SetRefreshCookie(result.RefreshToken);
        return Ok(result);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new RefreshSessionCommand
        {
            RefreshToken = Request.Cookies.TryGetValue(RefreshCookieName, out var token) ? token : string.Empty
        }, cancellationToken);
        SetRefreshCookie(result.RefreshToken);
        return Ok(result);
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await _mediator.Send(new LogoutSessionCommand
        {
            RefreshToken = Request.Cookies.TryGetValue(RefreshCookieName, out var token) ? token : string.Empty
        }, cancellationToken);
        Response.Cookies.Delete(RefreshCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            Path = "/api/v1.0/Auth"
        });
        return NoContent();
    }

    private void SetRefreshCookie(string token)
    {
        Response.Cookies.Append(RefreshCookieName, token, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            Path = "/api/v1.0/Auth",
            MaxAge = TimeSpan.FromDays(7)
        });
    }
}
