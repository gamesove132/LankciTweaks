using System.Linq;
using System.Windows;
using LankciTweaks.Services;

namespace LankciTweaks.Views;

public sealed class DialogService : IDialogService
{
    public bool Confirm(string title, string message, string confirmText)
    {
        var dialog = new ConfirmDialog(title, message, confirmText);
        // The main window may be hidden in the tray.
        var owner = Application.Current.Windows.OfType<MainWindow>().FirstOrDefault(w => w.IsVisible);
        if (owner is not null) dialog.Owner = owner;
        else
        {
            dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            dialog.Topmost = true;
        }
        return dialog.ShowDialog() == true;
    }
}
