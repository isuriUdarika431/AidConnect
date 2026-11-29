import { useCallback, useEffect, useState } from "react";

const API_URL = import.meta.env.VITE_API_URL || "http://localhost:5035";

import { STAFF_ROLES } from "./roleMenus.js";

async function apiRequest(token, path, options = {}) {
    const response = await fetch(`${API_URL}${path}`, {
        ...options,
        headers: {
            ...(options.body ? { "Content-Type": "application/json" } : {}),
            Authorization: `Bearer ${token}`,
            ...(options.headers || {}),
        },
    });
    const text = await response.text();
    let data;
    try { data = text ? JSON.parse(text) : null; } catch { data = text; }
    if (!response.ok) {
        const message = data?.message || data?.title || (typeof data === "string" ? data : "");
        throw new Error(message || `Request failed (${response.status}).`);
    }
    return data;
}

function PageHeading({ title, description, action }) {
    return <div className="role-page-heading">
        <div><p className="role-eyebrow">AIDCONNECT WORKSPACE</p><h2>{title}</h2><p>{description}</p></div>
        {action}
    </div>;
}

function Notice({ error, message }) {
    return <>
        {message && <div className="role-notice success">{message}</div>}
        {error && <div className="role-notice error">{error}</div>}
    </>;
}

function Empty({ children = "No records found." }) {
    return <div className="role-empty"><span>◌</span><p>{children}</p></div>;
}

function Table({ columns, rows, rowKey = "id", renderRow }) {
    return <div className="role-table-wrap"><table className="role-table"><thead><tr>{columns.map((col) => <th key={col}>{col}</th>)}</tr></thead>
        <tbody>{rows.map((row, index) => <tr key={row[rowKey] ?? index}>{renderRow(row)}</tr>)}</tbody>
    </table></div>;
}

function Field({ label, value, onChange, type = "text", required = false, options, placeholder, min, step }) {
    return <label className="role-field"><span>{label}{required && <i> *</i>}</span>
        {options ? <select value={value ?? ""} required={required} onChange={(e) => onChange(e.target.value)}>
            <option value="">Select {label.toLowerCase()}</option>{options.map((option) => typeof option === "string"
                ? <option key={option} value={option}>{option}</option>
                : <option key={option.value} value={option.value}>{option.label}</option>)}
        </select> : <input type={type} value={value ?? ""} required={required} min={min} step={step}
            placeholder={placeholder || ""} onChange={(e) => onChange(e.target.value)} />}
    </label>;
}

function FormCard({ title, onSubmit, onCancel, busy, children, submitLabel = "Save" }) {
    return <form className="role-form-card" onSubmit={onSubmit}>
        <div className="role-form-heading"><h3>{title}</h3>{onCancel && <button type="button" className="role-link-button" onClick={onCancel}>Close ×</button>}</div>
        <div className="role-form-grid">{children}</div>
        <div className="role-form-actions"><button type="submit" className="primary-button" disabled={busy}>{busy ? "Saving..." : submitLabel}</button>
            {onCancel && <button type="button" className="secondary-button" onClick={onCancel}>Cancel</button>}</div>
    </form>;
}

