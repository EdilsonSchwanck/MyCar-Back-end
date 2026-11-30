using System.ComponentModel.DataAnnotations;
using MyCarManutecao.DTOs.Common;

namespace MyCarManutecao.DTOs.Auth;

public sealed record RegisterRequest(
    [Required, StringLength(120, MinimumLength = 2)] string Name,
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, StrongPassword] string Password);

public sealed record LoginRequest(
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(128)] string Password);


public sealed record GoogleLoginRequest(
    [Required, StringLength(4096)] string IdToken);

public sealed record RefreshTokenRequest(
    [Required, StringLength(256)] string RefreshToken);

public sealed record ChangePasswordRequest(
    [StringLength(128)] string? CurrentPassword,
    [Required, StrongPassword] string NewPassword);

public sealed record ForgotPasswordRequest(
    [Required, EmailAddress, StringLength(254)] string Email);

public sealed record UserResponse(
    Guid Id,
    string Name,
    string Email,
    string? PictureUrl,
    bool HasPassword,
    bool GoogleLinked,
    DateTime CreatedAt,
    bool MustChangePassword);

public sealed record AuthResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt,
    string TokenType,
    UserResponse User);
