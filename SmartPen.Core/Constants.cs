namespace SmartPen.Core;

public static class Constants
{
    public const string AppName = "SmartPen Classroom";
    public const string Version = "1.0.0";
    public const string FileExtension = ".spen";
    public const string FileFilter = "SmartPen Dosyası (*.spen)|*.spen|Tüm Dosyalar (*.*)|*.*";
    
    public const int TargetFps = 60;
    public const double MinThickness = 1.0;
    public const double MaxThickness = 50.0;
    public const double MinOpacity = 0.1;
    public const double MaxOpacity = 1.0;
    
    public const int MaxUndoSteps = 1000;
    public const int MaxPages = 100;
}
