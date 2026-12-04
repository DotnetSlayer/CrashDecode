using CrashDecode.Core.Domain.ServiceContracts;
using CrashDecode.Core.Domain.ValueObjects;
using System.Text.RegularExpressions;

namespace CrashDecode.Core.Application.Services
{
    public sealed partial class SensitiveDataRedactor : ISensitiveDataRedactor
    {
        private static readonly (string Label, Regex Pattern, string Replacement)[] Rules =
        [
            ("Email", EmailRegex(), "[EMAIL_REDACTED]"),
            ("Token/Bearer", BearerOrTokenRegex(), "[TOKEN_REDACTED]"),
            ("Password/Secret", PasswordAssignmentRegex(), "$1[SECRET_REDACTED]"),
            ("IPv4", Ipv4Regex(), "[IPV4_REDACTED]")
        ];

        public RedactionResult Redact(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return new RedactionResult(string.Empty, 0, []);

            var current = input;
            var totalCount = 0;
            var detected = new List<string>();

            foreach (var (label, regex, replacement) in Rules)
            {
                var matches = regex.Matches(current);
                if (matches.Count > 0)
                {
                    totalCount += matches.Count;
                    detected.Add($"{label} ({matches.Count})");
                    current = regex.Replace(current, replacement);
                }
            }

            return new RedactionResult(current, totalCount, detected);
        }

        [GeneratedRegex(@"\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}\b", RegexOptions.Compiled)]
        private static partial Regex EmailRegex();

        [GeneratedRegex(@"(?i)\b(?:Bearer\s+[A-Za-z0-9\-._~+/]+=*|sk-[A-Za-z0-9\-_]{10,}|AIza[0-9A-Za-z\-_]{20,})\b", RegexOptions.Compiled)]
        private static partial Regex BearerOrTokenRegex();

        [GeneratedRegex(@"(?i)\b(password|pwd|secret|apikey|api_key|token)\s*[:=]\s*([^\s;&'""]+)", RegexOptions.Compiled)]
        private static partial Regex PasswordAssignmentRegex();

        [GeneratedRegex(@"\b(?:(?:25[0-5]|2[0-4]\d|[01]?\d\d?)\.){3}(?:25[0-5]|2[0-4]\d|[01]?\d\d?)\b", RegexOptions.Compiled)]
        private static partial Regex Ipv4Regex();
    }
}
