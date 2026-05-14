using System.Text.Json;
using System.Text.Json.Serialization;

namespace ConsensusFlow.Api.Modules.Templates;

// ─── DTO ─────────────────────────────────────────────────────────

public sealed record AiChatMessage(
    [property: JsonPropertyName("role")] string Role,
    [property: JsonPropertyName("content")] string Content);

public sealed record TemplateDraftRequest(
    [property: JsonPropertyName("messages")] IReadOnlyList<AiChatMessage> Messages);

public sealed record TemplateDraftFieldData(
    [property: JsonPropertyName("key")] string Key,
    [property: JsonPropertyName("label")] string Label,
    [property: JsonPropertyName("fieldType")] int FieldType,
    [property: JsonPropertyName("isRequired")] bool IsRequired,
    [property: JsonPropertyName("sortOrder")] int SortOrder);

public sealed record TemplateDraftTopicData(
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("description")] string Description,
    [property: JsonPropertyName("ownerDepartmentHint")] string OwnerDepartmentHint,
    [property: JsonPropertyName("isRequired")] bool IsRequired,
    [property: JsonPropertyName("sortOrder")] int SortOrder,
    [property: JsonPropertyName("aiInstructions")] string? AiInstructions = null,
    [property: JsonPropertyName("triggersJson")] string? TriggersJson = null);

public sealed record TemplateDraftData(
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("description")] string Description,
    [property: JsonPropertyName("defaultOutputTarget")] string DefaultOutputTarget,
    [property: JsonPropertyName("fields")] IReadOnlyList<TemplateDraftFieldData> Fields,
    [property: JsonPropertyName("topics")] IReadOnlyList<TemplateDraftTopicData> Topics);

public sealed record TemplateDraftResponse(
    [property: JsonPropertyName("reply")] string Reply,
    [property: JsonPropertyName("draft")] TemplateDraftData? Draft);

// ─── 介面 ─────────────────────────────────────────────────────────

public interface ITemplateAiService
{
    Task<TemplateDraftResponse> GenerateDraftAsync(IReadOnlyList<AiChatMessage> messages, CancellationToken cancellationToken = default);
}

// ─── Mock 實作 ─────────────────────────────────────────────────────

public sealed class MockTemplateAiService(ILogger<MockTemplateAiService> logger) : ITemplateAiService
{
    public Task<TemplateDraftResponse> GenerateDraftAsync(IReadOnlyList<AiChatMessage> messages, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("[MockTemplateAI] GenerateDraft, {MessageCount} messages", messages.Count);

        var lastUserMsg = messages.LastOrDefault(m => m.Role == "user")?.Content ?? "";
        var isFirstTurn = messages.Count(m => m.Role == "user") <= 1;

        if (isFirstTurn && lastUserMsg.Length < 10)
        {
            return Task.FromResult(new TemplateDraftResponse(
                "請描述這個流程的主要業務目的，以及需要哪些部門參與討論？",
                null));
        }

        var draft = new TemplateDraftData(
            Code: "SAMPLE",
            Name: "範例範本（Mock）",
            Description: $"根據「{lastUserMsg.Substring(0, Math.Min(20, lastUserMsg.Length))}」自動生成的範例範本",
            DefaultOutputTarget: "ERP — 採購申請模組",
            Fields:
            [
                new("partNumber", "料號", 0, true, 1),
                new("department", "申請部門", 0, true, 2),
                new("background", "背景說明", 1, true, 3),
                new("dueDate", "截止日期", 2, true, 4)
            ],
            Topics:
            [
                new("TECH", "技術可行性", "評估技術面可行性", "研發部", true, 1),
                new("COST", "成本影響", "評估成本影響", "財務部", true, 2),
                new("QUALITY", "品質確認", "確認品質標準", "品管部", false, 3)
            ]);

        return Task.FromResult(new TemplateDraftResponse(
            $"已根據您的描述生成草稿（Mock 模式）。包含 {draft.Fields.Count} 個基本欄位和 {draft.Topics.Count} 個討論議題，請確認後套用。",
            draft));
    }
}

// ─── HTTP 實作（OpenAI Chat Completions）──────────────────────────

