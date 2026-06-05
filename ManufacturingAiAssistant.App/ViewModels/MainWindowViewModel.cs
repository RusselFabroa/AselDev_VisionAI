using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ManufacturingAiAssistant.Core.Enums;
using ManufacturingAiAssistant.Core.Interfaces;
using ManufacturingAiAssistant.Core.Models;
using ManufacturingAiAssistant.App.Views;
using Serilog;
using CaptureMode = ManufacturingAiAssistant.Core.Enums.CaptureMode;

namespace ManufacturingAiAssistant.App.ViewModels
{
    public class MainWindowViewModel : BaseViewModel
    {
        private const int MaxContextParts = 5;
        private const int MaxContextPartCharacters = 3000;
        private const int MaxTotalContextCharacters = 12000;
        private const double CompactWindowWidth = 730;
        private const double CompactWindowHeight = 95;
        private const double FullWindowMinWidth = 1180;
        private const double FullWindowHeight = 150;
        private const double DetailsWindowHeight = 610;

        private readonly IScreenCaptureService _captureService;
        private readonly IOcrService _ocrService;
        private readonly IAiAnalysisService _aiService;
        private readonly IOverlayService _overlayService;
        private readonly ISettingsService _settingsService;
        private readonly IHistoryRepository _historyRepository;
        private readonly IEncryptionService _encryptionService;
        private readonly ILogger _logger;
        private readonly DispatcherTimer _autoCaptureTimer;

        private AppSettings _settings = new();
        private AiAnalysisResult? _lastResult;
        private CaptureRegion? _selectedRegion;
        private int _captureWidth;
        private int _captureHeight;
        private bool _isCapturing;
        private ulong? _lastVisualHash;
        private string _lastOcrText = string.Empty;
        private DateTime? _lastAnalysisAt;
        private AssistantMode _selectedAssistantMode = AssistantMode.QuestionAnswer;
        private CaptureMode _selectedCaptureMode = CaptureMode.EntireScreen;
        private AssistantModeOption? _selectedAssistantModeOption;
        private CaptureModeOption? _selectedCaptureModeOption;
        private string _userInstruction = string.Empty;
        private readonly List<string> _contextParts = new();
        private bool _isCompactMode = true;
        private string _compactButtonText = "Expand";

        public MainWindowViewModel(
            IScreenCaptureService captureService,
            IOcrService ocrService,
            IAiAnalysisService aiService,
            IOverlayService overlayService,
            ISettingsService settingsService,
            IHistoryRepository historyRepository,
            IEncryptionService encryptionService,
            ILogger logger)
        {
            _captureService = captureService;
            _ocrService = ocrService;
            _aiService = aiService;
            _overlayService = overlayService;
            _settingsService = settingsService;
            _historyRepository = historyRepository;
            _encryptionService = encryptionService;
            _logger = logger;

            _autoCaptureTimer = new DispatcherTimer();
            _autoCaptureTimer.Tick += async (_, _) => await CaptureAndAnalyzeAsync(forceAnalysis: false);

            CaptureCommand = new RelayCommand(async _ => await CaptureAndAnalyzeAsync(forceAnalysis: true), _ => !_isCapturing);
            SelectRegionCommand = new RelayCommand(_ => SelectRegionAsync());
            ShowOverlayCommand = new RelayCommand(_ => ShowOverlay(), _ => _lastResult != null);
            HideOverlayCommand = new RelayCommand(_ => _overlayService.HideOverlay());
            ToggleAutoCaptureCommand = new RelayCommand(_ => ToggleAutoCapture());
            OpenSettingsCommand = new RelayCommand(_ => OpenSettings());
            ClearHistoryCommand = new RelayCommand(_ => ClearOutput());
            ToggleDetailsCommand = new RelayCommand(_ => ToggleDetails());
            ToggleCompactModeCommand = new RelayCommand(_ => ToggleCompactMode());
            AddContextCommand = new RelayCommand(async _ => await AddContextAsync(), _ => !_isCapturing);
            ClearContextCommand = new RelayCommand(_ => ClearContext(), _ => _contextParts.Count > 0);

            SetSelectedAssistantModeOption(_selectedAssistantMode);
            SetSelectedCaptureModeOption(_selectedCaptureMode);
            LoadSettings();
        }

