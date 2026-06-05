# Asel Vision AI (MVP)

## Project Overview

A standalone Windows desktop application that captures the user's screen, extracts visible text using Windows OCR, analyzes the content using an AI provider (DeepSeek or OpenAI), and displays answers or recommendations through a compact WPF controller and overlay.

---

# Goals

- Provide screen-aware assistance across Q&A, summarization, coding, debugging, and manufacturing workflows.
- Analyze manufacturing dashboards and enterprise applications when Manufacturing mode is selected.
- Provide AI-driven answers, recommendations, summaries, and troubleshooting guidance.
- Operate with minimal infrastructure.
- Use free local components wherever possible.
- Keep recurring costs limited to AI API usage.

---

# Target Use Cases

## Manufacturing

- MES dashboards
- SAP transactions
- Oracle Forms
- Production monitoring
- Quality monitoring
- OEE dashboards
- Energy dashboards
- Maintenance monitoring

## Business Applications

- Excel
- Power BI
- Tableau
- SharePoint
- ERP systems

## General Assistant Modes

- Q&A over visible screen content
- Summarization
- Coding explanation and review
- Debugging from visible errors, logs, and stack traces
- Manufacturing operations analysis

---

# Technology Stack

## Application Layer

- .NET 8
- WPF
- MVVM Pattern

## OCR

- Windows OCR

## Capture Modes

- Entire screen capture
- Selected region capture with interactive region picker
- Main UI capture-mode dropdown
- Default mode: Entire Screen

## Assistant Modes

- Q&A (default)
- Manufacturing
- Summarize
- Coding
- Debugging
- Optional user instruction/question box

## AI

### Primary

- DeepSeek API

### Secondary

- OpenAI API

### Design Principle

Provider abstraction:

```text
IAiAnalysisService
    ├── DeepSeekAiService
    └── OpenAiService
```

Prompt construction is mode-aware through `AssistantPromptBuilder`.

## Logging

- Serilog
- Rolling log files

## Local Storage

- SQLite

## Dependency Injection

- Microsoft.Extensions.DependencyInjection

---

# High-Level Architecture

```text
Compact WPF Controller
       │
       ▼
Screen Capture Service
       │
       ▼
Change Detection
       │
       ▼
Windows OCR Service
       │
       ▼
AI Analysis Service
       │
       ▼
Overlay Recommendation Window
       │
       ▼
SQLite + Logs
```

---

# Solution Structure

```text
ManufacturingAiAssistant.sln

├── ManufacturingAiAssistant.App
├── ManufacturingAiAssistant.Core
├── ManufacturingAiAssistant.Infrastructure
└── ManufacturingAiAssistant.Storage
```

---

# Project Details

## ManufacturingAiAssistant.App

Responsibilities:

- Main WPF application
- Compact dark floating controller
- Overlay Window
- Settings Window
- Capture mode selection
- Assistant mode selection
- User instruction input
- Dependency Injection Startup

Contents:

```text
Views/
ViewModels/
App.xaml
MainWindow.xaml
OverlayWindow.xaml
```

---

## ManufacturingAiAssistant.Core

Responsibilities:

- Interfaces
- DTOs
- Domain Models

Interfaces:

```csharp
IScreenCaptureService
IOcrService
IAiAnalysisService
IOverlayService
ISettingsService
```

Models and enums:

```text
AssistantRequest
AiAnalysisResult
AppSettings
CaptureRegion
OcrResult

AssistantMode
CaptureMode
OverlayMode
```

---

## ManufacturingAiAssistant.Infrastructure

Responsibilities:

- Screen Capture
- OCR
- AI Integration

Services:

```text
ScreenCaptureService
WindowsOcrService
DeepSeekAiService
OpenAiService
AssistantPromptBuilder
```

---

## ManufacturingAiAssistant.Storage

Responsibilities:

- SQLite
- Configuration
- Logging

Tables:

```sql
AnalysisHistory
Settings
PromptTemplates
```

---

# Core Interfaces

