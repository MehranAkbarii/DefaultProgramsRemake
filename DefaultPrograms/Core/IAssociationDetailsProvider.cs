namespace DefaultPrograms.Core;

/// <summary>Looks up what extensions and protocols are and which app currently opens each of them.</summary>
public interface IAssociationDetailsProvider {
    /// <param name="includeDetails">
    /// False is much cheaper: only <see cref="Association.CurrentProgId"/> is filled in,
    /// description and current default app stay empty.
    /// </param>
    /// <returns>One result per name, in the same order. A name that cannot be described comes back with empty details.</returns>
    Task<IReadOnlyList<Association>> DescribeAsync(IReadOnlyList<string> associationNames, bool includeDetails, CancellationToken cancellationToken);
}