        public ICommand CaptureCommand { get; }
        public ICommand SelectRegionCommand { get; }
        public ICommand ShowOverlayCommand { get; }
        public ICommand HideOverlayCommand { get; }
        public ICommand ToggleAutoCaptureCommand { get; }
        public ICommand OpenSettingsCommand { get; }
        public ICommand ClearHistoryCommand { get; }
        public ICommand ToggleDetailsCommand { get; }
        public ICommand ToggleCompactModeCommand { get; }
        public ICommand AddContextCommand { get; }
        public ICommand ClearContextCommand { get; }

        public IReadOnlyList<AssistantModeOption> AssistantModeOptions { get; } =
        [
            new(AssistantMode.GeneralAnalyzer, "General Analyzer"),
            new(AssistantMode.Manufacturing, "Manufacturing"),
            new(AssistantMode.Summarize, "Summarize"),
            new(AssistantMode.QuestionAnswer, "Q&A"),
            new(AssistantMode.Coding, "Coding"),
            new(AssistantMode.Debugging, "Debugging")
        ];

        public IReadOnlyList<CaptureModeOption> CaptureModeOptions { get; } =
        [
            new(CaptureMode.EntireScreen, "Entire Screen"),
            new(CaptureMode.SelectedRegion, "Region")
        ];

        public bool IsCapturing
        {
            get => _isCapturing;
            set { SetField(ref _isCapturing, value); CommandManager.InvalidateRequerySuggested(); }
        }

        public string StatusText
        {
            get => _statusText;
            set => SetField(ref _statusText, value);
        }
        private string _statusText = "Ready";

        public string ProviderText
        {
            get => _providerText;
            set => SetField(ref _providerText, value);
        }
        private string _providerText = "DeepSeek";

        public string CaptureModeText
        {
            get => _captureModeText;
            set => SetField(ref _captureModeText, value);
        }
        private string _captureModeText = "Capture mode: Entire Screen";

        public string SelectedRegionText
        {
            get => _selectedRegionText;
            set => SetField(ref _selectedRegionText, value);
        }
        private string _selectedRegionText = "No custom region selected";

        public string AutoCaptureButtonText
        {
            get => _autoCaptureButtonText;
            set => SetField(ref _autoCaptureButtonText, value);
        }
        private string _autoCaptureButtonText = "Auto";

        public string OutputText
        {
            get => _outputText;
            set => SetField(ref _outputText, value);
        }
        private string _outputText = "Ready to analyze the screen. Press Capture & Analyze to start.";

        public string ContextStatusText
        {
            get => _contextStatusText;
            set => SetField(ref _contextStatusText, value);
        }
        private string _contextStatusText = "Context: 0 parts";

        public bool IsCompactMode
        {
            get => _isCompactMode;
            set
            {
                if (SetField(ref _isCompactMode, value))
                {
                    CompactButtonText = value ? "Expand" : "Compact";
                    OnPropertyChanged(nameof(IsFullMode));
                    if (value) { IsDetailsExpanded = false; }
                    ResizeForCompactMode(value);
                }
            }
        }

        public bool IsFullMode => !_isCompactMode;

        public string CompactButtonText
        {
            get => _compactButtonText;
            set => SetField(ref _compactButtonText, value);
        }

        public AssistantMode SelectedAssistantMode
        {
            get => _selectedAssistantMode;
            set
            {
                if (SetField(ref _selectedAssistantMode, value))
                {
                    _settings.AssistantMode = value;
                    SetSelectedAssistantModeOption(value);
                    SaveSettingsInBackground();
                }
            }
        }

        public AssistantModeOption? SelectedAssistantModeOption
        {
            get => _selectedAssistantModeOption;
            set
            {
                if (value != null && SetField(ref _selectedAssistantModeOption, value))
                {
                    SelectedAssistantMode = value.Mode;
                }
            }
        }

        public CaptureMode SelectedCaptureMode
        {
            get => _selectedCaptureMode;
            set
            {
                if (SetField(ref _selectedCaptureMode, value))
                {
                    _settings.CaptureMode = value;
                    SetSelectedCaptureModeOption(value);
                    CaptureModeText = $"Capture mode: {GetCaptureModeLabel(value)}";
                    SelectedRegionText = FormatSelectedRegionText(_selectedRegion, value);
                    OnPropertyChanged(nameof(IsSelectedRegionMode));
                    ResetChangeDetection();
                    SaveSettingsInBackground();
                }
            }
        }

