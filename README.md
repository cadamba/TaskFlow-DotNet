# TaskFlow — Multi-Tenant Project & Task Management API (.NET 8)

A layered **ASP.NET Core 8 Web API** with **Entity Framework Core (SQLite)**, **JWT Authentication & RBAC**, **SignalR Real-Time Updates**, **Swagger/OpenAPI**, and **xUnit Integration Tests**.

## Architecture

- **Controllers (`TaskFlow.Api/Controllers`):** Thin REST endpoints for Auth, Projects, and Tasks (`AuthController`, `ProjectsController`, `TasksController`).
- **Application Layer (`TaskFlow.Api/Application`):** Interface-driven services (`AuthService`, `ProjectService`, `TaskService`, `TokenService`), validated DTOs, and `AppException` error semantics.
- **Domain (`TaskFlow.Api/Domain`):** `AppUser`, `ProjectItem`, `TaskItem`, `WorkStatus`, `TaskPriority`.
- **Infrastructure (`TaskFlow.Api/Infrastructure`):** `AppDbContext` (EF Core Fluent API, unique email index, cascade rules) and `DataSeeder`.
- **Middleware & Real-Time (`TaskFlow.Api/Middleware`, `Hubs`):** `GlobalExceptionMiddleware` returning RFC 7807 `ProblemDetails`, plus authenticated `TaskHub` (`/hubs/tasks`) broadcasting `TaskCreated`, `TaskUpdated`, and `TaskDeleted` to project subscribers.

## Quick Start

```bash
dotnet test
dotnet run --project TaskFlow.Api
```

Open Swagger UI at `http://localhost:5000/swagger` (or the printed `localhost` port).  
Seeded accounts (password: `Password123!`):
- `admin@taskflow.dev` (`Admin`)
- `member@taskflow.dev` (`Member`)

## Key Endpoints

| Method | Path | Description |
| --- | --- | --- |
| `POST` | `/api/auth/register` | Register a member account |
| `POST` | `/api/auth/login` | Authenticate & receive JWT bearer token |
| `GET` | `/api/auth/me` | Current user profile |
| `GET/POST` | `/api/projects` | List accessible projects or create one |
| `GET/PUT/DELETE` | `/api/projects/{id}` | Project details, update, delete (owner/admin only) |
| `GET/POST` | `/api/projects/{projectId}/tasks` | Paginated, filtered, searchable tasks or create task |
| `PATCH/DELETE` | `/api/tasks/{taskId}` | Update status/fields (broadcasts via SignalR) or delete |
| `WS` | `/hubs/tasks` | SignalR hub (`JoinProject`, `LeaveProject`) |
