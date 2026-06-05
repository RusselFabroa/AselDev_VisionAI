# Asel Vision AI

Asel Vision AI is a Windows desktop assistant that captures visible screen content, extracts text with Windows OCR, sends the result to an AI provider, and displays practical answers or recommendations in a compact WPF controller and overlay.

The app is designed for manufacturing dashboards, enterprise systems, troubleshooting screens, code reviews, summaries, and general question answering over whatever text is visible on screen.

## Features

- Screen capture for the entire display or a selected region
- Windows OCR text extraction
- AI analysis through DeepSeek or OpenAI
- Assistant modes for General Analyzer, Q&A, Manufacturing, Summarize, Coding, and Debugging
- Optional user instruction field for targeted questions
- Multi-capture context support
- Persistent or conditional overlay output
- Auto-capture with visual and OCR change detection to reduce repeated AI calls
- Local SQLite history
- Local encrypted API key storage
- Rolling file logs with Serilog
- App and overlay capture exclusion to avoid self-capture flicker where supported by Windows

## Tech Stack

- .NET 8
- WPF
- MVVM
- Windows OCR
- SQLite with Entity Framework Core
- DeepSeek API
- OpenAI API
- Serilog

## Solution Structure

```text
ManufacturingAiAssistant.sln

├── ManufacturingAiAssistant.App             # WPF UI, windows, view models, startup/DI
├── ManufacturingAiAssistant.Core            # Interfaces, enums, request/result models
├── ManufacturingAiAssistant.Infrastructure  # Screen capture, OCR, AI providers, prompts
├── ManufacturingAiAssistant.Storage         # SQLite history and settings services
├── ManufacturingAiAssistant.Tests           # Lightweight backend verification runner
├── Skills                                   # Mode-specific prompt skill files
└── Scripts                                  # Build/test helper scripts
```

## Requirements

- Windows 10 or Windows 11
- .NET 8 SDK
- Windows OCR language support installed for the language you want to analyze
- DeepSeek or OpenAI API key for full AI responses

The app can still run without an API key, but it will use a limited local fallback instead of full AI analysis.

## Getting Started

Clone the repository:

```powershell
git clone <your-repository-url>
cd AselDev_ScreenAnalysis
```

Restore and build:

```powershell
dotnet restore ManufacturingAiAssistant.sln
dotnet build ManufacturingAiAssistant.sln
```

Run the desktop app:

```powershell
dotnet run --project ManufacturingAiAssistant.App\ManufacturingAiAssistant.App.csproj
```

Run backend checks:

```powershell
powershell -ExecutionPolicy Bypass -File Scripts\VerifyBackend.ps1
```

If the app is already running and you want the script to stop it first:

```powershell
powershell -ExecutionPolicy Bypass -File Scripts\VerifyBackend.ps1 -StopRunningApp
```

## Configuration

Default first-run configuration lives in:

```text
ManufacturingAiAssistant.App/appsettings.json
```

Example:

```json
{
  "AIProvider": "DeepSeek",
  "DeepSeekModel": "deepseek-v4-flash",
  "OpenAiModel": "gpt-4o-mini",
  "DeepSeekApiKey": "",
  "OpenAiApiKey": "",
  "CaptureIntervalSeconds": 10,
  "CaptureMode": "EntireScreen",
  "AssistantMode": "QuestionAnswer",
  "OverlayMode": "Persistent"
}
```

On first run, the app copies these defaults into `settings.json` in the app output directory. Runtime settings are then saved there. API keys entered through settings are encrypted before saving.

Supported values:

- `AIProvider`: `DeepSeek` or `OpenAI`
- `CaptureMode`: `EntireScreen` or `SelectedRegion`
- `AssistantMode`: `GeneralAnalyzer`, `QuestionAnswer`, `Manufacturing`, `Summarize`, `Coding`, or `Debugging`
- `OverlayMode`: `Persistent` or `Conditional`

## How It Works

```text
Screen Capture
      ↓
Windows OCR
      ↓
Mode-aware prompt construction
      ↓
DeepSeek or OpenAI analysis
      ↓
Overlay and main-window output
      ↓
SQLite history and log files
```

Manual capture always performs a fresh analysis. Auto-capture skips unnecessary AI calls when the captured screen has not visually changed or the OCR text is effectively the same.

## Assistant Modes

- `GeneralAnalyzer`: General explanation and observations from visible screen text
- `QuestionAnswer`: Direct answers to visible questions or the user's typed instruction
- `Manufacturing`: Operational analysis for MES, ERP, OEE, quality, energy, downtime, and production dashboards
- `Summarize`: Concise summaries of visible content
- `Coding`: Code explanation, review, and improvement suggestions
- `Debugging`: Error, log, stack trace, and failure analysis

Mode behavior is driven by prompt skill files in the `Skills` folder.

## Local Data

The app stores local data only for operation and history:

- SQLite history database: `%LOCALAPPDATA%\ManufacturingAiAssistant\assistant.db`
- Rolling logs: `Logs\app-*.log` in the app output directory
- Runtime settings: `settings.json` in the app output directory

Screenshots are used for OCR during analysis and are not stored by default.

## Privacy And Security

- API keys are encrypted locally before being saved.
- Screen content is captured only from visible pixels.
- The app does not inspect browser DOM, application internals, or process memory.
- OCR text is sent to the selected AI provider when an API key is configured.
- App and overlay windows are excluded from capture where Windows display affinity support is available.

Review your AI provider's data handling terms before using the app with sensitive production, customer, or company data.

## Development Notes

Useful commands:

```powershell
dotnet build ManufacturingAiAssistant.sln
dotnet run --project ManufacturingAiAssistant.App\ManufacturingAiAssistant.App.csproj
powershell -ExecutionPolicy Bypass -File Scripts\VerifyBackend.ps1
```

The lightweight test project is a console-based verification runner instead of a full xUnit/NUnit test suite. It validates settings defaults, response parsing, prompt construction, capture-region logic, and SQLite schema compatibility.

## Roadmap Ideas

- Installer or packaged release build
- More complete automated UI tests
- Vision model support for non-text screen regions
- Manufacturing rule engine and KPI anomaly detection
- Exportable analysis history
- Multi-language OCR and prompt profiles
- On-prem or private AI provider support

## License

No license has been selected yet. Add a license before publishing if you want others to use, modify, or redistribute the project.
