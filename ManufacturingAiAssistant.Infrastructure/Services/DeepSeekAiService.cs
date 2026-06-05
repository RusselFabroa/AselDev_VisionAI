using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ManufacturingAiAssistant.Core.Interfaces;
using ManufacturingAiAssistant.Core.Models;

namespace ManufacturingAiAssistant.Infrastructure.Services
{
    public class DeepSeekAiService : IAiAnalysisService
    {
        private readonly HttpClient _httpClient;
        private readonly ISettingsService _settingsService;
        private readonly IEncryptionService _encryptionService;
        private readonly Serilog.ILogger _logger;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
        };

        public DeepSeekAiService(
            HttpClient httpClient,
            ISettingsService settingsService,
            IEncryptionService encryptionService,
            Serilog.ILogger logger)
        {
            _httpClient = httpClient;
            _httpClient.Timeout = TimeSpan.FromSeconds(45);
            _settingsService = settingsService;
            _encryptionService = encryptionService;
            _logger = logger;
        }

        public async Task<AiAnalysisResult> AnalyzeAsync(AssistantRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.ScreenText))
            {
                return new AiAnalysisResult
                {
                    Summary = "No text detected in the captured screen.",
                    Severity = "Info",
                    Recommendation = "Capture a screen with visible text content to receive AI analysis."
                };
            }

            var settings = await _settingsService.GetSettingsAsync();
            var apiKey = _encryptionService.Decrypt(settings.DeepSeekApiKey);

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                _logger.Warning("DeepSeek API key is not configured. Using local analysis fallback.");
                return RunLocalFallback(request, "DeepSeek API key is not configured.");
            }

            try
            {
                return await CallDeepSeekApiAsync(request, apiKey, settings.DeepSeekModel);
            }
            catch (TaskCanceledException ex)
            {
                _logger.Error(ex, "DeepSeek API call timed out. Falling back to local analysis.");
                return RunLocalFallback(request, "DeepSeek API request timed out after 45 seconds.");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "DeepSeek API call failed. Falling back to local analysis.");
                return RunLocalFallback(request, $"DeepSeek API call failed: {ex.Message}");
            }
        }

        private async Task<AiAnalysisResult> CallDeepSeekApiAsync(AssistantRequest request, string apiKey, string configuredModel)
        {
            var model = GetDeepSeekModel(configuredModel);
            var requestBody = new
            {
                model,
                messages = new[]
                {
                    new { role = "system", content = AssistantPromptBuilder.BuildSystemPrompt(request.Mode) },
                    new { role = "user", content = AssistantPromptBuilder.BuildUserPrompt(request) }
                },
                temperature = 0.3,
                max_tokens = 700
            };

            var httpRequest = new HttpRequestMessage(HttpMethod.Post, "https://api.deepseek.com/v1/chat/completions")
            {
                Content = new StringContent(JsonSerializer.Serialize(requestBody, JsonOptions), Encoding.UTF8, "application/json")
            };
            httpRequest.Headers.Add("Authorization", $"Bearer {apiKey}");

            _logger.Information("Sending request to DeepSeek API. Model: {Model}, Mode: {Mode}, Text length: {Length}", model, request.Mode, request.ScreenText.Length);
            var response = await _httpClient.SendAsync(httpRequest);
            response.EnsureSuccessStatusCode();

            var apiResponse = await response.Content.ReadFromJsonAsync<DeepSeekResponse>(JsonOptions);
            var content = apiResponse?.Choices?[0]?.Message?.Content ?? string.Empty;

            return AiResponseParser.Parse(content);
        }

        private static string GetDeepSeekModel(string configuredModel)
        {
            return string.IsNullOrWhiteSpace(configuredModel)
                ? "deepseek-v4-flash"
                : configuredModel.Trim();
        }

        private static AiAnalysisResult RunLocalFallback(AssistantRequest request, string reason)
        {
            var text = request.ScreenText;
            var lower = text.ToLowerInvariant();
            var severity = "Info";
            if (lower.Contains("critical") || lower.Contains("failure") || lower.Contains("stop") || lower.Contains("error"))
                severity = "Critical";
            else if (lower.Contains("warning") || lower.Contains("alert") || lower.Contains("issue") || lower.Contains("delay"))
                severity = "Warning";

            var preview = text.Length > 200 ? text[..200] + "..." : text;
            var summary = $"AI provider unavailable. {reason}";
            var recommendation = severity switch
            {
                "Critical" => request.Mode == Core.Enums.AssistantMode.Debugging ? "Local fallback detected critical keywords. Check the visible error details and inspect the failing step first." : "Local fallback detected critical keywords. Review the active window immediately and escalate if needed.",
                "Warning" => "Local fallback detected warning keywords. Inspect the highlighted section and verify the current values or message details.",
                _ => $"Configure the DeepSeek API key or switch provider in Settings. OCR preview: {preview}"
            };

            return new AiAnalysisResult { Summary = summary, Severity = severity, Recommendation = recommendation };
        }

        private class DeepSeekResponse
        {
            [JsonPropertyName("choices")]
            public List<Choice>? Choices { get; set; }

            public class Choice
            {
                [JsonPropertyName("message")]
                public Message? Message { get; set; }
            }

            public class Message
            {
                [JsonPropertyName("content")]
                public string? Content { get; set; }
            }
        }

    }
}
