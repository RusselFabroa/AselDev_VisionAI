using System.Collections.Concurrent;
using ManufacturingAiAssistant.Core.Enums;
using ManufacturingAiAssistant.Core.Interfaces;

namespace ManufacturingAiAssistant.Infrastructure.Services
{
    public class SkillProvider : ISkillProvider, IDisposable
    {
        private readonly ConcurrentDictionary<AssistantMode, string> _cache = new();
        private readonly string _skillsFolder;

        public SkillProvider()
        {
            var baseDir = AppContext.BaseDirectory;
            _skillsFolder = Path.Combine(baseDir, "Skills");

            if (!Directory.Exists(_skillsFolder))
            {
                _skillsFolder = FindSkillsFolder(baseDir);
            }

            LoadAllSkills();
        }

        public Task<string> GetSystemPromptAsync(AssistantMode mode)
        {
            var prompt = _cache.TryGetValue(mode, out var value)
                ? value
                : GetDefaultPrompt(mode);

            return Task.FromResult(prompt);
        }

        private void LoadAllSkills()
        {
            if (!Directory.Exists(_skillsFolder))
            {
                LoadDefaults();
                return;
            }

            try
            {
                foreach (var file in Directory.GetFiles(_skillsFolder, "*.skill.md"))
                {
                    try
                    {
                        var (mode, prompt) = ParseSkillFile(file);
                        if (mode.HasValue)
                        {
                            _cache[mode.Value] = prompt;
                        }
                    }
                    catch
                    {
                        // Skip malformed skill files
                    }
                }

                foreach (AssistantMode mode in Enum.GetValues<AssistantMode>())
                {
                    _cache.GetOrAdd(mode, GetDefaultPrompt);
                }
            }
            catch
            {
                LoadDefaults();
            }
        }

        private void LoadDefaults()
        {
            foreach (AssistantMode mode in Enum.GetValues<AssistantMode>())
            {
                _cache.TryAdd(mode, GetDefaultPrompt(mode));
            }
        }

        private static (AssistantMode? Mode, string Prompt) ParseSkillFile(string filePath)
        {
            var content = File.ReadAllText(filePath);

            var frontmatterEnd = content.IndexOf("---", 4, StringComparison.Ordinal);
            if (frontmatterEnd < 0)
            {
                return (null, content.Trim());
            }

            var frontmatter = content[4..frontmatterEnd];
            var prompt = content[(frontmatterEnd + 3)..].Trim();

            string? modeValue = null;
            foreach (var line in frontmatter.Split('\n'))
            {
                var trimmed = line.Trim();
                if (trimmed.StartsWith("Mode:", StringComparison.OrdinalIgnoreCase))
                {
                    modeValue = trimmed[5..].Trim();
                    break;
                }
            }

            if (string.IsNullOrWhiteSpace(modeValue) || !Enum.TryParse<AssistantMode>(modeValue, ignoreCase: true, out var parsedMode))
            {
                return (null, prompt);
            }

            return (parsedMode, prompt);
        }

        private static string GetDefaultPrompt(AssistantMode mode)
        {
            return mode switch
            {
                AssistantMode.GeneralAnalyzer => DefaultPrompts.GeneralAnalyzer,
                AssistantMode.Manufacturing => DefaultPrompts.Manufacturing,
                AssistantMode.Summarize => DefaultPrompts.Summarize,
                AssistantMode.QuestionAnswer => DefaultPrompts.QuestionAnswer,
                AssistantMode.Coding => DefaultPrompts.Coding,
                AssistantMode.Debugging => DefaultPrompts.Debugging,
                _ => DefaultPrompts.GeneralAnalyzer
            };
        }

        private static string FindSkillsFolder(string baseDir)
        {
            var dir = new DirectoryInfo(baseDir);
            while (dir != null)
            {
                var candidate = Path.Combine(dir.FullName, "Skills");
                if (Directory.Exists(candidate))
                {
                    return candidate;
                }
                dir = dir.Parent;
            }
            return Path.Combine(baseDir, "Skills");
        }

        public void Dispose() { }
    }
}