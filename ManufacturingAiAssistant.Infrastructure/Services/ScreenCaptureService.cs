using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using ManufacturingAiAssistant.Core.Enums;
using ManufacturingAiAssistant.Core.Interfaces;
using ManufacturingAiAssistant.Core.Models;

namespace ManufacturingAiAssistant.Infrastructure.Services
{
    public class ScreenCaptureService : IScreenCaptureService
    {
        public Task<byte[]> CaptureAsync(CaptureMode captureMode, CaptureRegion? customRegion = null)
        {
            if (Screen.AllScreens.Length == 0)
            {
                throw new InvalidOperationException("No screen is available.");
            }

            var screenBounds = SystemInformation.VirtualScreen;
            var captureRectangle = ResolveCaptureRectangle(captureMode, screenBounds, customRegion);

            using var bitmap = new Bitmap(captureRectangle.Width, captureRectangle.Height, PixelFormat.Format32bppArgb);
            using var graphics = Graphics.FromImage(bitmap);
            graphics.CopyFromScreen(captureRectangle.Location, Point.Empty, captureRectangle.Size, CopyPixelOperation.SourceCopy);

            using var stream = new MemoryStream();
            bitmap.Save(stream, ImageFormat.Png);
            return Task.FromResult(stream.ToArray());
        }

        private static Rectangle GetSelectedRegion(Rectangle bounds)
        {
            const int defaultWidth = 1280;
            const int defaultHeight = 720;

            var width = Math.Min(defaultWidth, bounds.Width);
            var height = Math.Min(defaultHeight, bounds.Height);
            var left = bounds.Left + Math.Max(0, (bounds.Width - width) / 2);
            var top = bounds.Top + Math.Max(0, (bounds.Height - height) / 2);
            return new Rectangle(left, top, width, height);
        }

        public static Rectangle ResolveCaptureRectangle(CaptureMode captureMode, Rectangle screenBounds, CaptureRegion? customRegion = null)
        {
            if (customRegion.HasValue && !customRegion.Value.IsEmpty)
            {
                var region = customRegion.Value;
                var requested = new Rectangle(
                    (int)Math.Round(region.Left),
                    (int)Math.Round(region.Top),
                    Math.Max(1, (int)Math.Round(region.Width)),
                    Math.Max(1, (int)Math.Round(region.Height)));

                var clamped = Rectangle.Intersect(requested, screenBounds);
                if (clamped.Width > 0 && clamped.Height > 0)
                {
                    return clamped;
                }
            }

            return captureMode switch
            {
                CaptureMode.SelectedRegion => GetSelectedRegion(screenBounds),
                _ => screenBounds,
            };
        }
    }
}
