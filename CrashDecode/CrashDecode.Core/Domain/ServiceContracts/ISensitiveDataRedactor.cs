using CrashDecode.Core.Domain.ValueObjects;

namespace CrashDecode.Core.Domain.ServiceContracts
{
    public interface ISensitiveDataRedactor
    {
        RedactionResult Redact(string input);
    }
}
