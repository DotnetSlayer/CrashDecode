namespace CrashDecode.Core.Domain.ValueObjects
{
    public sealed record AnalysisTelemetry(
        string ModelUsed,
        long ElapsedMilliseconds,
        int PromptTokens,
        int CandidateTokens,
        int TotalTokens,
        int RedactedItemsCount
    );
}
