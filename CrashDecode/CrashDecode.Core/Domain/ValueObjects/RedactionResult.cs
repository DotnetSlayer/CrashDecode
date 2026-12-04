namespace CrashDecode.Core.Domain.ValueObjects
{
    public sealed record RedactionResult(string SanitizedText, int RedactedCount, IReadOnlyList<string> DetectedPatterns);
}
