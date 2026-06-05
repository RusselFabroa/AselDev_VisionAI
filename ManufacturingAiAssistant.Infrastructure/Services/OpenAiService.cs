using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ManufacturingAiAssistant.Core.Interfaces;
using ManufacturingAiAssistant.Core.Models;

namespace ManufacturingAiAssistant.Infrastructure.Services
{
    public class OpenAiService : IAiAnalysisService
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

        public OpenAiService(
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
            var apiKey = _encryptionService.Decrypt(settings.OpenAiApiKey);

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                _logger.Warning("OpenAI API key is not configured. Using local analysis fallback.");
                return RunLocalFallback(request, "OpenAI API key is not configured.");
            }

            try
            {
                return await CallOpenAiApiAsync(request, apiKey, settings.OpenAiModel);
            }
            catch (TaskCanceledException ex)
            {
                _logger.Error(ex, "OpenAI API call timed out. Falling back to local analysis.");
                return RunLocalFallback(request, "OpenAI API request timed out after 45 seconds.");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "OpenAI API call failed. Falling back to local analysis.");
                return RunLocalFallback(request, $"OpenAI API call failed: {ex.Message}");
            }
        }

        private async Task<AiAnalysisResult> CallOpenAiApiAsync(AssistantRequest request, string apiKey, string configuredModel)
        {
            var model = GetOpenAiModel(configuredModel);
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

            var httpRequest = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/chat/completions")
            {
                Content = new StringContent(JsonSerializer.Serialize(requestBody, JsonOptions), Encoding.UTF8, "application/json")
            };
            httpRequest.Headers.Add("Authorization", $"Bearer {apiKey}");

            _logger.Information("Sending request to OpenAI API. Model: {Model}, Mode: {Mode}, Text length: {Length}", model, request.Mode, request.ScreenText.Length);
            var response = await _httpClient.SendAsync(httpRequest);
            response.EnsureSuccessStatusCode();

            var apiResponse = await response.Content.ReadFromJsonAsync<OpenAiResponse>(JsonOptions);
            var content = apiResponse?.Choices?[0]?.Message?.Content ?? string.Empty;

            return AiResponseParser.Parse(content);
        }

        private static string GetOpenAiModel(string configuredModel)
        {
            return string.IsNullOrWhiteSpace(configuredModel)
                ? "gpt-4o-mini"
                : configuredModel.Trim();
        }

        private static AiAnalysisResult RunLocalFallback(AssistantRequest request, string reason)
        {
            var text = request.ScreenText;
            var lower = text.ToLowerInvariant();
            var severity = "Info";
            if (lower.Contains("error") || lower.Contains("failure") || lower.Contains("critical"))
                severity = "Critical";
            else if (lower.Contains("warning") || lower.Contains("alert") || lower.Contains("delay"))
                severity = "Warning";

            var preview = text.Length > 200 ? text[..200] + "..." : text;
            var summary = $"AI provider unavailable. {reason}";
            var recommendation = severity switch
            {
                "Critical" => request.Mode == Core.Enums.AssistantMode.Debugging ? "Local fallback detected critical keywords. Check the visible error details and inspect the failing step first." : "Local fallback detected critical keywords. Verify the affected item and escalate if needed.",
                "Warning" => "Local fallback detected warning keywords. Review the warning details and validate the current values.",
                _ => $"Configure the OpenAI API key or switch provider in Settings. OCR preview: {preview}"
            };

            return new AiAnalysisResult { Summary = summary, Severity = severity, Recommendation = recommendation };
        }

        private class OpenAiResponse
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
