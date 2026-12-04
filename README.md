# CrashDecode

Sistema web em **.NET** estruturado com **Clean Architecture** para triagem, diagnóstico e padronização de incidentes técnicos utilizando a **API do Gemini** com entrada multimodal (texto, logs e imagens), sanitização prévia de dados sensíveis e saída estruturada via `responseSchema`.

---

## Visão Geral

Na rotina de suporte técnico, SRE e infraestrutura, incidentes costumam chegar com logs extensos, *stack traces* misturados ou apenas capturas de tela, atrasando a priorização e aumentando o risco de expor informações sensíveis como e-mails, tokens, credenciais e endereços IP.

O **CrashDecode** automatiza a leitura inicial de chamados e devolve uma resposta estruturada para apoiar tanto a ação técnica quanto a comunicação com o usuário:

* **Classificação automática:** categoria (`Infrastructure`, `Network`, `Database`, `Application`, `Security`, `Unknown`) e severidade (`Low`, `Medium`, `High`, `Critical`).
* **Controle de incerteza:** *score* de confiança (`0–100%`) e sinalização de escalonamento humano (*human-in-the-loop*) em cenários críticos ou ambíguos.
* **Diagnóstico acionável:** resumo da provável causa raiz, passos recomendados, comandos diagnósticos seguros (somente leitura) e rascunho de resposta ao solicitante.
* **Privacidade na origem:** mascaramento automático via Regex compilado antes do envio da descrição/logs ao modelo externo.
* **Resiliência e observabilidade:** *timeout* por tentativa, *fallback* automático entre modelos configurados, telemetria (modelo utilizado, latência em ms, tokens consumidos e itens mascarados) e exportação em **Markdown**.

---

## Arquitetura

O projeto segue os princípios de **Clean Architecture**, mantendo regras de negócio e casos de uso isolados de detalhes de infraestrutura e interface:

```text
src/
├── CrashDecode.Core/
│   ├── Application/
│   │   ├── DTOs/                 # AnalyzeTicketRequest, TicketAnalysisResponse, TelemetryDto
│   │   ├── Services/             # SensitiveDataRedactor
│   │   └── UseCases/             # AnalyzeTicketUseCase
│   └── Domain/
│       ├── Entities/             # IncidentTicket, TicketAnalysisReport
│       ├── Enums/                # IncidentCategory, SeverityLevel
│       ├── ServiceContracts/     # IIncidentAnalyzer, ISensitiveDataRedactor
│       └── ValueObjects/         # AnalysisTelemetry, RedactionResult
│
├── CrashDecode.Infrastructure/
│   └── AI/                       # GeminiIncidentAnalyzer, GeminiOptions
│
└── CrashDecode.API/
    ├── Program.cs                # Minimal API (POST /api/analyze) e arquivos estáticos
    ├── appsettings.json
    └── wwwroot/
        └── index.html            # Console web em HTML + Tailwind CSS
