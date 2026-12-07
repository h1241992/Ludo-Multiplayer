using System;
using System.Threading;
using System.Threading.Tasks;

namespace Ludo.Engine;

public class TurnTimerService : IDisposable
{
    private readonly object _lock = new();
    private CancellationTokenSource? _activeCts;
    private bool _disposed;

    /// <summary>
    /// Schedules a timer for durationMs. When timer fires without cancellation,
    /// calls onTimeout(turnStepId).
    /// </summary>
    public void ScheduleTimer(int turnStepId, int durationMs, Func<int, Task> onTimeout)
    {
        lock (_lock)
        {
            if (_disposed) return;

            CancelCurrentTimer();

            _activeCts = new CancellationTokenSource();
            var token = _activeCts.Token;

            _ = Task.Run(async () =>
            {
                try
                {
                    await Task.Delay(durationMs, token);
                    if (!token.IsCancellationRequested)
                    {
                        await onTimeout(turnStepId);
                    }
                }
                catch (OperationCanceledException)
                {
                    // Timer was cleanly cancelled
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[TurnTimerService] Error in timeout callback: {ex}");
                }
            }, token);
        }
    }

    /// <summary>
    /// Cancels and disposes the current active timer (if any).
    /// </summary>
    public void CancelCurrentTimer()
    {
        lock (_lock)
        {
            if (_activeCts != null)
            {
                try
                {
                    _activeCts.Cancel();
                    _activeCts.Dispose();
                }
                catch
                {
                    // Ignore cancel exceptions
                }
                _activeCts = null;
            }
        }
    }

    public void Dispose()
    {
        lock (_lock)
        {
            if (!_disposed)
            {
                _disposed = true;
                CancelCurrentTimer();
            }
        }
    }
}