        public CaptureModeOption? SelectedCaptureModeOption
        {
            get => _selectedCaptureModeOption;
            set
            {
                if (value != null && SetField(ref _selectedCaptureModeOption, value))
                {
                    SelectedCaptureMode = value.Mode;
                }
            }
        }

        public bool IsSelectedRegionMode => SelectedCaptureMode == CaptureMode.SelectedRegion;

        public string UserInstruction
        {
            get => _userInstruction;
            set
            {
                if (SetField(ref _userInstruction, value))
                {
                    _settings.UserInstruction = value;
                    SaveSettingsInBackground();
                }
            }
        }

        public bool IsDetailsExpanded
        {
            get => _isDetailsExpanded;
            set
            {
                if (SetField(ref _isDetailsExpanded, value))
                {
                    DetailsButtonText = value ? "Less" : "More";
                    if (!_isCompactMode)
                    {
                        ResizeMainWindow(value);
                    }
                }
            }
        }
        private bool _isDetailsExpanded;

        public string DetailsButtonText
        {
            get => _detailsButtonText;
            set => SetField(ref _detailsButtonText, value);
        }
        private string _detailsButtonText = "More";

        public ObservableCollection<HistoryEntry> RecentHistory { get; } = new();

        public int CaptureIntervalSeconds => _settings.CaptureIntervalSeconds;

        private void ToggleCompactMode()
        {
            IsCompactMode = !IsCompactMode;
        }

        private void ResizeForCompactMode(bool compact)
        {
            var window = Application.Current.MainWindow;
            if (window == null) return;

            if (compact)
            {
                window.Width = CompactWindowWidth;
                window.Height = CompactWindowHeight;
            }
            else
            {
                var workArea = SystemParameters.WorkArea;
                window.Width = Math.Min(workArea.Width - 32, Math.Max(FullWindowMinWidth, workArea.Width * 0.82));
                window.Height = IsDetailsExpanded ? DetailsWindowHeight : FullWindowHeight;
            }
        }

        private async void LoadSettings()
        {
            _settings = await _settingsService.GetSettingsAsync();
            ProviderText = _settings.AIProvider;
            _selectedRegion = _settings.SelectedRegion;
            SelectedCaptureMode = _settings.CaptureMode;
            SelectedAssistantMode = _settings.AssistantMode;
            UserInstruction = _settings.UserInstruction;
            CaptureModeText = $"Capture mode: {GetCaptureModeLabel(SelectedCaptureMode)}";
            SelectedRegionText = FormatSelectedRegionText(_selectedRegion, SelectedCaptureMode);
            _logger.Information("Application started. Provider: {Provider}, Capture: {CaptureMode}, Assistant: {AssistantMode}",
                _settings.AIProvider, _settings.CaptureMode, _settings.AssistantMode);
            await LoadRecentHistoryAsync();
        }

        private async void SelectRegionAsync()
        {
            var regionWindow = new RegionSelectWindow();
            if (regionWindow.ShowDialog() == true && !regionWindow.SelectedRegion.IsEmpty)
            {
                var rect = regionWindow.SelectedRegion;
                _selectedRegion = new CaptureRegion(rect.Left, rect.Top, rect.Width, rect.Height);
                _settings.SelectedRegion = _selectedRegion;
                SelectedCaptureMode = CaptureMode.SelectedRegion;
                ResetChangeDetection();
                await _settingsService.SaveSettingsAsync(_settings);
                SelectedRegionText = FormatSelectedRegionText(_selectedRegion, SelectedCaptureMode);
                StatusText = "Region selected and saved. Press Capture & Analyze.";
            }
        }

        private void ShowOverlay()
        {
            if (_lastResult != null)
            {
                _overlayService.ShowAnalysis(_lastResult);
                StatusText = "Overlay shown.";
            }
        }

        private void ToggleAutoCapture()
        {
            if (_autoCaptureTimer.IsEnabled)
            {
                _autoCaptureTimer.Stop();
                AutoCaptureButtonText = "Auto";
                StatusText = "Auto-capture stopped.";
                _logger.Information("Auto-capture disabled.");
            }
            else
            {
                var interval = Math.Max(1, _settings.CaptureIntervalSeconds);
                _autoCaptureTimer.Interval = TimeSpan.FromSeconds(interval);
                _autoCaptureTimer.Start();
                AutoCaptureButtonText = "Stop";
                StatusText = $"Auto-capture started (every {interval}s).";
                _logger.Information("Auto-capture enabled with {Interval}s interval.", interval);
            }
        }

