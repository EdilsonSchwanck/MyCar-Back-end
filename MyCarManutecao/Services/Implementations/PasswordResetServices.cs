using System.Text.Encodings.Web;
using System.Threading.Channels;
using Microsoft.Extensions.Options;
using MyCarManutecao.Options;
using MyCarManutecao.Repositories.Interfaces;
using MyCarManutecao.Security;
using MyCarManutecao.Services.Email;

namespace MyCarManutecao.Services.Implementations;


/// Fila em memória dos pedidos de "esqueci minha senha".
/// O endpoint só enfileira e responde na hora, com a MESMA resposta e o MESMO tempo
/// para e-mail cadastrado ou não — impede descobrir quais e-mails têm conta (enumeração).

public interface IPasswordResetQueue
{
    void Enqueue(string normalizedEmail);
}

public sealed class PasswordResetQueue : IPasswordResetQueue
{
    // Limitada: se encher (ataque), novos pedidos são descartados em vez de consumir memória.
    private readonly Channel<string> _channel = Channel.CreateBounded<string>(
        new BoundedChannelOptions(500) { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true });

    public void Enqueue(string normalizedEmail) => _channel.Writer.TryWrite(normalizedEmail);

    public IAsyncEnumerable<string> ReadAllAsync(CancellationToken ct) => _channel.Reader.ReadAllAsync(ct);
}

public interface IPasswordResetProcessor
{
    Task ProcessAsync(string normalizedEmail, CancellationToken ct = default);
}

public sealed class PasswordResetProcessor(
    IUserRepository users,
    IUnitOfWork uow,
    IPasswordHasherService passwordHasher,
    IEmailSender emailSender,
    IOptions<SecurityOptions> securityOptions,
    TimeProvider clock,
    ILogger<PasswordResetProcessor> logger) : IPasswordResetProcessor
{
    public async Task ProcessAsync(string normalizedEmail, CancellationToken ct = default)
    {
        var user = await users.GetByEmailAsync(normalizedEmail, ct);
        if (user is null)
        {
            return;
        }

        var opt = securityOptions.Value;
        var now = clock.GetUtcNow().UtcDateTime;

    
        if (user.TempPasswordRequestedAt is { } last && last > now.AddMinutes(-opt.PasswordResetCooldownMinutes))
        {
            logger.LogInformation("Recuperação de senha ignorada (intervalo mínimo): {UserId}", user.Id);
            return;
        }

        var tempPassword = TemporaryPasswordGenerator.Generate();

       
        user.TempPasswordHash = passwordHasher.Hash(user, tempPassword);
        user.TempPasswordExpiresAt = now.AddMinutes(opt.TempPasswordMinutes);
        user.TempPasswordRequestedAt = now;
        await uow.SaveChangesAsync(ct);

        await emailSender.SendAsync(BuildMessage(user.Email, user.Name, tempPassword, opt.TempPasswordMinutes), ct);
        logger.LogInformation("Senha temporária enviada: {UserId}", user.Id);
    }

    private static EmailMessage BuildMessage(string email, string name, string tempPassword, int minutes)
    {
        var html = HtmlEncoder.Default;
        const string subject = "MyCar Manutenção - Sua senha temporária";

        var text = $"""
            Olá, {name}!

            Recebemos um pedido de recuperação de senha para a sua conta.

            Sua senha temporária é: {tempPassword}

            Ela é válida por {minutes} minutos e pode ser usada uma única vez.
            Ao entrar, você deverá cadastrar uma nova senha.

            Se não foi você quem pediu, ignore este e-mail: sua senha atual continua funcionando.
            """;

        var htmlBody = $"""
            <div style="font-family:Arial,Helvetica,sans-serif;font-size:15px;color:#222;max-width:520px">
              <p>Olá, {html.Encode(name)}!</p>
              <p>Recebemos um pedido de recuperação de senha para a sua conta.</p>
              <p>Sua senha temporária é:</p>
              <p style="font-family:Consolas,monospace;font-size:22px;font-weight:bold;letter-spacing:2px;background:#f2f2f2;padding:12px 16px;border-radius:6px;display:inline-block">{html.Encode(tempPassword)}</p>
              <p>Ela é válida por <b>{minutes} minutos</b> e pode ser usada uma única vez.
                 Ao entrar, você deverá cadastrar uma nova senha.</p>
              <p style="color:#666;font-size:13px">Se não foi você quem pediu, ignore este e-mail: sua senha atual continua funcionando.</p>
            </div>
            """;

        return new EmailMessage(email, name, subject, htmlBody, text);
    }
}


public sealed class PasswordResetWorker(
    PasswordResetQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<PasswordResetWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var email in queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IPasswordResetProcessor>()
                    .ProcessAsync(email, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
          
                logger.LogError(ex, "Falha ao processar pedido de recuperação de senha.");
            }
        }
    }
}
