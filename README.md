# 🏎️ F1 Telemetry Platform

Plataforma full-stack de telemetria de Fórmula 1 desenvolvida com **C# .NET 8** (Clean Architecture) e **Angular 22**, combinando ingestão assíncrona em tempo real (RabbitMQ + SignalR), cache distribuído (Redis), persistência relacional (PostgreSQL + EF Core) e uma pirâmide de testes automatizados com **Testcontainers**.

![CI Status](https://github.com/EndersonLcs/F1TelemetryAPI/actions/workflows/ci.yml/badge.svg)

## Arquitetura

```text
F1Telemetry.IngestionWorker ──► RabbitMQ (f1_laptimes_queue)
                                        │
                                        ▼
                           F1Telemetry.API (Consumer)
                            ├──► PostgreSQL (EF Core)
                            ├──► Redis (invalidação/cache)
                            └──► SignalR (/hubs/telemetry) ──► f1-telemetry-web (Angular)
```

* **`F1Telemetry.Domain`**: Entidades (`Season`, `GrandPrix`, `Session`, `Driver`, `LapTime`, `PitStop`) e interfaces de repositório.
* **`F1Telemetry.Application`**: DTOs e mapeamentos (`LapTimeDto`, `SeasonDto`, `GrandPrixDto`, `SessionDto`).
* **`F1Telemetry.Infrastructure`**: `F1TelemetryDbContext`, migrations Code-First e repositórios EF Core.
* **`F1Telemetry.API`**: Controllers REST (`api/v1`), SignalR Hub (`F1TelemetryHub`) e consumidor assíncrono do RabbitMQ (`LapTimeConsumerService`).
* **`F1Telemetry.IngestionWorker`**: Worker de simulação/ingestão que publica voltas na fila RabbitMQ.
* **`F1Telemetry.Tests`**: Testes unitários (xUnit, Moq, FluentAssertions) e de integração com banco real via Testcontainers (PostgreSQL 16).
* **`f1-telemetry-web`**: Dashboard Pit Wall em Angular 22 com SignalR e testes unitários em Vitest.

## Tecnologias

* **Backend:** C# .NET 8, ASP.NET Core Web API, SignalR, RabbitMQ.Client, StackExchangeRedis
* **Persistência:** PostgreSQL 16, Entity Framework Core (Code-First)
* **Frontend:** Angular 22, RxJS, `@microsoft/signalr`, Vitest
* **Testes & Infra:** xUnit, Moq, FluentAssertions, Testcontainers, Docker Compose, GitHub Actions

## Endpoints Principais (`api/v1`)

* `GET /api/v1/historical/seasons` — Lista temporadas e seus Grandes Prêmios.
* `GET /api/v1/historical/grandprix/{meetingKey}/sessions` — Lista sessões de um GP.
* `POST /api/v1/historical/seed` — Popula dados iniciais (disponível apenas em `Development`).
* `GET /api/v1/sessions/{sessionKey}/laptimes` — Lista voltas de uma sessão (com cache Redis).
* `GET /api/v1/sessions/{sessionKey}/laptimes/fastest` — Retorna a volta mais rápida da sessão.
* `WS /hubs/telemetry` — Hub SignalR (evento `ReceiveNewLap`).

## 🛠️ Como executar localmente

1. Clone o repositório:
```bash
git clone https://github.com/EndersonLcs/F1TelemetryAPI.git
cd F1TelemetryAPI
```

2. Suba PostgreSQL, Redis e RabbitMQ via Docker Compose:
```bash
docker compose up -d
```

3. Aplique as migrations e inicie a API:
```bash
dotnet ef database update --project F1Telemetry.Infrastructure --startup-project F1Telemetry.API
dotnet run --project F1Telemetry.API
```
Acesse o Swagger em `http://localhost:5209/swagger`.

4. (Opcional) Inicie o Worker de ingestão simulada:
```bash
dotnet run --project F1Telemetry.IngestionWorker
```

5. Inicie o Frontend Angular:
```bash
cd f1-telemetry-web
npm install
npm start
```
Acesse o dashboard em `http://localhost:4200`.

## 🧪 Como rodar os testes

### Backend (.NET + Testcontainers)
Garanta que o Docker está ativo e execute:
```bash
dotnet test
```

### Frontend (Angular + Vitest)
```bash
cd f1-telemetry-web
npx ng test --watch=false
```
