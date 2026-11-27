# Coursework requirements cross-check

This matrix maps the current prototype source to the SE205.3 Coursework 2026 brief. It is a source review, not a claim that every runtime workflow has passed on a Windows/SQL Server machine.

| Coursework area | Prototype implementation | Review status |
|---|---|---|
| Nine principal actors (p.2) | Nine canonical account roles, role-aware frontend menus and API authorization groups; legacy `Admin` accounts remain supported | Implemented in source; verify each role with a real account using the acceptance checklist |
| Citizen Portal (p.3) | Public Citizen registration, household profile, aid request, request tracking/history, shelter registration, volunteer self-service and post-completion feedback | Core flows implemented; secure supporting-evidence file upload is not configured |
| Emergency Coordination (p.3) | Disaster/request views, request status changes, operational pages and notifications | Core operational views implemented; validate each role's exact authorization in local API tests |
| AI decision support (pp.3–4) | Explainable rule-based priority analysis, confidence indicator, duplicate candidates, demand trend projection and review flags | Advisory rules implemented; not a trained ML model and confidence is not a calibrated probability |
| Human-in-the-loop (p.4) | Approve/reject/override fields and AI recommendation audit data | Implemented in source; execute the API review/audit scenario locally |
| Resource/logistics (p.4) | Resource inventory, allocations, multi-constraint stock/demand/disaster checks and priority Strategy/Factory | Core logic implemented; run a shortage competition test with controlled sample data |
| Shelter management (p.4) | Shelter records, capacity checks, registrations and check-out | Core workflow implemented; test over-capacity rejection locally |
| Volunteer management (p.4) | Citizen registration, staff verification/rejection, availability, task assignment, acceptance and completion | Core workflow implemented; verify using separate Citizen and Volunteer Coordinator accounts |
| Donor/donation (p.4) | Donor, monetary/material donation and allocation records | Core recordkeeping implemented; campaign and expenditure accounting is not configured |
| Partner organisations (pp.2, 5) | Organisation records, account-to-organisation link, partner offers and staff review | Core offer workflow implemented; verify cross-organisation data isolation locally |
| Communication (p.5) | Persisted in-app notifications with asynchronous background processing; optional SMTP email | In-app implemented; SMTP needs configuration; SMS and push are not configured |
| Mapping (p.5) | Leaflet/OpenStreetMap display and public Nominatim/OSRM integrations where configured in the existing client | Code included; internet/provider availability and usage limits affect live behaviour |
| Backend/database/security (pp.5–6) | ASP.NET Core Web API, EF Core/SQL Server, JWT, password hashing, RBAC, validation, repository abstraction | Source implemented; apply the new migration and build/test on .NET 10 + SQL Server |
| Design patterns (p.9) | Repository, DI, Factory, Strategy and Observer/Pub-Sub-style notification queue | Implemented in source; describe the bounded in-memory queue limitation in the report |
| Reliability/advanced requirements (pp.6, 11) | Transactions for request creation, duplicate candidate review, multi-constraint stock checks, asynchronous notification worker | Partial: queue is in-memory (not durable); retry/outbox guarantees and rate limiting are not configured |
| Required report diagrams/evidence (pp.9–10) | Test plan and Postman starter collection included | Not supplied as a fabricated report/video; the group must add its own diagrams, contribution evidence, screenshots and demo recording |

## Verification still required on the project machine

1. Apply EF Core migrations to a clean SQL Server LocalDB database.
2. Run `dotnet build` with the .NET 10 SDK.
3. Run `npm ci`, `npm run lint`, and `npm run build` on Windows or another supported Node environment.
4. Execute `docs/ACCEPTANCE_TEST_CHECKLIST.md` and retain screenshots/API responses for the report.
5. Confirm the team's report diagrams, individual contributions, and demonstration video/link are included in the final LMS submission package.