```csharp
public interface IScreenCaptureService
{
    Task<byte[]> CaptureAsync(CaptureMode captureMode, CaptureRegion? customRegion = null);
}

public interface IOcrService
{
    Task<OcrResult> ExtractTextAsync(byte[] imageBytes);
}

public interface IAiAnalysisService
{
    Task<AiAnalysisResult> AnalyzeAsync(AssistantRequest request);
}

public interface IOverlayService
{
    void ShowAnalysis(AiAnalysisResult result);
}
```

---

# Data Models

## OCR Result

```csharp
public class OcrResult
{
    public string Text { get; set; }
    public double Confidence { get; set; }
}
```

## AI Result

```csharp
public class AiAnalysisResult
{
    public string Summary { get; set; }
    public string Recommendation { get; set; }
    public string Severity { get; set; }
}
```

## Assistant Request

```csharp
public class AssistantRequest
{
    public string ScreenText { get; set; }
    public AssistantMode Mode { get; set; }
    public string UserInstruction { get; set; }
}
```

---

# MVP Workflow

```text
Capture Screen
      │
      ▼
Detect Screen Change
      │
      ▼
Windows OCR
      │
      ▼
Extract Text
      │
      ▼
Send To AI
      │
      ▼
Receive Analysis
      │
      ▼
Show Overlay
```

Auto-capture skips OCR/AI when the screen is visually unchanged. If the image changes but OCR text is effectively the same, the app keeps the previous analysis and avoids a new AI call.

Manual Analyze always forces a fresh AI analysis.

---

# Assistant Mode Behavior

## Q&A Mode

Default assistant mode.

Rules:

- If user instruction targets a specific question, answer only that question.
- If one clear question is visible, answer it directly.
- If multiple questions are visible and no target is specified, answer them as a numbered list.
- If more than 5 questions are visible, answer only the first 5 unless user asks to answer all.
- Do not summarize unrelated content.
- Put final answer(s) in `recommendation`.
- Keep `summary` short.
- Do not expose reasoning or internal analysis.

## Manufacturing Mode

- Focus on operational issues, KPI changes, warnings, downtime, quality, and practical operator actions.

## Summarize Mode

- Summarize visible content clearly.
- Preserve important names, numbers, dates, decisions, and action items.

## Coding Mode

- Explain visible code or technical text.
- Identify possible bugs or risks.
- Suggest practical improvements.

## Debugging Mode

- Analyze visible errors, logs, stack traces, or broken behavior.
- Identify likely root cause and concrete fixes.

---

# Overlay Design

Display:

- Summary
- Recommendations
- Severity
- Timestamp

Behavior:

- Default: persistent overlay
- Adjustable: show only on new analysis or on demand
- Easily dismissible
- About 75% of available screen height
- Right-side, vertically centered layout
- Scrollable answer/recommendation body
- Excluded from screen capture to prevent self-OCR flicker

Example:

```text
Summary:
Line 3 OEE below target.

Recommendation:
Investigate feeder station.

Severity:
Warning
```

---

# Logging Strategy

Serilog

Location:

```text
Logs/
```

Files:

```text
app-yyyyMMdd.log
```

Events:

- Screen Capture
- OCR Results
- AI Requests
- AI Responses
- Errors

---

# Configuration

appsettings.json

```json
{
  "AIProvider": "DeepSeek",
  "DeepSeekApiKey": "",
  "OpenAiApiKey": "",
  "CaptureIntervalSeconds": 10,
  "CaptureMode": "EntireScreen", // EntireScreen or SelectedRegion
  "AssistantMode": "QuestionAnswer",
  "OverlayMode": "Persistent" // Persistent or Conditional
}
```

Runtime settings are saved to `settings.json` in the app output folder. API keys are encrypted before saving.

---

# Security

- API keys encrypted locally.
- No screenshots stored by default.
- Optional screenshot retention.
- User-controlled monitoring.
- No browser integration: capture visible pixels only, avoid browser process hooks or DOM inspection.
- App and overlay windows are excluded from screen capture using Windows display affinity where supported.

---

# Future Roadmap

## Version 2

- Dynamic overlay labels per assistant mode
- Assistant-mode-specific history fields
- Manufacturing rule engine
- KPI anomaly detection

