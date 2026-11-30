using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Amazon.Runtime;
using Amazon.S3;
using Microsoft.Extensions.Options;
using MyCarManutecao.Services.Storage;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using MyCarManutecao.Data;
using MyCarManutecao.DTOs.Common;
using MyCarManutecao.Middlewares;
using MyCarManutecao.Options;
using MyCarManutecao.Repositories.Implementations;
using MyCarManutecao.Repositories.Interfaces;
using MyCarManutecao.Security;
using MyCarManutecao.Services.Implementations;
using MyCarManutecao.Services.Interfaces;
using MyCarManutecao.Services.Email;
using MyCarManutecao.Services.Notifications;

namespace MyCarManutecao.Extensions;


public static class ServiceCollectionExtensions
{
    public const string AuthRateLimitPolicy = "auth";
    public const string PasswordResetRateLimitPolicy = "password-reset";
    public const string CorsPolicy = "app";

    public static IServiceCollection AddAppOptions(this IServiceCollection services, IConfiguration config)
    {
        services.AddOptions<JwtOptions>()
            .Bind(config.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(o => Encoding.UTF8.GetByteCount(o.Key) >= 32, "Jwt:Key precisa ter no mínimo 32 bytes.")
            .ValidateOnStart();

        services.AddOptions<SecurityOptions>()
            .Bind(config.GetSection(SecurityOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<GoogleAuthOptions>()
            .Bind(config.GetSection(GoogleAuthOptions.SectionName));

        services.AddOptions<EmailOptions>()
            .Bind(config.GetSection(EmailOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }

    public static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration config)
    {
        var connectionString = config.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection não configurada.");

        services.AddDbContext<AppDbContext>((sp, options) => options
            .UseNpgsql(connectionString, npgsql => npgsql.EnableRetryOnFailure(3))
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(sp.GetRequiredService<MaintenanceAlertChangeInterceptor>()));

        return services;
    }

    public static IServiceCollection AddRepositories(this IServiceCollection services) => services
        .AddScoped<IUnitOfWork, UnitOfWork>()
        .AddScoped<IUserRepository, UserRepository>()
        .AddScoped<IRefreshTokenRepository, RefreshTokenRepository>()
        .AddScoped<IVehicleRepository, VehicleRepository>()
        .AddScoped<IMaintenanceRepository, MaintenanceRepository>()
        .AddScoped<IFuelRecordRepository, FuelRecordRepository>()
        .AddScoped<IReminderRepository, ReminderRepository>()
        .AddScoped<IVehiclePhotoRepository, VehiclePhotoRepository>()
        .AddScoped<IVehicleDocumentRepository, VehicleDocumentRepository>();

    public static IServiceCollection AddApplicationServices(this IServiceCollection services) => services
        .AddSingleton(TimeProvider.System)
        .AddHttpContextAccessor()
        .AddScoped<ICurrentUser, HttpCurrentUser>()
        .AddSingleton<IPasswordHasherService, PasswordHasherService>()
        .AddSingleton<ITokenService, JwtTokenService>()
        .AddSingleton<IGoogleTokenValidator, GoogleTokenValidator>()
        .AddSingleton<VehicleHealthCalculator>()
        .AddSingleton<FuelStatsCalculator>()
        .AddSingleton<VehicleHistoryCalculator>()
        .AddScoped<IVehicleOwnershipGuard, VehicleOwnershipGuard>()
        .AddScoped<IAuthService, AuthService>()
        .AddScoped<IAccountService, AccountService>()
        .AddScoped<IVehicleService, VehicleService>()
        .AddScoped<IVehicleInsightsService, VehicleInsightsService>()
        .AddScoped<IVehicleHistoryService, VehicleHistoryService>()
        .AddScoped<IMaintenanceService, MaintenanceService>()
        .AddScoped<IFuelRecordService, FuelRecordService>()
        .AddScoped<IReminderService, ReminderService>()
        .AddSingleton<ReminderEvaluator>()
        .AddScoped<IVehicleUsageEstimator, VehicleUsageEstimator>()
        .AddScoped<IRecurringReminderSync, RecurringReminderSync>()
        .AddScoped<IVehiclePhotoService, VehiclePhotoService>()
        .AddScoped<IVehicleDocumentService, VehicleDocumentService>()
        .AddPasswordReset();

    /// <summary>"Esqueci minha senha": fila + worker em segundo plano + envio de e-mail (SMTP).</summary>
    private static IServiceCollection AddPasswordReset(this IServiceCollection services)
    {
        services.AddSingleton<PasswordResetQueue>();
        services.AddSingleton<IPasswordResetQueue>(sp => sp.GetRequiredService<PasswordResetQueue>());
        services.AddScoped<IPasswordResetProcessor, PasswordResetProcessor>();
        services.AddHostedService<PasswordResetWorker>();

       
        services.AddOptions<Resend.ResendClientOptions>()
            .Configure<IOptions<EmailOptions>>((o, email) => o.ApiToken = email.Value.ResendApiKey ?? string.Empty);
        services.AddHttpClient<Resend.ResendClient>();
        services.AddTransient<Resend.IResend, Resend.ResendClient>();

        services.AddScoped<IEmailSender>(sp =>
        {
            var email = sp.GetRequiredService<IOptions<EmailOptions>>().Value;
            if (!email.IsConfigured)
            {
                return ActivatorUtilities.CreateInstance<DisabledEmailSender>(sp);
            }
            return email.Provider == EmailProvider.Resend
                ? ActivatorUtilities.CreateInstance<ResendEmailSender>(sp)
                : ActivatorUtilities.CreateInstance<SmtpEmailSender>(sp);
        });

        return services;
    }

    /// <summary>Storage de objetos compatível com S3 (RustFS) para fotos de veículos e notas fiscais.</summary>
    public static IServiceCollection AddFileStorage(this IServiceCollection services, IConfiguration config)
    {
        services.AddOptions<StorageOptions>()
            .Bind(config.GetSection(StorageOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IAmazonS3>(sp =>
        {
            var o = sp.GetRequiredService<IOptions<StorageOptions>>().Value;
            var s3Config = new AmazonS3Config
            {
                ServiceURL = o.ServiceUrl,
                AuthenticationRegion = o.Region,
                ForcePathStyle = true, // http://host:9000/bucket/key (RustFS/MinIO)
                // Checksums só quando a operação exige: storages S3 não-AWS nem sempre suportam os novos.
                RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
                ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
                Timeout = TimeSpan.FromSeconds(60),
                MaxErrorRetry = 2,
            };
            return new AmazonS3Client(new BasicAWSCredentials(o.AccessKey, o.SecretKey), s3Config);
        });

        return services
            .AddSingleton<IFileStorage, S3FileStorage>()
            .AddHostedService<StorageBucketInitializer>();
    }

    /// <summary>Avisos de manutenção: caixa de entrada, job periódico e push (FCM se configurado).</summary>
    public static IServiceCollection AddMaintenanceNotifications(this IServiceCollection services, IConfiguration config)
    {
        services.AddOptions<NotificationOptions>()
            .Bind(config.GetSection(NotificationOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddOptions<FirebaseOptions>()
            .Bind(config.GetSection(FirebaseOptions.SectionName));

        var firebase = config.GetSection(FirebaseOptions.SectionName).Get<FirebaseOptions>() ?? new FirebaseOptions();
        if (firebase.IsConfigured)
        {
            services.AddSingleton<IPushNotificationSender, FcmPushNotificationSender>();
        }
        else
        {
            services.AddSingleton<IPushNotificationSender, NoOpPushNotificationSender>();
        }

        return services
            .AddSingleton<MaintenanceAlertTrigger>()
            .AddSingleton<MaintenanceAlertChangeInterceptor>()
            .AddScoped<INotificationRepository, NotificationRepository>()
            .AddScoped<IDeviceTokenRepository, DeviceTokenRepository>()
            .AddScoped<IOdometerHistoryRepository, OdometerHistoryRepository>()
            .AddSingleton<MaintenanceAlertMessageBuilder>()
            .AddScoped<IMaintenanceAlertService, MaintenanceAlertService>()
            .AddScoped<INotificationService, NotificationService>()
            .AddHostedService<MaintenanceAlertWorker>();
    }

    public static IServiceCollection AddApiControllers(this IServiceCollection services)
    {
        services.AddControllers(options =>
            {
               
                options.Filters.Add(new Microsoft.AspNetCore.Mvc.Authorization.AuthorizeFilter());
                options.Filters.Add(new PasswordChangeRequiredFilter());

                // Campos de formulário (multipart) com cultura invariante: "22.5" é 22,5 em qualquer servidor.
                // Por padrão o ASP.NET usa a cultura da máquina e, em pt-BR, "22.5" virava 225.
                var formFactory = options.ValueProviderFactories
                    .OfType<Microsoft.AspNetCore.Mvc.ModelBinding.FormValueProviderFactory>().FirstOrDefault();
                if (formFactory is not null)
                {
                    options.ValueProviderFactories[options.ValueProviderFactories.IndexOf(formFactory)] =
                        new InvariantFormValueProviderFactory();
                }

                
                options.ModelMetadataDetailsProviders.Add(
                    new Microsoft.AspNetCore.Mvc.ModelBinding.Metadata.SystemTextJsonValidationMetadataProvider(
                        JsonNamingPolicy.SnakeCaseLower));
            })
            .AddJsonOptions(o => ConfigureJson(o.JsonSerializerOptions))
            // Erros de validação também no envelope: { sucesso: false, mensagem, objeto: { campo: [erros] } }.
            .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = ctx =>
            {
                var erros = ctx.ModelState
                    .Where(e => e.Value is { Errors.Count: > 0 })
                    .ToDictionary(
                        e => string.IsNullOrEmpty(e.Key) ? "body" : e.Key,
                        e => e.Value!.Errors.Select(err => TraduzirErroValidacao(e.Key, err)).Distinct().ToArray());

                var mensagem = string.Join(" ", erros.Values.SelectMany(v => v).Distinct());
                return new BadRequestObjectResult(ApiResponse.Falha(mensagem, erros));
            });

        services.ConfigureHttpJsonOptions(o => ConfigureJson(o.SerializerOptions));

        services.AddProblemDetails(o => o.CustomizeProblemDetails = ctx =>
        {
            ctx.ProblemDetails.Instance = $"{ctx.HttpContext.Request.Method} {ctx.HttpContext.Request.Path}";
            // Padroniza um único identificador de rastreio (o framework às vezes adiciona "traceId").
            ctx.ProblemDetails.Extensions.Remove("traceId");
            ctx.ProblemDetails.Extensions["trace_id"] = System.Diagnostics.Activity.Current?.Id ?? ctx.HttpContext.TraceIdentifier;
        });
        services.AddExceptionHandler<GlobalExceptionHandler>();

        return services;
    }

    
    private static string TraduzirErroValidacao(string campo, Microsoft.AspNetCore.Mvc.ModelBinding.ModelError erro)
    {
        if (string.IsNullOrEmpty(campo) || campo.StartsWith('$') || erro.Exception is not null
            || string.IsNullOrWhiteSpace(erro.ErrorMessage))
        {
            return "O corpo da requisição está vazio ou em formato inválido.";
        }

        return erro.ErrorMessage;
    }

    private static void ConfigureJson(JsonSerializerOptions json)
    {
        json.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
        json.DictionaryKeyPolicy = JsonNamingPolicy.CamelCase;
        json.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
        json.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
        json.MaxDepth = 32;
    }

    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration config)
    {
        var jwt = config.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.RequireHttpsMetadata = true;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    RequireSignedTokens = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = JwtRegisteredClaimNames.Name,
                };

                options.Events = new JwtBearerEvents
                {
                   
                    OnTokenValidated = async ctx =>
                    {
                        var sub = ctx.Principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
                        var stamp = ctx.Principal?.FindFirst(JwtTokenService.SecurityStampClaim)?.Value;
                        if (!Guid.TryParse(sub, out var userId) || !Guid.TryParse(stamp, out var tokenStamp))
                        {
                            ctx.Fail("Token inválido.");
                            return;
                        }

                        var users = ctx.HttpContext.RequestServices.GetRequiredService<IUserRepository>();
                        var current = await users.GetSecurityStampAsync(userId, ctx.HttpContext.RequestAborted);
                        if (current != tokenStamp)
                        {
                            ctx.Fail("Token revogado.");
                        }
                    },
                };
            });

        services.AddAuthorization();
        return services;
    }

    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (ctx, ct) =>
            {
                if (ctx.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    ctx.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString();
                }
                await ctx.HttpContext.Response.WriteAsJsonAsync(
                    ApiResponse.Falha("Você fez muitas requisições. Aguarde um pouco e tente novamente."), ct);
            };

            
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
            {
                var key = ctx.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                          ?? ctx.Connection.RemoteIpAddress?.ToString()
                          ?? "anon";
                return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 120,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                });
            });

      
            options.AddPolicy(AuthRateLimitPolicy, ctx =>
                RateLimitPartition.GetSlidingWindowLimiter(
                    ctx.Connection.RemoteIpAddress?.ToString() ?? "anon",
                    _ => new SlidingWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromMinutes(1),
                        SegmentsPerWindow = 6,
                        QueueLimit = 0,
                    }));

            // Esqueci minha senha: bem mais restrito (cada pedido pode disparar um e-mail).
            options.AddPolicy(PasswordResetRateLimitPolicy, ctx =>
                RateLimitPartition.GetFixedWindowLimiter(
                    ctx.Connection.RemoteIpAddress?.ToString() ?? "anon",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 5,
                        Window = TimeSpan.FromMinutes(15),
                        QueueLimit = 0,
                    }));
        });

        return services;
    }

    public static IServiceCollection AddCorsPolicy(this IServiceCollection services, IConfiguration config)
    {
        var origins = config.GetSection($"{SecurityOptions.SectionName}:AllowedOrigins").Get<string[]>() ?? [];
        services.AddCors(o => o.AddPolicy(CorsPolicy, p =>
        {
            if (origins.Length > 0)
            {
                p.WithOrigins(origins).AllowAnyHeader().WithMethods("GET", "POST", "PUT", "PATCH", "DELETE");
            }
          
        }));
        return services;
    }

    public static IServiceCollection AddOpenApiDocs(this IServiceCollection services)
    {
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info = new OpenApiInfo
                {
                    Title = "MyCar Manutenção API",
                    Version = "v1",
                    Description = "Histórico completo do veículo: revisões, manutenções, combustível, " +
                                  "pneus/óleo/peças, lembretes e relatório para venda.\n\n" +
                                  "**Como autenticar no Swagger:** chame `POST /api/auth/register` ou " +
                                  "`POST /api/auth/login`, copie o `access_token` e clique em **Authorize**.",
                };

                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Cole apenas o access_token (sem o prefixo 'Bearer').",
                };
                return Task.CompletedTask;
            });

            
            options.AddOperationTransformer((operation, context, _) =>
            {
                var metadata = context.Description.ActionDescriptor.EndpointMetadata;
                if (metadata.OfType<IAllowAnonymous>().Any()) return Task.CompletedTask;

                operation.Security ??= [];
                operation.Security.Add(new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = [],
                });
                return Task.CompletedTask;
            });
        });

        return services;
    }
}
