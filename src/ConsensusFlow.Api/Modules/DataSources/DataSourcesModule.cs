using ConsensusFlow.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using System.Text.Json;
using System.IO;

namespace ConsensusFlow.Api.Modules.DataSources;

public sealed record DataSourceContract(string Id, string Name, string Description, string Type, string SourceConfigJson, string OutputSchemaJson, string ParamsJson, string? DependsOn, int CacheTtlSec, bool IsActive, DateTime CreatedAt, string CreatedBy);
public sealed record CreateDataSourceRequest(string Id, string Name, string Description, string Type, string SourceConfigJson, string OutputSchemaJson, string ParamsJson, string? DependsOn, int CacheTtlSec);
public sealed record UpdateDataSourceRequest(string Name, string Description, string Type, string SourceConfigJson, string OutputSchemaJson, string ParamsJson, string? DependsOn, int CacheTtlSec, bool IsActive);
public sealed record DataSourceOption(string Value, string Label);

public sealed class N8nMcpClient(IHttpClientFactory httpClientFactory, ILogger<N8nMcpClient> logger, IConfiguration configuration)
{
    private string GetMcpUrl()
    {
        var baseUrl = configuration["ConsensusFlow:N8N:BaseUrl"]?.TrimEnd('/');
        var path = configuration["ConsensusFlow:N8N:McpPath"]?.TrimStart('/');
        return $"{baseUrl}/mcp/{path}";
    }

    private string? GetApiKey() => configuration["ConsensusFlow:N8N:ApiKey"];

    public async Task<List<object>> ExecuteToolAsync(string toolName, object? toolArguments, CancellationToken cancellationToken)
    {
        // === KEY FIX ===
        // SSE is a long-lived persistent connection. We CANNOT use the shared HttpClient
        // with a 100s timeout for this. We create a dedicated HttpClient with InfiniteTimeSpan
        // just for reading the SSE stream, while using the regular client for short POST calls.
        var sseHandler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (_, _, _, _) => true
        };
        using var sseClient = new HttpClient(sseHandler)
        {
            Timeout = Timeout.InfiniteTimeSpan
        };

        // Regular short-lived client for POST calls (30s timeout is fine)
        var postClient = httpClientFactory.CreateClient("mcp");
        
