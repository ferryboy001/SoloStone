using System;
using System.Collections.Generic;
using System.Linq;

internal sealed class MaccessMenu
{
    private static Func<object, string, Func<string>[], Action[], Action, int, bool> show;
    private static Func<object, int> selection;
    private static Action<object> hide;
    private static Action allowTextInput;
    private static int nextLookupFrame;

    private readonly List<(string Id, Func<string> Label, Action Action)> entries = new();
    private string[] shownIds;
    private string previousId;

    internal void Reset(bool keepSelection)
    {
        Suspend();
        if (!keepSelection) previousId = null;
        entries.Clear();
    }

    internal void Add(string id, Func<string> label, Action action)
    {
        entries.Add((id, label, action));
    }

    internal void Suspend()
    {
        if (shownIds == null) return;
        int index = selection(this);
        if (index >= 0 && index < shownIds.Length) previousId = shownIds[index];
        hide(this);
        shownIds = null;
    }

    internal void Update(string title, Action back, Func<string, int> order = null)
    {
        if (shownIds != null || entries.Count == 0 || !Connect()) return;
        var options = order == null ? entries.ToArray() : entries.OrderBy(entry => order(entry.Id)).ToArray();
        var ids = options.Select(entry => entry.Id).ToArray();
        int index = Array.IndexOf(ids, previousId);
        if (show(this, title, options.Select(entry => entry.Label).ToArray(), options.Select(entry => entry.Action).ToArray(), back, index))
            shownIds = ids;
    }

    internal static void AllowTextInput() => allowTextInput?.Invoke();

    private static bool Connect()
    {
        if (show != null) return true;
        int frame = UnityEngine.Time.frameCount;
        if (frame < nextLookupFrame) return false;
        nextLookupFrame = frame + 60;
        var assembly = Array.Find(AppDomain.CurrentDomain.GetAssemblies(), item => item.GetName().Name == "HearthstoneAccess");
        var type = assembly?.GetType("HearthstoneAccess.SoloStoneMenu");
        if (type == null) return false;
        var open = type.GetMethod("Show");
        if (open == null) return false;
        hide = (Action<object>)Delegate.CreateDelegate(typeof(Action<object>), type.GetMethod("Hide"));
        selection = (Func<object, int>)Delegate.CreateDelegate(typeof(Func<object, int>), type.GetMethod("Selection"));
        allowTextInput = (Action)Delegate.CreateDelegate(typeof(Action), type.GetMethod("AllowTextInput"));
        show = (Func<object, string, Func<string>[], Action[], Action, int, bool>)Delegate.CreateDelegate(
            typeof(Func<object, string, Func<string>[], Action[], Action, int, bool>), open);
        return true;
    }

    internal static string State(string label, bool selected, bool enabled = true)
    {
        if (!enabled) return LocalUiText.Format("access.unavailable", "{0}, unavailable", label);
        return selected ? LocalUiText.Format("access.selected", "{0}, selected", label) : label;
    }
}