        private void OpenSettings()
        {
            var settingsVm = new SettingsViewModel(_settingsService, _encryptionService);
            var window = new SettingsWindow(settingsVm);
            window.Owner = Application.Current.MainWindow;

            if (window.ShowDialog() == true)
            {
                LoadSettings();
                StatusText = "Settings updated.";
                _logger.Information("Settings updated by user.");
            }
        }

        private void ClearOutput()
        {
            OutputText = "Awaiting capture...";
            RecentHistory.Clear();
            _lastResult = null;
            ResetChangeDetection();
            _overlayService.HideOverlay();
        }

        private void ToggleDetails()
        {
            IsDetailsExpanded = !IsDetailsExpanded;
        }

        private async Task AddContextAsync()
        {
            if (IsCapturing) return;
            IsCapturing = true;
            try
            {
                StatusText = "Capturing context...";
                var (_, ocrResult, _, _) = await CaptureAndOcrAsync();
                if (string.IsNullOrWhiteSpace(ocrResult.Text))
                {
                    StatusText = "No text found for context.";
                    return;
                }
                var normalized = NormalizeOcrText(ocrResult.Text);
                if (_contextParts.Any(part => NormalizeOcrText(part) == normalized))
                {
                    StatusText = "Context part already captured.";
                    return;
                }
                var contextText = TrimContextPart(ocrResult.Text);
                if (_contextParts.Count >= MaxContextParts)
                {
                    _contextParts.RemoveAt(0);
                }

                _contextParts.Add(contextText);
                RefreshContextStatus();
                ResetChangeDetection();
                StatusText = contextText.Length < ocrResult.Text.Length
                    ? $"Context part {_contextParts.Count} added and trimmed."
                    : $"Context part {_contextParts.Count} added.";
                OutputText = BuildContextOutputText();
                _logger.Information("Context part added. Count: {Count}, Text length: {Length}", _contextParts.Count, contextText.Length);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error while adding context.");
                StatusText = $"Context error: {ex.Message}";
            }
            finally { IsCapturing = false; }
        }

        private void ClearContext()
        {
            _contextParts.Clear();
            RefreshContextStatus();
            ResetChangeDetection();
            StatusText = "Context cleared.";
            CommandManager.InvalidateRequerySuggested();
        }

        private async Task CaptureAndAnalyzeAsync(bool forceAnalysis)
        {
            if (IsCapturing) { _logger.Information("Capture skipped because another capture is already running."); return; }
            IsCapturing = true;
            try
            {
                StatusText = "Capturing screen...";
                var (imageBytes, ocrResult, width, height) = await CaptureAndOcrAsync();
                _captureWidth = width; _captureHeight = height;
                var visualHash = GetPerceptualHash(imageBytes);
                if (!forceAnalysis && IsVisuallyUnchanged(visualHash))
                {
                    StatusText = FormatStableStatus("No screen change detected");
                    _logger.Information("Auto-capture skipped. Visual hash is unchanged.");
                    return;
                }
                _logger.Information("OCR completed. Text length: {Length}, Confidence: {Confidence:P0}", ocrResult.Text.Length, ocrResult.Confidence);
                if (!forceAnalysis && IsTextUnchanged(ocrResult.Text))
                {
                    _lastVisualHash = visualHash; _lastOcrText = ocrResult.Text;
                    StatusText = FormatStableStatus("Text unchanged");
                    _logger.Information("Auto-capture skipped. OCR text is unchanged.");
                    return;
                }
                StatusText = "Analyzing content with AI...";
                var screenText = BuildScreenTextWithContext(ocrResult.Text);
                var assistantRequest = new AssistantRequest { ScreenText = screenText, Mode = SelectedAssistantMode, UserInstruction = UserInstruction };
                _lastResult = await _aiService.AnalyzeAsync(assistantRequest);
                _lastVisualHash = visualHash; _lastOcrText = ocrResult.Text; _lastAnalysisAt = DateTime.Now;
                _logger.Information("AI analysis complete. Severity: {Severity}", _lastResult.Severity);
                OutputText = BuildOutputText(ocrResult, _lastResult, assistantRequest, _contextParts.Count);
                await _historyRepository.AddEntryAsync(
                    _lastResult,
                    ocrResult,
                    _settings.AIProvider,
                    SelectedCaptureMode.ToString(),
                    SelectedAssistantMode.ToString(),
                    UserInstruction,
                    _contextParts.Count,
                    _captureWidth,
                    _captureHeight);
                var entry = new HistoryEntry
                {
                    Summary = _lastResult.Summary,
                    Severity = _lastResult.Severity,
                    AiProvider = _settings.AIProvider,
                    CaptureMode = SelectedCaptureMode.ToString(),
                    AssistantMode = SelectedAssistantMode.ToString(),
                    UserInstruction = UserInstruction,
                    ContextPartCount = _contextParts.Count,
                    CaptureWidth = _captureWidth,
                    CaptureHeight = _captureHeight,
                    OcrWordCount = ocrResult.WordCount,
                    OcrLineCount = ocrResult.LineCount,
                    OcrLanguageTag = ocrResult.LanguageTag,
                    Timestamp = DateTime.UtcNow
                };
                RecentHistory.Insert(0, entry);
                while (RecentHistory.Count > 20) RecentHistory.RemoveAt(RecentHistory.Count - 1);
                if (ShouldShowOverlay(_lastResult)) _overlayService.ShowAnalysis(_lastResult); else _overlayService.HideOverlay();
                StatusText = IsProviderUnavailable(_lastResult)
                    ? "AI provider unavailable. Local fallback used."
                    : $"{GetModeLabel(SelectedAssistantMode)} complete. Severity: {_lastResult.Severity}.";
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error during capture/analysis pipeline.");
                StatusText = $"Error: {ex.Message}";
                OutputText = $"Error during analysis:\n{ex.Message}\n\nDetails have been logged.";
            }
            finally { IsCapturing = false; }
        }