        // Add standard headers to mimic a browser/standard client
        postClient.DefaultRequestHeaders.UserAgent.ParseAdd("ConsensusFlow/1.0");
        postClient.DefaultRequestHeaders.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));

        var mcpUrl = GetMcpUrl();
        var apiKey = GetApiKey();

        var sseRequest = new HttpRequestMessage(HttpMethod.Get, mcpUrl);
        sseRequest.Headers.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("text/event-stream"));
        sseRequest.Headers.UserAgent.ParseAdd("ConsensusFlow/1.0");
        if (!string.IsNullOrEmpty(apiKey))
        {
            sseRequest.Headers.Add("X-N8N-API-KEY", apiKey);
        }

        // Add standard headers to postClient
        postClient.DefaultRequestHeaders.UserAgent.ParseAdd("ConsensusFlow/1.0");
        postClient.DefaultRequestHeaders.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));
        if (!string.IsNullOrEmpty(apiKey))
        {
            postClient.DefaultRequestHeaders.Add("X-N8N-API-KEY", apiKey);
        }

        logger.LogInformation("Connecting to MCP SSE endpoint: {Url}", mcpUrl);
        
        HttpResponseMessage response;
        try 
        {
            response = await sseClient.SendAsync(sseRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            logger.LogInformation("SSE Connection Response: {StatusCode}", response.StatusCode);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to connect to SSE endpoint {Url}", mcpUrl);
            throw;
        }

        var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream);

        string? postEndpoint = null;

        // 1. Read until we get the endpoint event (10s guard)
        logger.LogInformation("Waiting for 'endpoint' event from SSE stream...");
        using var endpointCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        endpointCts.CancelAfter(TimeSpan.FromSeconds(10));
        while (!reader.EndOfStream)
        {
            var line = await reader.ReadLineAsync(endpointCts.Token);
            if (!string.IsNullOrWhiteSpace(line)) logger.LogDebug("SSE line: {Line}", line);
            
            if (line != null && line.StartsWith("event: endpoint"))
            {
                var dataLine = await reader.ReadLineAsync(endpointCts.Token);
                postEndpoint = dataLine?.Substring(6).Trim();
                break;
            }
        }

        if (string.IsNullOrEmpty(postEndpoint))
        {
            logger.LogError("Did not receive 'endpoint' event from MCP SSE within 10 seconds.");
            throw new InvalidOperationException("Failed to receive endpoint from MCP SSE stream.");
        }

        if (!postEndpoint.StartsWith("http"))
        {
            var uri = new Uri(mcpUrl);
            postEndpoint = $"{uri.Scheme}://{uri.Authority}{postEndpoint}";
        }

        logger.LogInformation("MCP POST Endpoint acquired: {Endpoint}", postEndpoint);

        // 2. Perform MCP Initialize Handshake
        var initReqId = Guid.NewGuid().ToString();
        var initRequest = new
        {
            jsonrpc = "2.0",
            id = initReqId,
            method = "initialize",
            @params = new
            {
                protocolVersion = "2024-11-05",
                capabilities = new { },
                clientInfo = new { name = "ConsensusFlow", version = "1.0.0" }
            }
        };

        logger.LogInformation("Sending MCP 'initialize' request to {Endpoint} (id={Id})", postEndpoint, initReqId);
        var initResponse = await postClient.PostAsJsonAsync(postEndpoint, initRequest, cancellationToken);
        logger.LogInformation("MCP 'initialize' POST status: {StatusCode}", initResponse.StatusCode);
        
        if (!initResponse.IsSuccessStatusCode)
        {
            var errContent = await initResponse.Content.ReadAsStringAsync(cancellationToken);
            logger.LogError("MCP 'initialize' failed: {Content}", errContent);
            initResponse.EnsureSuccessStatusCode();
        }

        // Wait for initialize response on SSE (15s guard)
        logger.LogInformation("Waiting for 'initialize' confirmation on SSE stream...");
        using var initCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        initCts.CancelAfter(TimeSpan.FromSeconds(15));
        while (!reader.EndOfStream)
        {
            var line = await reader.ReadLineAsync(initCts.Token);
            if (line != null && line.StartsWith("event: message"))
            {
                var dataLine = await reader.ReadLineAsync(initCts.Token);
                var dataJson = dataLine?.Substring(6).Trim();
                if (dataJson != null && dataJson.Contains($"\"{initReqId}\""))
                {
                    logger.LogInformation("MCP Handshake Initialize confirmed via SSE.");
                    break;
                }
            }
        }

        // Send initialized notification
        logger.LogInformation("Sending MCP 'notifications/initialized'...");
        await postClient.PostAsJsonAsync(postEndpoint, new { jsonrpc = "2.0", method = "notifications/initialized" }, cancellationToken);

        // 3. Send JSON-RPC tool call
        // 4. Send JSON-RPC tool call (Normalize arguments for n8n schema)
        var normalizedArgs = toolArguments switch
        {
            string s => new { query = s, sql = "", limit = 10 },
            JsonElement e when e.ValueKind != JsonValueKind.Object => new { query = e.ToString(), sql = "", limit = 10 },
            _ => toolArguments ?? (object)new { sql = "", limit = 10, query = "" }
        };

        var reqId = Guid.NewGuid().ToString();
        var rpcRequest = new
        {
            jsonrpc = "2.0",
            id = reqId,
            method = "tools/call",
            @params = new { name = toolName, arguments = normalizedArgs }
        };

        logger.LogInformation("Calling MCP tool: {ToolName} (reqId={ReqId})", toolName, reqId);
        var postResponse = await postClient.PostAsJsonAsync(postEndpoint, rpcRequest, cancellationToken);
        logger.LogInformation("MCP tool call POST status: {StatusCode}", postResponse.StatusCode);

        if (!postResponse.IsSuccessStatusCode)
        {
            var errContent = await postResponse.Content.ReadAsStringAsync(cancellationToken);
            logger.LogError("MCP tool call failed: {Content}", errContent);
            postResponse.EnsureSuccessStatusCode();
        }

        // 4. Listen on the SSE stream for the result (60s guard for SQL query execution)
        logger.LogInformation("Waiting for tool result on SSE stream...");
        using var resultCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        resultCts.CancelAfter(TimeSpan.FromSeconds(60));
        while (!reader.EndOfStream)
        {
            var line = await reader.ReadLineAsync(resultCts.Token);
            if (line != null && line.StartsWith("event: message"))
            {
                var dataLine = await reader.ReadLineAsync(resultCts.Token);
                var dataJson = dataLine?.Substring(6).Trim();

                if (dataJson != null && dataJson.Contains($"\"{reqId}\""))
                {
                    logger.LogInformation("Received MCP Response for {ToolName}. Raw JSON: {Json}", toolName, dataJson);
                    using var doc = JsonDocument.Parse(dataJson);
                    
                    if (doc.RootElement.TryGetProperty("error", out var errorElement))
                    {
                        logger.LogError("MCP JSON-RPC Error: {Error}", errorElement.ToString());
                        throw new InvalidOperationException($"MCP JSON-RPC Error: {errorElement}");
                    }

                    if (!doc.RootElement.TryGetProperty("result", out var resultElement))
                    {
                        logger.LogError("MCP Response missing 'result' property. Full JSON: {Json}", dataJson);
                        throw new InvalidOperationException("MCP Response missing 'result' property.");
                    }

                    if (resultElement.TryGetProperty("isError", out var isError) && isError.GetBoolean())
                    {
                        string? errorMsg = null;
                        if (resultElement.TryGetProperty("error", out var errorObj))
                        {
                            errorMsg = errorObj.ToString();
                        }
                        else if (resultElement.TryGetProperty("content", out var errContentArray) && errContentArray.GetArrayLength() > 0)
                        {
                            errorMsg = errContentArray[0].TryGetProperty("text", out var textEl) ? textEl.GetString() : "Unknown error in content";
                        }
                        
                        errorMsg ??= "Unknown error";
                        logger.LogError("MCP Tool Execution Failed (in result): {Error}", errorMsg);
                        throw new InvalidOperationException($"MCP Tool Execution Failed: {errorMsg}");
                    }

                    if (!resultElement.TryGetProperty("content", out var contentArray))
                    {
                        logger.LogWarning("MCP result missing 'content' property. Full Result: {Json}", resultElement.ToString());
                        return new List<object>();
                    }

                    if (contentArray.GetArrayLength() == 0) return new List<object>();

                    var contentText = contentArray[0].GetProperty("text").GetString();
                    if (string.IsNullOrWhiteSpace(contentText)) return new List<object>();

                    logger.LogInformation("MCP raw result ({Len} chars): {Preview}",
                        contentText.Length, contentText[..Math.Min(200, contentText.Length)]);

                    try
                    {
                        if (contentText.Trim().StartsWith("[") || contentText.Trim().StartsWith("{"))
                            return JsonSerializer.Deserialize<List<object>>(contentText,
                                new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                                ?? new List<object>();

                        return new List<object> { new { result = contentText } };
                    }
                    catch (Exception ex)
                    {
                        logger.LogWarning("Failed to deserialize MCP result as List<object>. Returning raw string. Error: {Msg}", ex.Message);
                        return new List<object> { new { result = contentText } };
                    }
                }
            }
        }

        logger.LogWarning("MCP tool call timed out waiting for result on SSE.");
        return new List<object>();
    }
}

