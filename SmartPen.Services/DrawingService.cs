using SmartPen.Core;
using SmartPen.Models;
using System.IO;
using System.Text.Json;

namespace SmartPen.Services;

public class DrawingService : IDrawingService
{
    private Project _currentProject;
    private DrawingPage? _currentPage;
    private readonly UndoRedoStack<DrawingAction> _undoRedoStack;

    public Project CurrentProject => _currentProject;
    public DrawingPage? CurrentPage => _currentPage;

    public bool CanUndo => _undoRedoStack.CanUndo;
    public bool CanRedo => _undoRedoStack.CanRedo;

    public DrawingService()
    {
        _currentProject = new Project();
        _undoRedoStack = new UndoRedoStack<DrawingAction>
        {
            MaxSize = Constants.MaxUndoSteps
        };
        
        // İlk sayfayı oluştur
        AddPage();
    }

    public void CreateNewProject()
    {
        _currentProject = new Project();
        _currentPage = null;
        _undoRedoStack.Clear();
        AddPage();
    }

    public async Task SaveProjectAsync(string filePath)
    {
        _currentProject.FilePath = filePath;
        _currentProject.ModifiedAt = DateTime.Now;
        
        var json = JsonSerializer.Serialize(_currentProject, new JsonSerializerOptions
        {
            WriteIndented = true
        });
        
        await File.WriteAllTextAsync(filePath, json);
    }

    public async Task<Project?> LoadProjectAsync(string filePath)
    {
        if (!File.Exists(filePath))
            return null;

        var json = await File.ReadAllTextAsync(filePath);
        var project = JsonSerializer.Deserialize<Project>(json);
        
        if (project != null)
        {
            _currentProject = project;
            _currentPage = _currentProject.Pages.FirstOrDefault();
            _undoRedoStack.Clear();
        }

        return project;
    }

    public void AddPage()
    {
        var page = new DrawingPage
        {
            Name = $"Sayfa {_currentProject.Pages.Count + 1}"
        };
        
        _currentProject.Pages.Add(page);
        _currentPage = page;
        
        var action = new DrawingAction
        {
            Type = ActionType.AddPage,
            Page = page
        };
        _undoRedoStack.Push(action);
    }

    public void DeletePage(Guid pageId)
    {
        var page = _currentProject.Pages.FirstOrDefault(p => p.Id == pageId);
        if (page == null || _currentProject.Pages.Count == 1)
            return;

        var index = _currentProject.Pages.IndexOf(page);
        _currentProject.Pages.Remove(page);
        
        if (_currentPage?.Id == pageId)
        {
            _currentPage = _currentProject.Pages[Math.Max(0, index - 1)];
        }

        var action = new DrawingAction
        {
            Type = ActionType.DeletePage,
            Page = page
        };
        _undoRedoStack.Push(action);
    }

    public void DuplicatePage(Guid pageId)
    {
        var page = _currentProject.Pages.FirstOrDefault(p => p.Id == pageId);
        if (page == null)
            return;

        var newPage = new DrawingPage
        {
            Name = $"{page.Name} (Kopya)",
            BackgroundImage = page.BackgroundImage
        };

        foreach (var stroke in page.Strokes)
        {
            newPage.Strokes.Add(new DrawingStroke
            {
                Tool = stroke.Tool,
                Points = new List<System.Windows.Point>(stroke.Points),
                Color = stroke.Color,
                Thickness = stroke.Thickness,
                Opacity = stroke.Opacity,
                StartPoint = stroke.StartPoint,
                EndPoint = stroke.EndPoint,
                Text = stroke.Text,
                FontFamily = stroke.FontFamily,
                FontSize = stroke.FontSize
            });
        }

        var index = _currentProject.Pages.IndexOf(page);
        _currentProject.Pages.Insert(index + 1, newPage);
        _currentPage = newPage;
    }

    public void SetCurrentPage(Guid pageId)
    {
        var page = _currentProject.Pages.FirstOrDefault(p => p.Id == pageId);
        if (page != null)
        {
            _currentPage = page;
        }
    }

    public void AddStroke(DrawingStroke stroke)
    {
        if (_currentPage == null)
            return;

        _currentPage.Strokes.Add(stroke);
        _currentPage.ModifiedAt = DateTime.Now;

        var action = new DrawingAction
        {
            Type = ActionType.AddStroke,
            Stroke = stroke,
            PageId = _currentPage.Id
        };
        _undoRedoStack.Push(action);
    }

    public void RemoveStroke(Guid strokeId)
    {
        if (_currentPage == null)
            return;

        var stroke = _currentPage.Strokes.FirstOrDefault(s => s.Id == strokeId);
        if (stroke == null)
            return;

        _currentPage.Strokes.Remove(stroke);
        _currentPage.ModifiedAt = DateTime.Now;

        var action = new DrawingAction
        {
            Type = ActionType.RemoveStroke,
            Stroke = stroke,
            PageId = _currentPage.Id
        };
        _undoRedoStack.Push(action);
    }

    public void Undo()
    {
        var action = _undoRedoStack.Undo();
        if (action == null)
            return;

        ExecuteUndoAction(action);
    }

    public void Redo()
    {
        var action = _undoRedoStack.Redo();
        if (action == null)
            return;

        ExecuteRedoAction(action);
    }

    public void ClearHistory()
    {
        _undoRedoStack.Clear();
    }

    private void ExecuteUndoAction(DrawingAction action)
    {
        switch (action.Type)
        {
            case ActionType.AddStroke:
                if (action.Stroke != null)
                {
                    var page = _currentProject.Pages.FirstOrDefault(p => p.Id == action.PageId);
                    page?.Strokes.Remove(action.Stroke);
                }
                break;

            case ActionType.RemoveStroke:
                if (action.Stroke != null)
                {
                    var page = _currentProject.Pages.FirstOrDefault(p => p.Id == action.PageId);
                    page?.Strokes.Add(action.Stroke);
                }
                break;

            case ActionType.AddPage:
                if (action.Page != null)
                {
                    _currentProject.Pages.Remove(action.Page);
                }
                break;

            case ActionType.DeletePage:
                if (action.Page != null)
                {
                    _currentProject.Pages.Add(action.Page);
                }
                break;
        }
    }

    private void ExecuteRedoAction(DrawingAction action)
    {
        switch (action.Type)
        {
            case ActionType.AddStroke:
                if (action.Stroke != null)
                {
                    var page = _currentProject.Pages.FirstOrDefault(p => p.Id == action.PageId);
                    page?.Strokes.Add(action.Stroke);
                }
                break;

            case ActionType.RemoveStroke:
                if (action.Stroke != null)
                {
                    var page = _currentProject.Pages.FirstOrDefault(p => p.Id == action.PageId);
                    page?.Strokes.Remove(action.Stroke);
                }
                break;

            case ActionType.AddPage:
                if (action.Page != null)
                {
                    _currentProject.Pages.Add(action.Page);
                }
                break;

            case ActionType.DeletePage:
                if (action.Page != null)
                {
                    _currentProject.Pages.Remove(action.Page);
                }
                break;
        }
    }
}

internal class DrawingAction
{
    public ActionType Type { get; set; }
    public DrawingStroke? Stroke { get; set; }
    public DrawingPage? Page { get; set; }
    public Guid PageId { get; set; }
}

internal enum ActionType
{
    AddStroke,
    RemoveStroke,
    AddPage,
    DeletePage
}
