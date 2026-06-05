using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using ManufacturingAiAssistant.Core.Interfaces;
using OcrResultModel = ManufacturingAiAssistant.Core.Models.OcrResult;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

namespace ManufacturingAiAssistant.Infrastructure.Services
{
    public class WindowsOcrService : IOcrService
    {
        public async Task<OcrResultModel> ExtractTextAsync(byte[] imageBytes)
        {
            using var stream = new InMemoryRandomAccessStream();
            await stream.WriteAsync(imageBytes.AsBuffer());
            stream.Seek(0);

            var decoder = await BitmapDecoder.CreateAsync(stream);
            var softwareBitmap = await decoder.GetSoftwareBitmapAsync();
            if (softwareBitmap.BitmapPixelFormat != BitmapPixelFormat.Bgra8 || softwareBitmap.BitmapAlphaMode != BitmapAlphaMode.Premultiplied)
            {
                softwareBitmap = SoftwareBitmap.Convert(softwareBitmap, BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied);
            }

            var engine = OcrEngine.TryCreateFromUserProfileLanguages();
            if (engine == null)
            {
                return new OcrResultModel
                {
                    Text = string.Empty,
                    Confidence = 0.0,
                    LanguageTag = string.Empty
                };
            }

            var result = await engine.RecognizeAsync(softwareBitmap);

            var hasText = !string.IsNullOrWhiteSpace(result.Text);
            var wordCount = result.Lines.Sum(l => l.Words.Count);
            var confidence = hasText ? (wordCount > 0 ? 1.0 : 0.5) : 0.0;

            return new OcrResultModel
            {
                Text = result.Text?.Trim() ?? string.Empty,
                Confidence = confidence,
                WordCount = wordCount,
                LineCount = result.Lines.Count,
                LanguageTag = engine.RecognizerLanguage?.LanguageTag ?? string.Empty
            };
        }
    }
}
