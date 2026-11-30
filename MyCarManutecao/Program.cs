using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using MyCarManutecao.Data;
using MyCarManutecao.DTOs.Common;
using MyCarManutecao.Extensions;
using MyCarManutecao.Middlewares;

var builder = WebApplication.CreateBuilder(args);

// Não revela o servidor no header "Server" e limita o tamanho do corpo (anti-DoS).
builder.WebHost.ConfigureKestrel(k =>
{
    k.AddServerHeader = false;
    k.Limits.MaxRequestBodySize = 1 * 1024 * 1024; // 1 MB
});

builder.Services
    .AddAppOptions(builder.Configuration)
    .AddDatabase(builder.Configuration)
    .AddRepositories()
    .AddApplicationServices()
    .AddFileStorage(builder.Configuration)
    .AddMaintenanceNotifications(builder.Configuration)
    .AddApiControllers()
    .AddJwtAuthentication(builder.Configuration)
    .AddApiRateLimiting()
    .AddCorsPolicy(builder.Configuration)
    .AddOpenApiDocs();

builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");

builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
   
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});

var app = builder.Build();

app.UseForwardedHeaders();
app.UseExceptionHandler();

app.UseStatusCodePages(async ctx =>
{
    var response = ctx.HttpContext.Response;
    var mensagem = response.StatusCode switch
    {
        StatusCodes.Status401Unauthorized => "Você precisa estar autenticado. Faça login novamente.",
        StatusCodes.Status403Forbidden => "Você não tem permissão para acessar este recurso.",
        StatusCodes.Status404NotFound => "Recurso não encontrado.",
        StatusCodes.Status405MethodNotAllowed => "Método HTTP não permitido para este endereço.",
        StatusCodes.Status413PayloadTooLarge => "O arquivo ou corpo da requisição é grande demais.",
        StatusCodes.Status415UnsupportedMediaType => "Tipo de conteúdo não suportado.",
        _ => "Não foi possível processar a requisição.",
    };
    await response.WriteAsJsonAsync(ApiResponse.Falha(mensagem));
});
app.UseMiddleware<SecurityHeadersMiddleware>();

if (app.Environment.IsDevelopment())
{
    // Aplica as migrations automaticamente em desenvolvimento.
    await using (var scope = app.Services.CreateAsyncScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
    }
}

// Swagger habilitado em Development (ou via configuração "Swagger:Enabled": true).
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled"))
{
    app.MapOpenApi().AllowAnonymous();
    app.UseSwaggerUI(o =>
    {
        o.SwaggerEndpoint("/openapi/v1.json", "MyCar Manutenção API v1");
        o.DocumentTitle = "MyCar Manutenção API";
        o.EnablePersistAuthorization();
    });
}
else
{
    app.UseHsts();
}

// Em Development não redireciona para HTTPS: celulares e outros PCs da rede acessam por
// http://192.168.3.10:5274 (o certificado de desenvolvimento não é aceito por eles).
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseCors(ServiceCollectionExtensions.CorsPolicy);
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous().DisableRateLimiting();

app.Run();

public partial class Program;
