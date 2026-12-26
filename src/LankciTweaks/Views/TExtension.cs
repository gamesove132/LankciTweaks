using System.Windows.Data;
using System.Windows.Markup;
using LankciTweaks.Localization;

namespace LankciTweaks.Views;

/// <summary>{v:T key} — a translated text that updates when the language changes.</summary>
public sealed class TExtension(string key) : MarkupExtension
{
    public override object ProvideValue(IServiceProvider serviceProvider) =>
        new Binding($"[{key}]") { Source = Loc.Instance, Mode = BindingMode.OneWay }.ProvideValue(serviceProvider);
}
