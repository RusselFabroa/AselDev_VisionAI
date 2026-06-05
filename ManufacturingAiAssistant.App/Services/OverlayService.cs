using System.Windows;
using ManufacturingAiAssistant.Core.Interfaces;
using ManufacturingAiAssistant.Core.Models;
using ManufacturingAiAssistant.App.Views;

namespace ManufacturingAiAssistant.App.Services
{
    public class OverlayService : IOverlayService
    {
        private OverlayWindow? _overlayWindow;

        public void ShowAnalysis(AiAnalysisResult result)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (_overlayWindow == null || !_overlayWindow.IsLoaded)
                {
                    _overlayWindow = new OverlayWindow();
                }

                _overlayWindow.UpdateResult(result);

                if (!_overlayWindow.IsVisible)
                {
                    _overlayWindow.Show();
                }

                _overlayWindow.Topmost = true;
                _overlayWindow.Activate();
            });
        }

        public void HideOverlay()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (_overlayWindow != null && _overlayWindow.IsVisible)
                {
                    _overlayWindow.Hide();
                }
            });
        }
    }
}
