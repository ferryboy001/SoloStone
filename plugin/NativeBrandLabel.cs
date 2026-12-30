using System;
using System.Linq;
using MiniJSON;
using UnityEngine;

// The always-on "SoloStone Offline Mod" label in the top-right corner (FpsCounterLayout.PlaceBrand), so the player can see at a glance
// that this is not retail. One IMGUI label drawn from the plugin's OnGUI, in every scene and match (mulligan, result screen and
// pack opening included), in the installer build too (OfflineProbe.OnGUI has no build-flavour conditional). It has no setting, takes
// no input (a Label never does) and touches no game state. The FPS label (NativeFpsCounter) sits directly under it when that
// option is on. The text extent is measured once per resolution, so a repaint allocates nothing.
// Every path fails closed: a draw error disables the label for the session with one warning, never throws into the frame.
internal static class NativeBrandLabel
{
    private static GUIStyle text, shadow;
    private static int styleSize;
    private static readonly GUIContent content = new GUIContent(BrandLabelText.Text);
    private static Vector2 extent;
    private static bool failed;
    private static FpsRect drawn;
    private static int drawnFrame = -100, drawnWidth, drawnHeight;

    // The rect drawn in this very frame (empty when the label was not drawn yet or failed): what the FPS label stacks under.
    internal static FpsRect PlacedThisFrame => drawnFrame == Time.frameCount ? drawn : default;

    // Called from OfflineProbe.OnGUI. Disabled in this fork so the top-right watermark is never drawn;
    // PlacedThisFrame stays empty so NativeFpsCounter sits directly in the corner.
    internal static void Draw()
    {
        return;
    }

    // Test control (state.brandLabel): the fixed text; `drawn`: a repaint in the last frames issued the label's draw call at the
    // current resolution (the call returned: not proof of pixels, so look at a screenshot); and where (normalized 1280x720,
    // top-left origin, like every ui rect and state.fpsCounter.screenRect).
    internal static JsonNode State()
    {
        int width = Screen.width, height = Screen.height;
        bool issued = !failed && Time.frameCount - drawnFrame <= 2 && drawnWidth == width && drawnHeight == height
            && FpsCounterLayout.OnScreen(drawn, width, height);
        var node = new JsonNode {
            { "text", BrandLabelText.Text }, { "failed", failed }, { "drawn", issued }, { "fontSize", (long)styleSize },
            { "screen", TestControlProtocol.List(new object[] { (long)width, (long)height }) }
        };
        node["screenRect"] = !issued ? null : TestControlProtocol.List(FpsCounterLayout.Normalized(drawn, width, height).Select(value => (object)Math.Round((double)value, 1)));
        return node;
    }
}
