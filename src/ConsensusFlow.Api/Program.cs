using System.Text.Json.Serialization;
using ConsensusFlow.Api.Infrastructure.Persistence;
using ConsensusFlow.Api.Modules.AI;
using ConsensusFlow.Api.Modules.Audit;
using ConsensusFlow.Api.Modules.Cases;
using ConsensusFlow.Api.Modules.Closure;
using ConsensusFlow.Api.Modules.DataSources;
using ConsensusFlow.Api.Modules.Integrations;
using ConsensusFlow.Api.Modules.Templates;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
});

builder.Services.AddProblemDetails();
builder.Services.AddRouting(options => options.LowercaseUrls = true);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpClient("mcp").ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
{
    ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true
});
builder.Services.AddTransient<N8nMcpClient>();
builder.Services.AddConsensusFlowPersistence(builder.Configuration, builder.Environment);
builder.Services.AddTemplatesModule(builder.Configuration);
builder.Services.AddCasesModule();
builder.Services.AddAiModule(builder.Configuration);
builder.Services.AddClosureModule();
builder.Services.AddAuditModule();
builder.Services.AddIntegrationsModule(builder.Configuration);
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

app.UseExceptionHandler(exceptionApp =>
{
    exceptionApp.Run(async context =>
    {
        var feature = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>();
        var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Unhandled");
        if (feature?.Error is not null)
        {
            logger.LogError(feature.Error, "Unhandled request failure.");
        }

        context.Response.StatusCode = feature?.Error is InvalidOperationException
            ? StatusCodes.Status400BadRequest
            : StatusCodes.Status500InternalServerError;

        await Results.Problem(
            title: feature?.Error is InvalidOperationException ? "Business rule violation" : "Unhandled error",
            detail: feature?.Error?.Message)
            .ExecuteAsync(context);
    });
});

app.UseCors();

await app.InitializeDatabaseAsync();

app.MapGet("/", () => Results.Redirect("/api/health"));
app.MapGet("/api/health", async (ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
{
    return Results.Ok(new
    {
        name = "ConsensusFlow MVP",
        utcNow = DateTimeOffset.UtcNow,
        templates = await db.FormTemplates.CountAsync(cancellationToken),
        cases = await db.Cases.CountAsync(cancellationToken)
    });
});

app.MapTemplateEndpoints();
app.MapCaseEndpoints();
app.MapAiEndpoints();
app.MapClosureEndpoints();
app.MapIntegrationEndpoints();
app.MapAuditEndpoints();
app.MapDataSourceEndpoints();

app.Run();

public partial class Program;
