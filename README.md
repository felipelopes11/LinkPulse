# LinkPulse

Encurtador de URLs com analytics de cliques — saiba não só para onde seus links apontam, mas quando (e quanto) eles são clicados.

<p>
  <img src="https://img.shields.io/badge/C%23-239120?style=for-the-badge&logo=csharp&logoColor=white" alt="C#" />
  <img src="https://img.shields.io/badge/.NET%209-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET 9" />
  <img src="https://img.shields.io/badge/Blazor-5C2D91?style=for-the-badge&logo=blazor&logoColor=white" alt="Blazor" />
  <img src="https://img.shields.io/badge/SQLite-07405E?style=for-the-badge&logo=sqlite&logoColor=white" alt="SQLite" />
</p>

## Sobre

LinkPulse é um encurtador de URLs completo: gera links curtos únicos (base62) a partir de URLs longas e registra cada clique de forma assíncrona, permitindo visualizar estatísticas de acesso ao longo do tempo. O projeto é dividido em uma API em ASP.NET Core (Minimal API + EF Core + SQLite) e um cliente Blazor WebAssembly que consome essa API, incluindo um gráfico de cliques por dia desenhado em SVG puro, sem bibliotecas externas.

## Arquitetura

Monorepo com duas aplicações independentes que se comunicam via HTTP/JSON:

```
                 HTTP/JSON (REST)
  ┌───────────────┐   ──────────────>   ┌───────────────────┐        ┌──────────────┐
  │  client/       │                     │  server/           │        │              │
  │  Blazor WASM   │  <──────────────    │  ASP.NET Core API  │  EF   │   SQLite      │
  │  (porta 5261)  │     JSON / 302      │  (porta 5059)      │ Core  │  (linkpulse.db)│
  └───────────────┘                     └───────────────────┘  ──>   │              │
                                                                       └──────────────┘
```

- **`server/`** — API Minimal em ASP.NET Core responsável por gerar códigos curtos, persistir links e cliques via EF Core/SQLite, e expor estatísticas agregadas.
- **`client/`** — Aplicativo Blazor WebAssembly standalone que consome a API via `HttpClient`, oferece o formulário de encurtamento, a listagem "Meus Links" e a página de estatísticas com gráfico de barras.

Os dois projetos rodam em processos e portas separadas durante o desenvolvimento (CORS habilitado na API para permitir a comunicação).

## Como rodar

Pré-requisito: [.NET 9 SDK](https://dotnet.microsoft.com/download).

Abra **dois terminais** a partir da raiz do repositório.

**Terminal 1 — API (server):**

```bash
cd server/LinkPulse.Api
dotnet run
```

A API sobe em `http://localhost:5059` (Swagger disponível em `http://localhost:5059/swagger`). O banco SQLite (`linkpulse.db`) é criado automaticamente na primeira execução.

**Terminal 2 — Cliente (client):**

```bash
cd client/LinkPulse.Client
dotnet run
```

O cliente Blazor sobe em `http://localhost:5261`. A URL base da API é configurada em `client/LinkPulse.Client/wwwroot/appsettings.json` (`ApiBaseUrl`), caso queira apontar para outro endereço.

**Rodando os testes da API:**

```bash
cd server/LinkPulse.Api.Tests
dotnet test
```

## Endpoints principais

| Método | Rota                          | Descrição                                                                 |
|--------|--------------------------------|-----------------------------------------------------------------------------|
| POST   | `/api/links`                  | Cria um link curto a partir de uma URL longa (`{ "url": "https://..." }`). |
| GET    | `/{code}`                     | Redireciona (302) para a URL original e registra o clique de forma assíncrona. |
| GET    | `/api/links`                  | Lista todos os links criados com a contagem de cliques de cada um.         |
| GET    | `/api/links/{code}/stats`     | Retorna o total de cliques e a série temporal diária (últimos 30 dias).    |

## Tecnologias

- **Backend:** ASP.NET Core 9 (Minimal API), Entity Framework Core, SQLite, Swagger/Swashbuckle, xUnit
- **Frontend:** Blazor WebAssembly (standalone), HttpClient, SVG puro para visualização de dados
- **Infra/dev:** CORS configurado entre client e server, geração de código curto em base62, registro de cliques via fila em memória processada em background (não bloqueia o redirect)