public static class DataSourcesModule
{
    public static IEndpointRouteBuilder MapDataSourceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/datasources").WithTags("DataSources");

        group.MapGet("/", async (ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            var items = await db.DataSourceRegistries
                .OrderBy(x => x.Id)
                .ToListAsync(cancellationToken);

            return Results.Ok(items.Select(MapContract));
        });

        group.MapGet("/{id}", async (string id, ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            var item = await db.DataSourceRegistries.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            return item is null ? Results.NotFound() : Results.Ok(MapContract(item));
        });

        group.MapPost("/", async (CreateDataSourceRequest request, ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            if (await db.DataSourceRegistries.AnyAsync(x => x.Id == request.Id, cancellationToken))
            {
                return Results.Conflict(new { message = $"DataSource ID '{request.Id}' already exists." });
            }

            var entity = new DataSourceRegistry
            {
                Id = request.Id.Trim(),
                Name = request.Name.Trim(),
                Description = request.Description?.Trim() ?? "",
                Type = request.Type.Trim(),
                SourceConfigJson = request.SourceConfigJson.Trim(),
                OutputSchemaJson = request.OutputSchemaJson.Trim(),
                ParamsJson = request.ParamsJson.Trim(),
                DependsOn = request.DependsOn?.Trim(),
                CacheTtlSec = request.CacheTtlSec,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "System" // To be replaced with actual user context later
            };

            db.DataSourceRegistries.Add(entity);
            await db.SaveChangesAsync(cancellationToken);

            return Results.Created($"/api/datasources/{entity.Id}", MapContract(entity));
        });

