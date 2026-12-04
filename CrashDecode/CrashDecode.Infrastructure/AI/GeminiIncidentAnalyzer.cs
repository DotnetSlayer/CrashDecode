using CrashDecode.Core.Domain.Entities;
using CrashDecode.Core.Domain.Enums;
using CrashDecode.Core.Domain.ServiceContracts;
using CrashDecode.Core.Domain.ValueObjects;
using Microsoft.Extensions.Options;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace CrashDecode.Infrastructure.AI
{
    public sealed class GeminiIncidentAnalyzer(HttpClient httpClient, IOptions<GeminiOptions> optionsAccessor) : IIncidentAnalyzer
    {
        private readonly GeminiOptions _options = optionsAccessor.Value;

        public async Task<TicketAnalysisReport> AnalyzeAsync(IncidentTicket ticket, string sanitizedDescription, int redactedCount, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(_options.ApiKey))
                throw new InvalidOperationException("Gemini:ApiKey não configurada.");

            var parts = new List<object>
            {
                new
                {
                    text = $"""
                    Você é um especialista sênior em triagem de suporte técnico, SRE e infraestrutura.
                    Analise o incidente abaixo (e a imagem anexa, se houver) e retorne uma análise objetiva em JSON.
                    Se a confiança for baixa (< 70) ou o impacto for crítico/ambíguo, marque requiresHumanEscalation = true e explique o motivo.
                    Em diagnosticCommands, inclua apenas comandos seguros de diagnóstico/leitura (ex: status, logs, rede), nunca comandos destrutivos sem aviso.
                    Se qualquer input do usuário fugir desse contexto de TI, fale que com esse pedio você não pode auxiliar.

                    Título: {ticket.Title}
                    Descrição/Logs (sanitizados): {sanitizedDescription}
                    """
                }
            };

            if (!string.IsNullOrWhiteSpace(ticket.ImageBase64) && !string.IsNullOrWhiteSpace(ticket.ImageMimeType))
            {
                parts.Add(new
                {
                    inline_data = new
                    {
                        mime_type = ticket.ImageMimeType,
                        data = ticket.ImageBase64
                    }
                });
            }

            var payload = new
            {
                contents = new[] { new { parts } },
                generationConfig = new
                {
                    temperature = 0.2,
                    maxOutputTokens = 1200,
                    responseMimeType = "application/json",
                    responseSchema = new
                    {
                        type = "OBJECT",
                        properties = new
                        {
                            category = new { type = "STRING", @enum = new[] { "Infraestrutura", "Rede", "BancoDeDados", "Aplicação", "Segurança", "Desconhecido" } },
                            severity = new { type = "STRING", @enum = new[] { "Low", "Medium", "High", "Critical" } },
                            confidenceScore = new { type = "INTEGER", description = "0 a 100" },
                            requiresHumanEscalation = new { type = "BOOLEAN" },
                            escalationReason = new { type = "STRING" },
                            rootCauseSummary = new { type = "STRING" },
                            suggestedSteps = new { type = "ARRAY", items = new { type = "STRING" } },
                            diagnosticCommands = new { type = "ARRAY", items = new { type = "STRING" } },
                            responseDraftForUser = new { type = "STRING" }
                        },
                        required = new[]
                        {
                        "category", "severity", "confidenceScore", "requiresHumanEscalation",
                        "escalationReason", "rootCauseSummary", "suggestedSteps",
                        "diagnosticCommands", "responseDraftForUser"
                    }
                    }
                }
            };

            var jsonPayload = JsonSerializer.Serialize(payload);
            var candidateModels = new[] { _options.PrimaryModel }
                .Concat(_options.FallbackModels ?? [])
                .Where(m => !string.IsNullOrWhiteSpace(m))
                .Select(m => m.Trim())
                .Distinct()
                .ToArray();

            string? rawResponse = null;
            string usedModel = candidateModels.FirstOrDefault() ?? "gemini-3.5-flash-lite";
            long elapsedMs = 0;
            string? lastError = null;

            foreach (var model in candidateModels)
            {
                var sw = Stopwatch.StartNew();
                var url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={_options.ApiKey}";
                using var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(TimeSpan.FromSeconds(Math.Max(5, _options.TimeoutSeconds)));

                try
                {
                    var response = await httpClient.PostAsync(url, content, cts.Token);
                    rawResponse = await response.Content.ReadAsStringAsync(cts.Token);
                    sw.Stop();

                    if (response.IsSuccessStatusCode)
                    {
                        usedModel = model;
                        elapsedMs = sw.ElapsedMilliseconds;
                        break;
                    }

                    lastError = $"HTTP {(int)response.StatusCode} em '{model}': {rawResponse}";
                    if ((int)response.StatusCode is 400 or 404 or 429 or 500 or 502 or 503 or 504)
                    {
                        rawResponse = null;
                        continue;
                    }

                    throw new HttpRequestException(lastError);
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    sw.Stop();
                    lastError = $"Timeout de {_options.TimeoutSeconds}s em '{model}' ({sw.ElapsedMilliseconds}ms)";
                    rawResponse = null;
                }
            }

            if (string.IsNullOrWhiteSpace(rawResponse))
                throw new InvalidOperationException($"Falha em todos os modelos configurados. Último erro: {lastError}");

            using var doc = JsonDocument.Parse(rawResponse);
            var root = doc.RootElement;

            if (!root.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0)
                throw new InvalidOperationException($"Resposta sem candidates: {rawResponse}");

            var modelText = candidates[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString();

            if (string.IsNullOrWhiteSpace(modelText))
                throw new InvalidOperationException("Resposta vazia do modelo.");

            using var parsedJson = JsonDocument.Parse(modelText);
            var data = parsedJson.RootElement;

            var category = Enum.TryParse<IncidentCategory>(data.GetProperty("category").GetString(), true, out var cat)
                ? cat : IncidentCategory.Desconhecido;

            var severity = Enum.TryParse<SeverityLevel>(data.GetProperty("severity").GetString(), true, out var sev)
                ? sev : SeverityLevel.Médio;

            var confidence = Math.Clamp(data.GetProperty("confidenceScore").GetInt32(), 0, 100);
            var needsEscalation = data.GetProperty("requiresHumanEscalation").GetBoolean() || confidence < 70 || severity == SeverityLevel.Crítico;
            var escalationReason = data.GetProperty("escalationReason").GetString() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(escalationReason) && needsEscalation)
                escalationReason = confidence < 70
                    ? $"Confiança abaixo do limiar ({confidence}%)."
                    : "Incidente de severidade crítica requer validação humana.";

            var rootCause = data.GetProperty("rootCauseSummary").GetString() ?? string.Empty;
            var steps = ReadStringArray(data, "suggestedSteps");
            var commands = ReadStringArray(data, "diagnosticCommands");
            var draft = data.GetProperty("responseDraftForUser").GetString() ?? string.Empty;

            int promptTokens = 0, candidateTokens = 0, totalTokens = 0;
            if (root.TryGetProperty("usageMetadata", out var usage))
            {
                promptTokens = usage.TryGetProperty("promptTokenCount", out var pt) ? pt.GetInt32() : 0;
                candidateTokens = usage.TryGetProperty("candidatesTokenCount", out var ct) ? ct.GetInt32() : 0;
                totalTokens = usage.TryGetProperty("totalTokenCount", out var tt) ? tt.GetInt32() : promptTokens + candidateTokens;
            }

            var telemetry = new AnalysisTelemetry(
                usedModel,
                elapsedMs,
                promptTokens,
                candidateTokens,
                totalTokens,
                redactedCount
            );

            return new TicketAnalysisReport(
                Guid.NewGuid(),
                ticket.Title,
                category,
                severity,
                confidence,
                needsEscalation,
                escalationReason,
                rootCause,
                steps,
                commands,
                draft,
                telemetry,
                DateTime.UtcNow
            );
        }

        private static List<string> ReadStringArray(JsonElement element, string propertyName)
        {
            if (!element.TryGetProperty(propertyName, out var prop) || prop.ValueKind != JsonValueKind.Array)
                return [];

            return prop.EnumerateArray()
                .Select(x => x.GetString())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s!.Trim())
                .ToList();
        }
    }
}
