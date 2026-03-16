# Amateur Motorsport Competition Management Platform

A full-stack web application for managing amateur motorsport competitions — event creation, participant registration, results entry, and publishing.

## Stack

| Layer | Technology |
|-------|-----------|
| Frontend | Next.js 14, TypeScript, Tailwind CSS |
| Backend | ASP.NET Core 8, EF Core (modular monolith) |
| Database | PostgreSQL 16 |
| Auth | JWT (HttpOnly cookie) |

## Modules

- **Auth** — registration, email verification, login, password reset
- **Events** — create/publish events with competition classes and custom fields
- **Entries** — participant registration, status workflow (pending → confirmed/waitlisted/rejected), start number assignment
- **Results** — time/score entry per class, draft preview, publish with participant notification

## Quick Start (local)

### Prerequisites
- .NET 8 SDK
- Node.js 20+
- PostgreSQL 16

### Backend
```bash
cd backend
# Set connection string in appsettings.Development.json
dotnet run --project src/MotorsportPlatform.Api
```

### Frontend
```bash
cd frontend
npm install
# Copy .env.local.example to .env.local and set NEXT_PUBLIC_API_URL
npm run dev
```

### Docker Compose (full stack)
```bash
docker compose up
```
Frontend: http://localhost:3000
Backend API: http://localhost:5000

## Project Structure

```
├── backend/
│   ├── src/MotorsportPlatform.Api/
│   │   ├── Modules/Auth/
│   │   ├── Modules/Events/
│   │   ├── Modules/Entries/
│   │   ├── Modules/Results/
│   │   └── Infrastructure/
│   └── tests/
├── frontend/
│   └── src/
│       ├── app/          # Next.js App Router pages
│       ├── components/
│       └── lib/          # API client, auth context
└── docker-compose.yml
```
