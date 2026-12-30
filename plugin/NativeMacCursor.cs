using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

// Fixes the oversized glove cursor on macOS Retina displays: Hearthstone's macOS build hardcodes
// PegCursor.SetCursorFromCurrentMode to always use the 64x64 textures, which Unity renders at 64pt (2x too large).
// Switches to the built-in 32x32 cursor textures and matching hotspots, falling back to 64x64 if any is missing.
internal static class NativeMacCursor
{
    private static ManualLogSource log;
    private static bool loggedSizes;

    private static FieldInfo currentModeField;
    private static FieldInfo upTex, upHot, upTex64, upHot64;
    private static FieldInfo downTex, downHot, downTex64, downHot64;
    private static FieldInfo dragTex, dragHot, dragTex64, dragHot64;
    private static FieldInfo waitTex, waitHot, waitTex64, waitHot64;
    private static FieldInfo waitDownTex, waitDownHot, waitDownTex64, waitDownHot64;
    private static FieldInfo leftTex, leftHot, leftTex64, leftHot64;
    private static FieldInfo rightTex, rightHot, rightTex64, rightHot64;
    private static FieldInfo upArrTex, upArrHot, upArrTex64, upArrHot64;
    private static FieldInfo downArrTex, downArrHot, downArrTex64, downArrHot64;
    private static FieldInfo targetTex, targetHot, targetTex64, targetHot64;
    private static FieldInfo targetValidTex, targetValidHot, targetValidTex64, targetValidHot64;

    internal static void Initialize(Harmony harmony, ManualLogSource logger)
    {
        if (Application.platform != RuntimePlatform.OSXPlayer) return;
        log = logger;
        try
        {
            Type t = typeof(PegCursor);
            MethodInfo method = AccessTools.Method(t, "SetCursorFromCurrentMode", Type.EmptyTypes);
            if (method == null)
            {
                log?.LogWarning("MAC_CURSOR PegCursor.SetCursorFromCurrentMode not found");
                return;
            }

            currentModeField = AccessTools.Field(t, "m_currentMode");
            upTex = AccessTools.Field(t, "m_cursorUp");
            upHot = AccessTools.Field(t, "m_cursorUpHotspot");
            upTex64 = AccessTools.Field(t, "m_cursorUp64");
            upHot64 = AccessTools.Field(t, "m_cursorUpHotspot64");

            downTex = AccessTools.Field(t, "m_cursorDown");
            downHot = AccessTools.Field(t, "m_cursorDownHotspot");
            downTex64 = AccessTools.Field(t, "m_cursorDown64");
            downHot64 = AccessTools.Field(t, "m_cursorDownHotspot64");

            dragTex = AccessTools.Field(t, "m_cursorDrag");
            dragHot = AccessTools.Field(t, "m_cursorDragHotspot");
            dragTex64 = AccessTools.Field(t, "m_cursorDrag64");
            dragHot64 = AccessTools.Field(t, "m_cursorDragHotspot64");

            waitTex = AccessTools.Field(t, "m_cursorWaiting");
            waitHot = AccessTools.Field(t, "m_cursorWaitingHotspot");
            waitTex64 = AccessTools.Field(t, "m_cursorWaiting64");
            waitHot64 = AccessTools.Field(t, "m_cursorWaitingHotspot64");

            waitDownTex = AccessTools.Field(t, "m_cursorWaitingDown");
            waitDownHot = AccessTools.Field(t, "m_cursorWaitingDownHotspot");
            waitDownTex64 = AccessTools.Field(t, "m_cursorWaitingDown64");
            waitDownHot64 = AccessTools.Field(t, "m_cursorWaitingDownHotspot64");

            leftTex = AccessTools.Field(t, "m_leftArrow");
            leftHot = AccessTools.Field(t, "m_leftArrowHotspot");
            leftTex64 = AccessTools.Field(t, "m_leftArrow64");
            leftHot64 = AccessTools.Field(t, "m_leftArrowHotspot64");

            rightTex = AccessTools.Field(t, "m_rightArrow");
            rightHot = AccessTools.Field(t, "m_rightArrowHotspot");
            rightTex64 = AccessTools.Field(t, "m_rightArrow64");
            rightHot64 = AccessTools.Field(t, "m_rightArrowHotspot64");

            upArrTex = AccessTools.Field(t, "m_upArrow");
            upArrHot = AccessTools.Field(t, "m_upArrowHotspot");
            upArrTex64 = AccessTools.Field(t, "m_upArrow64");
            upArrHot64 = AccessTools.Field(t, "m_upArrowHotspot64");

            downArrTex = AccessTools.Field(t, "m_downArrow");
            downArrHot = AccessTools.Field(t, "m_downArrowHotspot");
            downArrTex64 = AccessTools.Field(t, "m_downArrow64");
            downArrHot64 = AccessTools.Field(t, "m_downArrowHotspot64");

            targetTex = AccessTools.Field(t, "m_target");
            targetHot = AccessTools.Field(t, "m_targetHotspot");
            targetTex64 = AccessTools.Field(t, "m_target64");
            targetHot64 = AccessTools.Field(t, "m_targetHotspot64");

            targetValidTex = AccessTools.Field(t, "m_targetValid");
            targetValidHot = AccessTools.Field(t, "m_targetValidHotspot");
            targetValidTex64 = AccessTools.Field(t, "m_targetValid64");
            targetValidHot64 = AccessTools.Field(t, "m_targetValidHotspot64");

            harmony.Patch(method, prefix: new HarmonyMethod(typeof(NativeMacCursor), nameof(UseStandardCursorPrefix)));
            log?.LogInfo("MAC_CURSOR patched PegCursor.SetCursorFromCurrentMode");
        }
        catch (Exception ex)
        {
            log?.LogWarning("MAC_CURSOR skipped: " + ex.Message);
        }
    }

