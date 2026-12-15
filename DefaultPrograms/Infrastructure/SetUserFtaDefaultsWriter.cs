using DefaultPrograms.Core;
using FileAssociationLibrary;

namespace DefaultPrograms.Infrastructure;

/// <summary>
/// Sets defaults with SetUserFTA, one association at a time, on the background thread.
/// An assignment counts as done only when Windows then reports the ProgID as the current default.
/// </summary>
internal sealed class SetUserFtaDefaultsWriter : IDefaultsWriter {
    private readonly IBackgroundExecutor executor;

    public SetUserFtaDefaultsWriter(IBackgroundExecutor executor) {
        this.executor = executor;
    }

    public Task<SetDefaultsResult> SetAsync(
        IReadOnlyList<AssociationAssignment> assignments,
        IProgress<(int Done, int Total)>? progress,
        CancellationToken cancellationToken) =>
        executor.RunAsync(() => {
            var failed = new List<string>();
            for (int i = 0; i < assignments.Count; i++) {
                cancellationToken.ThrowIfCancellationRequested();

                if (!AppAssociation.TrySetDefault(assignments[i].Name, assignments[i].ProgId))
                    failed.Add(assignments[i].Name);
                progress?.Report((i + 1, assignments.Count));
            }
            return new SetDefaultsResult(assignments.Count - failed.Count, failed);
        });

    public Task<SetDefaultsResult> UnsetAsync(
        IReadOnlyList<AssociationAssignment> assignments,
        IProgress<(int Done, int Total)>? progress,
        CancellationToken cancellationToken) =>
        executor.RunAsync(() => {
            var failed = new List<string>();
            for (int i = 0; i < assignments.Count; i++) {
                cancellationToken.ThrowIfCancellationRequested();

                if (!AppAssociation.TryUnsetDefault(assignments[i].Name, assignments[i].ProgId))
                    failed.Add(assignments[i].Name);
                progress?.Report((i + 1, assignments.Count));
            }
            return new SetDefaultsResult(assignments.Count - failed.Count, failed);
        });
}
