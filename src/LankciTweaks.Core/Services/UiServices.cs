using LankciTweaks.Core;

namespace LankciTweaks.Services;

public interface IDialogService
{
    /// <summary>Returns true only if the user explicitly confirms.</summary>
    bool Confirm(string title, string message, string confirmText);
}

/// <summary>One success or error banner shown above the current page.</summary>
public sealed class NotificationCenter : ObservableObject
{
    private string _message = "";
    private bool _isError;

    public NotificationCenter() => DismissCommand = new RelayCommand(_ => Message = "");

    public string Message
    {
        get => _message;
        private set { if (SetProperty(ref _message, value)) OnPropertyChanged(nameof(IsVisible)); }
    }
    public bool IsVisible => Message.Length > 0;
    public bool IsError { get => _isError; private set => SetProperty(ref _isError, value); }
    public RelayCommand DismissCommand { get; }

    public void Show(string message, bool success)
    {
        IsError = !success;
        Message = success ? message : Localization.Loc.T("common.failed", message);
    }
}

public interface IFileDialogs
{
    string? PickOpen();
    string? PickSave(string suggestedName);
}
