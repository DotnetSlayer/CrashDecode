using CrashDecode.Core.Domain.Entities;

namespace CrashDecode.Core.Domain.ServiceContracts
{
    public interface IIncidentAnalyzer
    {
        Task<TicketAnalysisReport> AnalyzeAsync(
            IncidentTicket ticket,
            string sanitizedDescription,
            int redactedCount,
            CancellationToken cancellationToken = default);
    }
}
