namespace CrashDecode.Core.Domain.Entities
{
    public sealed class IncidentTicket
    {
        public IncidentTicket(string title, string description, string? imageBase64 = null, string? imageMimeType = null)
        {
            if (string.IsNullOrWhiteSpace(title) && string.IsNullOrWhiteSpace(description))
                throw new ArgumentException("Informe ao menos o título ou a descrição do incidente.");

            Title = string.IsNullOrWhiteSpace(title) ? "Incidente sem título" : title.Trim();
            Description = description?.Trim() ?? string.Empty;
            ImageBase64 = string.IsNullOrWhiteSpace(imageBase64) ? null : imageBase64.Trim();
            ImageMimeType = string.IsNullOrWhiteSpace(imageMimeType) ? null : imageMimeType.Trim();
            CreatedAtUtc = DateTime.UtcNow;
        }

        public string Title { get; }

        public string Description { get; }

        public string? ImageBase64 { get; }

        public string? ImageMimeType { get; }

        public DateTime CreatedAtUtc { get; }
    }
}
