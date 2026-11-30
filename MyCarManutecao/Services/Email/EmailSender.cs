using MailKit;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Options;
using MimeKit;
using MyCarManutecao.Options;

namespace MyCarManutecao.Services.Email;

public sealed record EmailMessage(string ToAddress, string ToName, string Subject, string HtmlBody, string TextBody);

public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken ct = default);
}


public sealed class SmtpEmailSender(IOptions<EmailOptions> options, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public async Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        var opt = options.Value;
        if (!opt.IsConfigured)
        {
            throw new InvalidOperationException("SMTP não configurado.");
        }

        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(opt.FromName, opt.FromAddress!));
        mime.To.Add(new MailboxAddress(message.ToName, message.ToAddress));
        mime.Subject = message.Subject;
        mime.Body = new BodyBuilder { HtmlBody = message.HtmlBody, TextBody = message.TextBody }.ToMessageBody();

        using var client = new SmtpClient { Timeout = 30_000 };
        await client.ConnectAsync(opt.Host!, opt.Port, opt.SecureSocket, ct);
        if (!string.IsNullOrEmpty(opt.Username))
        {
            await client.AuthenticateAsync(opt.Username, opt.Password ?? string.Empty, ct);
        }
        await client.SendAsync(new SendRequest(mime), ct);
        await client.DisconnectAsync(quit: true, ct);

        logger.LogInformation("E-mail \"{Subject}\" enviado.", message.Subject);
    }
}


public sealed class ResendEmailSender(
    Resend.IResend resend,
    IOptions<EmailOptions> options,
    ILogger<ResendEmailSender> logger) : IEmailSender
{
    public async Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        var opt = options.Value;

        var resendMessage = new Resend.EmailMessage
        {
            From = $"{opt.FromName} <{opt.FromAddress}>",
            Subject = message.Subject,
            HtmlBody = message.HtmlBody,
            TextBody = message.TextBody,
        };
        resendMessage.To.Add(message.ToAddress);

        var response = await resend.EmailSendAsync(resendMessage, ct);
        if (!response.Success)
        {
            throw new InvalidOperationException("Resend recusou o envio do e-mail.", response.Exception);
        }

        logger.LogInformation("E-mail \"{Subject}\" enviado via Resend ({EmailId}).", message.Subject, response.Content);
    }
}


public sealed class DisabledEmailSender(ILogger<DisabledEmailSender> logger) : IEmailSender
{
    public Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        logger.LogWarning("Envio de e-mail não configurado (seção \"Email\"): e-mail \"{Subject}\" NÃO foi enviado.", message.Subject);
        return Task.CompletedTask;
    }
}
