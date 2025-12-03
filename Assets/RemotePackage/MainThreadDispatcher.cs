using System;
using System.Collections.Concurrent;
using UnityEngine;

public class MainThreadDispatcher : MonoBehaviour
{
    private static readonly ConcurrentQueue<Action> actions = new();

    public static void RunOnMainThread(Action action)
    {
        actions.Enqueue(action);
    }

    private void Update()
    {
        while (actions.TryDequeue(out var action))
        {
            action();
        }
    }
}