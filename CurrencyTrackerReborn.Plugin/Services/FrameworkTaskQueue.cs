using System.Diagnostics;
using Dalamud.Plugin.Services;

namespace CurrencyTrackerReborn.Services;

/// <summary>Small per-feature queue driven by Dalamud's framework update loop.</summary>
internal sealed class TaskHelper
{
    private readonly Queue<(Func<bool?>? Poll, Action? Action)> tasks = new();
    private long nextTaskDelay;
    private long taskStarted;
    private bool subscribed;

    public int TimeoutMS { get; set; } = 5_000;
    public bool IsBusy => tasks.Count > 0;

    public void Enqueue(Action action) => Add((null, action));
    public void Enqueue(Func<bool> poll) => Add((() => poll(), null));
    public void Enqueue(Func<bool?> poll) => Add((poll, null));

    public void DelayNext(int milliseconds) => nextTaskDelay = Stopwatch.GetTimestamp() + (long)(Math.Max(0, milliseconds) * (double)Stopwatch.Frequency / 1000);

    public void Abort()
    {
        tasks.Clear();
        Unsubscribe();
    }

    private void Add((Func<bool?>? Poll, Action? Action) task)
    {
        tasks.Enqueue(task);
        if (subscribed) return;
        subscribed = true;
        DalamudServices.Instance().Framework.Update += OnUpdate;
    }

    private void OnUpdate(IFramework framework)
    {
        if (tasks.Count == 0)
        {
            Unsubscribe();
            return;
        }

        var now = Stopwatch.GetTimestamp();
        if (now < nextTaskDelay) return;

        taskStarted = taskStarted == 0 ? now : taskStarted;
        var task = tasks.Peek();
        try
        {
            if (task.Action != null)
            {
                task.Action();
                tasks.Dequeue();
                taskStarted = 0;
            }
            else if (task.Poll?.Invoke() is not false)
            {
                tasks.Dequeue();
                taskStarted = 0;
            }
            else if (TimeoutMS > 0 && (now - taskStarted) * 1000 / Stopwatch.Frequency >= TimeoutMS)
            {
                tasks.Dequeue();
                taskStarted = 0;
            }
        }
        catch (Exception exception)
        {
            DalamudServices.Instance().Log.Error(exception, "A queued plugin action failed.");
            tasks.Dequeue();
            taskStarted = 0;
        }

        if (tasks.Count == 0) Unsubscribe();
    }

    private void Unsubscribe()
    {
        if (!subscribed) return;
        DalamudServices.Instance().Framework.Update -= OnUpdate;
        subscribed = false;
        taskStarted = 0;
    }
}
