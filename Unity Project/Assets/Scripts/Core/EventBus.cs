using System;
using System.Collections.Generic;

/* Provides a lightweight global event bus for broadcasting shared game events. */
public static class EventBus
{
    // Stores subscribed callbacks by event type.
    static readonly Dictionary<Type, List<Delegate>> listeners = new();

    /* Subscribes a callback to a specific event type. */
    public static void Subscribe<T>(Action<T> callback)
    {
        var type = typeof(T);

        // Create listener list if this event type has not been used yet.
        if (!listeners.ContainsKey(type))
            listeners[type] = new List<Delegate>();

        listeners[type].Add(callback);
    }

    /* Unsubscribes a callback from a specific event type. */
    public static void Unsubscribe<T>(Action<T> callback)
    {
        if (listeners.TryGetValue(typeof(T), out var list))
            list.Remove(callback);
    }

    /* Publishes an event to all subscribed listeners of that event type. */
    public static void Publish<T>(T evt)
    {
        if (listeners.TryGetValue(typeof(T), out var list))
            for (int i = list.Count - 1; i >= 0; i--)
                ((Action<T>)list[i])(evt);
    }

    /* Clears all event listeners to prevent stale scene references. */
    public static void Clear()
    {
        listeners.Clear();
    }
}