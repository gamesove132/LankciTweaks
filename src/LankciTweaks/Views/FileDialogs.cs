using LankciTweaks.Services;
using Microsoft.Win32;

namespace LankciTweaks.Views;

public sealed class FileDialogs : IFileDialogs
{
    private const string Filter = "JSON|*.json";

    public string? PickOpen()
    {
        var dialog = new OpenFileDialog { Filter = Filter };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? PickSave(string suggestedName)
    {
        // Profile names are free text, so characters that are not valid in file names are replaced.
        var name = string.Join("_", suggestedName.Split(System.IO.Path.GetInvalidFileNameChars()));
        var dialog = new SaveFileDialog { Filter = Filter, FileName = name };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
