using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Text.RegularExpressions;
using ManufacturingAiAssistant.App.Services;
using ManufacturingAiAssistant.Core.Models;

namespace ManufacturingAiAssistant.App.Views;

public partial class OverlayWindow : Window
{
    public OverlayWindow()
    {
        InitializeComponent();
        SizeAndPositionOverlay();
        SourceInitialized += (_, _) => WindowCaptureExclusion.Enable(this);
    }

    public void UpdateResult(AiAnalysisResult result)
    {
        SummaryText.Text = string.IsNullOrWhiteSpace(result.Summary) ? "No summary available." : result.Summary;
        var recommendation = string.IsNullOrWhiteSpace(result.Recommendation) ? "No recommendation available." : result.Recommendation;
        var snippet = ExtractSnippet(recommendation);
        RecommendationText.Text = snippet == null ? recommendation : RemoveSnippet(recommendation, snippet);
        SnippetText.Text = snippet ?? string.Empty;
        SnippetPanel.Visibility = snippet == null ? Visibility.Collapsed : Visibility.Visible;

        SeverityText.Text = string.IsNullOrWhiteSpace(result.Severity) ? "Info" : result.Severity;
        SeverityText.Foreground = result.Severity switch
        {
            "Critical" => new SolidColorBrush(Color.FromRgb(239, 68, 68)),
            "Warning" => new SolidColorBrush(Color.FromRgb(251, 191, 36)),
            _ => new SolidColorBrush(Color.FromRgb(52, 211, 153))
        };

        TimestampText.Text = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
    }

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Hide();
    }

    private void SizeAndPositionOverlay()
    {
        var workArea = SystemParameters.WorkArea;
        Height = Math.Max(360, workArea.Height * 0.75);
        Left = workArea.Right - Width - 24;
        Top = workArea.Top + Math.Max(24, (workArea.Height - Height) / 2);
    }

    private static string? ExtractSnippet(string text)
    {
        var fenced = Regex.Match(text, "```(?:[A-Za-z0-9_+#.-]+)?\\s*(.*?)```", RegexOptions.Singleline);
        if (fenced.Success)
        {
            return fenced.Groups[1].Value.Trim();
        }

        var lines = text.Replace("\r\n", "\n").Split('\n');
        var codeLines = lines
            .Where(line => IsCodeLikeLine(line))
            .Select(line => line.TrimEnd())
            .ToList();

        return codeLines.Count >= 3 ? string.Join(Environment.NewLine, codeLines).Trim() : null;
    }

    private static string RemoveSnippet(string text, string snippet)
    {
        var withoutFence = Regex.Replace(text, "```(?:[A-Za-z0-9_+#.-]+)?\\s*.*?```", string.Empty, RegexOptions.Singleline).Trim();
        if (!string.IsNullOrWhiteSpace(withoutFence) && withoutFence != text.Trim())
        {
            return withoutFence;
        }

        return text.Trim().Equals(snippet.Trim(), StringComparison.Ordinal)
            ? "Generated snippet:"
            : text.Trim();
    }

    private static bool IsCodeLikeLine(string line)
    {
        var trimmed = line.Trim();
        if (trimmed.Length < 3)
        {
            return false;
        }

        return trimmed.Contains(';')
            || trimmed.Contains('{')
            || trimmed.Contains('}')
            || trimmed.StartsWith("public ", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("private ", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("function ", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("def ", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("const ", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("let ", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("var ", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("SELECT ", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("UPDATE ", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("INSERT ", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("DELETE ", StringComparison.OrdinalIgnoreCase)
            || trimmed.Contains("=>")
            || trimmed.Contains(" = ");
    }
}
