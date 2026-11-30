using Microsoft.Extensions.Options;
using MyCarManutecao.DTOs.Auth;
using MyCarManutecao.Exceptions;
using MyCarManutecao.Mappings;
using MyCarManutecao.Models.Entities;
using MyCarManutecao.Options;
using MyCarManutecao.Repositories.Interfaces;
using MyCarManutecao.Security;
using MyCarManutecao.Services.Interfaces;

namespace MyCarManutecao.Services.Implementations;

public sealed class AuthService(
    IUserRepository users,
    IRefreshTokenRepository refreshTokens,
    IUnitOfWork uow,
    IPasswordHasherService passwordHasher,
    ITokenService tokenService,
    IGoogleTokenValidator googleValidator,
    ICurrentUser currentUser,
    IOptions<JwtOptions> jwtOptions,
    IOptions<SecurityOptions> securityOptions,
    TimeProvider clock,
    IPasswordResetQueue passwordResetQueue,
    ILogger<AuthService> logger) : IAuthService
{
  
    private const string InvalidCredentials = "E-mail ou senha inválidos.";

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var email = NormalizeEmail(request.Email);
        if (await users.EmailExistsAsync(email, ct))
        {
            throw new ConflictException("Não foi possível criar a conta com este e-mail.");
        }

        var user = new User
        {
            Name = request.Name.Trim(),
            Email = request.Email.Trim(),
            NormalizedEmail = email,
        };
        user.PasswordHash = passwordHasher.Hash(user, request.Password);
        users.Add(user);

        logger.LogInformation("Nova conta criada: {UserId}", user.Id);
        return await IssueTokensAsync(user, familyId: null, ct);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var user = await users.GetByEmailAsync(NormalizeEmail(request.Email), ct);

        // Senha temporária ("esqueci minha senha") ainda dentro da validade.
        var hasTempPassword = user is { TempPasswordHash: not null, TempPasswordExpiresAt: { } exp } && exp > Now;

        if (user is null || (user.PasswordHash is null && !hasTempPassword))
        {
            passwordHasher.SimulateVerification(request.Password);
            throw new AuthenticationFailedException(InvalidCredentials);
        }

        if (user.IsLockedOut(Now))
        {
            logger.LogWarning("Tentativa de login em conta bloqueada: {UserId}", user.Id);
            throw new AuthenticationFailedException(InvalidCredentials);
        }

        var result = user.PasswordHash is null
            ? PasswordCheck.Failed
            : passwordHasher.Verify(user, user.PasswordHash, request.Password);

        var usedTempPassword = result == PasswordCheck.Failed && hasTempPassword &&
            passwordHasher.Verify(user, user.TempPasswordHash!, request.Password) != PasswordCheck.Failed;

        if (result == PasswordCheck.Failed && !usedTempPassword)
        {
            await RegisterFailedAttemptAsync(user, ct);
            throw new AuthenticationFailedException(InvalidCredentials);
        }

        if (usedTempPassword)
        {
            // A temporária passa a ser a senha, mas o token sai com "pwd_change":
            // a API só libera os demais endpoints depois que uma senha nova for cadastrada.
            // Entrar com ela prova a posse do e-mail; por isso derruba todas as outras sessões
            // (inclusive de quem tenha criado a conta se passando pelo dono do e-mail).
            user.PasswordHash = user.TempPasswordHash;
            user.MustChangePassword = true;
            user.EmailConfirmed = true;
            user.SecurityStamp = Guid.NewGuid();
            await RevokeAllAsync(user.Id, ct);
            logger.LogInformation("Login com senha temporária: {UserId}", user.Id);
        }
        else if (result == PasswordCheck.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.Hash(user, request.Password);
        }

        // Uso único: depois de qualquer login com senha, a temporária deixa de valer.
        ClearTempPassword(user);

        return await CompleteLoginAsync(user, ct);
    }

    public async Task<AuthResponse> LoginWithGoogleAsync(GoogleLoginRequest request, CancellationToken ct = default)
    {
        var google = await googleValidator.ValidateAsync(request.IdToken, ct);
        if (!google.EmailVerified)
        {
            throw new AuthenticationFailedException("O e-mail da conta Google não está verificado.");
        }

        var user = await users.GetByGoogleSubjectAsync(google.Subject, ct);

        if (user is null)
        {
            var email = NormalizeEmail(google.Email);
            user = await users.GetByEmailAsync(email, ct);

            if (user is null)
            {
                user = new User
                {
                    Name = string.IsNullOrWhiteSpace(google.Name) ? google.Email.Split('@')[0] : google.Name,
                    Email = google.Email,
                    NormalizedEmail = email,
                    GoogleSubject = google.Subject,
                    PictureUrl = google.Picture,
                    EmailConfirmed = true,
                };
                users.Add(user);
                logger.LogInformation("Nova conta criada via Google: {UserId}", user.Id);
            }
            else
            {
                // Vincula o Google à conta existente com o mesmo e-mail.
                // Proteção contra "pre-account takeover": se o e-mail da conta local
                // nunca foi confirmado, alguém pode tê-la criado se passando pelo dono.
                // O Google prova a posse do e-mail, então descartamos a senha e as sessões.
                if (!user.EmailConfirmed && user.PasswordHash is not null)
                {
                    user.PasswordHash = null;
                    user.SecurityStamp = Guid.NewGuid();
                    await RevokeAllAsync(user.Id, ct);
                    logger.LogWarning("Senha não verificada descartada ao vincular Google: {UserId}", user.Id);
                }

                user.GoogleSubject = google.Subject;
                user.EmailConfirmed = true;
                user.PictureUrl ??= google.Picture;
                logger.LogInformation("Conta Google vinculada: {UserId}", user.Id);
            }
        }

        return await CompleteLoginAsync(user, ct);
    }

    public async Task<AuthResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken ct = default)
    {
        var hash = tokenService.HashRefreshToken(request.RefreshToken);
        var stored = await refreshTokens.GetByHashAsync(hash, ct)
                     ?? throw new AuthenticationFailedException("Sessão inválida.");

        if (stored.RevokedAt is not null)
        {
            // Token já usado/revogado sendo reapresentado: provável roubo.
            // Revoga toda a família (todas as sessões derivadas desse login).
            logger.LogWarning("Reuso de refresh token detectado. Usuário {UserId}, família {FamilyId}",
                stored.UserId, stored.FamilyId);
            foreach (var t in await refreshTokens.GetActiveByFamilyAsync(stored.FamilyId, ct))
            {
                t.RevokedAt = Now;
            }
            await uow.SaveChangesAsync(ct);
            throw new AuthenticationFailedException("Sessão inválida.");
        }

        if (stored.ExpiresAt <= Now || stored.User.IsLockedOut(Now))
        {
            throw new AuthenticationFailedException("Sessão expirada. Faça login novamente.");
        }

        var response = await IssueTokensAsync(stored.User, stored.FamilyId, ct, rotateFrom: stored);
        return response;
    }

    public async Task LogoutAsync(RefreshTokenRequest request, CancellationToken ct = default)
    {
        var hash = tokenService.HashRefreshToken(request.RefreshToken);
        var stored = await refreshTokens.GetByHashAsync(hash, ct);

        // Só revoga se pertencer ao usuário autenticado; resposta idêntica em qualquer caso.
        if (stored is not null && stored.UserId == currentUser.UserId && stored.RevokedAt is null)
        {
            stored.RevokedAt = Now;
            await uow.SaveChangesAsync(ct);
        }
    }

    public async Task LogoutAllAsync(CancellationToken ct = default)
    {
        var user = await users.GetByIdAsync(currentUser.UserId, ct)
                   ?? throw new AuthenticationFailedException("Usuário não encontrado.");

        // Trocar o security stamp invalida também os access tokens já emitidos.
        user.SecurityStamp = Guid.NewGuid();
        await RevokeAllAsync(user.Id, ct);
        await uow.SaveChangesAsync(ct);
    }

    public async Task<AuthResponse> ChangePasswordAsync(ChangePasswordRequest request, CancellationToken ct = default)
    {
        var user = await users.GetByIdAsync(currentUser.UserId, ct)
                   ?? throw new AuthenticationFailedException("Usuário não encontrado.");

        if (user.PasswordHash is not null)
        {
            if (string.IsNullOrEmpty(request.CurrentPassword) ||
                passwordHasher.Verify(user, user.PasswordHash, request.CurrentPassword) == PasswordCheck.Failed)
            {
                throw new BusinessRuleException("Senha atual incorreta.");
            }
        }

        if (user.MustChangePassword &&
            passwordHasher.Verify(user, user.PasswordHash!, request.NewPassword) != PasswordCheck.Failed)
        {
            throw new BusinessRuleException("A nova senha precisa ser diferente da senha temporária.");
        }

        user.PasswordHash = passwordHasher.Hash(user, request.NewPassword);
        user.MustChangePassword = false;
        ClearTempPassword(user);
        user.SecurityStamp = Guid.NewGuid();
        await RevokeAllAsync(user.Id, ct);

        logger.LogInformation("Senha alterada: {UserId}", user.Id);
        return await IssueTokensAsync(user, familyId: null, ct);
    }

    public void RequestPasswordReset(ForgotPasswordRequest request) =>
        // Só enfileira: a busca do usuário, a geração da senha e o envio do e-mail acontecem
        // em segundo plano, então a resposta é idêntica (conteúdo e tempo) exista a conta ou não.
        passwordResetQueue.Enqueue(NormalizeEmail(request.Email));

    // ----------------------------------------------------------------- helpers

    private async Task<AuthResponse> CompleteLoginAsync(User user, CancellationToken ct)
    {
        user.FailedLoginAttempts = 0;
        user.LockoutEndAt = null;
        user.LastLoginAt = Now;
        return await IssueTokensAsync(user, familyId: null, ct);
    }

    private async Task RegisterFailedAttemptAsync(User user, CancellationToken ct)
    {
        var opt = securityOptions.Value;
        user.FailedLoginAttempts++;
        if (user.FailedLoginAttempts >= opt.MaxFailedLoginAttempts)
        {
            user.LockoutEndAt = Now.AddMinutes(opt.LockoutMinutes);
            user.FailedLoginAttempts = 0;
            logger.LogWarning("Conta bloqueada por excesso de tentativas: {UserId}", user.Id);
        }
        await uow.SaveChangesAsync(ct);
    }

    private static void ClearTempPassword(User user)
    {
        user.TempPasswordHash = null;
        user.TempPasswordExpiresAt = null;
    }

    private async Task RevokeAllAsync(Guid userId, CancellationToken ct)
    {
        foreach (var t in await refreshTokens.GetActiveByUserAsync(userId, ct))
        {
            t.RevokedAt = Now;
        }
    }

    private async Task<AuthResponse> IssueTokensAsync(
        User user, Guid? familyId, CancellationToken ct, RefreshToken? rotateFrom = null)
    {
        var access = tokenService.CreateAccessToken(user);
        var rawRefresh = tokenService.GenerateRefreshToken();
        var refreshHash = tokenService.HashRefreshToken(rawRefresh);

        var refresh = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshHash,
            FamilyId = familyId ?? Guid.NewGuid(),
            ExpiresAt = Now.AddDays(jwtOptions.Value.RefreshTokenDays),
            CreatedByIp = currentUser.IpAddress,
            UserAgent = currentUser.UserAgent,
        };
        refreshTokens.Add(refresh);

        if (rotateFrom is not null)
        {
            rotateFrom.RevokedAt = Now;
            rotateFrom.ReplacedByTokenHash = refreshHash;
        }

        await uow.SaveChangesAsync(ct);

        return new AuthResponse(
            access.Token, access.ExpiresAt,
            rawRefresh, refresh.ExpiresAt,
            "Bearer", user.ToResponse());
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
