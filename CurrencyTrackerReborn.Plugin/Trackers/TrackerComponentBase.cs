using System;

namespace CurrencyTrackerReborn.Trackers;

public abstract class TrackerComponentBase
{
    public bool Initialized { get; private set; }

    /// <summary>
    /// Determines which contextual source wins when several trackers observe the same inventory change.
    /// Higher values take precedence over lower values.
    /// </summary>
    public virtual CurrencyChangePriority InventoryChangePriority => CurrencyChangePriority.ContextualTracker;

    /// <summary>
    /// Indicates that this component is still collecting a source-specific inventory change.
    /// </summary>
    public virtual bool IsCapturePending => false;

    public virtual void Init()
    {
        if (Initialized) return;

        try
        {
            OnInit();
            Initialized = true;

            DalamudServices.Instance().Log.Debug($"Loaded component {GetType().Name}");
        }
        catch (Exception ex)
        {
            HandleError(ex);
        }
    }

    public virtual void Uninit()
    {
        try
        {
            OnUninit();
            Initialized = false;

            DalamudServices.Instance().Log.Debug($"Unloaded component {GetType().Name}");
        }
        catch (Exception ex)
        {
            HandleError(ex);
        }
    }

    protected abstract void OnInit();

    protected abstract void OnUninit();

    protected virtual void HandleError(Exception ex)
    {
        try
        {
            OnUninit();
        }
        catch
        {
            // ignored
        }

        Initialized = false;

        DalamudServices.Instance().Log.Error(ex, $"Failed to load component {GetType().Name}: {ex.Message}");
    }
}
