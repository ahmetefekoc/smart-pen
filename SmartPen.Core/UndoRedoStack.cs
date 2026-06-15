namespace SmartPen.Core;

/// <summary>
/// Geri alma/yineleme stack'i
/// </summary>
public class UndoRedoStack<T>
{
    private readonly Stack<T> _undoStack = new();
    private readonly Stack<T> _redoStack = new();
    private int _maxSize = 1000;

    public int MaxSize
    {
        get => _maxSize;
        set
        {
            _maxSize = value;
            TrimStack(_undoStack, _maxSize);
        }
    }

    public bool CanUndo => _undoStack.Count > 0;
    public bool CanRedo => _redoStack.Count > 0;

    public void Push(T item)
    {
        _undoStack.Push(item);
        _redoStack.Clear();
        TrimStack(_undoStack, _maxSize);
    }

    public T? Undo()
    {
        if (!CanUndo) return default;
        
        var item = _undoStack.Pop();
        _redoStack.Push(item);
        return item;
    }

    public T? Redo()
    {
        if (!CanRedo) return default;
        
        var item = _redoStack.Pop();
        _undoStack.Push(item);
        return item;
    }

    public void Clear()
    {
        _undoStack.Clear();
        _redoStack.Clear();
    }

    private void TrimStack(Stack<T> stack, int maxSize)
    {
        if (stack.Count <= maxSize) return;
        
        var items = stack.Take(maxSize).ToList();
        stack.Clear();
        foreach (var item in items.AsEnumerable().Reverse())
        {
            stack.Push(item);
        }
    }
}
