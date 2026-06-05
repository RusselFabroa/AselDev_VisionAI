using System.Windows.Input;
using ManufacturingAiAssistant.Core.Interfaces;
using ManufacturingAiAssistant.Core.Models;

namespace ManufacturingAiAssistant.App.ViewModels
{
    public class SettingsViewModel : BaseViewModel
    {
        private readonly ISettingsService _settingsService;
        private readonly IEncryptionService _encryptionService;
        private AppSettings _settings = new();

        public SettingsViewModel(ISettingsService settingsService, IEncryptionService encryptionService)
        {
            _settingsService = settingsService;
            _encryptionService = encryptionService;
            SaveCommand = new RelayCommand(async _ => await SaveSettingsAsync());
            LoadSettingsAsync();
        }

        public ICommand SaveCommand { get; }

        public bool IsDeepSeek
        {
            get => _settings.AIProvider.Equals("DeepSeek", StringComparison.OrdinalIgnoreCase);
            set { if (value) { _settings.AIProvider = "DeepSeek"; OnPropertyChanged(); OnPropertyChanged(nameof(IsOpenAi)); } }
        }

        public bool IsOpenAi
        {
            get => _settings.AIProvider.Equals("OpenAI", StringComparison.OrdinalIgnoreCase);
            set { if (value) { _settings.AIProvider = "OpenAI"; OnPropertyChanged(); OnPropertyChanged(nameof(IsDeepSeek)); } }
        }

        public bool IsDeepSeekV4Flash
        {
            get => _settings.DeepSeekModel.Equals("deepseek-v4-flash", StringComparison.OrdinalIgnoreCase);
            set { if (value) { DeepSeekModel = "deepseek-v4-flash"; OnPropertyChanged(); OnPropertyChanged(nameof(IsDeepSeekV4Pro)); } }
        }

        public bool IsDeepSeekV4Pro
        {
            get => _settings.DeepSeekModel.Equals("deepseek-v4-pro", StringComparison.OrdinalIgnoreCase);
            set { if (value) { DeepSeekModel = "deepseek-v4-pro"; OnPropertyChanged(); OnPropertyChanged(nameof(IsDeepSeekV4Flash)); } }
        }

        public string DeepSeekModel
        {
            get => _settings.DeepSeekModel;
            set
            {
                _settings.DeepSeekModel = string.IsNullOrWhiteSpace(value) ? "deepseek-v4-flash" : value.Trim();
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsDeepSeekV4Flash));
                OnPropertyChanged(nameof(IsDeepSeekV4Pro));
            }
        }

        public string OpenAiModel
        {
            get => _settings.OpenAiModel;
            set
            {
                _settings.OpenAiModel = string.IsNullOrWhiteSpace(value) ? "gpt-4o-mini" : value.Trim();
                OnPropertyChanged();
            }
        }

        public string DeepSeekApiKey
        {
            get
            {
                var decrypted = _encryptionService.Decrypt(_settings.DeepSeekApiKey);
                return decrypted.Length > 0 ? new string('•', Math.Min(16, decrypted.Length)) : string.Empty;
            }
            set
            {
                if (!string.IsNullOrEmpty(value) && !value.All(c => c == '•'))
                {
                    _settings.DeepSeekApiKey = _encryptionService.Encrypt(value);
                }
                OnPropertyChanged();
            }
        }

        public string OpenAiApiKey
        {
            get
            {
                var decrypted = _encryptionService.Decrypt(_settings.OpenAiApiKey);
                return decrypted.Length > 0 ? new string('•', Math.Min(16, decrypted.Length)) : string.Empty;
            }
            set
            {
                if (!string.IsNullOrEmpty(value) && !value.All(c => c == '•'))
                {
                    _settings.OpenAiApiKey = _encryptionService.Encrypt(value);
                }
                OnPropertyChanged();
            }
        }

        public int CaptureIntervalSeconds
        {
            get => _settings.CaptureIntervalSeconds;
            set { _settings.CaptureIntervalSeconds = Math.Max(1, value); OnPropertyChanged(); }
        }

        public bool IsEntireScreen
        {
            get => _settings.CaptureMode == Core.Enums.CaptureMode.EntireScreen;
            set { if (value) _settings.CaptureMode = Core.Enums.CaptureMode.EntireScreen; OnPropertyChanged(); OnPropertyChanged(nameof(IsSelectedRegion)); }
        }

        public bool IsSelectedRegion
        {
            get => _settings.CaptureMode == Core.Enums.CaptureMode.SelectedRegion;
            set { if (value) _settings.CaptureMode = Core.Enums.CaptureMode.SelectedRegion; OnPropertyChanged(); OnPropertyChanged(nameof(IsEntireScreen)); }
        }

        public bool IsPersistentOverlay
        {
            get => _settings.OverlayMode == Core.Enums.OverlayMode.Persistent;
            set { if (value) _settings.OverlayMode = Core.Enums.OverlayMode.Persistent; OnPropertyChanged(); OnPropertyChanged(nameof(IsConditionalOverlay)); }
        }

        public bool IsConditionalOverlay
        {
            get => _settings.OverlayMode == Core.Enums.OverlayMode.Conditional;
            set { if (value) _settings.OverlayMode = Core.Enums.OverlayMode.Conditional; OnPropertyChanged(); OnPropertyChanged(nameof(IsPersistentOverlay)); }
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set { SetField(ref _statusMessage, value); }
        }
        private string _statusMessage = string.Empty;

        private async void LoadSettingsAsync()
        {
            _settings = await _settingsService.GetSettingsAsync();
            OnPropertyChanged(nameof(IsDeepSeek));
            OnPropertyChanged(nameof(IsOpenAi));
            OnPropertyChanged(nameof(IsDeepSeekV4Flash));
            OnPropertyChanged(nameof(IsDeepSeekV4Pro));
            OnPropertyChanged(nameof(DeepSeekModel));
            OnPropertyChanged(nameof(OpenAiModel));
            OnPropertyChanged(nameof(DeepSeekApiKey));
            OnPropertyChanged(nameof(OpenAiApiKey));
            OnPropertyChanged(nameof(CaptureIntervalSeconds));
            OnPropertyChanged(nameof(IsEntireScreen));
            OnPropertyChanged(nameof(IsSelectedRegion));
            OnPropertyChanged(nameof(IsPersistentOverlay));
            OnPropertyChanged(nameof(IsConditionalOverlay));
        }

        private async Task SaveSettingsAsync()
        {
            try
            {
                await _settingsService.SaveSettingsAsync(_settings);
                StatusMessage = "Settings saved successfully.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Failed to save settings: {ex.Message}";
            }
        }
    }

    public class RelayCommand : ICommand
    {
        private readonly Action<object?> _execute;
        private readonly Func<object?, bool>? _canExecute;

        public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        public event EventHandler? CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }

        public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter) ?? true;
        public void Execute(object? parameter) => _execute(parameter);
    }
}
