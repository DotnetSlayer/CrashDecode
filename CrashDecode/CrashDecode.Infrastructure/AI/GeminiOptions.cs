namespace CrashDecode.Infrastructure.AI
{
    public sealed class GeminiOptions
    {
        public string ApiKey { get; set; } = string.Empty;

        public string PrimaryModel { get; set; } = "gemini-3.5-flash-lite";

        public string[] FallbackModels { get; set; } =
        [
            "gemini-3.5-flash-lite",
            "gemini-3.8-flash",
            "gemini-2.5-flash"
        ];

        public int TimeoutSeconds { get; set; } = 15;
    }
}
