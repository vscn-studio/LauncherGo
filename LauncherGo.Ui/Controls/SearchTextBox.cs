using Avalonia.Controls;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Controls;

public sealed class SearchTextBox : TextBox
{
    protected override Type StyleKeyOverride => typeof(TextBox);

    public SearchTextBox() =>
        InnerLeftContent = new LucideIcon { Kind = LucideIconKind.Search, Size = 16, Opacity = 0.65, IsHitTestVisible = false };
}
