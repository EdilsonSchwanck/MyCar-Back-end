using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Google.Apis.Auth.OAuth2;
using Microsoft.Extensions.Options;
using MyCarManutecao.Options;

namespace MyCarManutecao.Services.Notifications;

public sealed record PushMessage(string Title, string Body, IReadOnlyDictionary<string, string> Data);


public interface IPushNotificationSender
{

    Task<IReadOnlyList<string>> SendAsync(IReadOnlyList<string> tokens, PushMessage message, CancellationToken ct = default);
}


public sealed class NoOpPushNotificationSender(ILogger<NoOpPushNotificationSender> logger) : IPushNotificationSender
{
    public Task<IReadOnlyList<string>> SendAsync(IReadOnlyList<string> tokens, PushMessage message, CancellationToken ct = default)
    {
        logger.LogDebug("Push desabilitado (Firebase não configurado). Mensagem: {Title}", message.Title);
        return Task.FromResult<IReadOnlyList<string>>([]);
    }
}


public sealed class FcmPushNotificationSender : IPushNotificationSender
{
    /// <summary>Canal Android criado pelo app Flutter (mesmo id lá).</summary>
    public const string AndroidChannelId = "mycar_alerts";

    private readonly FirebaseMessaging _messaging;
    private readonly ILogger<FcmPushNotificationSender> _logger;

    public FcmPushNotificationSender(IOptions<FirebaseOptions> options, ILogger<FcmPushNotificationSender> logger)
    {
        _logger = logger;
        var app = FirebaseApp.DefaultInstance ?? FirebaseApp.Create(new AppOptions
        {
            Credential = CredentialFactory
                .FromFile<ServiceAccountCredential>(options.Value.CredentialsPath)
                .ToGoogleCredential(),
        });
        _messaging = FirebaseMessaging.GetMessaging(app);
    }

    public async Task<IReadOnlyList<string>> SendAsync(IReadOnlyList<string> tokens, PushMessage message, CancellationToken ct = default)
    {
        if (tokens.Count == 0) return [];

        var response = await _messaging.SendEachForMulticastAsync(new MulticastMessage
        {
            Tokens = tokens.ToList(),
            Notification = new FirebaseAdmin.Messaging.Notification { Title = message.Title, Body = message.Body },
            Data = message.Data,
            // O canal precisa existir no app com importância alta para aparecer como banner (heads-up).
            Android = new AndroidConfig
            {
                Priority = Priority.High,
                Notification = new AndroidNotification { ChannelId = AndroidChannelId },
            },
            // iOS: som padrão e banner também com o app em segundo plano.
            Apns = new ApnsConfig
            {
                Headers = new Dictionary<string, string> { ["apns-priority"] = "10" },
                Aps = new Aps { Sound = "default" },
            },
        }, ct);

        var invalid = new List<string>();
        for (var i = 0; i < response.Responses.Count; i++)
        {
            var r = response.Responses[i];
            if (r.IsSuccess) continue;

            if (r.Exception?.MessagingErrorCode is MessagingErrorCode.Unregistered or MessagingErrorCode.InvalidArgument)
            {
                invalid.Add(tokens[i]);
            }
            else
            {
                _logger.LogWarning("Falha ao enviar push: {Error}", r.Exception?.Message);
            }
        }

        return invalid;
    }
}
