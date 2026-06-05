using System.Text.Json;
using System.Text.Json.Serialization;
using ManufacturingAiAssistant.Core.Models;

namespace ManufacturingAiAssistant.Infrastructure.Services
{
    public static class AiResponseParser
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
        };

        public static AiAnalysisResult Parse(string content)
        {
            var json = ExtractJson(content);
            if (!string.IsNullOrWhiteSpace(json))
            {
                try
                {
                    var parsed = JsonSerializer.Deserialize<AiResponse>(json, JsonOptions);
                    return new AiAnalysisResult
                    {
                        Summary = Clean(parsed?.Summary, "Analysis complete."),
                        Severity = NormalizeSeverity(parsed?.Severity),
                        Recommendation = Clean(parsed?.Recommendation, "Review the AI analysis summary for details.")
                    };
                }
                catch
                {
                    // Fall through to plain text handling.
                }
            }

            var summary = content.Trim();
            return new AiAnalysisResult
            {
                Summary = summary.Length > 500 ? summary[..500] + "..." : summary,
                Severity = "Info",
                Recommendation = "Review the AI analysis summary for details."
            };
        }

        private static string? ExtractJson(string content)
        {
            var trimmed = content.Trim();
            if (trimmed.StartsWith("```", StringComparison.Ordinal))
            {
                var firstLineEnd = trimmed.IndexOf('\n');
                var fenceEnd = trimmed.LastIndexOf("```", StringComparison.Ordinal);
                if (firstLineEnd >= 0 && fenceEnd > firstLineEnd)
                {
                    trimmed = trimmed[(firstLineEnd + 1)..fenceEnd].Trim();
                }
            }

            if (trimmed.StartsWith('{') && trimmed.EndsWith('}'))
            {
                return trimmed;
            }

            return ExtractFirstJsonObject(trimmed);
        }

        private static string? ExtractFirstJsonObject(string text)
        {
            var start = text.IndexOf('{');
            if (start < 0)
            {
                return null;
            }

            var depth = 0;
            var inString = false;
            var escaped = false;

            for (var i = start; i < text.Length; i++)
            {
                var c = text[i];

                if (inString)
                {
                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (c == '\\')
                    {
                        escaped = true;
                    }
                    else if (c == '"')
                    {
                        inString = false;
                    }
                    continue;
                }

                if (c == '"')
                {
                    inString = true;
                    continue;
                }

                if (c == '{')
                {
                    depth++;
                }
                else if (c == '}')
                {
                    depth--;
                    if (depth == 0)
                    {
                        return text[start..(i + 1)];
                    }
                }
            }

            return null;
        }

        private static string Clean(string? value, string fallback)
        {
            return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        }

        private static string NormalizeSeverity(string? severity)
        {
            return severity?.Trim().ToLowerInvariant() switch
            {
                "critical" => "Critical",
                "warning" => "Warning",
                _ => "Info"
            };
        }

        private sealed class AiResponse
        {
            [JsonPropertyName("summary")]
            public string? Summary { get; set; }

            [JsonPropertyName("severity")]
            public string? Severity { get; set; }

            [JsonPropertyName("recommendation")]
            public string? Recommendation { get; set; }
        }
    }
}
