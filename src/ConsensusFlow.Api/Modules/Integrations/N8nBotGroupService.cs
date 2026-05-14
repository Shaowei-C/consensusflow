using System.Net.Http.Json;
using System.Text.Json;

namespace ConsensusFlow.Api.Modules.Integrations;

public sealed class N8nBotGroupService(IHttpClientFactory httpClientFactory, IConfiguration configuration, ILogger<N8nBotGroupService> logger) : IBotGroupService
{
    public async Task<string> CreateGroupAsync(string caseNumber, string groupName, IEnumerable<string> participantEmails, CancellationToken cancellationToken = default)
    {
        var client = httpClientFactory.CreateClient("n8n-webhook");
        var baseUrl = configuration["ConsensusFlow:N8N:WebhookBaseUrl"]?.TrimEnd('/') ?? "http://n8n.fitipower.inc:5678/webhook";
        var url = $"{baseUrl}/ZoomCreateChatChannel";

        // Extract AD account from emails (before @)
        var members = participantEmails.Select(e => e.Split('@')[0]).ToArray();
        var defaultOwner = configuration["ConsensusFlow:Zoom:DefaultOwner"] ?? "system";

        var payload = new
        {
            ChannelName = groupName,
            Owner = defaultOwner,
            Members = members,
            PostingPermissions = 2
        };

        try
        {
            var response = await client.PostAsJsonAsync(url, payload, cancellationToken);
            response.EnsureSuccessStatusCode();

            var responseData = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);
            var channelId = responseData.GetProperty("channelId").GetString();

            logger.LogInformation("Successfully created Zoom channel {ChannelId} via n8n", channelId);
            return channelId ?? string.Empty;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to create Zoom channel via n8n for case {CaseNumber}", caseNumber);
            return string.Empty;
        }
    }

    public async Task SendMessageAsync(string externalGroupId, string message, IEnumerable<string> participantEmails, CancellationToken cancellationToken = default)
    {
        var client = httpClientFactory.CreateClient("n8n-webhook");
        var baseUrl = configuration["ConsensusFlow:N8N:WebhookBaseUrl"]?.TrimEnd('/') ?? "http://n8n.fitipower.inc:5678/webhook";
        var url = $"{baseUrl}/ZoomSendDataToChannel";
        
        var atMembers = participantEmails.Select(e => e.Split('@')[0]).ToArray();

        var payload = new
        {
            channelId = externalGroupId,
            message = new
            {
                text = message,
                atMembers = atMembers
            }
        };

        try
        {
            var response = await client.PostAsJsonAsync(url, payload, cancellationToken);
            response.EnsureSuccessStatusCode();
            logger.LogInformation("Successfully sent message to channel {ChannelId}", externalGroupId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send invite notification message to channel {ChannelId}", externalGroupId);
        }
    }

    public async Task<string> GetChannelLogAsync(string channelId, CancellationToken cancellationToken = default)
    {
        var client = httpClientFactory.CreateClient("n8n-webhook");
        var baseUrl = configuration["ConsensusFlow:N8N:WebhookBaseUrl"]?.TrimEnd('/') ?? "http://n8n.fitipower.inc:5678/webhook";
        var url = $"{baseUrl}/channelLog?channelId={channelId}";

        try
        {
            var response = await client.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to get channel log for channel {ChannelId}", channelId);
            return string.Empty;
        }
    }

    public async Task InviteToChannelAsync(string channelId, IEnumerable<string> participantEmails, CancellationToken cancellationToken = default)
    {
        var client = httpClientFactory.CreateClient("n8n-webhook");
        var baseUrl = configuration["ConsensusFlow:N8N:WebhookBaseUrl"]?.TrimEnd('/') ?? "http://n8n.fitipower.inc:5678/webhook";
        var url = $"{baseUrl}/zoom/invite";

        var members = participantEmails.Select(e => e.Split('@')[0]).ToArray();

        var payload = new
        {
            channelId = channelId,
            members = members
        };

        try
        {
            var response = await client.PostAsJsonAsync(url, payload, cancellationToken);
            response.EnsureSuccessStatusCode();
            logger.LogInformation("Successfully invited {Count} members to channel {ChannelId}", members.Length, channelId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to invite members to channel {ChannelId}", channelId);
        }
    }

    public async Task<string> GetChannelMembersAsync(string channelId, CancellationToken cancellationToken = default)
    {
        var client = httpClientFactory.CreateClient("n8n-webhook");
        var baseUrl = configuration["ConsensusFlow:N8N:WebhookBaseUrl"]?.TrimEnd('/') ?? "http://n8n.fitipower.inc:5678/webhook";
        var url = $"{baseUrl}/zoom/getMembers?channelId={channelId}";

        try
        {
            var response = await client.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to get members for channel {ChannelId}", channelId);
            return string.Empty;
        }
    }
}
