# AidConnect acceptance test checklist

Record the actual date, tester, test data and result for each run. The checklist is a test plan, not evidence that a test has already passed.

## A. Setup and smoke checks

- [ ] Apply EF Core migrations to a clean SQL Server LocalDB database.
- [ ] Confirm the API starts and `/swagger` loads.
- [ ] Confirm the React app starts on `http://localhost:5173` and login is displayed.
- [ ] Confirm the browser can call the API without a CORS/network error.
- [ ] Confirm seeded System Administrator, legacy Admin and Emergency Coordinator can log in.

## B. Role and access-control checks

- [ ] Citizen public registration creates a Citizen role only; it must not accept a client-supplied privileged role.
- [ ] System Administrator can create each of the eight staff-role types.
- [ ] Partner Organisation Officer account creation requires an active organisation.
- [ ] Each role receives its intended navigation pages after login.
- [ ] Calling a restricted API with the wrong role returns HTTP 403.
- [ ] An inactive account cannot log in.
- [ ] A Citizen cannot read or modify another Citizen's requests, volunteer tasks, profile or shelter registration.
- [ ] Last active System Administrator cannot be demoted or deactivated.

## C. Citizen and case workflow

- [ ] Citizen can create and update their household profile.
- [ ] Citizen can submit an aid request with a valid resource item and location.
- [ ] Citizen can view only their own requests.
- [ ] Duplicate request conflict is returned for an equivalent request from the same account/disaster/type/location.
- [ ] Authorised case staff can review and update request status.
- [ ] Request history shows creation, edit and status-change events.
- [ ] Citizen can submit one 1–5 rating only after their own request is Completed.

## D. AI decision-support and governance

- [ ] Analyse a valid aid request and confirm an AI recommendation is stored.
- [ ] Recommendation shows the explanation and indicative confidence score.
- [ ] Authorised staff can approve/reject and optionally override priority.
- [ ] Audit endpoint returns original recommendation and human decision evidence.
- [ ] Duplicate candidates are shown for review; no request is automatically merged or deleted.
- [ ] Demand forecast endpoint returns its method and time-window values.
- [ ] Review flags are advisory and do not alter request status.

## E. Resource and shelter workflows

- [ ] Resource manager can create/update resources; unauthorised roles cannot.
- [ ] Resource allocation rejects quantities above available stock.
- [ ] Effective allocation priority considers request priority and disaster severity.
- [ ] Shortage/competing-demand test case produces a safe, reviewable result.
- [ ] Shelter administrator can create/update a shelter.
- [ ] Citizen can check capacity and request accommodation.
- [ ] Registration cannot exceed available capacity.
- [ ] Staff can check out a registration and availability is recalculated.

## F. Volunteer workflows

- [ ] Citizen can register a volunteer profile linked to their signed-in account.
- [ ] Citizen cannot register a duplicate profile or impersonate another email.
- [ ] Volunteer Coordinator can verify/reject a pending volunteer and record notes.
- [ ] Only active, verified, available volunteers can be assigned tasks.
- [ ] Citizen can see and accept only tasks assigned to their volunteer profile.
- [ ] Citizen can complete an accepted task.
- [ ] Volunteer Coordinator can inspect submitted availability windows.
- [ ] Overlapping or past availability slots are rejected.

## G. Donor and partner workflows

- [ ] Donor/Funding Officer can add donors and record cash/material donations.
- [ ] Donation allocation records are traceable to a donation and disaster.
- [ ] System Administrator can create, update and deactivate partner organisations.
- [ ] Partner officer can see only their linked organisation and that organisation's offers.
- [ ] Partner officer can submit an assistance offer.
- [ ] Coordinator/Incident Case Manager can approve/reject a pending offer with review notes.

## H. Notifications and external services

- [ ] In-app notification is persisted and visible in the Notifications page.
- [ ] Duplicate notification test does not create repeated identical alerts within the configured deduplication window.
- [ ] If SMTP is configured, test a controlled email delivery; otherwise record email as not configured.
- [ ] Confirm map tiles and geocoding work while connected to the network.
- [ ] Confirm map-backed functions degrade gracefully if the external service is unavailable.

## I. Visual and responsive checks

- [ ] Confirm the role sidebar only displays permitted navigation items.
- [ ] Check all pages on desktop width and mobile/tablet widths.
- [ ] Check forms show required fields and understandable API errors.
- [ ] Check data tables can scroll horizontally on narrow screens.
- [ ] Check empty/loading/success/error states are understandable.

## Result record

| Test group | Passed | Failed | Not run | Evidence / notes |
|---|---:|---:|---:|---|
| Setup and smoke | | | | |
| Roles and access control | | | | |
| Citizen and case | | | | |
| AI and governance | | | | |
| Resource and shelter | | | | |
| Volunteer | | | | |
| Donor and partner | | | | |
| Notifications and external services | | | | |
| Visual and responsive | | | | |