## Version 3

- Licensing
- Multi-language support
- Historical trend analysis
- On-prem AI deployment
- True image/vision model support for detecting highlighted visual regions, not only OCR text

---

# Commercial Positioning

Product Name:

Asel Vision AI

Value Proposition:

- Adds AI capability to existing systems.
- No integration required.
- Works with legacy applications.
- General-purpose screen assistant for Q&A, summaries, coding, debugging, and manufacturing.
- Minimal deployment effort.

---

# Estimated MVP Timeline

Week 1
- Solution setup
- Screen capture

Week 2
- Windows OCR

Week 3
- DeepSeek/OpenAI integration

Week 4
- Overlay UI

Week 5
- SQLite
- Logging

Week 6
- Testing and packaging

---

# Development Log

- 2026-05-30: Created `ManufacturingAiAssistant.sln` and scaffolded WPF app + Core, Infrastructure, Storage projects.
- 2026-05-30: Added core interfaces, DTOs, enums, and application configuration.
- 2026-05-30: Implemented initial WPF UI (`MainWindow`, `OverlayWindow`), DI host startup, and overlay service.
- 2026-05-30: Added `ScreenCaptureService`, `WindowsOcrService`, `DeepSeekAiService`, `OpenAiService`, and `SettingsService`.
- 2026-05-30: Verified the solution builds successfully with `dotnet build ManufacturingAiAssistant.sln`.
- 2026-05-31: Implemented interactive region selection feature:
  - Created `CaptureRegion` struct in Core to avoid WPF dependency in Core project
  - Implemented `RegionSelectWindow.xaml` with full-screen transparent overlay and canvas-based rectangle drawing
  - Added `SelectRegionButton` event handler in MainWindow to open region selection dialog
  - Updated `IScreenCaptureService.CaptureAsync()` signature to accept optional `CaptureRegion? customRegion` parameter
  - Modified `ScreenCaptureService` to handle custom region capture with fallback to configured mode
  - Added `_selectedRegion` field and display in MainWindow to show selected region dimensions
  - Region selection triggered by mouse down/move/up with minimum 10×10 pixel validation
  - ESC key cancels region selection without saving
  - **Build Status**: Solution builds successfully with all 4 projects (Build succeeded in 1.6s)
- 2026-05-31: Rebranded user-facing app name to `Asel Vision AI`.
- 2026-05-31: Converted the main window into a compact dark floating controller with custom rounded shell, custom minimize/stop buttons, and expandable details panel.
- 2026-05-31: Added assistant modes: Q&A, Manufacturing, Summarize, Coding, and Debugging.
- 2026-05-31: Set default assistant mode to Q&A and default capture mode to Entire Screen.
- 2026-05-31: Added mode-aware prompt construction through `AssistantPromptBuilder`.
- 2026-05-31: Added Q&A-specific output behavior:
  - Answer targeted user instructions directly.
  - Answer one clear visible question directly.
  - Answer multiple visible questions as a numbered list.
  - Limit default multi-question answers to first 5 unless user asks for all.
  - Keep answers in `recommendation` and avoid internal reasoning text.
- 2026-05-31: Added optional user instruction/question input in the compact UI.
- 2026-05-31: Added capture mode dropdown in the main UI:
  - Entire Screen captures the full screen and ignores saved regions.
  - Region mode shows a locate button for selecting a screen area.
- 2026-05-31: Fixed region/full-screen behavior so switching back to Entire Screen no longer uses the previously selected region.
- 2026-05-31: Added visual/text change detection for auto-capture to avoid repeated AI calls when the screen has not changed.
- 2026-05-31: Added no-flicker capture behavior by excluding the main app and overlay windows from screen capture instead of hiding/showing them.
- 2026-05-31: Enlarged overlay to about 75% of available screen height and made answer content scrollable.
- 2026-05-31: Fixed startup/resource issues, settings async deadlock, auto-capture duplicate timer subscriptions, and real capture dimensions in history.
- 2026-05-31: Updated dropdown styling and binding for dark theme consistency.
