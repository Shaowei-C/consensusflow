using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
});

var app = builder.Build();

app.MapGet("/", () => Results.Ok(new { service = "ConsensusFlow MockWriteBackApi", status = "running" }));

// POST /api/mock-writeback/records
// 接收 ConsensusFlow Api 的回寫請求，記錄 log 並回傳 202 Accepted
app.MapPost("/api/mock-writeback/records", (
    [FromBody] WriteBackRequest request,
    ILogger<Program> logger) =>
{
    var correlationId = Guid.NewGuid().ToString("N")[..12];

    logger.LogInformation(
        "[MockWriteBackApi] 收到回寫請求 correlationId={CorrelationId} caseNumber={CaseNumber} targetSystem={TargetSystem} sentAt={SentAtUtc}",
        correlationId,
        request.CaseNumber,
        request.TargetSystem,
        request.SentAtUtc);

    return Results.Accepted($"/api/mock-writeback/records/{correlationId}", new
    {
        correlationId,
        status = "accepted",
        caseNumber = request.CaseNumber,
        receivedAtUtc = DateTimeOffset.UtcNow
    });
});

app.Run();

// 接收的請求 schema
public sealed record WriteBackRequest(
    string CaseNumber,
    string TargetSystem,
    string Payload,
    DateTimeOffset SentAtUtc);
