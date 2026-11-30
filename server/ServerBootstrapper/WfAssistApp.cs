using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.OpenApi;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Events;
using WfAssist.Executions;
using WfAssist.Shared;
using WfAssist.Shared.CQRS;
using WfAssist.Shared.Messaging;
using WfAssist.Workflows;

namespace WfAssistServerBootstrapper;

public static class WfAssistApp
{
    private const string CorsAllowAllPolicy = "AllowAllCorsPolicy";

    /// <summary>
    /// Registers WfAssist app as separate process.
    /// </summary>
    public static void RegisterWfAssistApp(this WebApplication hostApp, int httpPort = 7130)
    {
        var builder = WebApplication.CreateBuilder();
        builder.ConfigureWfAssistAppBuilder();

        var wfAssistApp = builder.Build();
        wfAssistApp.ConfigureWfAssistApp();

        // Careful - Debug mode in IDEs does not trigger these callbacks, but this host is still killed as child process
        // If this become a problem, wrap the wfAssist builder to IHostedService as Dashboard app in Aspire (DashboardServiceHost.cs) do it.
        hostApp.Lifetime.ApplicationStarted.Register(() =>
            {
                var url = $"http://localhost:{httpPort}";
                Log.Logger.Information("Starting WfAssist api server - {Url}/scalar.", url);
                Log.Logger.Information("Starting WfAssist app - {Url}/wfAssist.", url);
                wfAssistApp.RunAsync(url);
            }
        );

        hostApp.Lifetime.ApplicationStopping.Register(() =>
            {
                Log.Logger.Information("Stopping WfAssist api and client app.");
                wfAssistApp.StopAsync().GetAwaiter().GetResult();
            }
        );
    }

    internal static void ConfigureWfAssistAppBuilder(this WebApplicationBuilder builder)
    {
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
#if DEBUG
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore.Database.Command", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.AspNetCore.SignalR", LogEventLevel.Debug)
#endif
            .WriteTo.Console()
            .CreateLogger();

        builder.Services.AddSerilog();
        builder.Services.AddProblemDetails();
        builder.Services.Configure<JsonOptions>(options =>
        {
            options.SerializerOptions.AllowOutOfOrderMetadataProperties = true;
            options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
            options.SerializerOptions.PropertyNameCaseInsensitive = true;
            options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
            options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict; // do not allow Quoted numbers (JSON strings for number properties)
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
        });

        builder.Services.AddOpenApi(opt =>
        {
            opt.AddDocumentTransformer((document, _, _) =>
            {
                document.Info = new OpenApiInfo
                {
                    Title = "WFAssist API Reference",
                    Description = "API for WFAssist client."
                };
                return Task.CompletedTask;
            });
        });

        builder.Services.AddCors(options =>
        {
            options.AddPolicy(CorsAllowAllPolicy, policy => policy.AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin());
        });

        builder.Services.AddCqrs();
        builder.Services.AddMessaging();
        builder.Services.AddSqliteDbConnectionStringProvider();
        builder.Services.AddHttpClient();

        // Api modules
        builder.Services.AddExecutions();
        builder.Services.AddWorkflows();
    }

    internal static void ConfigureWfAssistApp(this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.MapScalarApiReference(options =>
            {
                options.DisableAgent();
                options.DisableMcp();
                options.DisableTelemetry();
                options.HideClientButton();
                options.WithDefaultHttpClient(ScalarTarget.JavaScript, ScalarClient.Fetch);
                options.EnabledClients = [ScalarClient.Curl, ScalarClient.Fetch];
                options.EnabledTargets = [ScalarTarget.Shell, ScalarTarget.JavaScript];

            });
        }

        app.UseExceptionHandler();
        app.UseStatusCodePages();

        app.UseCors(CorsAllowAllPolicy);

        app.UseMessaging();

        // JS client
        app.MapWfAssistAppClient();

        // Api modules
        app.MapExecutions();
        app.MapWorkflows();
    }

    private static void MapWfAssistAppClient(this WebApplication app)
    {
        var loggerFactory = app.Services.GetRequiredService<ILoggerFactory>();
        var logger = loggerFactory.CreateLogger($"{nameof(RegisterWfAssistApp)}-Client_and_UI_registration");

        var wfAssistClientDefaultRouteGroup = app
            .MapGroup(Constants.AppRoute)
            .WithTags(Constants.AppName)
            // TODO - remove when auth is supported
            .AllowAnonymous();

        wfAssistClientDefaultRouteGroup.MapWfAssistClientEndpoints(logger);
    }
}