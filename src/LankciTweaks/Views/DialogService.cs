using System.Linq;
using System.Windows;
using LankciTweaks.Services;

namespace LankciTweaks.Views;

public sealed class DialogService : IDialogService
{
    public bool Confirm(string title, string message, string confirmText)
    {
        var dialog = new ConfirmDialog(title, message, confirmText)
        {
            Owner = Application.Current.Windows.OfType<MainWindow>().FirstOrDefault()
        };
        return dialog.ShowDialog() == true;
    }
}
