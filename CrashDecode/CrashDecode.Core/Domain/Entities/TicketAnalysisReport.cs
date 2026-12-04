using CrashDecode.Core.Domain.Enums;
using CrashDecode.Core.Domain.ValueObjects;

namespace CrashDecode.Core.Domain.Entities
{
    public sealed record TicketAnalysisReport(
        Guid Id,
        string TicketTitle,
        IncidentCategory Category,
        SeverityLevel Severity,
        int ConfidenceScore,
        bool RequiresHumanEscalation,
        string EscalationReason,
        string RootCauseSummary,
        IReadOnlyList<string> SuggestedSteps,
        IReadOnlyList<string> DiagnosticCommands,
        string ResponseDraftForUser,
        AnalysisTelemetry Telemetry,
        DateTime AnalyzedAtUtc
    );
}
