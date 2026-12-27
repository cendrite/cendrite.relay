using Microsoft.AspNetCore.Http.Connections;
using System.Reflection;
using ChatServer.API.Extensions;
using ChatServer.API.Hubs;
using ChatServer.Application.Extensions;
using ChatServer.Infrastructure.Extensions;
using ChatServer.Infrastructure.Persistence.Context;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Scalar.AspNetCore;

#pragma warning disable ASP0027 // Unnecessary public Program class declaration
AppContext.SetSwitch("Switch.Microsoft.IdentityModel.UpdateConfigAsBlocking", true);

var builder = WebApplication.CreateBuilder(args);

var env = builder.Environment;

var configuration = builder.Configuration;
configuration.AddJsonFile("appsettings.json", false, true)
    .AddEnvironmentVariables();

if (env.IsDevelopment())
{

    configuration.AddJsonFile($"appsettings.{Environments.Development}.json", true, true);
    configuration.AddUserSecrets(Assembly.GetExecutingAssembly(), true);
}

builder.AddLogging();
builder.Services.AddObservability(configuration);

builder.Services.AddApplication(Assembly.Load("ChatServer.Application"));

builder.Services.AddInfrastructure(configuration, Assembly.Load("ChatServer.Infrastructure"));

builder.Services.AddAuthentication(configuration);

builder.Services.ConfigureSignalR();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowElectron", policy =>
    {
        var allowedOrigins = configuration.GetSection("AllowedOrigins").Get<string[]>();
        policy.WithOrigins(allowedOrigins!)
            .AllowAnyMethod()
            .AllowCredentials()
            .AllowAnyHeader();
    });
});

builder.Services.AddEndpoints();

builder.Services.AddHealthChecks()
    .AddDbContextCheck<ChatServerDbContext>(tags: ["ready"]);

builder.Services.AddOpenApi();

var app = builder.Build();

app.RegisterMinimalEndpoints();

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") }).AllowAnonymous();

if (env.IsProduction())
{
    app.Services.ApplyPendingMigrations();
    app.Services.ClearStaleConnections();
}

app.UseCors("AllowElectron");


if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.WithTitle("Keystore.API V1")
            .WithTheme(ScalarTheme.Purple)
            .HideDarkModeToggle()
            .WithDefaultHttpClient(ScalarTarget.JavaScript, ScalarClient.Axios);
    });
}

app.UseAuthentication();
app.UseAuthorization();

app.MapHub<ChangeEventHub>("change-eventhub", options =>
{
    options.CloseOnAuthenticationExpiration = true;
    options.Transports = HttpTransportType.WebSockets;
});
app.MapHub<MessageHub>("message-hub", options =>
{
    options.CloseOnAuthenticationExpiration = true;
    options.Transports = HttpTransportType.WebSockets;
});

var logger = app.Services.GetRequiredService<ILogger<Program>>();

try
{
    logger.LogInformation("Starting ChatServer API");
    app.Run();
}
catch (Exception ex)
{
    logger.LogCritical(ex, "Application terminated unexpectedly");
}

public partial class Program { }

