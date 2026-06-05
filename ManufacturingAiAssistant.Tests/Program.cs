using System.Drawing;
using ManufacturingAiAssistant.Core.Enums;
using ManufacturingAiAssistant.Core.Models;
using ManufacturingAiAssistant.Infrastructure.Services;
using ManufacturingAiAssistant.Storage.Data;
using ManufacturingAiAssistant.Storage.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var tests = new List<(string Name, Func<Task> Run)>
{
    ("AppSettings defaults to Q&A", TestAppSettingsDefault),
    ("AI parser accepts fenced JSON", TestFencedJsonParsing),
    ("AI parser extracts embedded JSON", TestEmbeddedJsonParsing),
    ("Prompt builder supports General Analyzer fallback", TestGeneralAnalyzerPrompt),
    ("SettingsService loads appsettings on first run", TestFirstRunSettings),
    ("Screen capture region is clamped", TestRegionClamping),
    ("Off-screen region falls back safely", TestOffScreenRegionFallback),
    ("Existing history schema is upgraded", TestHistorySchemaUpgrade)
};

var failures = new List<string>();

foreach (var test in tests)
{
    try
    {
        await test.Run();
        Console.WriteLine($"PASS {test.Name}");
    }
    catch (Exception ex)
    {
        failures.Add($"{test.Name}: {ex}");
        Console.WriteLine($"FAIL {test.Name}: {ex}");
    }
}

if (failures.Count > 0)
{
    Console.WriteLine();
    Console.WriteLine("Failed tests:");
    foreach (var failure in failures)
    {
        Console.WriteLine($"- {failure}");
    }
    return 1;
}

Console.WriteLine();
Console.WriteLine("All backend checks passed.");
return 0;

static Task TestAppSettingsDefault()
{
    var settings = new AppSettings();
    AssertEqual(AssistantMode.QuestionAnswer, settings.AssistantMode);
    return Task.CompletedTask;
}

static Task TestFencedJsonParsing()
{
    var result = AiResponseParser.Parse("""
        ```json
        {"summary":"Done","severity":"warning","recommendation":"Check line 1"}
        ```
        """);

    AssertEqual("Done", result.Summary);
    AssertEqual("Warning", result.Severity);
    AssertEqual("Check line 1", result.Recommendation);
    return Task.CompletedTask;
}

static Task TestEmbeddedJsonParsing()
{
    var result = AiResponseParser.Parse("""
        Here is the answer:
        {"summary":"Question answered.","severity":"Info","recommendation":"Use Q&A mode."}
        Done.
        """);

    AssertEqual("Question answered.", result.Summary);
    AssertEqual("Info", result.Severity);
    AssertEqual("Use Q&A mode.", result.Recommendation);
    return Task.CompletedTask;
}

static Task TestGeneralAnalyzerPrompt()
{
    var prompt = AssistantPromptBuilder.BuildSystemPrompt(AssistantMode.GeneralAnalyzer);
    AssertTrue(prompt.Contains("General Analyzer mode", StringComparison.Ordinal), "General Analyzer prompt should be available.");
    return Task.CompletedTask;
}

static async Task TestFirstRunSettings()
{
    var folder = Path.GetFullPath(Path.Combine(
        Directory.GetCurrentDirectory(),
        "TestArtifacts",
        "settings-test-" + Guid.NewGuid().ToString("N")));
    Directory.CreateDirectory(folder);
    var appSettingsPath = Path.Combine(folder, "appsettings.json");

    try
    {
        await File.WriteAllTextAsync(appSettingsPath, """
            {
              "AIProvider": "OpenAI",
              "DeepSeekModel": "deepseek-v4-pro",
              "OpenAiModel": "gpt-4o-mini",
              "CaptureIntervalSeconds": 7,
              "CaptureMode": "SelectedRegion",
              "AssistantMode": "Coding",
              "OverlayMode": "Conditional"
            }
            """);

        var service = new SettingsService(folder);
        var settings = await service.GetSettingsAsync();

        AssertEqual("OpenAI", settings.AIProvider);
        AssertEqual("deepseek-v4-pro", settings.DeepSeekModel);
        AssertEqual(7, settings.CaptureIntervalSeconds);
        AssertEqual(CaptureMode.SelectedRegion, settings.CaptureMode);
        AssertEqual(AssistantMode.Coding, settings.AssistantMode);
        AssertEqual(OverlayMode.Conditional, settings.OverlayMode);
        AssertTrue(File.Exists(Path.Combine(folder, "settings.json")), "settings.json should be created on first run.");
    }
    finally
    {
        TryDeleteDirectory(folder);
    }
}

