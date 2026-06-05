using ManufacturingAiAssistant.Core.Interfaces;
using ManufacturingAiAssistant.Core.Models;

namespace ManufacturingAiAssistant.Infrastructure.Services
{
    public sealed class AiAnalysisRouterService : IAiAnalysisService
    {
        private readonly ISettingsService _settingsService;
        private readonly DeepSeekAiService _deepSeekAiService;
        private readonly OpenAiService _openAiService;

        public AiAnalysisRouterService(
            ISettingsService settingsService,
            DeepSeekAiService deepSeekAiService,
            OpenAiService openAiService)
        {
            _settingsService = settingsService;
            _deepSeekAiService = deepSeekAiService;
            _openAiService = openAiService;
        }

        public async Task<AiAnalysisResult> AnalyzeAsync(AssistantRequest request)
        {
            var settings = await _settingsService.GetSettingsAsync();
            return settings.AIProvider.Equals("OpenAI", StringComparison.OrdinalIgnoreCase)
                ? await _openAiService.AnalyzeAsync(request)
                : await _deepSeekAiService.AnalyzeAsync(request);
        }
    }
}