        group.MapPut("/{id}", async (string id, UpdateDataSourceRequest request, ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            var entity = await db.DataSourceRegistries.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (entity is null)
            {
                return Results.NotFound();
            }

            entity.Name = request.Name.Trim();
            entity.Description = request.Description?.Trim() ?? "";
            entity.Type = request.Type.Trim();
            entity.SourceConfigJson = request.SourceConfigJson.Trim();
            entity.OutputSchemaJson = request.OutputSchemaJson.Trim();
            entity.ParamsJson = request.ParamsJson.Trim();
            entity.DependsOn = request.DependsOn?.Trim();
            entity.CacheTtlSec = request.CacheTtlSec;
            entity.IsActive = request.IsActive;

            await db.SaveChangesAsync(cancellationToken);

            return Results.NoContent();
        });

        // The query endpoint which acts as a proxy for both local registry and external MCP
        group.MapGet("/{id}/query", async (string id, [FromQuery] string? paramsJson, ConsensusFlowDbContext db, N8nMcpClient mcpClient, ILogger<DataSourceRegistry> logger, CancellationToken cancellationToken) =>
        {
            // If the id is an MCP tool proxy request (e.g. mcp:get_part)
            if (id.StartsWith("mcp:", StringComparison.OrdinalIgnoreCase))
            {
                var toolName = id["mcp:".Length..];
                logger.LogInformation("Proxying request to MCP tool: {ToolName}", toolName);
                
                try
                {
                    object? toolArgs = null;
                    if (!string.IsNullOrEmpty(paramsJson))
                    {
                        try { toolArgs = JsonSerializer.Deserialize<Dictionary<string, object>>(paramsJson); }
                        catch { /* Fallback if not valid JSON dictionary */ }
                    }

                    var mcpResult = await mcpClient.ExecuteToolAsync(toolName, toolArgs, cancellationToken);
                    return Results.Ok(mcpResult);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Failed to execute MCP tool: {ToolName}", toolName);
                    // Return more descriptive error for debugging
                    return Results.Problem(
                        detail: ex.Message,
                        title: "MCP 連線或執行失敗",
                        statusCode: 502);
                }
            }

            // Otherwise, it's a local registry source (id might be prefixed with local: or just the plain ID)
            var registryId = id.StartsWith("local:", StringComparison.OrdinalIgnoreCase) ? id["local:".Length..] : id;
            var ds = await db.DataSourceRegistries.FirstOrDefaultAsync(x => x.Id == registryId, cancellationToken);
            
            if (ds is null) return Results.NotFound(new { message = $"DataSource '{registryId}' not found." });

            // TODO: Execute the actual SQL query, API call, or parse static list based on ds.Type and Params
            // Mocking the result for MVP
            logger.LogInformation("Executing local query for: {RegistryId} of type {Type}", ds.Id, ds.Type);
            
            return Results.Ok(new List<DataSourceOption>
            {
                new DataSourceOption("LOCAL_VAL_1", $"Local Option 1 from {ds.Name}"),
                new DataSourceOption("LOCAL_VAL_2", $"Local Option 2 from {ds.Name}")
            });
        });

        return app;
    }

    private static DataSourceContract MapContract(DataSourceRegistry x) =>
        new(x.Id, x.Name, x.Description, x.Type, x.SourceConfigJson, x.OutputSchemaJson, x.ParamsJson, x.DependsOn, x.CacheTtlSec, x.IsActive, x.CreatedAt, x.CreatedBy);
}
