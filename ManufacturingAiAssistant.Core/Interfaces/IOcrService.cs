using ManufacturingAiAssistant.Core.Models;

namespace ManufacturingAiAssistant.Core.Interfaces
{
    public interface IOcrService
    {
        Task<OcrResult> ExtractTextAsync(byte[] imageBytes);
    }
}
