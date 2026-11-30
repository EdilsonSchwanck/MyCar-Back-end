namespace MyCarManutecao.Models.Entities;

public class User : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    
    public string NormalizedEmail { get; set; } = string.Empty;

   
    public string? PasswordHash { get; set; }

    
    public string? GoogleSubject { get; set; }

    public string? PictureUrl { get; set; }
    public bool EmailConfirmed { get; set; }

    public int FailedLoginAttempts { get; set; }
    public DateTime? LockoutEndAt { get; set; }

   
    public Guid SecurityStamp { get; set; } = Guid.NewGuid();

    public DateTime? LastLoginAt { get; set; }

    // ---- Recuperação de senha ("esqueci minha senha") ----
    // A senha temporária NÃO substitui a senha atual até ser usada no login:
    // assim, um terceiro que peça a recuperação não consegue bloquear o dono da conta.

    /// <summary>Hash da senha temporária enviada por e-mail (nunca o texto puro).</summary>
    public string? TempPasswordHash { get; set; }

    /// <summary>Validade da senha temporária.</summary>
    public DateTime? TempPasswordExpiresAt { get; set; }

    /// <summary>Último pedido de recuperação (para o intervalo mínimo entre pedidos).</summary>
    public DateTime? TempPasswordRequestedAt { get; set; }

    /// <summary>Entrou com senha temporária: o app deve obrigar a troca de senha.</summary>
    public bool MustChangePassword { get; set; }

    public ICollection<Vehicle> Vehicles { get; set; } = [];
    public ICollection<RefreshToken> RefreshTokens { get; set; } = [];

    public bool IsLockedOut(DateTime now) => LockoutEndAt.HasValue && LockoutEndAt.Value > now;
}
