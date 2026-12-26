using LankciTweaks.Core;
using LankciTweaks.Models;
using LankciTweaks.Services;

namespace LankciTweaks.ViewModels;

/// <summary>Honest placeholder page for a module that is not built yet.</summary>
public sealed class ModulePageViewModel : ObservableObject
{
    private string _message = "";

    public ModulePageViewModel(ModuleInfo module, ISettingsLauncher launcher)
    {
        Module = module;
        OpenWindowsSettingsCommand = new RelayCommand(
            _ => Message = launcher.Open(module.WindowsSettingsUri!) ? "" : "Windows Settings could not be opened.",
            _ => module.WindowsSettingsUri is not null);
    }

    public ModuleInfo Module { get; }
    public bool HasWindowsSettings => Module.WindowsSettingsUri is not null;
    public string Message { get => _message; private set => SetProperty(ref _message, value); }
    public RelayCommand OpenWindowsSettingsCommand { get; }
}
