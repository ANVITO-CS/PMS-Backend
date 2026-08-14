# Project Management System (PMS)

Full-stack sample app: **.NET 8 Web API (Clean Architecture)** + **Angular 18 (standalone components)**.

This was hand-built as source (no `dotnet`/`ng` CLI available in the generating environment), so run the
restore/install steps below before building.

## Features implemented
1. JWT-based login, route guard, and HTTP interceptor attaching the token to every API call.
2. Dashboard: total/active employees, total/active projects, department-wise employee bar chart.
3. Project list: server-side pagination, search, and column sorting; create/view/edit/delete.
4. Employee assignment to a project with allocation %, enforced server-side:
   - only active employees can be assigned,
   - no duplicate assignment to the same project,
   - an employee's total allocation across all projects cannot exceed 100%.
5. Task management per project (create/edit/delete), with an employee typeahead search
   using RxJS `debounceTime` + `distinctUntilChanged` + `switchMap` (auto-cancels stale
   in-flight requests) + `takeUntil` (cleans up on component destroy).
6. Global HTTP error interceptor: 401 logs the user out and redirects to `/login`;
   other errors (400/404/409) are surfaced with the API's message.
7. Centralized API exception-handling middleware mapping domain exceptions to
   404 / 400 / 409 / 401 with a consistent JSON error shape.
8. Department-wise employee counts, both on the dashboard and via `/api/departments`.
9. Full audit trail (`AuditLogs` table) for create/update/delete/assign/remove actions.
10. Optimistic concurrency on `Project` via SQL Server `rowversion` - the client
    round-trips the `RowVersion` it last read; a conflicting update returns `409`.
11. Server-side pagination + indexed columns (ProjectCode, Status, Employee.Email,
    Employee.DepartmentId, etc.) so list endpoints stay fast at large row counts.
12. Business rule: a `Completed` project is locked - edits, employee assignment/removal,
    and task changes are all rejected with a clear message (enforced in the service layer,
    not just the UI).
13. Clean layering (Domain -> Application -> Infrastructure -> API) makes it straightforward
    to add new entities/features without touching unrelated layers.

## Solution structure

```
backend/
  ProjectManagement.sln
  src/
    ProjectManagement.Domain/         entities, enums (no dependencies)
    ProjectManagement.Application/    DTOs, service interfaces + implementations, business rules
    ProjectManagement.Infrastructure/ EF Core DbContext, JWT/auth, seed data
    ProjectManagement.API/            controllers, Program.cs, middleware, appsettings

frontend/
  pms-ui/
    src/app/
      core/       models, services, guards, interceptors
      features/   login, shell (nav), dashboard, projects (list/detail/form)
      shared/     reusable modal component
```

## Backend - setup

Requires: .NET 8 SDK, SQL Server (or LocalDB), `dotnet-ef` tool.

```bash
cd backend
dotnet restore

# Update the connection string if needed:
#   src/ProjectManagement.API/appsettings.json -> ConnectionStrings:DefaultConnection

cd src/ProjectManagement.API
dotnet tool install --global dotnet-ef   # if not already installed
dotnet ef migrations add InitialCreate --project ../ProjectManagement.Infrastructure --startup-project .
dotnet ef database update --project ../ProjectManagement.Infrastructure --startup-project .

dotnet run
# Swagger UI: http://localhost:5000/swagger
```

The app auto-applies migrations and seeds sample data on startup (5 departments, 40 employees,
4 projects) plus a default login:

- **Username:** `admin`
- **Password:** `Admin@123`

Change `Jwt:Key` in `appsettings.json` to a real random secret (32+ chars) before deploying.

## Frontend - setup

Requires: Node.js 18+, npm.

```bash
cd frontend/pms-ui
npm install
npm start
# App: http://localhost:4200
```

`src/environments/environment.ts` points at `http://localhost:5000/api` by default - update it
if your API runs on a different port.

## Notes / assumptions made
- Roles (`Admin`/`Manager`/`Viewer`) exist on `User` for future role-based authorization,
  but all endpoints currently just require *any* authenticated user (`[Authorize]`) - add
  `[Authorize(Roles = "Admin")]` etc. where you need stricter control.
- No refresh-token flow; the JWT simply expires after `Jwt:ExpiryMinutes` (default 60) and
  the user is redirected to log in again.
- Employee assignment removal is blocked while the employee has open (non-Completed) tasks
  on that project, to avoid orphaning work.
- No UI framework (Material/Bootstrap) was added, to keep `npm install` dependency-light;
  styling is hand-written CSS in `styles.scss` and per-component `.scss` files.
