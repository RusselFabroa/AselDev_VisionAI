using ManufacturingAiAssistant.Core.Models;

namespace ManufacturingAiAssistant.Core.Interfaces
{
    public interface IOverlayService
    {
        void ShowAnalysis(AiAnalysisResult result);
        void HideOverlay();
    }
}
