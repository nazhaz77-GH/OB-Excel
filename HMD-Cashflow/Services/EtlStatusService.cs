namespace HMD_Cashflow.Services;

// Singleton in-memory status of the ETL pipeline.
// Provides a global lock to prevent concurrent runs (manual + scheduled racing each other).
public class EtlStatusService
{
    private readonly SemaphoreSlim _lock = new(1, 1);

    public bool      IsRunning          { get; private set; }
    public DateTime? RunningSince       { get; private set; }
    public string?   CurrentTriggerType { get; private set; } // 'Manual' | 'Scheduled'
    public string?   CurrentTriggeredBy { get; private set; }
    public int?      CurrentRunLogId    { get; private set; }

    // Attempts to acquire the run lock without waiting.
    // Returns true if acquired, false if another run is already in progress.
    public bool TryBeginRun(string triggerType, string? triggeredBy, int runLogId)
    {
        if (!_lock.Wait(0)) return false;

        IsRunning          = true;
        RunningSince       = DateTime.UtcNow;
        CurrentTriggerType = triggerType;
        CurrentTriggeredBy = triggeredBy;
        CurrentRunLogId    = runLogId;
        return true;
    }

    public void EndRun()
    {
        IsRunning          = false;
        RunningSince       = null;
        CurrentTriggerType = null;
        CurrentTriggeredBy = null;
        CurrentRunLogId    = null;
        _lock.Release();
    }
}
