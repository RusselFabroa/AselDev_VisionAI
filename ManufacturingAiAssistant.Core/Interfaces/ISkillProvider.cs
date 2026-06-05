using ManufacturingAiAssistant.Core.Enums;

namespace ManufacturingAiAssistant.Core.Interfaces
{
    public interface ISkillProvider
    {
        Task<string> GetSystemPromptAsync(AssistantMode mode);
    }
}