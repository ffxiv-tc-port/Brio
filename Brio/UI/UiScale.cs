using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;
using System.Numerics;

namespace Brio.UI;

/// <summary>出廠字級（16 px）下的設計像素換成目前字級的像素。</summary>
/// <remarks>
/// GetFontSize() 已含全域縮放，不再乘 GlobalScale；只在繪製中（含 PreDraw）呼叫。
/// Dalamud 的 IconFont 與預設字型同字級建置，推 IconFont 時算出的值相同。
/// </remarks>
public static class UiScale
{
    // Dalamud 出廠字級；不用 UiBuilder.DefaultFontSizePx：那是使用者改過的字級，當分母會抵銷放大。
    private const float FactoryFontSizePx = 16f;

    public static float Factor => ImGui.GetFontSize() / FactoryFontSizePx;

    public static float Px(float designPixels) => designPixels * Factor;

    public static Vector2 Px(Vector2 designPixels) => designPixels * Factor;

    /// <summary>給 Dalamud Window 的 Size／SizeConstraints：Window 套用時會再乘 GlobalScale，先除掉。</summary>
    public static Vector2 WindowPx(Vector2 designPixels) => designPixels * (Factor / ImGuiHelpers.GlobalScale);

    public static Window.WindowSizeConstraints WindowConstraints(Vector2 min, Vector2 max)
        => new() { MinimumSize = WindowPx(min), MaximumSize = WindowPx(max) };
}
