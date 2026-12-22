# Chubb APAC – Motor & Property Claims Platform

The solution uses one Angular application for both claimants and claims staff, backend by an ASP.NET Core Web API and SQL Server.

## Scope
- JWT authentication with `Claimant`, `ClaimsOfficer` and `Manager` roles.
- Claimant: submit a motor/property claim, list own claims, view status/history, and respond to an open information request.
- Claims staff: view/filter claims, assign a claim to self, request additional information, record approval/rejection, and view operational metrics.
- Claim status history and assessment records.
- Dashboard: status counts, outstanding estimated exposure, approved settlement totals and officer workload.
- Transactional outbox. The business change and event record are written in the same database save; a background dispatcher logs events locally by default or publishes them to Kafka when enabled.
- Swagger API documentation and a Postman collection.

## Technology
| Layer | Selection |
|---|---|
| Frontend | Angular 20 standalone application, reactive forms, HttpClient |
| Backend | ASP.NET Core Web API on .NET 8 |
| Persistence | EF Core 8 + SQL Server (default); SQLite is an optional local fallback |
| Authentication | JWT bearer token and role-based endpoint authorization |
| Async integration | Transactional outbox + optional Confluent Kafka producer |
| API docs/testing | Swagger UI + Postman collection |

## Prerequisites
- .NET 8 SDK
- Node.js 20.19+ and npm
- SQL Server Express/Developer running locally (default instance: `localhost\SQLEXPRESS`)
- SQL Server Management Studio is useful for inspecting the database
- Optional: Kafka broker at `localhost:9092` to exercise the Kafka publisher

## Run locally

### 1. Backend

Open solution in Visual Studio 2022
Restore Nuget Package
Run

The launch profile binds the API to `http://localhost:5000`. On first start the application uses EF Core `EnsureCreated` to create the assessment database and seeds demo users and two sample claims. Swagger is available at:

`http://localhost:5000/swagger`

**SQL Server connection:** The default connection string is in `backend/Chubb.Claims.Api/appsettings.json` and uses the `SQLEXPRESS` named instance. Change it to match your local SQL Server instance if needed. The SQL login running the API must be allowed to create the database, or create `ChubbClaimsAssessment` first and grant the login access.

**SQLite fallback:** To run without SQL Server, change `Database:Provider` to `Sqlite` and `ConnectionStrings:Claims` to `Data Source=claims-assessment.db`. The SQLite EF provider is included. This is only a local convenience; SQL Server remains the assessment default.

### 2. Frontend

Open a second terminal in `frontend`:

```powershell
npm install
npm start
```

Open `http://localhost:4200`. The API base URL is currently `http://localhost:5000/api` in `src/app/core/auth.service.ts` and `claims-api.service.ts`; update those constants if the API is hosted elsewhere.

### 3. Demo accounts

All seeded accounts use the password `Passw0rd!`.

| Role | Email | Capabilities |
|---|---|---|
| Claimant | `claimant@demo.com` | Submit and track own claims; respond to information requests |
| Claims officer | `officer@demo.com` | Review queue, assign claims to self, request information, decide claims |
| Manager | `manager@demo.com` | Review queue, assign to a claims officer, request information, decide claims, view workload |

The login screen includes quick-fill buttons for each demo account. Credentials and JWT signing secret are for local assessment use only.

## Kafka (optional)

Kafka integration is intentionally disabled by default so the application can be demonstrated without another infrastructure dependency. To enable it:

1. Start a Kafka broker reachable at `localhost:9092`.
2. Set `Kafka:Enabled` to `true` in `appsettings.json`.
3. Set `Kafka:BootstrapServers` and `Kafka:Topic` as appropriate.
4. Restart the API and perform a claim operation.

The outbox dispatcher publishes event payloads to `claims.events` (default), with `event-id` and `event-type` Kafka headers. It records a row as processed only after the publisher returns successfully. Delivery is **at-least-once**, so a production consumer should be idempotent using the outbox message ID/event ID. With Kafka disabled, the same outbox is drained to structured application logs to keep the demo self-contained.

## API overview

| Method | Endpoint | Role | Purpose |
|---|---|---|---|
| POST | `/api/auth/login` | Public | Obtain JWT |
| GET | `/api/auth/me` | Authenticated | Current user |
| POST | `/api/claims` | Claimant | Submit claim |
| GET | `/api/claims/mine` | Claimant | List own claims |
| GET | `/api/claims` | Staff | List/filter claims (`?status=Submitted`) |
| GET | `/api/claims/{id}` | Authenticated | Claim detail, history and assessments |
| POST | `/api/claims/{id}/assign` | Staff | Assign to self (officer) or selected officer (manager) |
| POST | `/api/claims/{id}/request-information` | Staff | Ask claimant for information |
| POST | `/api/claims/{id}/respond-information` | Claimant | Respond to the latest open request |
| POST | `/api/claims/{id}/decision` | Staff | Approve or reject claim |
| GET | `/api/dashboard/summary` | Staff | Workload and liability summary |
| GET | `/api/users/claims-officers` | Staff | List assignable claims officers |

Detailed sample requests and a token-saving Postman collection are in [`postman/Chubb-Claims-Assessment.postman_collection.json`](postman/Chubb-Claims-Assessment.postman_collection.json).

## Repository layout

```text
backend/Chubb.Claims.Api/  ASP.NET Core API, domain, EF Core, auth, outbox
frontend/                  Angular claimant + staff portal
postman/                   API collection
scripts/                   Local utility scripts
 docs/                     Solution write-up, AI journal, assumptions, diagrams
```

## Validation note

The source and configuration files are included, but this generated workspace did not have the .NET SDK or installed npm dependencies available, and network package restore was unavailable. Therefore I could not run `dotnet build`, `dotnet test`, `npm install` or `ng build` here. Run the commands above on the development laptop before submission and fix any environment-specific issues. The code has not been represented as build-verified.
