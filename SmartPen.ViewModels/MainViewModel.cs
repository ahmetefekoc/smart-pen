using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartPen.Models;
using SmartPen.Services;
using System.Collections.ObjectModel;
using System.Windows.Media;

namespace SmartPen.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly IDrawingService _drawingService;

    [ObservableProperty]
    private DrawingTool _selectedTool = DrawingTool.Pen;

    [ObservableProperty]
    private Color _selectedColor = Colors.Black;

    [ObservableProperty]
    private double _selectedThickness = 3.0;

    [ObservableProperty]
    private double _selectedOpacity = 1.0;

    [ObservableProperty]
    private bool _isDarkTheme = false;

    [ObservableProperty]
    private bool _isToolbarCollapsed = false;

    [ObservableProperty]
    private bool _isFullScreen = false;

    [ObservableProperty]
    private DrawingPage? _currentPage;

    [ObservableProperty]
    private bool _canUndo;

    [ObservableProperty]
    private bool _canRedo;

    public ObservableCollection<DrawingPage> Pages { get; }
    public ObservableCollection<Color> QuickColors { get; }

    public MainViewModel(IDrawingService drawingService)
    {
        _drawingService = drawingService;
        Pages = _drawingService.CurrentProject.Pages;
        _currentPage = _drawingService.CurrentPage;

        QuickColors = new ObservableCollection<Color>
        {
            Colors.Black, Colors.White, Colors.Red, Colors.Blue,
            Colors.Green, Colors.Yellow, Colors.Orange, Colors.Purple,
            Colors.Pink, Colors.Brown, Colors.Gray, Colors.Cyan
        };

        UpdateUndoRedoState();
    }

    [RelayCommand]
    private void SelectTool(string toolName)
    {
        if (Enum.TryParse<DrawingTool>(toolName, out var tool))
        {
            SelectedTool = tool;
        }
    }

    [RelayCommand]
    private void SelectColor(Color color)
    {
        SelectedColor = color;
    }

    [RelayCommand]
    private void NewProject()
    {
        _drawingService.CreateNewProject();
        Pages.Clear();
        foreach (var page in _drawingService.CurrentProject.Pages)
        {
            Pages.Add(page);
        }
        CurrentPage = _drawingService.CurrentPage;
        UpdateUndoRedoState();
    }

    [RelayCommand]
    private async Task SaveProject()
    {
        // File dialog will be handled in View
        await Task.CompletedTask;
    }

    [RelayCommand]
    private async Task LoadProject()
    {
        // File dialog will be handled in View
        await Task.CompletedTask;
    }

    [RelayCommand]
    private void AddPage()
    {
        _drawingService.AddPage();
        CurrentPage = _drawingService.CurrentPage;
        UpdateUndoRedoState();
    }

    [RelayCommand]
    private void DeletePage(Guid pageId)
    {
        _drawingService.DeletePage(pageId);
        CurrentPage = _drawingService.CurrentPage;
        UpdateUndoRedoState();
    }

    [RelayCommand]
    private void DuplicatePage(Guid pageId)
    {
        _drawingService.DuplicatePage(pageId);
        CurrentPage = _drawingService.CurrentPage;
        UpdateUndoRedoState();
    }

    [RelayCommand]
    private void SelectPage(Guid pageId)
    {
        _drawingService.SetCurrentPage(pageId);
        CurrentPage = _drawingService.CurrentPage;
    }

    [RelayCommand]
    private void Undo()
    {
        _drawingService.Undo();
        UpdateUndoRedoState();
    }

    [RelayCommand]
    private void Redo()
    {
        _drawingService.Redo();
        UpdateUndoRedoState();
    }

    [RelayCommand]
    private void ToggleTheme()
    {
        IsDarkTheme = !IsDarkTheme;
    }

    [RelayCommand]
    private void ToggleToolbar()
    {
        IsToolbarCollapsed = !IsToolbarCollapsed;
    }

    [RelayCommand]
    private void ToggleFullScreen()
    {
        IsFullScreen = !IsFullScreen;
    }

    [RelayCommand]
    private void Clear()
    {
        if (CurrentPage != null)
        {
            CurrentPage.Strokes.Clear();
            UpdateUndoRedoState();
        }
    }

    [RelayCommand]
    private async Task ExportToPng()
    {
        // Export logic will be handled in View
        await Task.CompletedTask;
    }

    [RelayCommand]
    private async Task ExportToPdf()
    {
        // Export logic will be handled in View
        await Task.CompletedTask;
    }

    [RelayCommand]
    private async Task CaptureScreen()
    {
        // Screen capture logic will be handled in View
        await Task.CompletedTask;
    }

    public void AddStroke(DrawingStroke stroke)
    {
        _drawingService.AddStroke(stroke);
        UpdateUndoRedoState();
    }

    private void UpdateUndoRedoState()
    {
        CanUndo = _drawingService.CanUndo;
        CanRedo = _drawingService.CanRedo;
    }

    public void IncreaseThickness()
    {
        SelectedThickness = Math.Min(50, SelectedThickness + 1);
    }

    public void DecreaseThickness()
    {
        SelectedThickness = Math.Max(1, SelectedThickness - 1);
    }
}