    private static bool UseStandardCursorPrefix(object __instance)
    {
        try
        {
            if (__instance == null || currentModeField == null) return true;

            if (!loggedSizes)
            {
                loggedSizes = true;
                var u32 = upTex?.GetValue(__instance) as Texture2D;
                var u64 = upTex64?.GetValue(__instance) as Texture2D;
                string s32 = u32 != null ? (u32.width + "x" + u32.height) : "null";
                string s64 = u64 != null ? (u64.width + "x" + u64.height) : "null";
                log?.LogInfo("MAC_CURSOR cursorUp=" + s32 + " cursorUp64=" + s64);
            }

            int mode = Convert.ToInt32(currentModeField.GetValue(__instance));
            FieldInfo texF = null, hotF = null, fbTexF = null, fbHotF = null;
            switch (mode)
            {
                case 0: // UP
                case 2: // OVER
                case 4: // STOPDRAG
                case 6: // STOPWAITING
                    texF = upTex; hotF = upHot; fbTexF = upTex64; fbHotF = upHot64; break;
                case 1: // DOWN
                    texF = downTex; hotF = downHot; fbTexF = downTex64; fbHotF = downHot64; break;
                case 3: // DRAG
                    texF = dragTex; hotF = dragHot; fbTexF = dragTex64; fbHotF = dragHot64; break;
                case 5: // WAITING
                    texF = waitTex; hotF = waitHot; fbTexF = waitTex64; fbHotF = waitHot64; break;
                case 7: // DOWNWAITING
                    texF = waitDownTex; hotF = waitDownHot; fbTexF = waitDownTex64; fbHotF = waitDownHot64; break;
                case 8: // LEFTARROW
                    texF = leftTex; hotF = leftHot; fbTexF = leftTex64; fbHotF = leftHot64; break;
                case 9: // RIGHTARROW
                    texF = rightTex; hotF = rightHot; fbTexF = rightTex64; fbHotF = rightHot64; break;
                case 10: // UPARROW
                    texF = upArrTex; hotF = upArrHot; fbTexF = upArrTex64; fbHotF = upArrHot64; break;
                case 11: // DOWNARROW
                    texF = downArrTex; hotF = downArrHot; fbTexF = downArrTex64; fbHotF = downArrHot64; break;
                case 12: // TARGET
                    texF = targetTex; hotF = targetHot; fbTexF = targetTex64; fbHotF = targetHot64; break;
                case 13: // TARGET_VALID
                    texF = targetValidTex; hotF = targetValidHot; fbTexF = targetValidTex64; fbHotF = targetValidHot64; break;
                default:
                    return false;
            }

            var tex = texF?.GetValue(__instance) as Texture2D;
            Vector2 hot = hotF != null ? (Vector2)hotF.GetValue(__instance) : Vector2.zero;
            if (tex == null)
            {
                tex = fbTexF?.GetValue(__instance) as Texture2D;
                hot = fbHotF != null ? (Vector2)fbHotF.GetValue(__instance) : Vector2.zero;
            }
            if (tex == null) return true;

            Cursor.SetCursor(tex, hot, CursorMode.Auto);
            return false;
        }
        catch (Exception ex)
        {
            log?.LogWarning("MAC_CURSOR fallback: " + ex.Message);
            return true;
        }
    }
}
