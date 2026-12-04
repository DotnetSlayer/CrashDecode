namespace CrashDecode.Core.Application.DTOs
{
    public sealed record Telemetry(string ModelUsed, long ElapsedMilliseconds, int PromptTokens, int CandidateTokens, int TotalTokens, int RedactedItemsCount);
}
