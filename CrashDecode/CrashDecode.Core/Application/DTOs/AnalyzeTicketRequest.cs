namespace CrashDecode.Core.Application.DTOs
{
    public sealed record AnalyzeTicketRequest(string Title, string Description, string? ImageBase64, string? ImageMimeType);
}
