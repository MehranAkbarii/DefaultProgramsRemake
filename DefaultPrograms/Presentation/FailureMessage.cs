namespace DefaultPrograms.Presentation;

internal static class FailureMessage {
    private const int MaxListed = 10;

    public static string Build(IReadOnlyList<string> failedNames) {
        string listed = string.Join(", ", failedNames.Take(MaxListed));
        string more = failedNames.Count > MaxListed ? $" and {failedNames.Count - MaxListed} more" : string.Empty;
        return $"Windows did not accept the change for: {listed}{more}.";
    }
}
