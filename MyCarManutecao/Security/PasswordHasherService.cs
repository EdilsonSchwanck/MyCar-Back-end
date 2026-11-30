using Microsoft.AspNetCore.Identity;
using MyCarManutecao.Models.Entities;

namespace MyCarManutecao.Security;

public enum PasswordCheck { Failed, Success, SuccessRehashNeeded }

public interface IPasswordHasherService
{
    string Hash(User user, string password);
    PasswordCheck Verify(User user, string hash, string password);


    void SimulateVerification(string password);
}


public sealed class PasswordHasherService : IPasswordHasherService
{
    private readonly PasswordHasher<User> _hasher = new();
    private readonly string _dummyHash;

    public PasswordHasherService() => _dummyHash = _hasher.HashPassword(new User(), Guid.NewGuid().ToString());

    public string Hash(User user, string password) => _hasher.HashPassword(user, password);

    public PasswordCheck Verify(User user, string hash, string password) =>
        _hasher.VerifyHashedPassword(user, hash, password) switch
        {
            PasswordVerificationResult.Success => PasswordCheck.Success,
            PasswordVerificationResult.SuccessRehashNeeded => PasswordCheck.SuccessRehashNeeded,
            _ => PasswordCheck.Failed,
        };

    public void SimulateVerification(string password) =>
        _hasher.VerifyHashedPassword(new User(), _dummyHash, password);
}
