using System.Security.Cryptography;
using System.Text;
using FamilyTree.Application.Commands;
using FamilyTree.Application.Interfaces;
using FamilyTree.Domain.Entities;
using FamilyTree.Domain.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FamilyTree.Application.Handlers.Commands;

public sealed class ResendEmailVerificationCommandHandler : IRequestHandler<ResendEmailVerificationCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEmailSender _emailSender;
    private readonly ILogger<ResendEmailVerificationCommandHandler> _logger;

    public ResendEmailVerificationCommandHandler(
        IUnitOfWork unitOfWork,
        IEmailSender emailSender,
        ILogger<ResendEmailVerificationCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _emailSender = emailSender;
        _logger = logger;
    }

    public async Task<bool> Handle(ResendEmailVerificationCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _unitOfWork.Repository<User>().GetQueryable()
            .FirstOrDefaultAsync(item => item.Email == email && item.IsActive && !item.EmailConfirmed, cancellationToken);
        if (user == null) return true;

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        user.EmailVerificationTokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        user.EmailVerificationTokenExpiresAt = DateTime.UtcNow.AddHours(24);
        user.UpdatedDate = DateTime.UtcNow;
        await _unitOfWork.Repository<User>().UpdateAsync(user);
        await _unitOfWork.SaveChangesAsync();

        try
        {
            await _emailSender.SendAsync(user.Email, "Verify your Family Tree account",
                $"Verify your email within 24 hours using this token: {token}", cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Email verification delivery failed for user {UserId}.", user.Id);
        }
        return true;
    }
}

public sealed class VerifyEmailCommandHandler : IRequestHandler<VerifyEmailCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;
    public VerifyEmailCommandHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

    public async Task<bool> Handle(VerifyEmailCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Token)) return false;
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(request.Token)));
        var user = await _unitOfWork.Repository<User>().GetQueryable().IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.EmailVerificationTokenHash == hash, cancellationToken);
        if (user == null || !user.EmailVerificationTokenExpiresAt.HasValue ||
            user.EmailVerificationTokenExpiresAt.Value <= DateTime.UtcNow || user.IsDeleted)
            return false;

        user.EmailConfirmed = true;
        user.EmailVerificationTokenHash = null;
        user.EmailVerificationTokenExpiresAt = null;
        user.UpdatedDate = DateTime.UtcNow;
        await _unitOfWork.Repository<User>().UpdateAsync(user);
        await _unitOfWork.SaveChangesAsync();
        return true;
    }
}

public sealed class RequestPasswordResetCommandHandler : IRequestHandler<RequestPasswordResetCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEmailSender _emailSender;
    private readonly ILogger<RequestPasswordResetCommandHandler>? _logger;

    public RequestPasswordResetCommandHandler(
        IUnitOfWork unitOfWork,
        IEmailSender emailSender,
        ILogger<RequestPasswordResetCommandHandler>? logger = null)
    {
        _unitOfWork = unitOfWork;
        _emailSender = emailSender;
        _logger = logger;
    }

    public async Task<bool> Handle(RequestPasswordResetCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _unitOfWork.Repository<User>().GetQueryable()
            .FirstOrDefaultAsync(x => x.Email == email && x.IsActive && x.EmailConfirmed, cancellationToken);
        if (user == null) return true;

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        user.PasswordResetTokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        user.PasswordResetTokenExpiresAt = DateTime.UtcNow.AddMinutes(30);
        user.UpdatedDate = DateTime.UtcNow;
        await _unitOfWork.Repository<User>().UpdateAsync(user);
        await _unitOfWork.SaveChangesAsync();

        try
        {
            await _emailSender.SendAsync(user.Email, "Reset your Family Tree password",
                $"Use this one-time token within 30 minutes to reset your password: {token}", cancellationToken);
        }
        catch (Exception exception)
        {
            _logger?.LogError(exception, "Password reset email delivery failed for user {UserId}.", user.Id);
        }
        return true;
    }
}

public sealed class ResetPasswordCommandHandler : IRequestHandler<ResetPasswordCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;

    public ResetPasswordCommandHandler(IUnitOfWork unitOfWork, IPasswordHasher passwordHasher)
    {
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
    }

    public async Task<bool> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Token) || string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 12)
            return false;
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(request.Token)));
        var user = await _unitOfWork.Repository<User>().GetQueryable().IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.PasswordResetTokenHash == hash, cancellationToken);
        if (user == null || user.IsDeleted || !user.PasswordResetTokenExpiresAt.HasValue ||
            user.PasswordResetTokenExpiresAt.Value <= DateTime.UtcNow)
            return false;

        user.PasswordHash = _passwordHasher.HashPassword(request.NewPassword);
        user.PasswordResetTokenHash = null;
        user.PasswordResetTokenExpiresAt = null;
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;
        user.UpdatedDate = DateTime.UtcNow;
        await _unitOfWork.Repository<User>().UpdateAsync(user);

        var sessions = await _unitOfWork.Repository<RefreshToken>().GetQueryable().IgnoreQueryFilters()
            .Where(x => x.UserId == user.Id && !x.RevokedAt.HasValue).ToListAsync(cancellationToken);
        foreach (var session in sessions)
        {
            session.RevokedAt = DateTime.UtcNow;
            session.UpdatedDate = DateTime.UtcNow;
            await _unitOfWork.Repository<RefreshToken>().UpdateAsync(session);
        }
        await _unitOfWork.SaveChangesAsync();
        return true;
    }
}

public sealed class ChangePasswordCommandHandler : IRequestHandler<ChangePasswordCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;

    public ChangePasswordCommandHandler(IUnitOfWork unitOfWork, IPasswordHasher passwordHasher)
    {
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
    }

    public async Task<bool> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        if (request.UserId == Guid.Empty || string.IsNullOrWhiteSpace(request.CurrentPassword) || string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 12)
            return false;
        var user = await _unitOfWork.Repository<User>().GetByIdAsync(request.UserId);
        if (user == null || !_passwordHasher.Verify(request.CurrentPassword, user.PasswordHash))
            return false;

        user.PasswordHash = _passwordHasher.HashPassword(request.NewPassword);
        user.PasswordResetTokenHash = null;
        user.PasswordResetTokenExpiresAt = null;
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.UpdatedDate = DateTime.UtcNow;
        await _unitOfWork.Repository<User>().UpdateAsync(user);

        var sessions = await _unitOfWork.Repository<RefreshToken>().GetQueryable()
            .Where(x => x.UserId == user.Id && !x.RevokedAt.HasValue).ToListAsync(cancellationToken);
        foreach (var session in sessions)
        {
            session.RevokedAt = DateTime.UtcNow;
            session.UpdatedDate = DateTime.UtcNow;
            await _unitOfWork.Repository<RefreshToken>().UpdateAsync(session);
        }
        await _unitOfWork.SaveChangesAsync();
        return true;
    }
}