        private async Task LoadRecentHistoryAsync()
        {
            try
            {
                var entries = await _historyRepository.GetRecentEntriesAsync();
                RecentHistory.Clear();
                foreach (var entry in entries) RecentHistory.Add(entry);
            }
            catch (Exception ex) { _logger.Warning(ex, "Failed to load recent history."); }
        }

        private async Task<(byte[] ImageBytes, OcrResult OcrResult, int Width, int Height)> CaptureAndOcrAsync()
        {
            var captureRegion = SelectedCaptureMode == CaptureMode.SelectedRegion ? _selectedRegion : null;
            _logger.Information("Starting capture with mode: {Mode}", SelectedCaptureMode);
            var imageBytes = await _captureService.CaptureAsync(SelectedCaptureMode, captureRegion);
            var (width, height) = GetImageDimensions(imageBytes);
            StatusText = "Running OCR...";
            _logger.Information("Running OCR on captured image ({Size} bytes).", imageBytes.Length);
            var ocrResult = await _ocrService.ExtractTextAsync(imageBytes);
            return (imageBytes, ocrResult, width, height);
        }

        private async void SaveSettingsInBackground()
        {
            try { await _settingsService.SaveSettingsAsync(_settings); }
            catch (Exception ex) { _logger.Warning(ex, "Failed to save assistant mode settings."); }
        }

        private void SetSelectedAssistantModeOption(AssistantMode mode)
        {
            var option = AssistantModeOptions.FirstOrDefault(item => item.Mode == mode);
            if (option != null) SetField(ref _selectedAssistantModeOption, option, nameof(SelectedAssistantModeOption));
        }

        private void SetSelectedCaptureModeOption(CaptureMode mode)
        {
            var option = CaptureModeOptions.FirstOrDefault(item => item.Mode == mode);
            if (option != null) SetField(ref _selectedCaptureModeOption, option, nameof(SelectedCaptureModeOption));
        }

        private bool ShouldShowOverlay(AiAnalysisResult result) => _settings.OverlayMode == OverlayMode.Persistent || IsAlertSeverity(result.Severity);
        private static bool IsAlertSeverity(string severity) => severity.Equals("Critical", StringComparison.OrdinalIgnoreCase) || severity.Equals("Warning", StringComparison.OrdinalIgnoreCase);

        private void ResetChangeDetection() { _lastVisualHash = null; _lastOcrText = string.Empty; _lastAnalysisAt = null; }

