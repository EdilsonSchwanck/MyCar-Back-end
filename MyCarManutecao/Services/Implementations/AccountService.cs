using MyCarManutecao.DTOs.Auth;
using MyCarManutecao.Exceptions;
using MyCarManutecao.Mappings;
using MyCarManutecao.Repositories.Interfaces;
using MyCarManutecao.Security;
using MyCarManutecao.Services.Interfaces;
using MyCarManutecao.Services.Storage;

namespace MyCarManutecao.Services.Implementations;

public sealed class AccountService(
    IUserRepository users,
    IUnitOfWork uow,
    ICurrentUser currentUser,
    IFileStorage storage,
    ILogger<AccountService> logger) : IAccountService
{
    public async Task<UserResponse> GetMeAsync(CancellationToken ct = default)
    {
        var user = await users.GetByIdAsync(currentUser.UserId, ct) ?? throw new NotFoundException("Usuário não encontrado.");
        return user.ToResponse();
    }

   
    public async Task DeleteMeAsync(CancellationToken ct = default)
    {
        var user = await users.GetByIdAsync(currentUser.UserId, ct) ?? throw new NotFoundException("Usuário não encontrado.");
        users.Remove(user);
        await uow.SaveChangesAsync(ct);
        logger.LogInformation("Conta excluída: {UserId}", user.Id);

        // LGPD: apaga também fotos e notas fiscais do usuário no storage.
        await StorageCleanup.TryDeletePrefixAsync(storage, StorageKeys.UserPrefix(user.Id), logger);
    }
}
