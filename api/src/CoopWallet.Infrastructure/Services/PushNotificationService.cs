using CoopWallet.Application.Abstractions;
using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Google.Apis.Auth.OAuth2;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CoopWallet.Infrastructure.Services;

/// <summary>Notificaciones push con Firebase Cloud Messaging.
/// Requiere la variable Firebase__CredentialsPath (JSON de cuenta de servicio). Si no existe, solo registra en el log.</summary>
public class FcmPushNotificationService : IPushNotificationService
{
    private readonly ILogger<FcmPushNotificationService> _logger;
    private readonly FirebaseMessaging? _messaging;

    public FcmPushNotificationService(IConfiguration config, ILogger<FcmPushNotificationService> logger)
    {
        _logger = logger;
        var path = config["Firebase:CredentialsPath"];
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return;
        var app = FirebaseApp.DefaultInstance ?? FirebaseApp.Create(new AppOptions
        {
            Credential = CredentialFactory.FromFile<ServiceAccountCredential>(path).ToGoogleCredential()
        });
        _messaging = FirebaseMessaging.GetMessaging(app);
    }

    public async Task SendAsync(string? deviceToken, string title, string body, IDictionary<string, string>? data = null, CancellationToken ct = default)
    {
        if (_messaging is null || string.IsNullOrWhiteSpace(deviceToken))
        {
            _logger.LogInformation("[PUSH-DEV] {Title}: {Body} (token: {Token})", title, body, deviceToken ?? "sin registrar");
            return;
        }
        try
        {
            await _messaging.SendAsync(new Message
            {
                Token = deviceToken,
                Notification = new Notification { Title = title, Body = body },
                Data = data?.ToDictionary(k => k.Key, v => v.Value),
                Android = new AndroidConfig { Priority = Priority.High }
            }, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo enviar la notificación push");
        }
    }
}
