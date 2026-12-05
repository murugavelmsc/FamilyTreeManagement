using Asp.Versioning;
using FamilyTree.Application.Commands;
using FamilyTree.Application.DTOs;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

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

    [HttpPost("resend-verification")]
    [AllowAnonymous]
    public async Task<IActionResult> ResendVerification([FromBody] ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ResendEmailVerificationCommand { Email = request.Email }, cancellationToken);
        return Accepted(new { message = "If the account needs verification, instructions will be sent." });
    }

    [HttpPost("verify-email")]
    [AllowAnonymous]
    public async Task<IActionResult> VerifyEmail([FromBody] TokenRequest request, CancellationToken cancellationToken)
    {
        var verified = await _mediator.Send(new VerifyEmailCommand { Token = request.Token }, cancellationToken);
        return verified ? Ok(new { message = "Email verified. You can now sign in." }) : BadRequest(new { message = "The verification token is invalid or expired." });
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        await _mediator.Send(new RequestPasswordResetCommand { Email = request.Email }, cancellationToken);
        return Accepted(new { message = "If the account exists and is verified, password reset instructions will be sent." });
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var reset = await _mediator.Send(new ResetPasswordCommand
        {
            Token = request.Token,
            NewPassword = request.NewPassword
        }, cancellationToken);
        return reset ? NoContent() : BadRequest(new { message = "The reset token is invalid, expired, or the password does not meet the minimum length." });
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();
        var changed = await _mediator.Send(new ChangePasswordCommand
        {
            UserId = userId,
            CurrentPassword = request.CurrentPassword,
            NewPassword = request.NewPassword
        }, cancellationToken);
        return changed ? NoContent() : BadRequest(new { message = "Current password is incorrect or the new password is too short." });
    }

    public sealed record TokenRequest(string Token);
    public sealed record ForgotPasswordRequest(string Email);
    public sealed record ResetPasswordRequest(string Token, string NewPassword);
    public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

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
