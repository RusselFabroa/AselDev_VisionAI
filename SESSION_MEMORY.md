# Asel Vision AI - Session Memory

Last updated: 2026-05-31

## Current Project

- Project path: `C:\My Personal Libray of Knowledge\AselDev_ScreenAnalysis`
- Solution: `ManufacturingAiAssistant.sln`
- User-facing product name: `Asel Vision AI`
- Internal project/namespace names remain `ManufacturingAiAssistant`.
- Main app type: .NET 8 WPF desktop app.

## Current App State

- Compact dark floating controller with custom rounded shell.
- Custom minimize and stop app buttons.
- Expandable details panel.
- Overlay window is right-side, about 75% of work-area height, scrollable.
- Main UI supports:
  - Assistant mode dropdown
  - Capture mode dropdown
  - Optional user instruction/question box
  - Analyze, Auto, Settings, Show/Hide overlay
  - Region locate button only when Region capture mode is selected

## Defaults

- Assistant mode default: `Q&A`
- Capture mode default: `Entire Screen`
- `appsettings.json` includes:
  - `"CaptureMode": "EntireScreen"`
  - `"AssistantMode": "QuestionAnswer"`

## Assistant Modes

- Q&A
- Manufacturing
- Summarize
- Coding
- Debugging

## Q&A Mode Behavior

- If user instruction targets a specific question, answer only that.
- If one clear question is visible, answer it directly.
- If multiple questions are visible and no target is specified, answer them as a numbered list.
- If more than 5 questions are visible, answer only the first 5 unless user asks to answer all.
- Put direct answers in `recommendation`.
- Keep `summary` short.
- Avoid internal reasoning/system-thinking language.

## Coding Mode Behavior

- Dedicated prompt added in `AssistantPromptBuilder`.
- Handles:
  - visible coding task/request, e.g. `Create function to sum of two numbers`
  - code review
  - code explanation
  - coding questions
  - error + code scenarios
  - diff/PR review
  - JSON/YAML/SQL/regex/command/config checks
- Uses minimal snippets by default.
- Keeps current JSON schema: `summary`, `severity`, `recommendation`.
- Prompt asks AI not to wrap the whole JSON response in markdown fences.

## Recent Fixes

- Fixed startup XAML resource issue by moving `BoolToVisibility` resource into `MainWindow.xaml`.
- Fixed settings async deadlock by using `ConfigureAwait(false)` in `SettingsService`.
- Fixed auto-capture duplicate timer subscriptions.
- Fixed capture dimensions saved to history.
- Fixed switching back to Entire Screen so previous selected region is ignored.
- Added visual/text change detection to skip repeated auto-capture AI calls.
- Added Windows display-affinity capture exclusion so app/overlay do not flicker or OCR themselves.
- Added dark styled dropdowns and fixed selected dropdown labels/bindings.
- Added snippet panel in overlay for code-like AI responses.
- Updated main design doc: `Manufacturing_AI_Screen_Assistant_Design.md`.

## Important Files

- `ManufacturingAiAssistant.Infrastructure\Services\AssistantPromptBuilder.cs`
  - mode-specific prompts live here.
- `ManufacturingAiAssistant.App\ViewModels\MainWindowViewModel.cs`
  - capture pipeline, mode selection, change detection, UI state.
- `ManufacturingAiAssistant.App\MainWindow.xaml`
  - compact dark controller UI.
- `ManufacturingAiAssistant.App\Views\OverlayWindow.xaml`
  - overlay layout and snippet panel.
- `ManufacturingAiAssistant.App\Views\OverlayWindow.xaml.cs`
  - overlay result rendering and snippet extraction.
- `ManufacturingAiAssistant.Core\Models\AppSettings.cs`
  - defaults and persisted settings shape.

## Run Commands

From PowerShell:

```powershell
cd "C:\My Personal Libray of Knowledge\AselDev_ScreenAnalysis"
dotnet run --project "ManufacturingAiAssistant.App\ManufacturingAiAssistant.App.csproj"
```

Build:

```powershell
dotnet build "ManufacturingAiAssistant.sln" --no-restore
```

Stop stuck app:

```powershell
Stop-Process -Name "ManufacturingAiAssistant.App"
```

## Last Verified

- `dotnet build "ManufacturingAiAssistant.sln" --no-restore -m:1 -nr:false -p:UseAppHost=false -v:m`
- Result: Build succeeded, 0 warnings, 0 errors.

## Suggested Next Steps

- Test Coding mode with a small selected region containing only a coding task.
- Consider shortening AI timeout or adding visible timeout/status handling.
- Consider dynamic overlay labels per mode:
  - Q&A: `Answer`
  - Coding: `Solution / Snippet`
  - Debugging: `Fix`
  - Summarize: `Summary`
- Consider dedicated Debugging prompt next.
