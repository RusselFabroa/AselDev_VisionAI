using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using ManufacturingAiAssistant.Core.Interfaces;
using ManufacturingAiAssistant.Core.Models;

namespace ManufacturingAiAssistant.Storage.Services
{
    public class SettingsService : ISettingsService
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter(allowIntegerValues: true) }
        };

        private readonly string _baseDirectory;
        private readonly string _settingsPath;

        public SettingsService()
            : this(AppContext.BaseDirectory)
        {
        }

        public SettingsService(string baseDirectory)
        {
            _baseDirectory = baseDirectory;
            _settingsPath = Path.Combine(_baseDirectory, "settings.json");
        }

        public async Task<AppSettings> GetSettingsAsync()
        {
            if (!File.Exists(_settingsPath))
            {
                var settings = await LoadFirstRunSettingsAsync().ConfigureAwait(false);
                await SaveSettingsAsync(settings).ConfigureAwait(false);
                return settings;
            }

            var json = await File.ReadAllTextAsync(_settingsPath).ConfigureAwait(false);
            return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
        }

        public async Task SaveSettingsAsync(AppSettings settings)
        {
            var json = JsonSerializer.Serialize(settings, JsonOptions);
            await File.WriteAllTextAsync(_settingsPath, json).ConfigureAwait(false);
        }

        private async Task<AppSettings> LoadFirstRunSettingsAsync()
        {
            var appSettingsPath = Path.Combine(_baseDirectory, "appsettings.json");
            if (!File.Exists(appSettingsPath))
            {
                return new AppSettings();
            }

            try
            {
                var json = await File.ReadAllTextAsync(appSettingsPath).ConfigureAwait(false);
                return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
            }
            catch
            {
                return new AppSettings();
            }
        }
    }
}
