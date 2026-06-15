using SmartPen.Models;

namespace SmartPen.Services;

public interface IDrawingService
{
    Project CurrentProject { get; }
    DrawingPage? CurrentPage { get; }
    
    void CreateNewProject();
    Task SaveProjectAsync(string filePath);
    Task<Project?> LoadProjectAsync(string filePath);
    
    void AddPage();
    void DeletePage(Guid pageId);
    void DuplicatePage(Guid pageId);
    void SetCurrentPage(Guid pageId);
    
    void AddStroke(DrawingStroke stroke);
    void RemoveStroke(Guid strokeId);
    
    bool CanUndo { get; }
    bool CanRedo { get; }
    void Undo();
    void Redo();
    void ClearHistory();
}
