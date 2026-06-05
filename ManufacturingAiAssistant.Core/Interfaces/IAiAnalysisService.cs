using ManufacturingAiAssistant.Core.Models;

namespace ManufacturingAiAssistant.Core.Interfaces
{
    public interface IAiAnalysisService
    {
        Task<AiAnalysisResult> AnalyzeAsync(AssistantRequest request);
    }
}
