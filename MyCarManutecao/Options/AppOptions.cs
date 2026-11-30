using System.ComponentModel.DataAnnotations;

namespace MyCarManutecao.Options;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required] public string Issuer { get; init; } = string.Empty;
    [Required] public string Audience { get; init; } = string.Empty;


    [Required, MinLength(32)] public string Key { get; init; } = string.Empty;

    [Range(1, 120)] public int AccessTokenMinutes { get; init; } = 15;
    [Range(1, 90)] public int RefreshTokenDays { get; init; } = 14;
}

public sealed class GoogleAuthOptions
{
    public const string SectionName = "Authentication:Google";

    
    public string[] ClientIds { get; init; } = [];
}

public sealed class NotificationOptions
{
    public const string SectionName = "Notifications";

   
    public bool Enabled { get; init; } = true;

  
    [Range(1, 1440)] public int CheckIntervalMinutes { get; init; } = 360;

  
    [Range(1, 3650)] public int RetentionDays { get; init; } = 180;
}

public sealed class FirebaseOptions
{
    public const string SectionName = "Firebase";

   
    public string? CredentialsPath { get; init; }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(CredentialsPath) && File.Exists(CredentialsPath);
}


public sealed class StorageOptions
{
    public const string SectionName = "Storage";

   
    [Required, Url] public string ServiceUrl { get; init; } = string.Empty;

  
    [Required] public string AccessKey { get; init; } = string.Empty;

   
    [Required] public string SecretKey { get; init; } = string.Empty;

  
    [Required, RegularExpression("^[a-z0-9][a-z0-9.-]{1,61}[a-z0-9]$")]
    public string BucketName { get; init; } = "mycar-files";

    public string Region { get; init; } = "us-east-1";
}

public sealed class SecurityOptions
{
    public const string SectionName = "Security";

    [Range(1, 20)] public int MaxFailedLoginAttempts { get; init; } = 5;
    [Range(1, 1440)] public int LockoutMinutes { get; init; } = 15;
    public string[] AllowedOrigins { get; init; } = [];

  
    [Range(5, 1440)] public int TempPasswordMinutes { get; init; } = 30;

   
    [Range(1, 1440)] public int PasswordResetCooldownMinutes { get; init; } = 5;
}

public enum EmailProvider { Resend, Smtp }


public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public EmailProvider Provider { get; init; } = EmailProvider.Resend;

   
    public string? ResendApiKey { get; init; }


    public string? Host { get; init; }
    [Range(1, 65535)] public int Port { get; init; } = 587;

  
    public MailKit.Security.SecureSocketOptions SecureSocket { get; init; } = MailKit.Security.SecureSocketOptions.StartTls;

   
    public string? Username { get; init; }

   
    public string? Password { get; init; }

    public string? FromAddress { get; init; }
    public string FromName { get; init; } = "MyCar Manutenção";

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(FromAddress) &&
        (Provider == EmailProvider.Resend
            ? !string.IsNullOrWhiteSpace(ResendApiKey)
            : !string.IsNullOrWhiteSpace(Host));
}
