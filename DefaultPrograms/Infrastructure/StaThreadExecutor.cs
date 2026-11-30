using System.Collections.Concurrent;

namespace DefaultPrograms.Infrastructure;

/// <summary>Runs blocking work off the UI thread.</summary>
internal interface IBackgroundExecutor {
    Task<T> RunAsync<T>(Func<T> work);
    Task RunAsync(Action work);
}

/// <summary>
/// Runs work, one item at a time, on a single dedicated STA thread.
/// One thread (STA like the UI thread was) because the registry/shell/COM code of FileAssociationLibrary
/// was written for single-threaded use: its COM object is created and used on this thread only.
/// </summary>
internal sealed class StaThreadExecutor : IBackgroundExecutor, IDisposable {
    private readonly BlockingCollection<Action> queue = new();

    public StaThreadExecutor() {
        var thread = new Thread(Work) {
            Name = "FileAssociation worker",
            IsBackground = true,
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    }

    public Task<T> RunAsync<T>(Func<T> work) {
        // continuations must not run on (and block) the worker thread
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        queue.Add(() => {
            try {
                completion.SetResult(work());
            } catch (Exception ex) {
                completion.SetException(ex);
            }
        });
        return completion.Task;
    }

    public Task RunAsync(Action work) =>
        RunAsync<object?>(() => {
            work();
            return null;
        });

    public void Dispose() => queue.CompleteAdding();

    private void Work() {
        foreach (Action item in queue.GetConsumingEnumerable())
            item();
    }
}