export default function RoleModulePage({ page, token, user, userId, onRefresh }) {
    const [rows, setRows] = useState([]);
    const [resources, setResources] = useState([]);
    const [shelters, setShelters] = useState([]);
    const [disasters, setDisasters] = useState([]);
    const [donors, setDonors] = useState([]);
    const [donations, setDonations] = useState([]);
    const [volunteers, setVolunteers] = useState([]);
    const [organizations, setOrganizations] = useState([]);
    const [offers, setOffers] = useState([]);
    const [citizenProfile, setCitizenProfile] = useState(null);
    const [historyRows, setHistoryRows] = useState([]);
    const [historyRequestId, setHistoryRequestId] = useState(null);
    const [volunteerProfile, setVolunteerProfile] = useState(null);
    const [overview, setOverview] = useState(null);
    const [query, setQuery] = useState("");
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState("");
    const [message, setMessage] = useState("");
    const [showForm, setShowForm] = useState(false);
    const [form, setForm] = useState({});

    const load = useCallback(async () => {
        setBusy(true); setError(""); setMessage("");
        try {
            switch (page) {
                case "Citizen Portal":
                    if (!userId) throw new Error("Unable to identify the signed-in user.");
                    {
                        const [requestData, resourceData, shelterData, disasterData] = await Promise.all([
                            apiRequest(token, `/api/AidRequests/user/${userId}`),
                            apiRequest(token, "/api/Resources"),
                            apiRequest(token, "/api/Shelters"),
                            apiRequest(token, "/api/Disasters"),
                        ]);
                        setRows(requestData); setResources(resourceData); setShelters(shelterData); setDisasters(disasterData);
                    }
                    break;
                case "My Profile": {
                    const profile = await apiRequest(token, "/api/CitizenProfiles/me");
                    setCitizenProfile(profile);
                    setForm({ householdType: profile.householdType || "Individual", householdSize: profile.householdSize || 1,
                        address: profile.address || "", preferredLanguage: profile.preferredLanguage || "English",
                        accessibilityNeeds: profile.accessibilityNeeds || "", emergencyContactName: profile.emergencyContactName || "",
                        emergencyContactPhone: profile.emergencyContactPhone || "" });
                    break;
                }
                case "My Aid Requests":
                    setRows(await apiRequest(token, `/api/AidRequests/user/${userId}`));
                    break;
                case "Volunteer Availability Management":
                    setRows(await apiRequest(token, "/api/VolunteerAvailabilities"));
                    break;
                case "Find Shelters":
                    setRows(await apiRequest(token, "/api/Shelters"));
                    break;
                case "Volunteer Registration":
                    setVolunteerProfile(await apiRequest(token, "/api/Volunteers/my"));
                    break;
                case "My Volunteer Tasks":
                    setRows(await apiRequest(token, "/api/VolunteerTasks/my"));
                    break;
                case "Volunteer Availability":
                    setRows(await apiRequest(token, "/api/VolunteerAvailabilities/my"));
                    break;
                case "User Management": {
                    const [userData, organizationData] = await Promise.all([
                        apiRequest(token, "/api/Users"), apiRequest(token, "/api/Organizations"),
                    ]);
                    setRows(userData); setOrganizations(organizationData);
                    break;
                }
                case "Organizations":
                    setRows(await apiRequest(token, "/api/Organizations"));
                    break;
                case "Donors":
                    setRows(await apiRequest(token, "/api/Donors"));
                    break;
                case "Donations": {
                    const [donationData, donorData] = await Promise.all([
                        apiRequest(token, "/api/Donations"), apiRequest(token, "/api/Donors"),
                    ]);
                    setRows(donationData); setDonors(donorData);
                    break;
                }
                case "Donation Allocations": {
                    const [allocationData, donationData, disasterData] = await Promise.all([
                        apiRequest(token, "/api/DonationAllocations"),
                        apiRequest(token, "/api/Donations"), apiRequest(token, "/api/Disasters"),
                    ]);
                    setRows(allocationData); setDonations(donationData); setDisasters(disasterData);
                    break;
                }
                case "Resource Allocations": {
                    const [allocationData, resourceData, disasterData] = await Promise.all([
                        apiRequest(token, "/api/ResourceAllocations"),
                        apiRequest(token, "/api/Resources"), apiRequest(token, "/api/Disasters"),
                    ]);
                    setRows(allocationData); setResources(resourceData); setDisasters(disasterData);
                    break;
                }
                case "Volunteer Tasks": {
                    const [taskData, volunteerData] = await Promise.all([
                        apiRequest(token, "/api/VolunteerTasks"), apiRequest(token, "/api/Volunteers"),
                    ]);
                    setRows(taskData); setVolunteers(volunteerData);
                    break;
                }
                case "Partner Coordination": {
                    const [data, offerData, organizationData] = await Promise.all([
                        apiRequest(token, "/api/PartnerCoordination/overview"),
                        apiRequest(token, "/api/PartnerCoordination/offers"),
                        apiRequest(token, "/api/Organizations"),
                    ]);
                    setOverview(data); setRows(data.activeDisasterList || []); setOffers(offerData); setOrganizations(organizationData);
                    break;
                }
                default:
                    break;
            }
        } catch (e) { setError(e.message); }
        finally { setBusy(false); }
    }, [page, token, userId]);

    // Fetching data is an intentional external synchronization after the page is mounted.
    // eslint-disable-next-line react-hooks/set-state-in-effect
    useEffect(() => { void load(); }, [load]);

    const setValue = (key, value) => setForm((current) => ({ ...current, [key]: value }));
    const filteredRows = rows.filter((row) => JSON.stringify(row).toLowerCase().includes(query.toLowerCase()));

    async function submit(path, payload, method = "POST") {
        setBusy(true); setError(""); setMessage("");
        try {
            await apiRequest(token, path, { method, body: JSON.stringify(payload) });
            setShowForm(false); setForm({});
            await load(); setMessage("Saved successfully."); onRefresh?.();
        } catch (e) { setError(e.message); }
        finally { setBusy(false); }
    }

    async function updateDonationAllocationStatus(allocation, newStatus) {
        if (!allocation?.id) return;

        setBusy(true);
        setError("");
        setMessage("");

        try {
            await apiRequest(
                token,
                `/api/DonationAllocations/${allocation.id}/status`,
                {
                    method: "PUT",
                    body: JSON.stringify(newStatus)
                }
            );

            await load();

            setMessage(
                `Donation allocation DA-${allocation.id} updated to ${newStatus}.`
            );

            onRefresh?.();

        } catch (e) {
            setError(e.message);
        } finally {
            setBusy(false);
        }
    }

    async function markDonationReceived(donation) {
        if (!donation || donation.status !== "Pending") return;

        setBusy(true);
        setError("");
        setMessage("");

        try {
            await apiRequest(
                token,
                `/api/Donations/${donation.id}/status`,
                {
                    method: "PUT",
                    body: JSON.stringify("Received")
                }
            );

            await load();

            setMessage(`Donation DN-${donation.id} marked as Received successfully.`);
            onRefresh?.();

        } catch (e) {
            setError(e.message);
        } finally {
            setBusy(false);
        }
    }

    async function registerShelter(shelter) {
        const peopleText = window.prompt(`How many people need accommodation at ${shelter.shelterName}?`, "1");
        if (peopleText === null) return;
        const numberOfPeople = Number(peopleText);
        if (!Number.isInteger(numberOfPeople) || numberOfPeople <= 0) {
            setError("Enter a valid number of people."); return;
        }
        const notes = window.prompt("Additional notes (optional):", "") ?? "";
        await submit(`/api/Shelters/${shelter.id}/registrations`, { numberOfPeople, notes });
    }

    async function taskAction(task, action) {
        setError(""); setMessage(""); setBusy(true);
        try {
            await apiRequest(token, `/api/VolunteerTasks/${task.id}/${action}`, { method: "PUT" });
            await load();
            setMessage(action === "accept" ? "Task accepted." : "Task marked as completed.");
        } catch (e) { setError(e.message); }
        finally { setBusy(false); }
    }

    async function changeUserStatus(row) {
        setError(""); setMessage("");
        try {
            await apiRequest(token, `/api/Users/${row.id}/status`, {
                method: "PUT", body: JSON.stringify({ isActive: !row.isActive }),
            });
            await load(); setMessage(`Account ${row.isActive ? "deactivated" : "activated"}.`);
        } catch (e) { setError(e.message); }
    }

    async function changeUserRole(row, role) {
        if (!role || role === row.role) return;
        let organizationId = null;
        if (role === "Partner Organisation Officer") {
            const candidates = organizations.filter(o => o.isActive);
            if (row.organizationId) organizationId = row.organizationId;
            else if (candidates.length === 1) organizationId = candidates[0].id;
            else {
                const chosen = window.prompt(`Enter an active organisation ID (${candidates.map(o => `${o.id}: ${o.name}`).join(", ")})`);
                organizationId = chosen ? Number(chosen) : null;
            }
            if (!organizationId) { setError("Choose an active organisation before assigning this role."); return; }
        }
        try {
            await apiRequest(token, `/api/Users/${row.id}/role`, { method: "PUT", body: JSON.stringify({ role, organizationId }) });
            await load(); setMessage("User role updated.");
        } catch (e) { setError(e.message); }
    }

    async function reviewOffer(offer, decision) {
        const notes = decision === "Rejected" ? window.prompt("Enter the reason for rejection:", "") : window.prompt("Review note (optional):", "") ?? "";
        if (notes === null || (decision === "Rejected" && !notes.trim())) return;
        try {
            await apiRequest(token, `/api/PartnerCoordination/offers/${offer.id}/review`, {
                method: "PUT", body: JSON.stringify({ decision, notes }),
            });
            await load(); setMessage(`Offer ${decision.toLowerCase()}.`);
        } catch (e) { setError(e.message); }
    }


    async function viewRequestHistory(request) {
        setHistoryRequestId(request.id); setHistoryRows([]); setError("");
        try {
            setHistoryRows(await apiRequest(token, `/api/AidRequests/${request.id}/history`));
        } catch (e) { setError(e.message); }
    }

    async function submitRequestFeedback(request) {
        const rating = Number(window.prompt("Rate the assistance from 1 to 5:", "5"));
        if (!Number.isInteger(rating) || rating < 1 || rating > 5) { setError("Enter a rating from 1 to 5."); return; }
        const comments = window.prompt("Share your feedback (optional):", "");
        if (comments === null) return;
        try {
            await apiRequest(token, `/api/AidRequests/${request.id}/feedback`, {
                method: "POST", body: JSON.stringify({ rating, comments }),
            });
            setMessage("Thank you. Your feedback has been recorded.");
        } catch (e) { setError(e.message); }
    }

    async function saveCitizenProfile(event) {
        event.preventDefault();
        const payload = { ...form, householdSize: Number(form.householdSize || 1) };
        await submit("/api/CitizenProfiles/me", payload, "PUT");
        setCitizenProfile(payload);
    }

    function renderCitizenPortal() {
        return <>
            <div className="role-welcome-card">
                <div><p className="role-eyebrow">CITIZEN SUPPORT</p><h2>Hello, {user?.fullName || "there"}</h2>
                    <p>Submit an assistance request, follow its progress, or find an approved shelter.</p></div>
                <span className="role-welcome-icon">⌂</span>
            </div>
            <div className="role-summary-grid">
                <div className="role-summary-card"><span>My requests</span><strong>{rows.length}</strong><small>Recorded assistance requests</small></div>
                <div className="role-summary-card"><span>Available resources</span><strong>{resources.length}</strong><small>Resource categories listed</small></div>
                <div className="role-summary-card"><span>Open shelters</span><strong>{shelters.filter(s => s.status === "Open" && s.availableCapacity > 0).length}</strong><small>With available places</small></div>
            </div>
            <div className="role-two-column">
                <section className="role-card"><div className="role-card-heading"><div><h3>Request emergency assistance</h3><p>Complete all required fields to submit a request.</p></div></div>
                    <form onSubmit={(e) => { e.preventDefault(); submit("/api/AidRequests", {
                        requestTitle: form.requestTitle, requestType: form.requestType, description: form.description || "",
                        location: form.location, latitude: Number(form.latitude || 0), longitude: Number(form.longitude || 0),
                        peopleAffected: Number(form.peopleAffected), disasterId: form.disasterId ? Number(form.disasterId) : null,
                        items: [{ resourceId: Number(form.resourceId), quantityRequired: Number(form.quantityRequired), notes: form.itemNotes || "" }],
                    }); }}>
                        <div className="role-form-grid">
                            <Field label="Request title" value={form.requestTitle} onChange={v => setValue("requestTitle", v)} required placeholder="e.g. Drinking water needed" />
                            <Field label="Assistance category" value={form.requestType} onChange={v => setValue("requestType", v)} required options={["Food", "Water", "Medicine", "Shelter", "Transportation", "Accessibility Assistance", "Other"]} />
                            <Field label="Location / address" value={form.location} onChange={v => setValue("location", v)} required />
                            <Field label="People affected" type="number" min="1" value={form.peopleAffected || "1"} onChange={v => setValue("peopleAffected", v)} required />
                            <Field label="Latitude (optional)" type="number" step="any" value={form.latitude} onChange={v => setValue("latitude", v)} />
                            <Field label="Longitude (optional)" type="number" step="any" value={form.longitude} onChange={v => setValue("longitude", v)} />
                            <Field label="Related disaster (optional)" value={form.disasterId} onChange={v => setValue("disasterId", v)} options={disasters.map(d => ({ value: String(d.id), label: `${d.title} — ${d.location}` }))} />
                            <Field label="Requested resource" value={form.resourceId} onChange={v => setValue("resourceId", v)} required options={resources.map(r => ({ value: String(r.id), label: `${r.resourceName} (${r.unit})` }))} />
                            <Field label="Quantity needed" type="number" min="1" value={form.quantityRequired || "1"} onChange={v => setValue("quantityRequired", v)} required />
                        </div>
                        <label className="role-field role-field-full"><span>Description / supporting details</span><textarea rows="3" value={form.description || ""} onChange={e => setValue("description", e.target.value)} placeholder="Describe what happened and the help needed." /></label>
                        <button className="primary-button" type="submit" disabled={busy || resources.length === 0}>Submit assistance request</button>
                    </form>
                </section>
                <section className="role-card"><div className="role-card-heading"><div><h3>Available shelters</h3><p>Check availability before requesting accommodation.</p></div></div>
                    <div className="role-shelter-list">{shelters.filter(s => s.status === "Open").slice(0, 5).map(s => <div className="role-shelter-item" key={s.id}>
                        <div><strong>{s.shelterName}</strong><span>{s.location} · {s.availableCapacity} spaces available</span></div>
                        <button className="secondary-button" onClick={() => registerShelter(s)}>Request place</button>
                    </div>)}{shelters.filter(s => s.status === "Open").length === 0 && <Empty>No open shelters are currently listed.</Empty>}</div>
                </section>
            </div>
            <section className="role-card"><div className="role-card-heading"><div><h3>My latest assistance requests</h3><p>Track the progress of submitted requests.</p></div><button className="role-link-button" onClick={load}>Refresh</button></div>
                {rows.length ? <Table columns={["REFERENCE", "REQUEST", "LOCATION", "PEOPLE", "PRIORITY", "STATUS", "SUBMITTED"]} rows={rows.slice(0, 8)} renderRow={r => <><td>AC-{r.id}</td><td><strong>{r.requestTitle}</strong><small>{r.requestType}</small></td><td>{r.location}</td><td>{r.peopleAffected}</td><td><span className={`role-status ${String(r.priority).toLowerCase()}`}>{r.priority}</span></td><td><span className="role-status">{r.status}</span></td><td>{r.createdAt ? new Date(r.createdAt).toLocaleDateString() : "—"}</td></>} /> : <Empty>You have not submitted any requests yet.</Empty>}
            </section>
        </>;
    }

    function renderCitizenProfile() {
        return <section className="role-card role-narrow-card">
            <PageHeading title="My household profile" description="Keep your household details and communication preferences up to date so assistance can be coordinated appropriately." />
            <form onSubmit={saveCitizenProfile}>
                <div className="role-form-grid">
                    <Field label="Household type" value={form.householdType || "Individual"} onChange={v => setValue("householdType", v)} options={["Individual", "Family", "Group", "Other"]} required />
                    <Field label="Household size" type="number" min="1" value={form.householdSize || 1} onChange={v => setValue("householdSize", v)} required />
                    <Field label="Address" value={form.address} onChange={v => setValue("address", v)} required />
                    <Field label="Preferred language" value={form.preferredLanguage || "English"} onChange={v => setValue("preferredLanguage", v)} options={["English", "Sinhala", "Tamil"]} required />
                    <Field label="Emergency contact name" value={form.emergencyContactName} onChange={v => setValue("emergencyContactName", v)} />
                    <Field label="Emergency contact phone" value={form.emergencyContactPhone} onChange={v => setValue("emergencyContactPhone", v)} />
                </div>
                <label className="role-field role-field-full"><span>Accessibility or special assistance needs</span><textarea rows="4" value={form.accessibilityNeeds || ""} onChange={e => setValue("accessibilityNeeds", e.target.value)} placeholder="Mobility, medication storage, communication support, or other requirements" /></label>
                <div className="role-form-actions"><button className="primary-button" type="submit" disabled={busy}>Save household profile</button>
                    {citizenProfile?.updatedAt && <small>Last updated {new Date(citizenProfile.updatedAt).toLocaleString()}</small>}</div>
            </form>
        </section>;
    }

    function renderVolunteerAvailabilityManagement() {
        return <section className="role-card">
            <div className="role-card-heading"><div><h3>Volunteer availability schedule</h3><p>Review availability windows submitted by citizen volunteers before assigning operational tasks.</p></div><button className="secondary-button" onClick={load}>Refresh</button></div>
            {filteredRows.length ? <Table columns={["VOLUNTEER", "DATE", "TIME WINDOW", "STATUS", "NOTES"]} rows={filteredRows} renderRow={r => <><td>Volunteer #{r.volunteerId}</td><td>{new Date(r.availableDate).toLocaleDateString()}</td><td>{String(r.startTime).slice(0, 5)} – {String(r.endTime).slice(0, 5)}</td><td><span className={`role-status ${r.isAvailable ? "available" : "inactive"}`}>{r.isAvailable ? "Available" : "Unavailable"}</span></td><td>{r.notes || "—"}</td></>} /> : <Empty>No volunteer availability records have been submitted.</Empty>}
        </section>;
    }

    function renderMyRequests() {
        return <section className="role-card"><div className="role-card-heading"><div><h3>My assistance requests</h3><p>Request history and current progress.</p></div><button className="secondary-button" onClick={load}>Refresh</button></div>
            {rows.length ? <Table columns={["REFERENCE", "REQUEST", "TYPE", "LOCATION", "PEOPLE", "PRIORITY", "STATUS", "DATE", "ACTIONS"]} rows={filteredRows} renderRow={r => <><td>AC-{r.id}</td><td><strong>{r.requestTitle}</strong></td><td>{r.requestType}</td><td>{r.location}</td><td>{r.peopleAffected}</td><td>{r.priority}</td><td><span className="role-status">{r.status}</span></td><td>{new Date(r.createdAt).toLocaleDateString()}</td><td><div className="role-inline-actions"><button className="secondary-button small" onClick={() => viewRequestHistory(r)}>Timeline</button>{r.status === "Completed" && <button className="primary-button small" onClick={() => submitRequestFeedback(r)}>Feedback</button>}</div></td></>} /> : <Empty>No assistance requests have been submitted.</Empty>}
            {historyRequestId && <div className="role-timeline-panel"><div className="role-card-heading"><h3>Request AC-{historyRequestId} timeline</h3><button className="role-link-button" onClick={() => { setHistoryRequestId(null); setHistoryRows([]); }}>Close ×</button></div>{historyRows.length ? historyRows.map(item => <div className="role-timeline-item" key={item.id}><strong>{item.eventType}: {item.previousStatus || "—"} {item.newStatus ? `→ ${item.newStatus}` : ""}</strong><span>{item.changedByName} · {new Date(item.createdAt).toLocaleString()}</span><p>{item.notes}</p></div>) : <Empty>No timeline records returned.</Empty>}</div>}
        </section>;
    }

    function renderShelters() {
        return <div className="role-shelter-grid">{rows.filter(r => r.status === "Open").map(s => <article className="role-shelter-card" key={s.id}>
            <div className="role-shelter-top"><span className="role-status available">OPEN</span><span>SH-{s.id}</span></div>
            <h3>{s.shelterName}</h3><p>{s.address || s.location}</p>
            <div className="role-capacity"><div><strong>{s.availableCapacity}</strong><span>places available</span></div><div><strong>{s.totalCapacity}</strong><span>total capacity</span></div></div>
            <div className="role-capacity-track"><span style={{ width: `${s.totalCapacity > 0 ? Math.min(100, ((s.totalCapacity - s.availableCapacity) / s.totalCapacity) * 100) : 0}%` }} /></div>
            <div className="role-shelter-footer"><span>{s.contactNumber || "Contact details not supplied"}</span><button className="primary-button" onClick={() => registerShelter(s)}>Request accommodation</button></div>
        </article>)}{rows.filter(r => r.status === "Open").length === 0 && <Empty>No open shelters are currently available.</Empty>}</div>;
    }

    function renderVolunteerRegistration() {
        if (volunteerProfile) {
            return <section className="role-card role-narrow-card">
                <PageHeading title="Volunteer registration" description="Your profile is linked to your Citizen account." />
                <div className="role-profile-summary">
                    <div><span className="role-eyebrow">APPLICATION STATUS</span><strong className={`role-status ${String(volunteerProfile.verificationStatus).toLowerCase()}`}>{volunteerProfile.verificationStatus}</strong></div>
                    <div><span className="role-profile-label">Name</span><strong>{volunteerProfile.fullName}</strong></div>
                    <div><span className="role-profile-label">Skills</span><strong>{volunteerProfile.skills || "Not supplied"}</strong></div>
                    <div><span className="role-profile-label">Availability</span><strong>{volunteerProfile.availability}</strong></div>
                    {volunteerProfile.verificationNotes && <p>{volunteerProfile.verificationNotes}</p>}
                </div>
                <p className="role-card-description">Your profile cannot be assigned to a task until it has been verified by a Volunteer Coordinator.</p>
            </section>;
        }
        return <section className="role-card role-narrow-card"><PageHeading title="Volunteer registration" description="Register your skills and availability. Your application must be verified before task assignment." />
            <FormCard title="Volunteer profile" busy={busy} onSubmit={(e) => { e.preventDefault(); submit("/api/Volunteers", {
                fullName: user?.fullName || form.fullName, email: user?.email || form.email, phoneNumber: form.phoneNumber || "",
                address: form.address || "", skills: form.skills || "", availability: form.availability || "Available", status: "Active",
            }); }} submitLabel="Submit for verification">
                <Field label="Full name" value={user?.fullName || form.fullName} onChange={v => setValue("fullName", v)} required />
                <Field label="Email" value={user?.email || form.email} onChange={v => setValue("email", v)} required />
                <Field label="Phone number" value={form.phoneNumber} onChange={v => setValue("phoneNumber", v)} required />
                <Field label="Address" value={form.address} onChange={v => setValue("address", v)} required />
                <Field label="Skills" value={form.skills} onChange={v => setValue("skills", v)} required placeholder="First Aid, Logistics, Translation" />
                <Field label="Availability" value={form.availability || "Available"} onChange={v => setValue("availability", v)} options={["Available", "Unavailable"]} />
            </FormCard>
        </section>;
    }

    function renderMyTasks() {
        return <section className="role-card"><div className="role-card-heading"><div><h3>My volunteer assignments</h3><p>Review, accept and complete tasks assigned to your volunteer profile.</p></div><button className="secondary-button" onClick={load}>Refresh</button></div>
            {rows.length ? <Table columns={["TASK", "LOCATION", "PRIORITY", "DUE DATE", "STATUS", "ACTION"]} rows={rows} renderRow={task => <><td><strong>{task.taskTitle}</strong><small>{task.description}</small></td><td>{task.location}</td><td>{task.priority}</td><td>{task.dueDate ? new Date(task.dueDate).toLocaleDateString() : "Not specified"}</td><td><span className="role-status">{task.status}</span></td><td>{task.status === "Assigned" ? <button className="primary-button small" disabled={busy} onClick={() => taskAction(task, "accept")}>Accept</button> : task.status === "Accepted" ? <button className="primary-button small" disabled={busy} onClick={() => taskAction(task, "complete")}>Complete</button> : "—"}</td></>} /> : <Empty>No tasks are assigned to your volunteer profile.</Empty>}
        </section>;
    }

    function renderAvailability() {
        return <section className="role-two-column">
            <div className="role-card"><PageHeading title="Availability schedule" description="Add the dates and times when you can volunteer." />
                <form onSubmit={e => { e.preventDefault(); submit("/api/VolunteerAvailabilities/my", {
                    availableDate: form.availableDate, startTime: `${form.startTime}:00`, endTime: `${form.endTime}:00`,
                    isAvailable: form.isAvailable !== "false", notes: form.notes || "",
                }); }}>
                    <div className="role-form-grid"><Field label="Available date" type="date" value={form.availableDate} onChange={v => setValue("availableDate", v)} required />
                        <Field label="Start time" type="time" value={form.startTime} onChange={v => setValue("startTime", v)} required />
                        <Field label="End time" type="time" value={form.endTime} onChange={v => setValue("endTime", v)} required />
                        <Field label="Availability" value={form.isAvailable ?? "true"} onChange={v => setValue("isAvailable", v)} options={[{ value: "true", label: "Available" }, { value: "false", label: "Unavailable" }]} />
                    </div>
                    <label className="role-field role-field-full"><span>Notes</span><textarea rows="3" value={form.notes || ""} onChange={e => setValue("notes", e.target.value)} /></label>
                    <button className="primary-button" type="submit" disabled={busy}>Add availability</button>
                </form>
            </div>
            <div className="role-card"><h3>My schedule records</h3><p className="role-card-description">Your saved availability windows.</p>
                {rows.length ? <Table columns={["DATE", "TIME", "STATUS", "NOTES"]} rows={rows} renderRow={r => <><td>{new Date(r.availableDate).toLocaleDateString()}</td><td>{String(r.startTime).slice(0, 5)}–{String(r.endTime).slice(0, 5)}</td><td>{r.isAvailable ? "Available" : "Unavailable"}</td><td>{r.notes}</td></>} /> : <Empty>No availability records yet.</Empty>}
            </div>
        </section>;
    }

    function renderUsers() {
        return <>
            {showForm && <FormCard title="Create staff account" busy={busy} onCancel={() => setShowForm(false)} onSubmit={e => { e.preventDefault(); submit("/api/Users/staff", form); }}>
                <Field label="Full name" value={form.fullName} onChange={v => setValue("fullName", v)} required />
                <Field label="Email" type="email" value={form.email} onChange={v => setValue("email", v)} required />
                <Field label="Phone number" value={form.phoneNumber} onChange={v => setValue("phoneNumber", v)} required />
                <Field label="Temporary password" type="password" value={form.password} onChange={v => setValue("password", v)} required placeholder="At least 10 characters" />
                <Field label="Role" value={form.role} onChange={v => setValue("role", v)} options={STAFF_ROLES} required />
                {form.role === "Partner Organisation Officer" && <Field label="Organisation" value={form.organizationId} onChange={v => setValue("organizationId", v ? Number(v) : "")} options={organizations.filter(o => o.isActive).map(o => ({ value: String(o.id), label: `${o.name} · ${o.country}` }))} required />}
            </FormCard>}
            <section className="role-card"><div className="role-card-heading"><div><h3>Platform accounts</h3><p>Create and manage staff access. Public registration is restricted to Citizens.</p></div><button className="primary-button" onClick={() => { setForm({ role: STAFF_ROLES[0] }); setShowForm(true); }}>+ Create staff account</button></div>
                <input className="role-search" placeholder="Search by name, email or role..." value={query} onChange={e => setQuery(e.target.value)} />
                {filteredRows.length ? <Table columns={["USER", "EMAIL", "ROLE", "ORGANISATION", "STATUS", "CREATED", "ACCOUNT ACTION"]} rows={filteredRows} renderRow={r => <><td><strong>{r.fullName}</strong><small>AC-{r.id}</small></td><td>{r.email}</td><td><select className="role-inline-select" value={r.role} onChange={e => changeUserRole(r, e.target.value)}>{["Citizen", ...STAFF_ROLES].map(role => <option key={role}>{role}</option>)}{r.role === "Admin" && <option>Admin</option>}</select></td><td>{r.organizationName || "—"}</td><td><span className={`role-status ${r.isActive ? "available" : "inactive"}`}>{r.isActive ? "Active" : "Inactive"}</span></td><td>{new Date(r.createdAt).toLocaleDateString()}</td><td><button className="secondary-button small" onClick={() => changeUserStatus(r)}>{r.isActive ? "Deactivate" : "Activate"}</button></td></>} /> : <Empty>No user accounts found.</Empty>}
            </section>
        </>;
    }


    function renderOrganizations() {
        return <>
            {showForm && <FormCard title="Register partner organisation" busy={busy} onCancel={() => setShowForm(false)} onSubmit={e => { e.preventDefault(); submit("/api/Organizations", { name: form.name, organizationType: form.organizationType || "NGO", country: form.country, contactPerson: form.contactPerson || "", email: form.email || "", phoneNumber: form.phoneNumber || "", address: form.address || "" }); }}>
                <Field label="Organisation name" value={form.name} onChange={v => setValue("name", v)} required />
                <Field label="Organisation type" value={form.organizationType || "NGO"} onChange={v => setValue("organizationType", v)} options={["NGO", "Government", "UN Agency", "Community Group", "Private Sector", "Other"]} />
                <Field label="Country" value={form.country} onChange={v => setValue("country", v)} required />
                <Field label="Contact person" value={form.contactPerson} onChange={v => setValue("contactPerson", v)} />
                <Field label="Email" type="email" value={form.email} onChange={v => setValue("email", v)} />
                <Field label="Phone" value={form.phoneNumber} onChange={v => setValue("phoneNumber", v)} />
                <Field label="Address" value={form.address} onChange={v => setValue("address", v)} />
            </FormCard>}
            <section className="role-card"><div className="role-card-heading"><div><h3>Partner organisations</h3><p>Maintain organisation records used by partner-officer accounts and assistance offers.</p></div><button className="primary-button" onClick={() => { setForm({ organizationType: "NGO" }); setShowForm(true); }}>+ Add organisation</button></div>
                {filteredRows.length ? <Table columns={["ORGANISATION", "TYPE", "COUNTRY", "CONTACT", "STATUS", "CREATED", "ACTION"]} rows={filteredRows} renderRow={o => <><td><strong>{o.name}</strong><small>{o.email}</small></td><td>{o.organizationType}</td><td>{o.country}</td><td>{o.contactPerson || "—"}</td><td><span className={`role-status ${o.isActive ? "available" : "inactive"}`}>{o.isActive ? "Active" : "Inactive"}</span></td><td>{new Date(o.createdAt).toLocaleDateString()}</td><td><button className="secondary-button small" disabled={busy} onClick={() => submit(`/api/Organizations/${o.id}`, { name: o.name, organizationType: o.organizationType, country: o.country, contactPerson: o.contactPerson, email: o.email, phoneNumber: o.phoneNumber, address: o.address, isActive: !o.isActive }, "PUT")}>{o.isActive ? "Deactivate" : "Activate"}</button></td></>} /> : <Empty>No organisations registered.</Empty>}
            </section>
        </>;
    }

    function renderDonors() {
        return <>
            {showForm && <FormCard title="Register donor" busy={busy} onCancel={() => setShowForm(false)} onSubmit={e => { e.preventDefault(); submit("/api/Donors", form); }}>
                <Field label="Full name / organisation" value={form.fullName} onChange={v => setValue("fullName", v)} required />
                <Field label="Email" type="email" value={form.email} onChange={v => setValue("email", v)} required />
                <Field label="Phone number" value={form.phoneNumber} onChange={v => setValue("phoneNumber", v)} />
                <Field label="Address" value={form.address} onChange={v => setValue("address", v)} />
                <Field label="Donor type" value={form.donorType || "Individual"} onChange={v => setValue("donorType", v)} options={["Individual", "Organization"]} />
            </FormCard>}
            <section className="role-card"><div className="role-card-heading"><div><h3>Donor directory</h3><p>Maintain individual and organisational donor records.</p></div><button className="primary-button" onClick={() => { setForm({ donorType: "Individual" }); setShowForm(true); }}>+ Add donor</button></div>
                {filteredRows.length ? <Table columns={["DONOR", "EMAIL", "PHONE", "TYPE", "STATUS", "REGISTERED"]} rows={filteredRows} renderRow={r => <><td><strong>{r.fullName}</strong><small>{r.address}</small></td><td>{r.email}</td><td>{r.phoneNumber}</td><td>{r.donorType}</td><td>{r.status}</td><td>{new Date(r.registeredAt).toLocaleDateString()}</td></>} /> : <Empty>No donors have been registered.</Empty>}
            </section>
        </>;
    }


    function renderDonations() {
        return <>
            {showForm && <FormCard title="Record donation" busy={busy} onCancel={() => setShowForm(false)} onSubmit={e => {
                e.preventDefault();

                const type = form.donationType || "Cash";

                const payload = {
                    donorId: Number(form.donorId),
                    donationType: type,
                    amount: type === "Cash" ? Number(form.amount) : null,
                    quantity: type === "Material" ? Number(form.quantity) : null,
                    currency: type === "Cash" ? (form.currency || "LKR") : "",
                    unit: type === "Material" ? form.unit : "",
                    description: form.description || "",
                    category: form.category || "",
                    notes: form.notes || ""
                };

                submit("/api/Donations", payload);
            }}>
                <Field label="Donor" value={form.donorId} onChange={v => setValue("donorId", v)} required options={donors.map(d => ({ value: String(d.id), label: `${d.fullName} (${d.email})` }))} />

                <Field label="Donation type" value={form.donationType || "Cash"} onChange={v => setValue("donationType", v)} options={["Cash", "Material"]} />

                {form.donationType !== "Material" ?
                    <Field label="Amount" type="number" min="0.01" step="0.01" value={form.amount} onChange={v => setValue("amount", v)} required />
                    :
                    <>
                        <Field label="Quantity" type="number" min="0.01" step="0.01" value={form.quantity} onChange={v => setValue("quantity", v)} required />
                        <Field label="Unit" value={form.unit} onChange={v => setValue("unit", v)} required />
                    </>
                }

                <Field label="Category" value={form.category} onChange={v => setValue("category", v)} required />
                <Field label="Description" value={form.description} onChange={v => setValue("description", v)} />

                {form.donationType !== "Material" &&
                    <Field label="Currency" value={form.currency || "LKR"} onChange={v => setValue("currency", v)} />
                }
            </FormCard>}

            <section className="role-card">
                <div className="role-card-heading">
                    <div>
                        <h3>Donation register</h3>
                        <p>Record monetary and material contributions for transparent allocation.</p>
                    </div>

                    <button
                        className="primary-button"
                        onClick={() => {
                            setForm({ donationType: "Cash", currency: "LKR" });
                            setShowForm(true);
                        }}
                    >
                        + Record donation
                    </button>
                </div>

                {filteredRows.length ?
                    <Table
                        columns={["DONATION", "DONOR ID", "TYPE", "VALUE", "CATEGORY", "STATUS", "DATE", "ACTIONS"]}
                        rows={filteredRows}
                        renderRow={r => <>
                            <td>DN-{r.id}<small>{r.description}</small></td>
                            <td>{r.donorId}</td>
                            <td>{r.donationType}</td>
                            <td>{r.donationType === "Cash" ? `${r.currency} ${r.amount}` : `${r.quantity} ${r.unit}`}</td>
                            <td>{r.category}</td>
                            <td><span className="role-status">{r.status}</span></td>
                            <td>{new Date(r.donationDate).toLocaleDateString()}</td>
                            <td>
                                {r.status === "Pending" ? (
                                    <button
                                        type="button"
                                        className="text-button"
                                        disabled={busy}
                                        onClick={() => markDonationReceived(r)}
                                    >
                                        {busy ? "Updating..." : "Mark as Received"}
                                    </button>
                                ) : (
                                    <span className="role-status">{r.status}</span>
                                )}
                            </td>
                        </>}
                    />
                    :
                    <Empty>No donations have been recorded.</Empty>
                }
            </section>
        </>;
    }


    function renderResourceAllocations() {
        return <>
            {showForm && <FormCard title="Allocate resource to a crisis" busy={busy} onCancel={() => setShowForm(false)} onSubmit={e => { e.preventDefault(); submit("/api/ResourceAllocations", {
                resourceId: Number(form.resourceId), disasterId: Number(form.disasterId), quantityAllocated: Number(form.quantityAllocated),
                destination: form.destination, status: "Pending", priority: form.priority || "Medium", notes: form.notes || "",
            }); }}>
                <Field label="Resource" value={form.resourceId} onChange={v => setValue("resourceId", v)} required options={resources.map(r => ({ value: String(r.id), label: `${r.resourceName} · ${r.quantityAvailable} ${r.unit} available` }))} />
                <Field label="Disaster" value={form.disasterId} onChange={v => setValue("disasterId", v)} required options={disasters.map(d => ({ value: String(d.id), label: `${d.title} · ${d.location}` }))} />
                <Field label="Quantity" type="number" min="1" value={form.quantityAllocated} onChange={v => setValue("quantityAllocated", v)} required />
                <Field label="Destination" value={form.destination} onChange={v => setValue("destination", v)} required />
                <Field label="Priority" value={form.priority || "Medium"} onChange={v => setValue("priority", v)} options={["Low", "Medium", "High", "Critical"]} />
                <Field label="Notes" value={form.notes} onChange={v => setValue("notes", v)} />
            </FormCard>}
            <section className="role-card"><div className="role-card-heading"><div><h3>Resource allocations</h3><p>Allocation checks consider stock, disaster status, outstanding demand and urgency.</p></div><button className="primary-button" onClick={() => { setForm({ priority: "Medium" }); setShowForm(true); }}>+ New allocation</button></div>
                {filteredRows.length ? <Table columns={["REFERENCE", "RESOURCE", "DISASTER", "QUANTITY", "DESTINATION", "PRIORITY", "STATUS"]} rows={filteredRows} renderRow={r => <><td>RA-{r.id}</td><td>RS-{r.resourceId}</td><td>DS-{r.disasterId}</td><td>{r.quantityAllocated}</td><td>{r.destination}</td><td>{r.priority}</td><td>{r.status}</td></>} /> : <Empty>No resource allocations recorded.</Empty>}
            </section>
        </>;
    }

    function renderDonationAllocations() {
        return <>
            {showForm && <FormCard title="Allocate a donation" busy={busy} onCancel={() => setShowForm(false)} onSubmit={e => { e.preventDefault();
                const donation = donations.find(d => d.id === Number(form.donationId));
                const isCash = donation?.donationType === "Cash";
                submit("/api/DonationAllocations", {
                    donationId: Number(form.donationId), disasterId: Number(form.disasterId),
                    amountAllocated: isCash ? Number(form.amountAllocated) : null,
                    quantityAllocated: isCash ? null : Number(form.quantityAllocated), unit: isCash ? "" : (donation?.unit || ""),
                    allocatedTo: form.allocatedTo, purpose: form.purpose, status: "Pending", notes: form.notes || "",
                });
            }}>
                <Field label="Received donation" value={form.donationId} onChange={v => setValue("donationId", v)} required options={donations.filter(d => ["Received", "Allocated"].includes(d.status)).map(d => ({ value: String(d.id), label: `DN-${d.id} · ${d.donationType} · ${d.category}` }))} />
                <Field label="Disaster" value={form.disasterId} onChange={v => setValue("disasterId", v)} required options={disasters.map(d => ({ value: String(d.id), label: d.title }))} />
                {donations.find(d => d.id === Number(form.donationId))?.donationType === "Cash"
                    ? <Field label="Amount to allocate" type="number" min="0.01" step="0.01" value={form.amountAllocated} onChange={v => setValue("amountAllocated", v)} required />
                    : <Field label="Quantity to allocate" type="number" min="0.01" step="0.01" value={form.quantityAllocated} onChange={v => setValue("quantityAllocated", v)} required />}
                <Field label="Allocated to" value={form.allocatedTo} onChange={v => setValue("allocatedTo", v)} required />
                <Field label="Purpose" value={form.purpose} onChange={v => setValue("purpose", v)} required />
                <Field label="Notes" value={form.notes} onChange={v => setValue("notes", v)} />
            </FormCard>}
            <section className="role-card"><div className="role-card-heading"><div><h3>Donation allocations</h3><p>Trace received contributions to a disaster and intended beneficiary.</p></div><button className="primary-button" onClick={() => { setForm({}); setShowForm(true); }}>+ Allocate donation</button></div>

                {filteredRows.length ? (
                    <Table
                        columns={[
                            "REFERENCE",
                            "DONATION",
                            "DISASTER",
                            "VALUE",
                            "ALLOCATED TO",
                            "PURPOSE",
                            "STATUS",
                            "ACTIONS"
                        ]}
                        rows={filteredRows}
                        renderRow={r => (
                            <>
                                <td>DA-{r.id}</td>
                                <td>DN-{r.donationId}</td>
                                <td>DS-{r.disasterId}</td>
                                <td>
                                    {r.amountAllocated != null
                                        ? r.amountAllocated
                                        : `${r.quantityAllocated ?? ""} ${r.unit}`}
                                </td>
                                <td>{r.allocatedTo}</td>
                                <td>{r.purpose}</td>
                                <td>{r.status}</td>

                                <td>
                                    {r.status === "Pending" ? (
                                        <button
                                            type="button"
                                            className="text-button"
                                            disabled={busy}
                                            onClick={() =>
                                                updateDonationAllocationStatus(r, "Allocated")
                                            }
                                        >
                                            {busy ? "Updating..." : "Mark as Allocated"}
                                        </button>
                                    ) : r.status === "Allocated" ? (
                                        <button
                                            type="button"
                                            className="text-button"
                                            disabled={busy}
                                            onClick={() =>
                                                updateDonationAllocationStatus(r, "Delivered")
                                            }
                                        >
                                            {busy ? "Updating..." : "Mark as Delivered"}
                                        </button>
                                    ) : (
                                        <span className="role-status">{r.status}</span>
                                    )}
                                </td>

                            </>
                        )}
                    />
                ) : (
                    <Empty>No donation allocations recorded.</Empty>
                )}

            </section>
        </>;
    }

    function renderVolunteerTasks() {
        return <>
            {showForm && <FormCard title="Assign volunteer task" busy={busy} onCancel={() => setShowForm(false)} onSubmit={e => { e.preventDefault(); submit("/api/Volunteers/assign-task", {
                volunteerId: Number(form.volunteerId), taskTitle: form.taskTitle, description: form.description || "",
                location: form.location, dueDate: form.dueDate ? new Date(`${form.dueDate}T23:59:00`).toISOString() : null,
                priority: form.priority || "Medium",
            }); }}>
                <Field label="Verified volunteer" value={form.volunteerId} onChange={v => setValue("volunteerId", v)} required options={volunteers.filter(v => v.status === "Active" && v.verificationStatus === "Verified" && v.availability === "Available").map(v => ({ value: String(v.id), label: `${v.fullName} · ${v.skills}` }))} />
                <Field label="Task title" value={form.taskTitle} onChange={v => setValue("taskTitle", v)} required />
                <Field label="Location" value={form.location} onChange={v => setValue("location", v)} required />
                <Field label="Due date" type="date" value={form.dueDate} onChange={v => setValue("dueDate", v)} />
                <Field label="Priority" value={form.priority || "Medium"} onChange={v => setValue("priority", v)} options={["Low", "Medium", "High", "Critical"]} />
                <label className="role-field role-field-full"><span>Task description</span><textarea rows="3" value={form.description || ""} onChange={e => setValue("description", e.target.value)} /></label>
            </FormCard>}
            <section className="role-card"><div className="role-card-heading"><div><h3>Volunteer task assignments</h3><p>Only active, verified and available volunteers can be assigned.</p></div><button className="primary-button" onClick={() => { setForm({ priority: "Medium" }); setShowForm(true); }}>+ Assign task</button></div>
                {filteredRows.length ? <Table columns={["TASK", "VOLUNTEER", "LOCATION", "PRIORITY", "DUE", "STATUS"]} rows={filteredRows} renderRow={r => <><td><strong>{r.taskTitle}</strong><small>{r.description}</small></td><td>Volunteer #{r.volunteerId}</td><td>{r.location}</td><td>{r.priority}</td><td>{r.dueDate ? new Date(r.dueDate).toLocaleDateString() : "—"}</td><td><span className="role-status">{r.status}</span></td></>} /> : <Empty>No tasks have been assigned.</Empty>}
            </section>
        </>;
    }

    function renderPartner() {
        return <>
            <div className="role-summary-grid">
                {[["Active disasters", overview?.activeDisasters], ["Unresolved requests", overview?.unresolvedRequests], ["Available resources", overview?.availableResources], ["Open shelters", overview?.openShelters]].map(([label, value]) => <div className="role-summary-card" key={label}><span>{label}</span><strong>{value ?? "—"}</strong><small>Latest operational overview</small></div>)}
            </div>
            <div className="role-two-column">
                <section className="role-card"><PageHeading title="Offer partner assistance" description="Send available supplies or services to the coordination team for human review." />
                    <form onSubmit={e => { e.preventDefault(); submit("/api/PartnerCoordination/assistance-offers", {
                        organizationId: form.organizationId ? Number(form.organizationId) : null,
                        category: form.category, quantity: Number(form.quantity), unit: form.unit, location: form.location, notes: form.notes || "",
                    }); }}>
                        {user?.role !== "Partner Organisation Officer" && <Field label="Organisation" value={form.organizationId} onChange={v => setValue("organizationId", v)} options={organizations.filter(o => o.isActive).map(o => ({ value: String(o.id), label: o.name }))} required />}
                        <div className="role-form-grid"><Field label="Aid category" value={form.category} onChange={v => setValue("category", v)} required options={["Food", "Water", "Medicine", "Transport", "Medical Team", "Temporary Shelter", "Other"]} />
                            <Field label="Quantity" type="number" min="1" value={form.quantity} onChange={v => setValue("quantity", v)} required />
                            <Field label="Unit" value={form.unit} onChange={v => setValue("unit", v)} required placeholder="boxes, litres, vehicles..." />
                            <Field label="Available location" value={form.location} onChange={v => setValue("location", v)} required />
                        </div>
                        <label className="role-field role-field-full"><span>Additional details</span><textarea rows="3" value={form.notes || ""} onChange={e => setValue("notes", e.target.value)} /></label>
                        <button className="primary-button" type="submit" disabled={busy}>Send assistance offer</button>
                    </form>
                </section>
                <section className="role-card"><h3>Active crisis areas</h3><p className="role-card-description">Operational information visible to partner officers.</p>
                    {rows.length ? rows.map(d => <div className="role-crisis-row" key={d.id}><div><strong>{d.title}</strong><span>{d.location}</span></div><span className={`role-status ${String(d.severity).toLowerCase()}`}>{d.severity}</span></div>) : <Empty>No active disaster records.</Empty>}
                </section>
            </div>
            <section className="role-card"><h3>Partner assistance offers</h3><p className="role-card-description">Offers remain pending until an authorised coordinator reviews them.</p>
                {offers.length ? <Table columns={["ORGANISATION", "OFFER", "LOCATION", "STATUS", "SUBMITTED", "REVIEW"]} rows={offers} renderRow={o => <><td>{o.organization?.name || `Organisation #${o.organizationId}`}</td><td><strong>{o.quantity} {o.unit} · {o.category}</strong><small>{o.notes}</small></td><td>{o.location}</td><td><span className="role-status">{o.status}</span></td><td>{new Date(o.submittedAt).toLocaleString()}</td><td>{["Admin", "System Administrator", "Emergency Coordinator", "Incident Case Manager"].includes(user?.role) && o.status === "Pending Review" ? <div className="role-inline-actions"><button className="primary-button small" onClick={() => reviewOffer(o, "Approved")}>Approve</button><button className="secondary-button small" onClick={() => reviewOffer(o, "Rejected")}>Reject</button></div> : (o.reviewNotes || "—")}</td></>} /> : <Empty>No partner assistance offers submitted yet.</Empty>}
            </section>
        </>;
    }

    function renderMain() {
        switch (page) {
            case "Citizen Portal": return renderCitizenPortal();
            case "My Profile": return renderCitizenProfile();
            case "My Aid Requests": return renderMyRequests();
            case "Find Shelters": return renderShelters();
            case "Volunteer Registration": return renderVolunteerRegistration();
            case "My Volunteer Tasks": return renderMyTasks();
            case "Volunteer Availability": return renderAvailability();
            case "Volunteer Availability Management": return renderVolunteerAvailabilityManagement();
            case "User Management": return renderUsers();
            case "Organizations": return renderOrganizations();
            case "Donors": return renderDonors();
            case "Donations": return renderDonations();
            case "Resource Allocations": return renderResourceAllocations();
            case "Donation Allocations": return renderDonationAllocations();
            case "Volunteer Tasks": return renderVolunteerTasks();
            case "Partner Coordination": return renderPartner();
            default: return <Empty>Page is not available for this role.</Empty>;
        }
    }

    return <div className="role-module-page">
        <PageHeading title={page} description={page === "Citizen Portal" ? "Your personal humanitarian assistance space." : `Manage ${page.toLowerCase()} for AidConnect operations.`}
            action={<button className="secondary-button" onClick={load} disabled={busy}>↻ Refresh</button>} />
        <Notice error={error} message={message} />
        {busy && !rows.length && <div className="role-loading">Loading {page.toLowerCase()}...</div>}
        {renderMain()}
    </div>;
}
