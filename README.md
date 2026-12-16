# TaskFlow — Multi-Tenant Project & Task Management API (.NET 8)

A layered **ASP.NET Core 8 Web API** with **Entity Framework Core (SQLite)**, **JWT Authentication & RBAC**, **SignalR Real-Time Updates**, **Swagger/OpenAPI**, and **xUnit Integration Tests**.

## Live Demo Video

> **[Watch Full Walkthrough Video (Swagger UI + Live SignalR + RBAC Demo)](https://drive.google.com/file/d/1iESZtCXEi5eTJNjeBtogJoULt0VoHv8s/view?usp=sharing)**

The demo covers end-to-end live verification against the running `.NET 8` server:
- **Tests & Health:** `dotnet test` (`5/5` xUnit integration tests passing) and `GET /health`
- **Authentication & Authorization:** Member registration (`201 Created`), Admin login (`200 OK` JWT), Swagger Bearer auth, and `GET /api/Auth/me`
- **Projects, Tasks & Live SignalR:** Creating projects/tasks, updating status, filtering/pagination, and deleting tasks on Swagger while real-time `TaskCreated`, `TaskUpdated`, and `TaskDeleted` events stream over `/hubs/tasks`
- **Error Handling & Multi-Tenant RBAC:** RFC 7807 `ProblemDetails` (`404 Not Found`) and tenant isolation enforcement (`403 Forbidden` when an unassigned member accesses another project)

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

Open Swagger UI at `http://localhost:5000/swagger` (or the printed `localhost` port), or import `/swagger/v1/swagger.json` into Postman.  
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
