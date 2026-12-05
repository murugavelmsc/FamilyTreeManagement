using FamilyTree.Application.Interfaces;
using System.Security.Cryptography;
using FamilyTree.Application.Commands;
using FamilyTree.Application.DTOs;
using FamilyTree.Domain.Entities;
using FamilyTree.Domain.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FamilyTree.Application.Handlers.Commands;

public class RegisterUserCommandHandler : IRequestHandler<RegisterUserCommand, UserDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILogger<RegisterUserCommandHandler>? _logger;
    private readonly IEmailSender? _emailSender;

    public RegisterUserCommandHandler(
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        ILogger<RegisterUserCommandHandler>? logger = null,
        IEmailSender? emailSender = null)
    {
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _logger = logger;
        _emailSender = emailSender;
    }

    public async Task<UserDto> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var exists = await _unitOfWork.Repository<User>()
            .GetQueryable()
            .AnyAsync(x => x.Email == normalizedEmail, cancellationToken);

        if (exists)
        {
            throw new InvalidOperationException("A user with this email already exists.");
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = normalizedEmail,
            PasswordHash = _passwordHasher.HashPassword(request.Password),
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            IsActive = true,
            EmailConfirmed = _emailSender == null,
            EmailVerificationTokenHash = null,
            EmailVerificationTokenExpiresAt = null
        };

        await _unitOfWork.Repository<User>().AddAsync(user);

        var userRole = await _unitOfWork.Repository<Role>()
            .GetQueryable()
            .FirstOrDefaultAsync(x => x.Name == "User", cancellationToken);

        if (userRole == null)
        {
            _logger?.LogError("Registration failed because the platform User role is not seeded.");
            throw new InvalidOperationException("The platform User role is not configured.");
        }

        await _unitOfWork.Repository<UserRole>().AddAsync(new UserRole
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            RoleId = userRole.Id
        });

        await _unitOfWork.SaveChangesAsync();

        if (_emailSender != null)
        {
            var verificationToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            user.EmailVerificationTokenHash = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(verificationToken)));
            user.EmailVerificationTokenExpiresAt = DateTime.UtcNow.AddHours(24);
            await _unitOfWork.Repository<User>().UpdateAsync(user);
            await _unitOfWork.SaveChangesAsync();
            try
            {
                await _emailSender.SendAsync(user.Email, "Verify your Family Tree account",
                    $"Verify your email within 24 hours using this token: {verificationToken}");
            }
            catch (Exception exception)
            {
                _logger?.LogError(exception, "Email verification delivery failed for user {UserId}.", user.Id);
            }
        }

        return new UserDto
        {
            Id = user.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            IsActive = true
        };
    }
}

public class LoginCommandHandler : IRequestHandler<LoginCommand, LoginResponseDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;

    public LoginCommandHandler(
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        IJwtTokenService jwtTokenService)
    {
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<LoginResponseDto> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _unitOfWork.Repository<User>()
            .GetQueryable()
            .FirstOrDefaultAsync(x => x.Email == normalizedEmail && x.IsActive, cancellationToken);

        if (user == null || !user.EmailConfirmed)
            throw new UnauthorizedAccessException("Invalid credentials.");

        var now = DateTime.UtcNow;
        if (user.LockoutEnd.HasValue && user.LockoutEnd.Value > now)
            throw new UnauthorizedAccessException("Account is temporarily locked. Try again later.");

        if (!_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= 5)
            {
                user.FailedLoginAttempts = 0;
                user.LockoutEnd = now.AddMinutes(15);
            }
            user.UpdatedDate = now;
            await _unitOfWork.Repository<User>().UpdateAsync(user);
            await _unitOfWork.SaveChangesAsync();
            throw new UnauthorizedAccessException("Invalid credentials.");
        }

        if (user.FailedLoginAttempts != 0 || user.LockoutEnd.HasValue)
        {
            user.FailedLoginAttempts = 0;
            user.LockoutEnd = null;
            user.UpdatedDate = now;
            await _unitOfWork.Repository<User>().UpdateAsync(user);
            await _unitOfWork.SaveChangesAsync();
        }

        var roles = await _unitOfWork.Repository<UserRole>()
            .GetQueryable()
            .Where(x => x.UserId == user.Id)
            .Join(
                _unitOfWork.Repository<Role>().GetQueryable(),
                ur => ur.RoleId,
                r => r.Id,
                (ur, r) => r.Name)
            .Distinct()
            .ToListAsync(cancellationToken);

        var token = _jwtTokenService.GenerateToken(user, roles);
        var refreshToken = _jwtTokenService.GenerateRefreshToken();
        await _unitOfWork.Repository<RefreshToken>().AddAsync(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            SessionId = Guid.NewGuid(),
            TokenHash = _jwtTokenService.HashRefreshToken(refreshToken),
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            CreatedDate = DateTime.UtcNow
        });
        await _unitOfWork.SaveChangesAsync();

        return new LoginResponseDto
        {
            UserId = user.Id,
            Email = user.Email,
            Token = token,
            Roles = roles,
            RefreshToken = refreshToken
        };
    }
}

