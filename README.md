AidConnect — AI-Powered Humanitarian Crisis Management and Aid Coordination Platform
A modular-monolith prototype for the SE205.3 Software Architecture coursework. The solution contains a React web client, ASP.NET Core Web API, SQL Server persistence, JWT authentication, role-based access control, AI-assisted rule-based decision support, notifications, and map/geocoding/routing integrations.
> **Prototype notice:** The AI components in this submission are explainable rule-based decision-support heuristics, not a trained machine-learning model. Scores are advisory indicators, not calibrated probabilities. Authorised staff remain responsible for approval, rejection, or overrides.
1. Project structure
```text
AidConnect/
├── AidConnect.API/              # ASP.NET Core Web API and EF Core data layer
│   ├── Controllers/             # REST API endpoints
│   ├── Data/                    # ApplicationDbContext and seeded accounts
│   ├── DTOs/                    # Request/response contracts
│   ├── Interfaces/              # Repository abstractions
│   ├── Migrations/              # SQL Server schema migrations
│   ├── Models/                  # Domain entities
│   ├── Repositories/             # EF Core repository implementation
│   ├── Security/                # Canonical role names and access groups
│   ├── Services/                # Application and notification services
│   └── Strategies/              # Allocation strategy and factory
├── aidconnect-frontend/         # React + Vite client
│   └── src/                     # Role-aware pages, components and styles
├── docs/                        # Acceptance test checklist and technical notes
└── AidConnect.slnx
```
2. Technology and architecture
Architecture: Modular monolith. The client communicates with a single REST API; controllers delegate business decisions to application services and persistence abstractions.
Backend: C# / ASP.NET Core Web API, Entity Framework Core.
Database: SQL Server (LocalDB by default for local coursework development).
Frontend: React, Vite, CSS, Leaflet.
Authentication: JWT bearer tokens and ASP.NET Core role authorisation.
Mapping: Leaflet with OpenStreetMap tiles; Nominatim geocoding and OSRM route calculation.
Notifications: persisted in-app notifications processed by an asynchronous background worker; optional SMTP email.
Design patterns used
Pattern	Location / use
Repository	`Interfaces/IRepository.cs`, `Repositories/EfRepository.cs`; application services depend on persistence abstraction.
Dependency Injection	`Program.cs`; repositories, strategies and application services are registered in the service container.
Factory	`Strategies/AllocationStrategyFactory.cs` selects the allocation priority strategy.
Strategy	`Strategies/HighestPriorityWinsStrategy.cs` calculates the effective urgency from request priority and disaster severity.
Observer / Pub-Sub style	`NotificationQueueService` publishes events to a bounded asynchronous channel consumed by `NotificationBackgroundService`.
3. Principal roles
The nine coursework actors are represented by these role names. A single login endpoint issues a token containing the account's role; the client displays a role-specific navigation menu and the API independently checks permissions.
Coursework actor	Account role	Main workspace
Affected Person / Citizen	`Citizen`	Citizen Portal, profile, own requests, shelters, volunteer self-service
Emergency Coordinator	`Emergency Coordinator`	Coordination, incidents, requests, resources, shelters, volunteers, donations and partners
Incident / Case Manager	`Incident Case Manager`	Aid request review, disaster/case coordination and AI recommendations
Resource and Logistics Manager	`Resource and Logistics Manager`	Resources, resource allocations and request visibility
Shelter Administrator	`Shelter Administrator`	Shelter records and occupancy/registration workflow
Volunteer Coordinator	`Volunteer Coordinator`	Volunteer verification, assignments and availability schedule
Donor / Funding Officer	`Donor / Funding Officer`	Donors, donations and donation allocations
Partner Organisation Officer	`Partner Organisation Officer`	Own organisation's assistance offers and operational overview
System Administrator	`System Administrator`	User/role management and organisation management
The legacy `Admin` role is retained as a compatibility alias for existing database accounts. Public registration creates Citizen accounts only. Staff accounts must be created by a System Administrator. Partner Organisation Officer accounts must be linked to an active organisation.
4. Local setup (Windows)
Prerequisites
.NET 10 SDK (matching `AidConnect.API.csproj`).
SQL Server LocalDB or a SQL Server instance.
Node.js 22 LTS (or another version supported by the installed Vite 8 release).
Visual Studio / Visual Studio Code and a browser.
4.1 Configure the database
The default connection string is in `AidConnect.API/appsettings.json` and targets SQL Server LocalDB:
```text
Server=(localdb)\MSSQLLocalDB;Database=AidConnectDB;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True
```
Open Command Prompt in the `AidConnect.API` folder. Install the EF tool if it is not already available:
```cmd
dotnet tool install --global dotnet-ef --version 10.0.15
```
If it is already installed, update it with:
```cmd
dotnet tool update --global dotnet-ef --version 10.0.15
```
Apply all migrations, including the organisation, citizen-profile, request-history and feedback tables:
```cmd
dotnet ef database update
```
Do this before starting the API because startup seeds the default staff accounts and expects the database tables to exist.
4.2 Run the backend
From the repository root:
```cmd
dotnet run --project "AidConnect.API\AidConnect.API.csproj"
```
The HTTP development endpoint is `http://localhost:5035`. Swagger is available at `http://localhost:5035/swagger` when the application runs in Development.
4.3 Run the frontend
Open a second Command Prompt:
```cmd
cd aidconnect-frontend
npm ci
npm run dev
```
Open `http://localhost:5173`.
The API base URL defaults to `http://localhost:5035`. To change it, create `aidconnect-frontend/.env.local`:
```env
VITE_API_URL=http://localhost:5035
```
Restart Vite after changing the environment file.
5. Development sign-in accounts
The application seeds these local development accounts when the database has been migrated:
Role	Email	Password
System Administrator	`systemadmin@aidconnect.com`	`SystemAdmin@Connect2026!`
Legacy Admin	`admin@aidconnect.com`	`Admin@Connect2026!`
Emergency Coordinator	`coordinator@aidconnect.com`	`Coordinator@Connect2026!`
These are coursework development credentials only. Change all seeded passwords and the JWT signing key before deployment or sharing outside the local coursework environment. Do not commit real SMTP passwords, API keys, or production secrets to source control.
Citizens can register from the login page. Other staff accounts are created by a System Administrator under User Management. Create the partner organisation first under Organizations, then assign that organisation when creating a Partner Organisation Officer.
6. Main implemented workflows
Citizen registration and login; personal/household profile management.
Citizen assistance requests with requested-resource items, request tracking, status timeline and post-completion feedback.
Role-based case, disaster, resource, shelter, volunteer, donor and partner workspaces.
Resource stock checks and allocation decisions that consider urgency and current demand/availability.
Shelter capacity and citizen registration/check-out workflow.
Volunteer registration from a Citizen account, staff verification/rejection, availability scheduling, task assignment, acceptance and completion.
Donor, donation and donation-allocation records.
Partner organisation records, linked partner-officer accounts and reviewable assistance offers.
Rule-based request-priority recommendations, human review/override audit, potential duplicate candidates, demand trend projection and unusual-request review flags.
In-app notification events processed asynchronously; email is optional and requires SMTP configuration.
Map display, address search/geocoding and route calculation using OpenStreetMap/Nominatim/OSRM services.
7. Optional email configuration
In-app notifications are stored in the database even when email is not configured. To enable SMTP email, use .NET user-secrets in the `AidConnect.API` project instead of putting credentials in `appsettings.json`:
```cmd
dotnet user-secrets set "EmailSettings:SenderName" "AidConnect" 
dotnet user-secrets set "EmailSettings:SenderEmail" "your-sender@example.com"
dotnet user-secrets set "EmailSettings:SmtpServer" "smtp.example.com"
dotnet user-secrets set "EmailSettings:Username" "your-smtp-username"
dotnet user-secrets set "EmailSettings:AppPassword" "your-smtp-app-password"
dotnet user-secrets set "EmailSettings:Port" "587"
```
Use the settings required by your actual email provider. Never paste a real password into coursework screenshots or a public repository.
8. Testing
See `docs/ACCEPTANCE_TEST_CHECKLIST.md` for repeatable role and workflow checks and `docs/COURSEWORK_REQUIREMENTS_MATRIX.md` for a scope cross-check against the brief. Import `Postman/AidConnect.postman_collection.json` to start API checks after applying the database migrations. Recommended end-to-end scenario:
Log in as a System Administrator and create an organisation and staff accounts.
Register a Citizen and sign in as that Citizen.
Save the household profile, register a volunteer profile and add availability.
Submit an aid request; sign in as an Incident Case Manager / Emergency Coordinator to review it.
Generate an AI recommendation; approve or reject it and inspect the audit record.
Verify the volunteer and assign a task; sign in as that Citizen to accept and complete it.
Allocate resources or register the citizen at a shelter; verify capacity cannot be over-allocated.
Complete an aid request and submit citizen feedback.
Sign in as a Partner Organisation Officer, submit an assistance offer and review it as a coordinator.
9. Known limitations and operational notes
AI assistance is rule-based and explainable; it is not a trained or externally hosted machine-learning service. Forecasts are simple trend extrapolations and anomaly rules are review flags, not fraud determinations.
Notification processing uses a bounded in-memory queue. Notifications are saved to SQL Server by the background worker and duplicate notifications are suppressed by the existing notification service, but queued work can be lost if the application process stops before the queue item is processed. A durable broker/outbox would be required for production-grade recovery guarantees.
Email requires valid SMTP configuration. SMS and mobile push notifications are not configured in this prototype.
OpenStreetMap, Nominatim and OSRM are third-party public services; availability, usage limits and terms apply. Provide a production provider or self-hosted service for high-volume deployment.
File evidence upload, multilingual generative AI responses, a donor-campaign accounting module, external payment processing, SMS/mobile push and API rate limiting are not configured in this prototype. The request form accepts detailed text and location information, but a secure evidence-file repository would be a future extension.
SQL Server migration and backend build must be run on a machine with the .NET 10 SDK and SQL Server. See the test checklist and report the actual local results rather than treating static source checks as runtime tests.
10. Coursework packaging
The final submission ZIP should include this source tree, the report PDF, demo link/recording details, database scripts/setup information and any required evidence. Keep personal API keys and passwords out of the ZIP. Check the module's latest submission instructions before uploading.
