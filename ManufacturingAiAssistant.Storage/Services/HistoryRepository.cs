using ManufacturingAiAssistant.Core.Interfaces;
using ManufacturingAiAssistant.Core.Models;
using ManufacturingAiAssistant.Storage.Data;
using ManufacturingAiAssistant.Storage.Models;
using Microsoft.EntityFrameworkCore;

namespace ManufacturingAiAssistant.Storage.Services
{
    public class HistoryRepository : IHistoryRepository
    {
        private readonly IDbContextFactory<AssistantDbContext> _dbFactory;

        public HistoryRepository(IDbContextFactory<AssistantDbContext> dbFactory)
        {
            _dbFactory = dbFactory;
        }

        public async Task AddEntryAsync(
            AiAnalysisResult result,
            OcrResult ocrResult,
            string provider,
            string captureMode,
            string assistantMode,
            string userInstruction,
            int contextPartCount,
            int width,
            int height)
        {
            using var db = await _dbFactory.CreateDbContextAsync();
            var record = new AnalysisHistoryRecord
            {
                OcrText = ocrResult.Text.Length > 2000 ? ocrResult.Text[..2000] : ocrResult.Text,
                OcrConfidence = ocrResult.Confidence,
                Summary = result.Summary.Length > 1000 ? result.Summary[..1000] : result.Summary,
                Recommendation = result.Recommendation.Length > 2000 ? result.Recommendation[..2000] : result.Recommendation,
                Severity = result.Severity,
                AiProvider = provider,
                CaptureMode = captureMode,
                AssistantMode = assistantMode,
                UserInstruction = userInstruction.Length > 500 ? userInstruction[..500] : userInstruction,
                ContextPartCount = contextPartCount,
                CaptureWidth = width,
                CaptureHeight = height,
                OcrWordCount = ocrResult.WordCount,
                OcrLineCount = ocrResult.LineCount,
                OcrLanguageTag = ocrResult.LanguageTag.Length > 25 ? ocrResult.LanguageTag[..25] : ocrResult.LanguageTag,
                Timestamp = DateTime.UtcNow
            };

            db.AnalysisHistory.Add(record);
            await db.SaveChangesAsync();
        }

        public async Task<List<HistoryEntry>> GetRecentEntriesAsync(int count = 20)
        {
            using var db = await _dbFactory.CreateDbContextAsync();
            var records = await db.AnalysisHistory
                .OrderByDescending(e => e.Timestamp)
                .Take(count)
                .ToListAsync();

            return records.Select(r => new HistoryEntry
            {
                Id = r.Id,
                OcrText = r.OcrText,
                OcrConfidence = r.OcrConfidence,
                Summary = r.Summary,
                Recommendation = r.Recommendation,
                Severity = r.Severity,
                AiProvider = r.AiProvider,
                CaptureMode = r.CaptureMode,
                AssistantMode = r.AssistantMode,
                UserInstruction = r.UserInstruction,
                ContextPartCount = r.ContextPartCount,
                CaptureWidth = r.CaptureWidth,
                CaptureHeight = r.CaptureHeight,
                OcrWordCount = r.OcrWordCount,
                OcrLineCount = r.OcrLineCount,
                OcrLanguageTag = r.OcrLanguageTag,
                Timestamp = r.Timestamp
            }).ToList();
        }
    }
}
