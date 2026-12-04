namespace CrashDecode.Core.Application.DTOs
{
    public sealed record TicketAnalysisResponse(
        Guid Id,
        string TicketTitle,
        string Category,
        string Severity,
        int ConfidenceScore,
        bool RequiresHumanEscalation,
        string EscalationReason,
        string RootCauseSummary,
        IReadOnlyList<string> SuggestedSteps,
        IReadOnlyList<string> DiagnosticCommands,
        string ResponseDraftForUser,
        string MarkdownExport,
        Telemetry Telemetry
    );
}
