using SmartPen.Models;
using SmartPen.ViewModels;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace SmartPen.UI;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private bool _isDrawing;
    private WpfPoint _lastPoint;
    private DrawingStroke? _currentStroke;
    private readonly List<UIElement> _currentElements = new();

    private bool _isToolbarDragging;
    private WpfPoint _toolbarDragStart;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;
        KeyDown += MainWindow_KeyDown;
        Loaded += (_, _) =>
            Toolbar.Measure(new WpfSize(double.PositiveInfinity, double.PositiveInfinity));
    }

    private void MainWindow_KeyDown(object sender, WpfKeyEventArgs e)
    {
        if (Keyboard.Modifiers == ModifierKeys.Control)
        {
            switch (e.Key)
            {
                case Key.Z: _viewModel.UndoCommand.Execute(null); RedrawCanvas(); e.Handled = true; break;
                case Key.Y: _viewModel.RedoCommand.Execute(null); RedrawCanvas(); e.Handled = true; break;
            }
        }
        else
        {
            switch (e.Key)
            {
                case Key.P: _viewModel.SelectedTool = DrawingTool.Pen;         e.Handled = true; break;
                case Key.H: _viewModel.SelectedTool = DrawingTool.Highlighter; e.Handled = true; break;
                case Key.E: _viewModel.SelectedTool = DrawingTool.Eraser;      e.Handled = true; break;
                case Key.T: _viewModel.SelectedTool = DrawingTool.Text;        e.Handled = true; break;
                case Key.OemPlus:
                case Key.Add:
                    _viewModel.IncreaseThickness();
                    ThicknessSlider.Value = _viewModel.SelectedThickness;
                    e.Handled = true;
                    break;
                case Key.OemMinus:
                case Key.Subtract:
                    _viewModel.DecreaseThickness();
                    ThicknessSlider.Value = _viewModel.SelectedThickness;
                    e.Handled = true;
                    break;
            }
        }
    }

    private void Canvas_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) return;
        _isDrawing = true;
        _lastPoint = e.GetPosition(DrawingCanvas);
        _currentStroke = new DrawingStroke
        {
            Tool = _viewModel.SelectedTool,
            Color = _viewModel.SelectedColor,
            Thickness = _viewModel.SelectedThickness,
            Opacity = _viewModel.SelectedTool == DrawingTool.Highlighter
                ? 0.4 : _viewModel.SelectedOpacity
        };
        _currentStroke.Points.Add(_lastPoint);
        DrawingCanvas.CaptureMouse();
    }

    private void Canvas_MouseMove(object sender, WpfMouseEventArgs e)
    {
        if (!_isDrawing || _currentStroke == null) return;
        WpfPoint cur = e.GetPosition(DrawingCanvas);
        _currentStroke.Points.Add(cur);
        DrawStrokePreview(_lastPoint, cur);
        _lastPoint = cur;
    }

    private void Canvas_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDrawing || _currentStroke == null) return;
        _isDrawing = false;
        DrawingCanvas.ReleaseMouseCapture();
        _viewModel.AddStroke(_currentStroke);
        ClearPreview();
        RedrawCanvas();
        _currentStroke = null;
    }

    private void DrawStrokePreview(WpfPoint start, WpfPoint end)
    {
        if (_currentStroke == null) return;
        var line = new Line
        {
            X1 = start.X, Y1 = start.Y, X2 = end.X, Y2 = end.Y,
            Stroke = new SolidColorBrush(_currentStroke.Color),
            StrokeThickness = _currentStroke.Thickness,
            Opacity = _currentStroke.Opacity,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap   = PenLineCap.Round
        };
        _currentElements.Add(line);
        DrawingCanvas.Children.Add(line);
    }

    private void ClearPreview()
    {
        foreach (var el in _currentElements)
            DrawingCanvas.Children.Remove(el);
        _currentElements.Clear();
    }

    private void RedrawCanvas()
    {
        DrawingCanvas.Children.Clear();
        if (_viewModel.CurrentPage == null) return;
        foreach (var stroke in _viewModel.CurrentPage.Strokes)
            DrawStroke(stroke);
    }

    private void DrawStroke(DrawingStroke stroke)
    {
        if (stroke.Points.Count < 2) return;
        for (int i = 0; i < stroke.Points.Count - 1; i++)
        {
            var line = new Line
            {
                X1 = stroke.Points[i].X,     Y1 = stroke.Points[i].Y,
                X2 = stroke.Points[i + 1].X, Y2 = stroke.Points[i + 1].Y,
                Stroke = new SolidColorBrush(stroke.Color),
                StrokeThickness = stroke.Thickness,
                Opacity = stroke.Opacity,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap   = PenLineCap.Round
            };
            DrawingCanvas.Children.Add(line);
        }
    }

    private void SelectTool_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button btn || btn.Tag is not string toolName) return;
        if (Enum.TryParse<DrawingTool>(toolName, out var tool))
            _viewModel.SelectedTool = tool;
    }

    private void SelectColor_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button btn || btn.Tag is not string colorName) return;
        var color = (WpfColor)System.Windows.Media.ColorConverter.ConvertFromString(colorName);
        _viewModel.SelectedColor = color;
        SelectedColorBrush.Color = color;
    }

    private void Undo_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.UndoCommand.Execute(null); RedrawCanvas();
    }

    private void Redo_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.RedoCommand.Execute(null); RedrawCanvas();
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        var r = WpfMessageBox.Show("Tüm çizimleri silmek istediğinizden emin misiniz?",
            "Temizle", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (r == MessageBoxResult.Yes)
        {
            _viewModel.ClearCommand.Execute(null);
            RedrawCanvas();
        }
    }

    private void AddPage_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.AddPageCommand.Execute(null);
        RedrawCanvas();
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void Toolbar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) return;
        _isToolbarDragging = true;
        _toolbarDragStart  = e.GetPosition(this);
        Toolbar.CaptureMouse();
    }

    private void Toolbar_MouseMove(object sender, WpfMouseEventArgs e)
    {
        if (!_isToolbarDragging) return;
        WpfPoint cur = e.GetPosition(this);
        double dx = cur.X - _toolbarDragStart.X;
        double dy = cur.Y - _toolbarDragStart.Y;
        var m = Toolbar.Margin;
        Toolbar.Margin = new Thickness(m.Left + dx, m.Top + dy, m.Right, m.Bottom);
        _toolbarDragStart = cur;
    }

    private void Toolbar_MouseUp(object sender, MouseButtonEventArgs e)
    {
        _isToolbarDragging = false;
        Toolbar.ReleaseMouseCapture();
    }
}
