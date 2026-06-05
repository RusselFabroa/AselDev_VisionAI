using System;
using System.Windows;
using System.Windows.Input;
using ManufacturingAiAssistant.App.Services;
using ManufacturingAiAssistant.App.ViewModels;

namespace ManufacturingAiAssistant.App;

public partial class MainWindow : Window
{
    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;

        MouseLeftButtonDown += OnWindowMouseLeftButtonDown;

        SourceInitialized += (_, _) =>
        {
            WindowCaptureExclusion.Enable(this);
            PositionAtTopOfScreen();
        };
    }

    private void OnWindowMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void PositionAtTopOfScreen()
    {
        var workArea = SystemParameters.WorkArea;
        Width = 730;
        Left = workArea.Left + Math.Max(0, (workArea.Width - Width) / 2);
        Top = workArea.Top + 8;
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Application.Current.Shutdown();
    }
}
