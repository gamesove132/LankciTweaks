namespace LankciTweaks.ViewModels;

/// <summary>Pages that re-read system state when shown or when Windows settings change.</summary>
public interface IRefreshable { void Refresh(); }
