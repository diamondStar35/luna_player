using WxSharp;

namespace LunaPlayer.UI.Controls;

internal sealed class VideoSurface(Window parent) : Panel(parent)
{
    public override bool AcceptsFocus() => false;
    public override bool AcceptsFocusFromKeyboard() => false;
}