        private void RefreshContextStatus()
        {
            var totalChars = _contextParts.Sum(part => part.Length);
            ContextStatusText = $"Context: {_contextParts.Count}/{MaxContextParts} part{(_contextParts.Count == 1 ? string.Empty : "s")}, {totalChars:N0}/{MaxTotalContextCharacters:N0} chars";
            CommandManager.InvalidateRequerySuggested();
        }

        private string BuildScreenTextWithContext(string currentText)
        {
            if (_contextParts.Count == 0) return currentText;
            var builder = new StringBuilder();
            builder.AppendLine("Multi-capture context:");
            var remainingCharacters = MaxTotalContextCharacters;
            for (var i = 0; i < _contextParts.Count; i++) { builder.AppendLine(); builder.AppendLine($"--- Context Part {i + 1} ---"); builder.AppendLine(_contextParts[i]); }
            if (builder.Length > MaxTotalContextCharacters)
            {
                var context = builder.ToString();
                builder.Clear();
                builder.AppendLine("Multi-capture context:");
                builder.AppendLine("[Older context was trimmed to fit the context limit.]");
                var tailLength = Math.Min(context.Length, remainingCharacters);
                builder.AppendLine(context[^tailLength..]);
            }
            builder.AppendLine(); builder.AppendLine("--- Current Visible Screen ---"); builder.AppendLine(currentText);
            return builder.ToString();
        }

        private string BuildContextOutputText()
        {
            var builder = new StringBuilder();
            builder.AppendLine("=== CONTEXT ==="); builder.AppendLine($"{_contextParts.Count} part(s) captured."); builder.AppendLine();
            for (var i = 0; i < _contextParts.Count; i++) { var text = _contextParts[i]; builder.AppendLine($"--- Part {i + 1} ---"); builder.AppendLine(text.Length > 500 ? text[..500] + "..." : text); builder.AppendLine(); }
            return builder.ToString();
        }

        private static string FormatSelectedRegionText(CaptureRegion? region, CaptureMode captureMode)
        {
            if (captureMode == CaptureMode.EntireScreen) return "Entire screen capture";
            if (!region.HasValue || region.Value.IsEmpty) return "No region selected";
            return $"Region: {(int)region.Value.Width}x{(int)region.Value.Height}";
        }

        private static (int Width, int Height) GetImageDimensions(byte[] imageBytes)
        {
            using var stream = new MemoryStream(imageBytes);
            var frame = BitmapFrame.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.OnLoad);
            return (frame.PixelWidth, frame.PixelHeight);
        }

        private bool IsVisuallyUnchanged(ulong visualHash) => _lastVisualHash.HasValue && _lastResult != null && GetHammingDistance(_lastVisualHash.Value, visualHash) <= 4;

        private bool IsTextUnchanged(string currentText)
        {
            if (string.IsNullOrWhiteSpace(_lastOcrText) || _lastResult == null) return false;
            var previous = NormalizeOcrText(_lastOcrText); var current = NormalizeOcrText(currentText);
            if (previous.Length == 0 || current.Length == 0) return false;
            return previous == current || GetSimilarity(previous, current) >= 0.98;
        }

        private string FormatStableStatus(string reason) => _lastAnalysisAt.HasValue ? $"{reason}. Last analyzed {_lastAnalysisAt.Value:HH:mm:ss}." : $"{reason}. Keeping previous analysis.";

        private static bool IsProviderUnavailable(AiAnalysisResult result) => result.Summary.StartsWith("AI provider unavailable.", StringComparison.OrdinalIgnoreCase);

