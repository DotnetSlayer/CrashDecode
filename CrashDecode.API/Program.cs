using CrashDecode.Core.Application.DTOs;
using CrashDecode.Core.Application.Services;
using CrashDecode.Core.Application.UseCases;
using CrashDecode.Core.Domain.ServiceContracts;
using CrashDecode.Infrastructure.AI;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<GeminiOptions>(builder.Configuration.GetSection("Gemini"));
builder.Services.AddSingleton<ISensitiveDataRedactor, SensitiveDataRedactor>();
builder.Services.AddHttpClient<IIncidentAnalyzer, GeminiIncidentAnalyzer>();
builder.Services.AddScoped<AnalyzeTicketUseCase>();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapPost("/api/analyze", async (
    AnalyzeTicketRequest request,
    AnalyzeTicketUseCase useCase,
    CancellationToken ct) =>
{
    try
    {
        var result = await useCase.ExecuteAsync(request, ct);
        return Results.Ok(result);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
    catch (Exception ex)
    {
        return Results.Problem(detail: ex.Message, title: "Falha ao analisar incidente");
    }
});

app.Run();