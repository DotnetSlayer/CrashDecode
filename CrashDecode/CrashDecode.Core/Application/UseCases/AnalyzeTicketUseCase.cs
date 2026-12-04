using CrashDecode.Core.Application.DTOs;
using CrashDecode.Core.Domain.Entities;
using CrashDecode.Core.Domain.ServiceContracts;
using System.Text;

namespace CrashDecode.Core.Application.UseCases
{
    public sealed class AnalyzeTicketUseCase(ISensitiveDataRedactor redactor, IIncidentAnalyzer analyzer)
    {
        public async Task<TicketAnalysisResponse> ExecuteAsync(AnalyzeTicketRequest request, CancellationToken cancellationToken = default)
        {
            var ticket = new IncidentTicket(
                request.Title,
                request.Description,
                request.ImageBase64,
                request.ImageMimeType);

            var redaction = redactor.Redact(ticket.Description);

            var report = await analyzer.AnalyzeAsync(
                ticket,
                redaction.SanitizedText,
                redaction.RedactedCount,
                cancellationToken);

            var markdown = BuildMarkdown(report);

            return new TicketAnalysisResponse(
                report.Id,
                report.TicketTitle,
                report.Category.ToString(),
                report.Severity.ToString(),
                report.ConfidenceScore,
                report.RequiresHumanEscalation,
                report.EscalationReason,
                report.RootCauseSummary,
                report.SuggestedSteps,
                report.DiagnosticCommands,
                report.ResponseDraftForUser,
                markdown,
                new Telemetry(
                    report.Telemetry.ModelUsed,
                    report.Telemetry.ElapsedMilliseconds,
                    report.Telemetry.PromptTokens,
                    report.Telemetry.CandidateTokens,
                    report.Telemetry.TotalTokens,
                    report.Telemetry.RedactedItemsCount
                )
            );
        }

        private static string BuildMarkdown(TicketAnalysisReport r)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"## Diagnóstico: {r.TicketTitle}");
            sb.AppendLine($"- **Categoria:** {r.Category} | **Severidade:** {r.Severity} | **Confiança:** {r.ConfidenceScore}%");
            if (r.RequiresHumanEscalation)
                sb.AppendLine($"- **Escalonamento Humano:** Sim ({r.EscalationReason})");
            sb.AppendLine();
            sb.AppendLine("### Causa Raiz Provável");
            sb.AppendLine(r.RootCauseSummary);
            sb.AppendLine();
            sb.AppendLine("### Passos Recomendados");
            foreach (var step in r.SuggestedSteps)
                sb.AppendLine($"1. {step}");
            if (r.DiagnosticCommands.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("### Comandos Diagnósticos");
                sb.AppendLine("```bash");
                foreach (var cmd in r.DiagnosticCommands)
                    sb.AppendLine(cmd);
                sb.AppendLine("```");
            }
            sb.AppendLine();
            sb.AppendLine("### Sugestão de Resposta ao Usuário");
            sb.AppendLine($"> {r.ResponseDraftForUser}");
            return sb.ToString();
        }
    }
}