public sealed class HttpTemplateAiService(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    ILogger<HttpTemplateAiService> logger) : ITemplateAiService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    // OpenAI 回應最小子集
    private sealed record ChatChoice([property: JsonPropertyName("message")] ChatMsg Message);
    private sealed record ChatMsg([property: JsonPropertyName("content")] string Content);
    private sealed record ChatResponse([property: JsonPropertyName("choices")] List<ChatChoice> Choices);

    private const string SystemPrompt = """
        你是 ConsensusFlow 的表單範本設計助理，協助用戶設計跨部門討論流程的表單範本。

        工作方式：
        1. 若用戶描述不夠清楚，提出 1-2 個具體問題再生成
        2. 資訊足夠時，用繁體中文說明設計思路，並在回應末尾附上 JSON 草稿
        3. JSON 草稿必須用 ```json 和 ``` 包住

        JSON 格式（嚴格遵守）：
        ```json
        {
          "code": "大寫英文縮寫，例如 COF",
          "name": "範本名稱",
          "description": "範本描述",
          "defaultOutputTarget": "寫回目標系統，如 ERP — 採購申請模組",
          "fields": [
            {"key": "camelCase鍵名", "label": "顯示名稱", "fieldType": 0, "isRequired": true, "sortOrder": 1}
          ],
          "topics": [
            {
              "code": "大寫_蛇底線", 
              "name": "議題名稱", 
              "description": "討論重點", 
              "ownerDepartmentHint": "負責部門", 
              "isRequired": true, 
              "sortOrder": 1,
              "aiInstructions": "給 AI 的監控與追催指令 (Prompt)",
              "triggersJson": "事件觸發定義 (JSON 格式，選填)"
            }
          ]
        }
        ```

        fieldType 值：0=文字, 1=多行文字, 2=日期, 3=下拉選單
        """;

    public async Task<TemplateDraftResponse> GenerateDraftAsync(IReadOnlyList<AiChatMessage> messages, CancellationToken cancellationToken = default)
    {
        // 優先讀取環境變數 OPENAI_API_KEY，其次讀 config
        var apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY")
            ?? configuration["ConsensusFlow:AI:ApiKey"]
            ?? string.Empty;

        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("未設定 OPENAI_API_KEY 環境變數，或 ConsensusFlow:AI:ApiKey config。");

        var baseUrl = (Environment.GetEnvironmentVariable("OPENAI_BASE_URL")
            ?? configuration["ConsensusFlow:AI:BaseUrl"]
            ?? "https://api.openai.com").TrimEnd('/');

        var model = configuration["ConsensusFlow:AI:Model"] ?? "gpt-4o-mini";

        var requestBody = new
        {
            model,
            messages = new object[] { new { role = "system", content = SystemPrompt } }
                .Concat(messages.Select(m => new { role = m.Role, content = m.Content } as object))
                .ToArray(),
            temperature = 0.7
        };

        var client = httpClientFactory.CreateClient("ai");
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);

        var content = new StringContent(
            JsonSerializer.Serialize(requestBody),
            System.Text.Encoding.UTF8,
            "application/json");

        var response = await client.PostAsync($"{baseUrl}/v1/chat/completions", content, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException($"LLM API 錯誤 HTTP {(int)response.StatusCode}：{body}");
        }

        var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
        var chatResponse = JsonSerializer.Deserialize<ChatResponse>(responseJson, JsonOpts);
        var replyText = chatResponse?.Choices?.FirstOrDefault()?.Message?.Content?.Trim()
            ?? throw new InvalidOperationException("LLM 回應為空");

        logger.LogInformation("[HttpTemplateAI] 回應長度 {Length} chars", replyText.Length);

        // 嘗試從回應中解析 ```json ... ``` 區塊
        var draft = TryParseDraft(replyText);

        return new TemplateDraftResponse(replyText, draft);
    }

    private static TemplateDraftData? TryParseDraft(string text)
    {
        var start = text.IndexOf("```json", StringComparison.OrdinalIgnoreCase);
        if (start < 0) return null;

        start += 7; // 跳過 ```json
        var end = text.IndexOf("```", start, StringComparison.Ordinal);
        if (end < 0) return null;

        var json = text[start..end].Trim();
        try
        {
            return JsonSerializer.Deserialize<TemplateDraftData>(json, JsonOpts);
        }
        catch
        {
            return null;
        }
    }
}
