using ManufacturingAiAssistant.Core.Enums;
using ManufacturingAiAssistant.Core.Interfaces;
using ManufacturingAiAssistant.Core.Models;

namespace ManufacturingAiAssistant.Infrastructure.Services
{
    public static class AssistantPromptBuilder
    {
        private static ISkillProvider? _skillProvider;

        public static void Initialize(ISkillProvider skillProvider)
        {
            _skillProvider = skillProvider;
        }

        public static string BuildSystemPrompt(AssistantMode mode)
        {
            if (_skillProvider != null)
            {
                return _skillProvider.GetSystemPromptAsync(mode).GetAwaiter().GetResult();
            }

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

        public static string BuildUserPrompt(AssistantRequest request)
        {
            var instruction = string.IsNullOrWhiteSpace(request.UserInstruction)
                ? "No extra user instruction was provided."
                : request.UserInstruction.Trim();

            return $"""
                User instruction:
                {instruction}

                Visible screen text:
                {request.ScreenText}
                """;
        }

        public static string GetModeLabel(AssistantMode mode)
        {
            return mode switch
            {
                AssistantMode.QuestionAnswer => "Q&A",
                _ => mode.ToString()
            };
        }
    }
}
