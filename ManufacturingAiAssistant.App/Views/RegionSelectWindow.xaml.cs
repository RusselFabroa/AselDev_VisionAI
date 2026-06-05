using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ManufacturingAiAssistant.App.Views
{
    public partial class RegionSelectWindow : Window
    {
        private Point _startPoint;
        private Point _currentPoint;
        private Rectangle? _selectionRectangle;
        private bool _isSelecting;
        public Rect SelectedRegion { get; private set; }

        public RegionSelectWindow()
        {
            InitializeComponent();
            Left = SystemParameters.VirtualScreenLeft;
            Top = SystemParameters.VirtualScreenTop;
            Width = SystemParameters.VirtualScreenWidth;
            Height = SystemParameters.VirtualScreenHeight;
            Background = new SolidColorBrush(Color.FromArgb(50, 0, 0, 0));
        }

        private void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            _isSelecting = true;
            _startPoint = e.GetPosition(SelectionCanvas);
            _currentPoint = _startPoint;

            if (_selectionRectangle != null)
            {
                SelectionCanvas.Children.Remove(_selectionRectangle);
            }

            _selectionRectangle = new Rectangle
            {
                Stroke = new SolidColorBrush(Colors.White),
                StrokeThickness = 2,
                Fill = new SolidColorBrush(Color.FromArgb(30, 0, 255, 0)),
                StrokeDashArray = new DoubleCollection { 5, 5 }
            };

            Canvas.SetLeft(_selectionRectangle, _startPoint.X);
            Canvas.SetTop(_selectionRectangle, _startPoint.Y);
            SelectionCanvas.Children.Add(_selectionRectangle);
        }

        private void Window_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_isSelecting || _selectionRectangle == null)
                return;

            _currentPoint = e.GetPosition(SelectionCanvas);

            double left = Math.Min(_startPoint.X, _currentPoint.X);
            double top = Math.Min(_startPoint.Y, _currentPoint.Y);
            double width = Math.Abs(_currentPoint.X - _startPoint.X);
            double height = Math.Abs(_currentPoint.Y - _startPoint.Y);

            Canvas.SetLeft(_selectionRectangle, left);
            Canvas.SetTop(_selectionRectangle, top);
            _selectionRectangle.Width = width;
            _selectionRectangle.Height = height;
        }

        private void Window_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isSelecting)
                return;

            _isSelecting = false;

            double left = Math.Min(_startPoint.X, _currentPoint.X);
            double top = Math.Min(_startPoint.Y, _currentPoint.Y);
            double width = Math.Abs(_currentPoint.X - _startPoint.X);
            double height = Math.Abs(_currentPoint.Y - _startPoint.Y);

            if (width > 10 && height > 10)
            {
                SelectedRegion = ToPhysicalScreenRect(new Rect(left, top, width, height));
                DialogResult = true;
            }

            Close();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                SelectedRegion = Rect.Empty;
                DialogResult = false;
                Close();
            }
        }

        private Rect ToPhysicalScreenRect(Rect logicalSelection)
        {
            var source = PresentationSource.FromVisual(this);
            if (source?.CompositionTarget == null)
            {
                return new Rect(
                    logicalSelection.Left + Left,
                    logicalSelection.Top + Top,
                    logicalSelection.Width,
                    logicalSelection.Height);
            }

            var topLeft = PointToScreen(new Point(logicalSelection.Left, logicalSelection.Top));
            var bottomRight = PointToScreen(new Point(logicalSelection.Right, logicalSelection.Bottom));

            return new Rect(
                Math.Min(topLeft.X, bottomRight.X),
                Math.Min(topLeft.Y, bottomRight.Y),
                Math.Abs(bottomRight.X - topLeft.X),
                Math.Abs(bottomRight.Y - topLeft.Y));
        }
    }
}
