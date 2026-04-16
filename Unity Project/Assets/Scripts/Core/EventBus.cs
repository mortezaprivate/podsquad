using System;
using System.Collections.Generic;

/// <summary>
/// Lightweight global event bus. Use ONLY for truly global broadcasts
/// (game over, scene transitions, companion death). For direct system-to-system
/// communication, prefer C# events on the owning class instead.
/// </summary>
public static class EventBus
{
    static readonly Dictionary<Type, List<Delegate>> listeners = new();

    public static void Subscribe<T>(Action<T> callback)
    {
        var type = typeof(T);
        if (!listeners.ContainsKey(type))
            listeners[type] = new List<Delegate>();
        listeners[type].Add(callback);
    }

    public static void Unsubscribe<T>(Action<T> callback)
    {
        if (listeners.TryGetValue(typeof(T), out var list))
            list.Remove(callback);
    }

    public static void Publish<T>(T evt)
    {
        if (listeners.TryGetValue(typeof(T), out var list))
            for (int i = list.Count - 1; i >= 0; i--)
                ((Action<T>)list[i])(evt);
    }

    /// <summary>
    /// Call on scene unload to prevent stale references from destroyed objects.
    /// </summary>
    public static void Clear()
    {
        listeners.Clear();
    }
}