static Task TestRegionClamping()
{
    var bounds = new Rectangle(0, 0, 1920, 1080);
    var region = new CaptureRegion(1800, 900, 500, 300);
    var resolved = ScreenCaptureService.ResolveCaptureRectangle(CaptureMode.SelectedRegion, bounds, region);

    AssertEqual(new Rectangle(1800, 900, 120, 180), resolved);
    return Task.CompletedTask;
}

static Task TestOffScreenRegionFallback()
{
    var bounds = new Rectangle(0, 0, 1920, 1080);
    var region = new CaptureRegion(2500, 1200, 300, 200);
    var resolved = ScreenCaptureService.ResolveCaptureRectangle(CaptureMode.SelectedRegion, bounds, region);

    AssertTrue(resolved.Width > 0, "Fallback width should be positive.");
    AssertTrue(resolved.Height > 0, "Fallback height should be positive.");
    AssertTrue(bounds.Contains(resolved), "Fallback region should stay inside screen bounds.");
    return Task.CompletedTask;
}

static async Task TestHistorySchemaUpgrade()
{
    await using var connection = new SqliteConnection("Data Source=:memory:");
    await connection.OpenAsync();

    var options = new DbContextOptionsBuilder<AssistantDbContext>()
        .UseSqlite(connection)
        .Options;

    await using (var db = new AssistantDbContext(options))
    {
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE AnalysisHistory (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                OcrText TEXT NOT NULL,
                OcrConfidence REAL NOT NULL,
                Summary TEXT NOT NULL,
                Recommendation TEXT NOT NULL,
                Severity TEXT NOT NULL,
                AiProvider TEXT NOT NULL,
                CaptureMode TEXT NOT NULL,
                CaptureWidth INTEGER NOT NULL,
                CaptureHeight INTEGER NOT NULL,
                Timestamp TEXT NOT NULL
            );
            """);
    }

    await using (var db = new AssistantDbContext(options))
    {
        db.EnsureCompatibleSchema();
    }

    await using (var db = new AssistantDbContext(options))
    {
        var columns = await db.Database
            .SqlQueryRaw<string>("SELECT name AS Value FROM pragma_table_info('AnalysisHistory');")
            .ToListAsync();

        AssertTrue(columns.Contains("AssistantMode"), "AssistantMode column should be added.");
        AssertTrue(columns.Contains("UserInstruction"), "UserInstruction column should be added.");
        AssertTrue(columns.Contains("ContextPartCount"), "ContextPartCount column should be added.");
        AssertTrue(columns.Contains("OcrWordCount"), "OcrWordCount column should be added.");
        AssertTrue(columns.Contains("OcrLineCount"), "OcrLineCount column should be added.");
        AssertTrue(columns.Contains("OcrLanguageTag"), "OcrLanguageTag column should be added.");
    }
}

static void AssertEqual<T>(T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
    {
        throw new InvalidOperationException($"Expected '{expected}', got '{actual}'.");
    }
}

static void AssertTrue(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}

static void TryDeleteDirectory(string folder)
{
    if (!Directory.Exists(folder))
    {
        return;
    }

    try
    {
        foreach (var file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        Directory.Delete(folder, recursive: true);
    }
    catch
    {
        // Test cleanup should not mask the behavior being verified.
    }
}