        private static ulong GetPerceptualHash(byte[] imageBytes)
        {
            const int size = 8;
            using var stream = new MemoryStream(imageBytes);
            var frame = BitmapFrame.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.OnLoad);
            var resized = new TransformedBitmap(frame, new ScaleTransform((double)size / Math.Max(1, frame.PixelWidth), (double)size / Math.Max(1, frame.PixelHeight)));
            var grayscale = new FormatConvertedBitmap(resized, PixelFormats.Gray8, null, 0);
            var pixels = new byte[size * size]; grayscale.CopyPixels(pixels, size, 0);
            var average = pixels.Average(p => p);
            ulong hash = 0;
            for (var i = 0; i < pixels.Length; i++) if (pixels[i] >= average) hash |= 1UL << i;
            return hash;
        }

        private static int GetHammingDistance(ulong left, ulong right) { var value = left ^ right; var count = 0; while (value != 0) { value &= value - 1; count++; } return count; }

        private static string NormalizeOcrText(string text)
        {
            var builder = new StringBuilder(text.Length); var lastWasWhite = true;
            foreach (var c in text.ToLowerInvariant()) { if (char.IsWhiteSpace(c)) { if (!lastWasWhite) { builder.Append(' '); lastWasWhite = true; } continue; } builder.Append(c); lastWasWhite = false; }
            return builder.ToString().Trim();
        }

        private static string TrimContextPart(string text)
        {
            var trimmed = text.Trim();
            if (trimmed.Length <= MaxContextPartCharacters)
            {
                return trimmed;
            }

            return trimmed[..MaxContextPartCharacters] + "\n[Context part trimmed.]";
        }

        private static double GetSimilarity(string left, string right)
        {
            const int max = 3000; if (left.Length > max) left = left[..max]; if (right.Length > max) right = right[..max];
            var maxLen = Math.Max(left.Length, right.Length);
            return maxLen == 0 ? 1.0 : 1.0 - ((double)GetLevenshteinDistance(left, right) / maxLen);
        }

        private static int GetLevenshteinDistance(string left, string right)
        {
            if (left.Length == 0) return right.Length; if (right.Length == 0) return left.Length;
            var prev = new int[right.Length + 1]; var curr = new int[right.Length + 1];
            for (var j = 0; j <= right.Length; j++) prev[j] = j;
            for (var i = 1; i <= left.Length; i++) { curr[0] = i; for (var j = 1; j <= right.Length; j++) curr[j] = Math.Min(Math.Min(curr[j - 1] + 1, prev[j] + 1), prev[j - 1] + (left[i - 1] == right[j - 1] ? 0 : 1)); (prev, curr) = (curr, prev); }
            return prev[right.Length];
        }

        private static void ResizeMainWindow(bool expanded)
        {
            var window = Application.Current.MainWindow;
            if (window == null) return;
            var workArea = SystemParameters.WorkArea;
            window.Width = Math.Min(workArea.Width - 32, Math.Max(FullWindowMinWidth, workArea.Width * 0.82));
            window.Height = expanded ? DetailsWindowHeight : FullWindowHeight;
        }

        private static string GetModeLabel(AssistantMode mode) => mode switch
        {
            AssistantMode.GeneralAnalyzer => "General Analyzer",
            AssistantMode.QuestionAnswer => "Q&A",
            _ => mode.ToString()
        };
        private static string GetCaptureModeLabel(CaptureMode mode) => mode == CaptureMode.SelectedRegion ? "Region" : "Entire Screen";

        private static string BuildOutputText(OcrResult ocr, AiAnalysisResult analysis, AssistantRequest request, int contextPartCount)
        {
            var builder = new StringBuilder();
            builder.AppendLine("=== ASSISTANT ==="); builder.AppendLine($"Mode: {GetModeLabel(request.Mode)}"); builder.AppendLine($"Context parts: {contextPartCount}");
            if (!string.IsNullOrWhiteSpace(request.UserInstruction)) builder.AppendLine($"Instruction: {request.UserInstruction}");
            builder.AppendLine(); builder.AppendLine("=== OCR RESULT ==="); builder.AppendLine(ocr.Text); builder.AppendLine(); builder.AppendLine($"Confidence: {ocr.Confidence:P0}");
            builder.AppendLine($"OCR diagnostics: {ocr.WordCount} words, {ocr.LineCount} lines{(string.IsNullOrWhiteSpace(ocr.LanguageTag) ? string.Empty : $", language {ocr.LanguageTag}")}");
            builder.AppendLine(); builder.AppendLine("=== AI ANALYSIS ==="); builder.AppendLine($"Summary: {analysis.Summary}"); builder.AppendLine($"Severity: {analysis.Severity}");
            builder.AppendLine($"Recommendation: {analysis.Recommendation}"); builder.AppendLine(); builder.AppendLine($"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            return builder.ToString();
        }
    }

    public sealed class AssistantModeOption { public AssistantModeOption(AssistantMode mode, string label) { Mode = mode; Label = label; } public AssistantMode Mode { get; } public string Label { get; } public override string ToString() => Label; }
    public sealed class CaptureModeOption { public CaptureModeOption(CaptureMode mode, string label) { Mode = mode; Label = label; } public CaptureMode Mode { get; } public string Label { get; } public override string ToString() => Label; }
}