public class RefreshSessionCommandHandler : IRequestHandler<RefreshSessionCommand, LoginResponseDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IJwtTokenService _jwtTokenService;

    public RefreshSessionCommandHandler(IUnitOfWork unitOfWork, IJwtTokenService jwtTokenService)
    {
        _unitOfWork = unitOfWork;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<LoginResponseDto> Handle(RefreshSessionCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            throw new UnauthorizedAccessException("Invalid refresh token.");

        var tokenHash = _jwtTokenService.HashRefreshToken(request.RefreshToken);
        var storedToken = await _unitOfWork.Repository<RefreshToken>().GetQueryable()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);
        if (storedToken == null)
            throw new UnauthorizedAccessException("Invalid refresh token.");

        if (storedToken.RevokedAt.HasValue)
        {
            await RevokeSessionAsync(storedToken.SessionId, cancellationToken);
            throw new UnauthorizedAccessException("Refresh token reuse detected. Please sign in again.");
        }

        if (storedToken.ExpiresAt <= DateTime.UtcNow)
        {
            await RevokeSessionAsync(storedToken.SessionId, cancellationToken);
            throw new UnauthorizedAccessException("Refresh token has expired.");
        }

        var user = await _unitOfWork.Repository<User>().GetByIdAsync(storedToken.UserId);
        if (user == null || !user.IsActive)
        {
            await RevokeSessionAsync(storedToken.SessionId, cancellationToken);
            throw new UnauthorizedAccessException("Invalid refresh token.");
        }

        var roles = await _unitOfWork.Repository<UserRole>().GetQueryable()
            .Where(userRole => userRole.UserId == user.Id)
            .Join(
                _unitOfWork.Repository<Role>().GetQueryable(),
                userRole => userRole.RoleId,
                role => role.Id,
                (userRole, role) => role.Name)
            .Distinct()
            .ToListAsync(cancellationToken);

        var replacement = _jwtTokenService.GenerateRefreshToken();
        var replacementHash = _jwtTokenService.HashRefreshToken(replacement);
        storedToken.RevokedAt = DateTime.UtcNow;
        storedToken.ReplacedByTokenHash = replacementHash;
        storedToken.UpdatedDate = DateTime.UtcNow;
        await _unitOfWork.Repository<RefreshToken>().UpdateAsync(storedToken);
        await _unitOfWork.Repository<RefreshToken>().AddAsync(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            SessionId = storedToken.SessionId,
            TokenHash = replacementHash,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            CreatedDate = DateTime.UtcNow
        });
        await _unitOfWork.SaveChangesAsync();

        return new LoginResponseDto
        {
            UserId = user.Id,
            Email = user.Email,
            Roles = roles,
            Token = _jwtTokenService.GenerateToken(user, roles),
            RefreshToken = replacement
        };
    }

    private async Task RevokeSessionAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        var activeTokens = await _unitOfWork.Repository<RefreshToken>().GetQueryable()
            .IgnoreQueryFilters()
            .Where(token => token.SessionId == sessionId && !token.RevokedAt.HasValue)
            .ToListAsync(cancellationToken);
        foreach (var token in activeTokens)
        {
            token.RevokedAt = DateTime.UtcNow;
            token.UpdatedDate = DateTime.UtcNow;
            await _unitOfWork.Repository<RefreshToken>().UpdateAsync(token);
        }
        await _unitOfWork.SaveChangesAsync();
    }
}

public class LogoutSessionCommandHandler : IRequestHandler<LogoutSessionCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IJwtTokenService _jwtTokenService;

    public LogoutSessionCommandHandler(IUnitOfWork unitOfWork, IJwtTokenService jwtTokenService)
    {
        _unitOfWork = unitOfWork;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<bool> Handle(LogoutSessionCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return true;

        var tokenHash = _jwtTokenService.HashRefreshToken(request.RefreshToken);
        var token = await _unitOfWork.Repository<RefreshToken>().GetQueryable()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(item => item.TokenHash == tokenHash, cancellationToken);
        if (token == null || token.RevokedAt.HasValue)
            return true;

        token.RevokedAt = DateTime.UtcNow;
        token.UpdatedDate = DateTime.UtcNow;
        await _unitOfWork.Repository<RefreshToken>().UpdateAsync(token);
        await _unitOfWork.SaveChangesAsync();
        return true;
    }
}
