# Game Service API

[![CI](https://github.com/RuvhuanGouws/GameServiceApi/actions/workflows/ci.yml/badge.svg?branch=master)](https://github.com/RuvhuanGouws/GameServiceApi/actions/workflows/ci.yml)

## About

The Game Service API is a RESTful API that provides information about Steam users' games and achievements. It integrates with the Steam Web API to fetch that data, so developers and gamers can build custom tools, websites and dashboards to track their achievement progress.

## Features

- Register users by SteamID. The SteamID is validated and checked against Steam, and duplicates are rejected.
- List all registered users, or look one up by internal id or by SteamID.
- Fetch a user's Steam game library, including playtime.
- Retrieve a game's details and its achievement schema.

## Architecture

The solution (`GameServiceApi.slnx`) is split into four projects plus tests:

| Project | Owns |
| --- | --- |
| `GameService.Api` | ASP.NET Core host: controllers, DI registrations (`Program.cs`), Swagger |
| `GameService.Application` | Commands, queries, handlers, the mediator, DTOs, output boundaries and mappers |
| `GameService.Domain` | The `User` entity and value objects (`SteamId`, `AppId`) with their validation rules |
| `GameService.Infrastructure` | Cosmos DB `UserRepository` and the typed Steam Web API client |
| `GameService.Tests` | xUnit + Moq tests |

- **CQRS:** every operation is a command (`CreateUserCommand`) or a query (`GetOwnedGamesQuery`, `GetUserBySteamIdQuery`, ...) implementing `IRequest<TResponse>`, with exactly one `IRequestHandler<TRequest, TResponse>`.
- **Hand-written mediator:** controllers only depend on `IMediator`. `Mediator.Send` resolves the matching handler from the DI container and invokes it. It is hand-written to show the pattern explicitly, in a few dozen readable lines, and to avoid a third-party dependency (MediatR has since moved to a commercial license).
- **Dependency injection:** handlers, the repository, the mediator, the Cosmos `Container` and the Steam `HttpClient` are all registered in `Program.cs`. Controllers and handlers depend only on interfaces, which keeps them unit-testable.
- **Cosmos DB:** users are stored in Azure Cosmos DB (database `GameService`, container `Users`).
- **Steam Web API:** `SteamApiClient` is a typed `HttpClient` calling `IPlayerService/GetOwnedGames` and `ISteamUserStats/GetSchemaForGame`.

```mermaid
flowchart LR
    Client -->|HTTP| Controller[Controller<br/>GameService.Api]
    Controller -->|Send command / query| Mediator[Mediator]
    Mediator -->|resolve from DI| Handler[Handler<br/>GameService.Application]
    Handler --> Repo[UserRepository]
    Handler --> Steam[SteamApiClient]
    Repo --> Cosmos[(Azure Cosmos DB)]
    Steam --> SteamApi[Steam Web API]
    Handler -->|map to DTO| Controller
```

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (pinned in `global.json`)
- A Steam Web API key from <https://steamcommunity.com/dev/apikey>
- An Azure Cosmos DB account with a database `GameService` and a container `Users` (partition key `/id`)

### Configuration

The app reads `STEAM_API_KEY` and `Cosmos_ConnectionString` from configuration. **Never put them in `appsettings.json` or `launchSettings.json`.** Use user secrets for local development:

```sh
git clone https://github.com/RuvhuanGouws/GameServiceApi
cd GameServiceApi
dotnet user-secrets set "STEAM_API_KEY" "<your-steam-api-key>" --project GameServiceApi
dotnet user-secrets set "Cosmos_ConnectionString" "<your-cosmos-connection-string>" --project GameServiceApi
```

Or set them as environment variables:

```powershell
$env:STEAM_API_KEY = "<your-steam-api-key>"
$env:Cosmos_ConnectionString = "<your-cosmos-connection-string>"
```

```sh
export STEAM_API_KEY="<your-steam-api-key>"
export Cosmos_ConnectionString="<your-cosmos-connection-string>"
```

### Run

```sh
dotnet run --project GameServiceApi --launch-profile https
```

Swagger UI is available at <https://localhost:7193/swagger> in the Development environment.

## Running tests

```sh
dotnet test
```

The test suite covers the controllers (status codes and payloads for each outcome), the handlers (validation, Steam and repository interactions, error paths) and the mappers. External dependencies are mocked with Moq, so no Steam key or Cosmos account is needed. [GitHub Actions](.github/workflows/ci.yml) restores, builds and runs the tests on .NET 10 for every push and pull request to `master`.

## Endpoints

| Method | Route | Description |
| --- | --- | --- |
| `GET` | `/GameService/user/{steamId}` | Get a user's owned games |
| `GET` | `/GameService/{appId}` | Get a game's details and achievement schema |
| `GET` | `/User` | Get all users |
| `GET` | `/User/{id}` | Get a user by internal id |
| `GET` | `/User/Steam/{steamId}` | Get a user by SteamID |
| `POST` | `/User` | Create a user (`steamId`, `displayName`, `email`) |

---

This is a personal portfolio project. It is licensed under the [MIT License](LICENSE).
