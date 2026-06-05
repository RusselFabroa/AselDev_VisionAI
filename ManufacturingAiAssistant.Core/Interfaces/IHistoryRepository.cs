using ManufacturingAiAssistant.Core.Models;

namespace ManufacturingAiAssistant.Core.Interfaces
{
    public interface IHistoryRepository
    {
        Task AddEntryAsync(
            AiAnalysisResult result,
            OcrResult ocrResult,
            string provider,
            string captureMode,
            string assistantMode,
            string userInstruction,
            int contextPartCount,
            int width,
            int height);
        Task<List<HistoryEntry>> GetRecentEntriesAsync(int count = 20);
    }

    public class HistoryEntry
    {
        public int Id { get; set; }
        public string OcrText { get; set; } = string.Empty;
        public double OcrConfidence { get; set; }
        public string Summary { get; set; } = string.Empty;
        public string Recommendation { get; set; } = string.Empty;
        public string Severity { get; set; } = string.Empty;
        public string AiProvider { get; set; } = string.Empty;
        public string CaptureMode { get; set; } = string.Empty;
        public string AssistantMode { get; set; } = string.Empty;
        public string UserInstruction { get; set; } = string.Empty;
        public int ContextPartCount { get; set; }
        public int CaptureWidth { get; set; }
        public int CaptureHeight { get; set; }
        public int OcrWordCount { get; set; }
        public int OcrLineCount { get; set; }
        public string OcrLanguageTag { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
    }
}
