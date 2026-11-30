import { useEffect, useState } from "react";
import {
    MapContainer,
    TileLayer,
    Marker,
    Popup,
    Polyline,
    useMap,
} from "react-leaflet";
import L from "leaflet";
import "leaflet/dist/leaflet.css";
import "./App.css";
import "./App.additions.css";
import RoleModulePage from "./RolePages.jsx";
import { getRoleMenu } from "./roleMenus.js";

const API_URL = import.meta.env.VITE_API_URL || "http://localhost:5035";

const NAV_ICON_BY_PAGE = {
    Dashboard: "▦", "Citizen Portal": "⌂", "My Profile": "♙", "My Aid Requests": "▤", "Find Shelters": "⌂",
    "Volunteer Registration": "♙", "My Volunteer Tasks": "✓", "Volunteer Availability": "◷", "Volunteer Availability Management": "◷",
    "User Management": "♙", "Aid Requests": "▤", Disasters: "⚠", Resources: "□",
    "Resource Allocations": "⇄", Shelters: "⌂", Volunteers: "♙", "Volunteer Tasks": "✓",
    Donors: "♡", Donations: "✚", "Donation Allocations": "⇄",
    "AI Recommendations": "✧", "Partner Coordination": "⇆", Organizations: "⌂", Notifications: "♧",
};

const disasterIcon = L.divIcon({
    className: "disaster-marker-icon",
    html: `<div style="width:20px;height:20px;background:#e74c3c;border:3px solid white;border-radius:50%;box-shadow:0 1px 5px rgba(0,0,0,.45)"></div>`,
    iconSize: [26, 26],
    iconAnchor: [13, 13],
});

const shelterIcon = L.divIcon({
    className: "shelter-marker-icon",
    html: `<div style="width:20px;height:20px;background:#16a085;border:3px solid white;border-radius:50%;box-shadow:0 1px 5px rgba(0,0,0,.45)"></div>`,
    iconSize: [26, 26],
    iconAnchor: [13, 13],
});

const searchIcon = L.divIcon({
    className: "search-marker-icon",
    html: `<div style="width:20px;height:20px;background:#3498db;border:3px solid white;border-radius:50%;box-shadow:0 1px 5px rgba(0,0,0,.45)"></div>`,
    iconSize: [26, 26],
    iconAnchor: [13, 13],
});

function getUserIdFromToken(jwt) {
    try {
        const part = jwt.split(".")[1];
        const normalized = part.replace(/-/g, "+").replace(/_/g, "/");
        const padded =
            normalized + "=".repeat((4 - normalized.length % 4) % 4);
        const payload = JSON.parse(atob(padded));

        const id =
            payload.nameid ||
            payload.sub ||
            payload[
            "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier"
            ];

        return id ? Number(id) : null;
    } catch {
        return null;
    }
}

function MapResizeHandler() {
    const map = useMap();

    useEffect(() => {
        const timer = setTimeout(() => map.invalidateSize(), 300);
        return () => clearTimeout(timer);
    }, [map]);

    return null;
}

function MapFlyTo({ location }) {
    const map = useMap();

    useEffect(() => {
        if (location) {
            map.flyTo(
                [location.latitude, location.longitude],
                13,
                { duration: 1.5 }
            );
        }
    }, [location, map]);

    return null;
}

function RouteMapView({ routePositions }) {
    const map = useMap();

    useEffect(() => {
        if (routePositions.length > 0) {
            map.fitBounds(routePositions, { padding: [40, 40] });
        }
    }, [routePositions, map]);

    return null;
}

// Automatically zoom to show all valid disaster and shelter markers.
function FitMarkers({ positions }) {
    const map = useMap();

    // A stable string prevents fitBounds from running on every render.
    const positionsKey = positions
        .map(([latitude, longitude]) => `${latitude},${longitude}`)
        .join("|");

    useEffect(() => {
        if (positions.length > 0) {
            map.fitBounds(positions, {
                padding: [35, 35],
                maxZoom: 10,
            });
        }
        // positionsKey contains the values used to represent the positions array.
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [positionsKey, map]);

    return null;
}

function hasValidCoordinates(latitude, longitude) {
    if (
        latitude === null ||
        latitude === undefined ||
        longitude === null ||
        longitude === undefined ||
        String(latitude).trim() === "" ||
        String(longitude).trim() === ""
    ) {
        return false;
    }

    const lat = Number(latitude);
    const lng = Number(longitude);

    return (
        Number.isFinite(lat) &&
        Number.isFinite(lng) &&
        lat >= -90 &&
        lat <= 90 &&
        lng >= -180 &&
        lng <= 180
    );
}

function DisasterMap({ disasters, shelters }) {
    const [searchQuery, setSearchQuery] = useState("");
    const [searchResult, setSearchResult] = useState(null);
    const [searchLoading, setSearchLoading] = useState(false);
    const [searchError, setSearchError] = useState("");

    const [selectedDisaster, setSelectedDisaster] = useState("");
    const [selectedShelter, setSelectedShelter] = useState("");
    const [routePositions, setRoutePositions] = useState([]);
    const [routeDistance, setRouteDistance] = useState(null);
    const [routeDuration, setRouteDuration] = useState(null);
    const [routeLoading, setRouteLoading] = useState(false);
    const [routeError, setRouteError] = useState("");

    const validDisasters = disasters.filter((item) =>
        hasValidCoordinates(item.latitude, item.longitude)
    );

    const validShelters = shelters.filter((item) =>
        hasValidCoordinates(item.latitude, item.longitude)
    );

    const markerPositions = [
        ...validDisasters.map((item) => [
            Number(item.latitude),
            Number(item.longitude),
        ]),
        ...validShelters.map((item) => [
            Number(item.latitude),
            Number(item.longitude),
        ]),
    ];

    async function handleLocationSearch(event) {
        event.preventDefault();
        setSearchError("");
        setSearchResult(null);

        if (!searchQuery.trim()) {
            setSearchError("Please enter a location.");
            return;
        }

        setSearchLoading(true);

        try {
            const params = new URLSearchParams({
                format: "jsonv2",
                q: searchQuery.trim(),
                limit: "1",
            });

            const response = await fetch(
                `https://nominatim.openstreetmap.org/search?${params}`,
                { headers: { Accept: "application/json" } }
            );

            if (!response.ok) {
                throw new Error("Location search service is unavailable.");
            }

            const data = await response.json();

            if (!data.length) {
                throw new Error("Location not found.");
            }

            setSearchResult({
                name: data[0].display_name,
                latitude: Number(data[0].lat),
                longitude: Number(data[0].lon),
            });
        } catch (error) {
            setSearchError(error.message);
        } finally {
            setSearchLoading(false);
        }
    }

    async function handleCalculateRoute() {
        setRouteError("");
        setRoutePositions([]);
        setRouteDistance(null);
        setRouteDuration(null);

        const disaster = validDisasters.find(
            (item) => String(item.id) === String(selectedDisaster)
        );

        const shelter = validShelters.find(
            (item) => String(item.id) === String(selectedShelter)
        );

        if (!disaster || !shelter) {
            setRouteError("Please select a disaster and a shelter.");
            return;
        }

        setRouteLoading(true);

        try {
            const routeUrl =
                `https://router.project-osrm.org/route/v1/driving/` +
                `${disaster.longitude},${disaster.latitude};` +
                `${shelter.longitude},${shelter.latitude}` +
                `?overview=full&geometries=geojson`;

            const response = await fetch(routeUrl);

            if (!response.ok) {
                throw new Error("Route service is unavailable.");
            }

            const data = await response.json();

            if (data.code !== "Ok" || !data.routes?.length) {
                throw new Error("No driving route found.");
            }

            const route = data.routes[0];

            setRoutePositions(
                route.geometry.coordinates.map(
                    ([longitude, latitude]) => [latitude, longitude]
                )
            );

            setRouteDistance((route.distance / 1000).toFixed(2));
            setRouteDuration(Math.round(route.duration / 60));
        } catch (error) {
            setRouteError(error.message);
        } finally {
            setRouteLoading(false);
        }
    }

    return (
        <div style={{ width: "100%" }}>
            <form
                onSubmit={handleLocationSearch}
                style={{ display: "flex", gap: 8, marginBottom: 10 }}
            >
                <input
                    type="search"
                    value={searchQuery}
                    onChange={(e) => setSearchQuery(e.target.value)}
                    placeholder="Search a location"
                    style={{
                        flex: 1,
                        minWidth: 0,
                        padding: 10,
                        border: "1px solid #dce3ec",
                        borderRadius: 7,
                    }}
                />
                <button type="submit" disabled={searchLoading}>
                    {searchLoading ? "Searching..." : "Search"}
                </button>
            </form>

            {searchError && (
                <p style={{ color: "#c0392b" }}>{searchError}</p>
            )}

            <div
                style={{
                    display: "grid",
                    gridTemplateColumns: "minmax(0, 1fr) minmax(0, 1fr)",
                    gap: 8,
                    marginBottom: 10,
                }}
            >
                <select
                    value={selectedDisaster}
                    onChange={(e) => setSelectedDisaster(e.target.value)}
                >
                    <option value="">Select Disaster</option>
                    {validDisasters.map((item) => (
                        <option key={item.id} value={item.id}>
                            {item.title}
                        </option>
                    ))}
                </select>

                <select
                    value={selectedShelter}
                    onChange={(e) => setSelectedShelter(e.target.value)}
                >
                    <option value="">Select Shelter</option>
                    {validShelters.map((item) => (
                        <option key={item.id} value={item.id}>
                            {item.shelterName}
                        </option>
                    ))}
                </select>
            </div>

            <button
                type="button"
                onClick={handleCalculateRoute}
                disabled={routeLoading}
                style={{
                    width: "100%",
                    padding: 10,
                    marginBottom: 10,
                    background: "#2563eb",
                    color: "white",
                    border: 0,
                    borderRadius: 7,
                }}
            >
                {routeLoading ? "Calculating Route..." : "Calculate Route"}
            </button>

            {routeError && (
                <p style={{ color: "#c0392b" }}>{routeError}</p>
            )}

            {routeDistance !== null && (
                <p>
                    Distance: {routeDistance} km | Estimated time: {routeDuration} min
                </p>
            )}

            <div
                style={{
                    width: "100%",
                    height: 350,
                    borderRadius: 10,
                    overflow: "hidden",
                    position: "relative",
                    zIndex: 1,
                }}
            >
                <MapContainer
                    center={[7.8731, 80.7718]}
                    zoom={7}
                    scrollWheelZoom
                    style={{ height: "100%", width: "100%" }}
                >
                    <MapResizeHandler />
                    <MapFlyTo location={searchResult} />
                    <RouteMapView routePositions={routePositions} />
                    <FitMarkers positions={markerPositions} />

                    <TileLayer
                        attribution='&copy; OpenStreetMap contributors'
                        url="https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png"
                    />

                    {routePositions.length > 0 && (
                        <Polyline
                            positions={routePositions}
                            pathOptions={{ color: "#2563eb", weight: 5 }}
                        />
                    )}

                    {validDisasters.map((item) => (
                        <Marker
                            key={`disaster-${item.id}`}
                            position={[
                                Number(item.latitude),
                                Number(item.longitude),
                            ]}
                            icon={disasterIcon}
                        >
                            <Popup>
                                <strong>{item.title}</strong>
                                <br />
                                {item.location}
                                <br />
                                Severity: {item.severity}
                            </Popup>
                        </Marker>
                    ))}

                    {validShelters.map((item) => (
                        <Marker
                            key={`shelter-${item.id}`}
                            position={[
                                Number(item.latitude),
                                Number(item.longitude),
                            ]}
                            icon={shelterIcon}
                        >
                            <Popup>
                                <strong>{item.shelterName}</strong>
                                <br />
                                {item.location}
                                <br />
                                Available: {item.availableCapacity}
                            </Popup>
                        </Marker>
                    ))}

                    {searchResult && (
                        <Marker
                            position={[
                                searchResult.latitude,
                                searchResult.longitude,
                            ]}
                            icon={searchIcon}
                        >
                            <Popup>{searchResult.name}</Popup>
                        </Marker>
                    )}
                </MapContainer>
            </div>

            <p style={{ fontSize: 10, color: "#8995a8", marginTop: 7 }}>
                Geocoding: Nominatim · Routing: OSRM · Map data: OpenStreetMap
            </p>
        </div>
    );
}


function AdditionalManagementPages({ page, token, user, requests }) {
    const [items, setItems] = useState([]);
    const [registrations, setRegistrations] = useState([]);
    const [recommendations, setRecommendations] = useState([]);
    const [query, setQuery] = useState("");
    const [busy, setBusy] = useState(false);
    const [message, setMessage] = useState("");
    const [error, setError] = useState("");
    const [showForm, setShowForm] = useState(false);
    const [editing, setEditing] = useState(null);
    const [audit, setAudit] = useState(null);
    const [duplicateResults, setDuplicateResults] = useState(null);
    const [demandForecasts, setDemandForecasts] = useState([]);
    const [reviewFlags, setReviewFlags] = useState([]);
    const [selectedRequest, setSelectedRequest] = useState("");
    const [reviewNotes, setReviewNotes] = useState("");
    const [overridePriority, setOverridePriority] = useState("");
    const [form, setForm] = useState({});
    const isAdmin = user?.role === "Admin" || user?.role === "System Administrator";
    const roleByPage = {
        Resources: ["Resource and Logistics Manager", "Emergency Coordinator"],
        Shelters: ["Shelter Administrator", "Emergency Coordinator"],
        Volunteers: ["Volunteer Coordinator", "Emergency Coordinator"],
        "AI Recommendations": ["Incident Case Manager", "Emergency Coordinator"],
    };
    const canManage = isAdmin || (roleByPage[page] || []).includes(user?.role);
    const headers = { Authorization: `Bearer ${token}`, "Content-Type": "application/json" };

    const resourceEmpty = { resourceName: "", category: "", description: "", quantityAvailable: 0, unit: "", storageLocation: "", status: "Available" };
    const shelterEmpty = { shelterName: "", address: "", location: "", latitude: "", longitude: "", totalCapacity: 1, contactNumber: "", status: "Open" };
    const volunteerEmpty = { fullName: "", email: "", phoneNumber: "", address: "", skills: "", availability: "Available", status: "Active" };

    async function api(path, options = {}) {
        const response = await fetch(`${API_URL}${path}`, { ...options, headers: { ...headers, ...(options.headers || {}) } });
        const text = await response.text();
        let data;
        try { data = text ? JSON.parse(text) : null; } catch { data = text; }
        if (!response.ok) throw new Error((data && (data.message || data.title)) || (typeof data === "string" && data) || `Request failed (${response.status})`);
        return data;
    }

    async function load() {
        setBusy(true); setError(""); setMessage("");
        try {
            if (page === "Resources") setItems(await api("/api/Resources"));
            if (page === "Shelters") {
                setItems(await api("/api/Shelters"));
                if (canManage) {
                    try { setRegistrations(await api("/api/Shelters/registrations")); }
                    catch { setRegistrations([]); }
                }
            }
            if (page === "Volunteers") setItems(await api(canManage ? "/api/Volunteers" : "/api/Volunteers/eligible"));
            if (page === "AI Recommendations") {
                const [recommendationData, forecastData, flagData] = await Promise.all([
                    api("/api/AIRecommendations"),
                    api("/api/AIRecommendations/demand-forecast"),
                    api("/api/AIRecommendations/review-flags"),
                ]);
                setRecommendations(recommendationData);
                setDemandForecasts(forecastData?.forecasts || []);
                setReviewFlags(flagData?.flags || []);
                setDuplicateResults(null);
            }
        } catch (e) { setError(e.message); }
        finally { setBusy(false); }
    }
    // Data loading is an intentional API synchronization when the selected module changes.
    useEffect(() => {
        const timer = window.setTimeout(() => { void load(); }, 0);
        return () => window.clearTimeout(timer);
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [page, token]);

    function openNew() {
        setEditing(null);
        setForm(page === "Resources" ? resourceEmpty : page === "Shelters" ? shelterEmpty : volunteerEmpty);
        setShowForm(true); setError(""); setMessage("");
    }
    function openEdit(item) {
        setEditing(item);
        const defaults = page === "Resources" ? resourceEmpty : page === "Shelters" ? shelterEmpty : volunteerEmpty;
        setForm({ ...defaults, ...item });
        setShowForm(true); setError(""); setMessage("");
    }
    async function save(event) {
        event.preventDefault(); setBusy(true); setError(""); setMessage("");
        try {
            let payload = { ...form };
            if (page === "Resources") {
                payload = { ...payload, quantityAvailable: Number(payload.quantityAvailable) };
            } else if (page === "Shelters") {
                payload = { ...payload, latitude: Number(payload.latitude), longitude: Number(payload.longitude), totalCapacity: Number(payload.totalCapacity) };
            }
            const base = page === "Resources" ? "/api/Resources" : page === "Shelters" ? "/api/Shelters" : "/api/Volunteers";
            await api(editing ? `${base}/${editing.id}` : base, { method: editing ? "PUT" : "POST", body: JSON.stringify(payload) });
            setShowForm(false); setMessage(editing ? "Updated successfully." : "Created successfully."); await load();
        } catch (e) { setError(e.message); }
        finally { setBusy(false); }
    }
    async function remove(item) {
        if (!window.confirm(`Delete ${item.resourceName || item.shelterName || item.fullName}?`)) return;
        setError(""); setMessage("");
        try {
            const base = page === "Resources" ? "/api/Resources" : page === "Shelters" ? "/api/Shelters" : "/api/Volunteers";
            await api(`${base}/${item.id}`, { method: "DELETE" });
            setMessage("Deleted successfully."); await load();
        } catch (e) { setError(e.message); }
    }
    async function volunteerDecision(item, decision) {
        const notes = window.prompt(decision === "verify" ? "Verification notes (optional):" : "Reason for rejection (required):", "");
        if (notes === null) return;
        try {
            const path = decision === "verify" ? `/api/Volunteers/${item.id}/verify` : `/api/Volunteers/${item.id}/reject`;
            await api(path, { method: "PUT", body: JSON.stringify({ verifiedBy: user?.fullName || user?.email || "Coordinator", notes }) });
            setMessage(`Volunteer ${decision === "verify" ? "verified" : "rejected"}.`); await load();
        } catch (e) { setError(e.message); }
    }
    async function analyze() {
        if (!selectedRequest) { setError("Select an aid request first."); return; }
        setBusy(true); setError("");
        try { await api(`/api/AIRecommendations/analyze/${selectedRequest}`, { method: "POST" }); setMessage("Analysis completed."); await load(); }
        catch (e) { setError(e.message); }
        finally { setBusy(false); }
    }

    async function inspectDuplicates() {
        if (!selectedRequest) { setError("Select an aid request first."); return; }
        setBusy(true); setError(""); setDuplicateResults(null);
        try {
            const result = await api(`/api/AIRecommendations/duplicates/${selectedRequest}`);
            setDuplicateResults(result);
        } catch (e) { setError(e.message); }
        finally { setBusy(false); }
    }
    async function review(item, decision) {
        setError("");
        try {
            await api(`/api/AIRecommendations/${item.id}/review`, {
                method: "PUT",
                body: JSON.stringify({ decision, notes: reviewNotes, ...(overridePriority ? { overridePriority } : {}) })
            });
            setMessage(`Recommendation ${decision.toLowerCase()}.`); setReviewNotes(""); setOverridePriority(""); await load();
        } catch (e) { setError(e.message); }
    }
    async function showAudit(item) {
        try { setAudit(await api(`/api/AIRecommendations/${item.id}/audit`)); }
        catch (e) { setError(e.message); }
    }

    const filtered = items.filter(x => JSON.stringify(x).toLowerCase().includes(query.toLowerCase()));
    const field = (key, label, type = "text", required = false) => (
        <label className="ac-field" key={key}>{label}
            {key === "status" && page === "Resources" ? <select value={form[key] ?? ""} onChange={e => setForm({ ...form, [key]: e.target.value })}><option>Available</option><option>Low Stock</option><option>Out of Stock</option></select> :
                key === "status" && page === "Shelters" ? <select value={form[key] ?? ""} onChange={e => setForm({ ...form, [key]: e.target.value })}><option>Open</option><option>Full</option><option>Closed</option></select> :
                    key === "availability" ? <select value={form[key] ?? "Available"} onChange={e => setForm({ ...form, [key]: e.target.value })}><option>Available</option><option>Unavailable</option></select> :
                        <input type={type} step={type === "number" ? "any" : undefined} value={form[key] ?? ""} required={required} onChange={e => setForm({ ...form, [key]: e.target.value })} />}
        </label>
    );

    return <section className="panel ac-management">
        <div className="panel-heading"><div><h2>{page}</h2><p>Manage {page.toLowerCase()} using the AidConnect API</p></div>
            <div className="ac-toolbar">
                <button className="text-button" onClick={load}>Refresh</button>
                {canManage && ["Resources", "Shelters"].includes(page) && <button className="primary-button" onClick={openNew}>+ Add {page === "Resources" ? "Resource" : "Shelter"}</button>}
            </div>
        </div>
        {message && <div className="ac-success">{message}</div>}
        {error && <div className="ac-error">{error}</div>}
        {page === "AI Recommendations" && <div className="ac-analyze">
            <label>Analyze an Aid Request</label>
            <select value={selectedRequest} onChange={e => setSelectedRequest(e.target.value)}><option value="">Select aid request</option>{requests.map(r => <option key={r.id} value={r.id}>AC-{r.id} · {r.requestTitle || "Aid Request"}</option>)}</select>
            <button className="primary-button" disabled={busy} onClick={analyze}>{busy ? "Analyzing..." : "Run Analysis"}</button>
            <button className="secondary-button" disabled={busy} onClick={inspectDuplicates}>Check possible duplicates</button>
        </div>}
        {page === "AI Recommendations" && <div className="ac-ai-support-grid">
            <article className="ac-ai-support-card"><div><span className="role-eyebrow">DEMAND OUTLOOK</span><h3>Resource demand forecast</h3><p>Indicative projection based on the last two 30-day request windows.</p></div>
                {demandForecasts.length ? <div className="table-wrap"><table><thead><tr><th>RESOURCE</th><th>LAST 30 DAYS</th><th>PREVIOUS 30 DAYS</th><th>PROJECTED</th></tr></thead><tbody>{demandForecasts.slice(0,8).map(f => <tr key={f.resourceId}><td>{f.resourceName}</td><td>{f.demandLast30Days}</td><td>{f.demandPrevious30Days}</td><td><strong>{f.projectedNext30Days}</strong></td></tr>)}</tbody></table></div> : <p className="empty-state">No historical request data is available for forecasting.</p>}
            </article>
            <article className="ac-ai-support-card"><div><span className="role-eyebrow">HUMAN REVIEW</span><h3>Requests flagged for review</h3><p>Potentially unusual requests are highlighted; the system does not automatically reject or delete them.</p></div>
                {reviewFlags.length ? reviewFlags.slice(0,8).map(flag => <div className="ac-flag-row" key={flag.id}><strong>AC-{flag.id} · {flag.requestTitle}</strong><span>{(flag.reasons || []).join(" ")}</span></div>) : <p className="empty-state">No requests currently meet the review rules.</p>}
            </article>
        </div>}
        {page === "AI Recommendations" && duplicateResults && <div className="ac-ai-support-card"><div className="panel-heading"><div><h3>Potential duplicate candidates · Request #{duplicateResults.aidRequestId}</h3><p>Similarity is advisory only. A staff member must decide whether requests are related.</p></div><span className="role-status">Human review</span></div>
            {duplicateResults.candidates?.length ? <div className="table-wrap"><table><thead><tr><th>REQUEST</th><th>TYPE</th><th>LOCATION</th><th>SIMILARITY</th><th>STATUS</th></tr></thead><tbody>{duplicateResults.candidates.map(candidate => <tr key={candidate.aidRequestId}><td>AC-{candidate.aidRequestId} · {candidate.requestTitle}</td><td>{candidate.requestType}</td><td>{candidate.location}</td><td>{candidate.similarityScore}%</td><td>{candidate.status}</td></tr>)}</tbody></table></div> : <p className="empty-state">No likely duplicate candidates found.</p>}
        </div>}
        {page !== "AI Recommendations" && <input className="search-input" placeholder={`Search ${page.toLowerCase()}...`} value={query} onChange={e => setQuery(e.target.value)} />}
        {busy && <p className="empty-state">Loading...</p>}
        {page !== "AI Recommendations" && !busy && <div className="table-wrap"><table><thead><tr>
            {(page === "Resources" ? ["ID", "RESOURCE", "CATEGORY", "QUANTITY", "LOCATION", "STATUS", "ACTIONS"] : page === "Shelters" ? ["ID", "SHELTER", "LOCATION", "CAPACITY", "CONTACT", "STATUS", "ACTIONS"] : ["ID", "VOLUNTEER", "EMAIL", "SKILLS", "AVAILABILITY", "VERIFICATION", "ACTIONS"]).map(h => <th key={h}>{h}</th>)}
        </tr></thead><tbody>
                {filtered.map(item => <tr key={item.id}>
                    {page === "Resources" ? <><td>RS-{item.id}</td><td><strong>{item.resourceName}</strong><small>{item.description}</small></td><td>{item.category}</td><td>{item.quantityAvailable} {item.unit}</td><td>{item.storageLocation}</td><td>{item.status}</td></> :
                        page === "Shelters" ? <><td>SH-{item.id}</td><td><strong>{item.shelterName}</strong><small>{item.address}</small></td><td>{item.location}</td><td>{item.availableCapacity} / {item.totalCapacity}</td><td>{item.contactNumber}</td><td>{item.status}</td></> :
                            <><td>VL-{item.id}</td><td><strong>{item.fullName}</strong><small>{item.phoneNumber}</small></td><td>{item.email}</td><td>{item.skills}</td><td>{item.availability}</td><td>{item.verificationStatus}</td></>}
                    <td><div className="ac-actions">
                        {page === "Volunteers" && item.verificationStatus === "Pending" && canManage && <><button className="text-button" onClick={() => volunteerDecision(item, "verify")}>Verify</button><button className="text-button danger" onClick={() => volunteerDecision(item, "reject")}>Reject</button></>}
                        {canManage && <button className="text-button" onClick={() => openEdit(item)}>Edit</button>}
                        {isAdmin && <button className="text-button danger" onClick={() => remove(item)}>Delete</button>}
                    </div></td>
                </tr>)}
                {filtered.length === 0 && <tr><td colSpan="7" className="empty-state">No records found.</td></tr>}
            </tbody></table></div>}
        {page === "Shelters" && canManage && <div className="ac-subpanel"><h3>Shelter Registrations</h3>{registrations.length ? <div className="table-wrap"><table><thead><tr><th>ID</th><th>SHELTER</th><th>PEOPLE</th><th>STATUS</th><th>ACTION</th></tr></thead><tbody>{registrations.map(r => <tr key={r.id}><td>{r.id}</td><td>{r.shelterName || r.shelterId}</td><td>{r.numberOfPeople}</td><td>{r.status}</td><td>{r.status !== "CheckedOut" && <button className="text-button" onClick={async () => { try { await api(`/api/Shelters/registrations/${r.id}/checkout`, { method: "PUT" }); setMessage("Registration checked out."); await load(); } catch (e) { setError(e.message) } }}>Check out</button>}</td></tr>)}</tbody></table></div> : <p className="empty-state">No registration records available.</p>}</div>}
        {page === "AI Recommendations" && !busy && <div className="ac-recommendations">{recommendations.map(r => <article className="ac-recommendation" key={r.id}>
            <div className="panel-heading"><div><h3>{r.recommendationType}</h3><p>Recommendation #{r.id} · Aid Request {r.aidRequestId ?? "—"}</p></div><span className={`ac-pill ${String(r.humanDecision).toLowerCase()}`}>{r.humanDecision}</span></div>
            <p>{r.description}</p><p><strong>Suggested action:</strong> {r.recommendedAction}</p>
            <div className="ac-rec-meta"><span>Suggested priority: <strong>{r.recommendedPriority || "—"}</strong></span><span>Confidence: <strong>{Math.round((r.confidenceScore || 0) * 100)}%</strong></span><span>Final: <strong>{r.finalPriority || "Pending review"}</strong></span></div>
            <div className="ac-review"><input placeholder="Review notes" value={reviewNotes} onChange={e => setReviewNotes(e.target.value)} /><select value={overridePriority} onChange={e => setOverridePriority(e.target.value)}><option value="">Use suggested priority</option>{["Low", "Medium", "High", "Critical"].map(p => <option key={p}>{p}</option>)}</select>
                {r.humanDecision === "Pending" && canManage && <><button className="primary-button" onClick={() => review(r, "Approved")}>Approve</button><button className="text-button danger" onClick={() => review(r, "Rejected")}>Reject</button></>}
                <button className="text-button" onClick={() => showAudit(r)}>View audit</button></div>
            {audit?.id === r.id && <pre className="ac-audit">{JSON.stringify(audit, null, 2)}</pre>}
        </article>)}{recommendations.length === 0 && <p className="empty-state">No recommendations yet. Select an aid request above and run an analysis.</p>}</div>}
        {showForm && <div className="ac-modal-backdrop"><form className="ac-modal" onSubmit={save}><div className="panel-heading"><h2>{editing ? "Edit" : "Add"} {page.slice(0, -1)}</h2><button type="button" className="text-button" onClick={() => setShowForm(false)}>Close ×</button></div>
            {page === "Resources" ? <>{field("resourceName", "Resource name", "text", true)}{field("category", "Category", "text", true)}{field("description", "Description")}{field("quantityAvailable", "Quantity available", "number", true)}{field("unit", "Unit", "text", true)}{field("storageLocation", "Storage location", "text", true)}{field("status", "Status")}</> :
                page === "Shelters" ? <>{field("shelterName", "Shelter name", "text", true)}{field("address", "Address", "text", true)}{field("location", "Location", "text", true)}{field("latitude", "Latitude", "number", true)}{field("longitude", "Longitude", "number", true)}{field("totalCapacity", "Total capacity", "number", true)}{field("contactNumber", "Contact number")}{field("status", "Status")}</> :
                    <>{field("fullName", "Full name", "text", true)}{field("email", "Email", "email", true)}{field("phoneNumber", "Phone number")}{field("address", "Address")}{field("skills", "Skills")}{field("availability", "Availability")}{field("status", "Status")}</>}
            <div className="ac-modal-actions"><button type="button" className="text-button" onClick={() => setShowForm(false)}>Cancel</button><button className="primary-button" disabled={busy}>{busy ? "Saving..." : "Save"}</button></div>
        </form></div>}
    </section>;
}


function App() {
    const [user, setUser] = useState(() => {
        try {
            const saved = localStorage.getItem("aidconnectUser");
            return saved ? JSON.parse(saved) : null;
        } catch {
            return null;
        }
    });

    const [token, setToken] = useState(
        () => localStorage.getItem("aidconnectToken") || ""
    );

    const [email, setEmail] = useState("");
    const [password, setPassword] = useState("");
    const [loginError, setLoginError] = useState("");
    const [showRegister, setShowRegister] = useState(false);
    const [registerMessage, setRegisterMessage] = useState("");
    const [registerForm, setRegisterForm] = useState({ fullName: "", email: "", phoneNumber: "", password: "" });
    const [loading, setLoading] = useState(false);

    const [activeMenu, setActiveMenu] = useState(() => {
        try {
            const savedUser = JSON.parse(localStorage.getItem("aidconnectUser") || "null");
            return savedUser?.role === "Citizen" ? "Citizen Portal" : "Dashboard";
        } catch { return "Dashboard"; }
    });
    const [search, setSearch] = useState("");

    const [requests, setRequests] = useState([]);
    const [requestsLoading, setRequestsLoading] = useState(false);
    const [requestsError, setRequestsError] = useState("");
    const [selectedAidRequest, setSelectedAidRequest] = useState(null);

    const [aidStatusUpdating, setAidStatusUpdating] = useState(false);
    const [aidStatusError, setAidStatusError] = useState("");
    const [aidStatusMessage, setAidStatusMessage] = useState("");

    const [disasters, setDisasters] = useState([]);
    const [disastersLoading, setDisastersLoading] = useState(false);
    const [disastersError, setDisastersError] = useState("");

    const [shelters, setShelters] = useState([]);
    const [sheltersLoading, setSheltersLoading] = useState(false);
    const [sheltersError, setSheltersError] = useState("");

    const [volunteers, setVolunteers] = useState([]);
    const [volunteersLoading, setVolunteersLoading] = useState(false);
    const [volunteersError, setVolunteersError] = useState("");

    const [notifications, setNotifications] = useState([]);
    const [notificationsLoading, setNotificationsLoading] = useState(false);
    const [notificationsError, setNotificationsError] = useState("");

    // Disaster management states
    const [disasterSearch, setDisasterSearch] = useState("");
    const [showDisasterForm, setShowDisasterForm] = useState(false);
    const [editingDisaster, setEditingDisaster] = useState(null);
    const [selectedDisasterDetails, setSelectedDisasterDetails] = useState(null);
    const [relatedAidRequests, setRelatedAidRequests] = useState([]);
    const [disasterSummary, setDisasterSummary] = useState(null);
    const [detailsLoading, setDetailsLoading] = useState(false);
    const [detailsError, setDetailsError] = useState("");
    const [disasterMessage, setDisasterMessage] = useState("");
    const [disasterError, setDisasterError] = useState("");
    const [disasterSaving, setDisasterSaving] = useState(false);

    const emptyDisasterForm = {
        title: "",
        disasterType: "",
        description: "",
        location: "",
        latitude: "",
        longitude: "",
        severity: "Medium",
        status: "Active",
    };

    const [disasterForm, setDisasterForm] = useState(emptyDisasterForm);

    const userId = token ? getUserIdFromToken(token) : null;
    const isAdmin = user?.role === "Admin" || user?.role === "System Administrator";

    const canManageAidRequests = [
        "Admin",
        "System Administrator",
        "Emergency Coordinator",
        "Incident Case Manager"
    ].includes(user?.role);
    const canManageDisasters = isAdmin || [
        "Emergency Coordinator", "Incident Case Manager"
    ].includes(user?.role);
    const menuItems = getRoleMenu(user?.role);

    const unreadCount = notifications.filter(
        (item) => !item.isRead
    ).length;

    async function handleLogin(event) {
        event.preventDefault();
        setLoginError("");
        setLoading(true);

        try {
            const response = await fetch(`${API_URL}/api/Auth/login`, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({
                    email: email.trim(),
                    password,
                }),
            });

            const data = await response.json();

            if (!response.ok) {
                throw new Error(data.message || "Login failed.");
            }

            const role = data.role || data.Role;
            const jwt = data.token || data.Token;

            if (!jwt) {
                throw new Error("Login response did not contain a token.");
            }

            const allowedRoles = [
                "Citizen", "Admin", "System Administrator", "Emergency Coordinator",
                "Incident Case Manager", "Resource and Logistics Manager",
                "Shelter Administrator", "Volunteer Coordinator",
                "Donor / Funding Officer", "Partner Organisation Officer"
            ];
            if (!allowedRoles.includes(role)) {
                throw new Error("This account has an unrecognised AidConnect role. Contact the system administrator.");
            }

            const loggedInUser = {
                fullName: data.fullName || data.FullName,
                email: data.email || data.Email,
                role,
            };

            localStorage.setItem("aidconnectToken", jwt);
            localStorage.setItem(
                "aidconnectUser",
                JSON.stringify(loggedInUser)
            );

            setToken(jwt);
            setUser(loggedInUser);
            setActiveMenu(role === "Citizen" ? "Citizen Portal" : "Dashboard");
        } catch (error) {
            setLoginError(error.message);
        } finally {
            setLoading(false);
        }
    }

    async function handleRegister(event) {
        event.preventDefault();
        setLoginError("");
        setRegisterMessage("");
        setLoading(true);
        try {
            const response = await fetch(`${API_URL}/api/Auth/register`, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify(registerForm),
            });
            const data = await response.json();
            if (!response.ok) throw new Error(data.message || "Registration failed.");
            setRegisterMessage("Your Citizen account was created. You can now sign in.");
            setEmail(registerForm.email);
            setPassword("");
            setRegisterForm({ fullName: "", email: "", phoneNumber: "", password: "" });
            setShowRegister(false);
        } catch (error) {
            setLoginError(error.message);
        } finally {
            setLoading(false);
        }
    }

    function handleLogout() {
        localStorage.removeItem("aidconnectToken");
        localStorage.removeItem("aidconnectUser");

        setToken("");
        setUser(null);
        setEmail("");
        setPassword("");
        setRequests([]);
        setDisasters([]);
        setShelters([]);
        setVolunteers([]);
        setNotifications([]);
        setActiveMenu("Dashboard");
    }

    async function loadData(
        url,
        setter,
        setLoading,
        setError,
        errorText
    ) {
        setLoading(true);
        setError("");

        try {
            const response = await fetch(url, {
                headers: { Authorization: `Bearer ${token}` },
            });

            if (!response.ok) {
                throw new Error(errorText);
            }

            const data = await response.json();
            setter(Array.isArray(data) ? data : []);
        } catch (error) {
            setError(error.message);
        } finally {
            setLoading(false);
        }
    }

    async function refreshDisasters() {
        await loadData(
            `${API_URL}/api/Disasters`,
            setDisasters,
            setDisastersLoading,
            setDisastersError,
            "Could not load disasters."
        );
    }

    // Role changes trigger API reads for the newly authorised workspace.


    async function changeAidRequestStatus(newStatus) {
        if (!selectedAidRequest || !canManageAidRequests) return;

        setAidStatusUpdating(true);
        setAidStatusError("");
        setAidStatusMessage("");

        try {
            const response = await fetch(
                `${API_URL}/api/AidRequests/${selectedAidRequest.id}/status`,
                {
                    method: "PUT",
                    headers: {
                        "Content-Type": "application/json",
                        Authorization: `Bearer ${token}`
                    },
                    body: JSON.stringify(newStatus)
                }
            );

            if (!response.ok) {
                const errorText = await response.text();
                throw new Error(errorText || "Status update failed.");
            }

            setRequests(previous =>
                previous.map(item =>
                    item.id === selectedAidRequest.id
                        ? { ...item, status: newStatus }
                        : item
                )
            );

            setSelectedAidRequest(previous =>
                previous ? { ...previous, status: newStatus } : null
            );

            setAidStatusMessage(
                `Request status successfully updated to ${newStatus}.`
            );

        } catch (error) {
            setAidStatusError(error.message);
        } finally {
            setAidStatusUpdating(false);
        }
    }

    useEffect(() => {
        if (!token || !user) return;

        const role = user.role;
        const canReadAllRequests = [
            "Admin", "System Administrator", "Emergency Coordinator",
            "Incident Case Manager", "Resource and Logistics Manager"
        ].includes(role);

        if (canReadAllRequests) {
            loadData(`${API_URL}/api/AidRequests`, setRequests, setRequestsLoading,
                setRequestsError, "Could not load aid requests.");
        } else if (role === "Citizen" && userId) {
            loadData(`${API_URL}/api/AidRequests/user/${userId}`, setRequests,
                setRequestsLoading, setRequestsError, "Could not load your aid requests.");
        }

        refreshDisasters();

        if (["Admin", "System Administrator", "Emergency Coordinator", "Shelter Administrator", "Citizen"].includes(role)) {
            loadData(`${API_URL}/api/Shelters`, setShelters, setSheltersLoading,
                setSheltersError, "Could not load shelters.");
        }

        if (["Admin", "System Administrator", "Emergency Coordinator", "Volunteer Coordinator"].includes(role)) {
            loadData(`${API_URL}/api/Volunteers/eligible`, setVolunteers,
                setVolunteersLoading, setVolunteersError, "Could not load volunteers.");
        }
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [token, user?.role, userId]);

    async function loadNotifications() {
        if (!token || !userId) {
            setNotificationsError("Unable to identify user ID.");
            return;
        }

        setNotificationsLoading(true);
        setNotificationsError("");

        try {
            const response = await fetch(
                `${API_URL}/api/Notifications/user/${userId}`,
                {
                    headers: { Authorization: `Bearer ${token}` },
                }
            );

            if (!response.ok) {
                throw new Error(
                    `Could not load notifications. Status: ${response.status}`
                );
            }

            const data = await response.json();
            setNotifications(Array.isArray(data) ? data : []);
        } catch (error) {
            setNotificationsError(error.message);
        } finally {
            setNotificationsLoading(false);
        }
    }

    // Notification polling is an intentional API synchronization for the signed-in account.
    useEffect(() => {
        if (token && userId) {
            // eslint-disable-next-line react-hooks/set-state-in-effect
            void loadNotifications();
        }
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [token, userId]);

    async function markNotificationAsRead(id) {
        try {
            const response = await fetch(
                `${API_URL}/api/Notifications/${id}/read`,
                {
                    method: "PUT",
                    headers: { Authorization: `Bearer ${token}` },
                }
            );

            if (!response.ok) {
                throw new Error("Unable to mark notification as read.");
            }

            setNotifications((previous) =>
                previous.map((item) =>
                    item.id === id ? { ...item, isRead: true } : item
                )
            );
        } catch (error) {
            setNotificationsError(error.message);
        }
    }

    async function markAllNotificationsAsRead() {
        if (!userId) return;

        try {
            const response = await fetch(
                `${API_URL}/api/Notifications/user/${userId}/read-all`,
                {
                    method: "PUT",
                    headers: { Authorization: `Bearer ${token}` },
                }
            );

            if (!response.ok) {
                throw new Error("Unable to mark all notifications as read.");
            }

            setNotifications((previous) =>
                previous.map((item) => ({ ...item, isRead: true }))
            );
        } catch (error) {
            setNotificationsError(error.message);
        }
    }

    // Open the create form
    function openCreateDisasterForm() {
        setEditingDisaster(null);
        setDisasterForm(emptyDisasterForm);
        setDisasterMessage("");
        setDisasterError("");
        setShowDisasterForm(true);
    }

    // Open the edit form
    function openEditDisasterForm(disaster) {
        setEditingDisaster(disaster);

        setDisasterForm({
            title: disaster.title || "",
            disasterType: disaster.disasterType || "",
            description: disaster.description || "",
            location: disaster.location || "",
            latitude: String(disaster.latitude ?? ""),
            longitude: String(disaster.longitude ?? ""),
            severity: disaster.severity || "Medium",
            status: disaster.status || "Active",
        });

        setDisasterMessage("");
        setDisasterError("");
        setShowDisasterForm(true);
    }

    // Create or update disaster
    async function saveDisaster(event) {
        event.preventDefault();
        setDisasterError("");
        setDisasterMessage("");

        const latitude = Number(disasterForm.latitude);
        const longitude = Number(disasterForm.longitude);

        if (
            !disasterForm.title.trim() ||
            !disasterForm.disasterType.trim() ||
            !disasterForm.location.trim()
        ) {
            setDisasterError(
                "Title, disaster type and location are required."
            );
            return;
        }

        if (
            disasterForm.latitude.trim() === "" ||
            disasterForm.longitude.trim() === "" ||
            !Number.isFinite(latitude) ||
            !Number.isFinite(longitude) ||
            latitude < -90 ||
            latitude > 90 ||
            longitude < -180 ||
            longitude > 180
        ) {
            setDisasterError("Please enter valid latitude and longitude values.");
            return;
        }

        if (!userId) {
            setDisasterError("Could not identify the logged-in user.");
            return;
        }

        const payload = {
            ...(editingDisaster ? { id: editingDisaster.id } : {}),
            title: disasterForm.title.trim(),
            disasterType: disasterForm.disasterType.trim(),
            description: disasterForm.description.trim(),
            location: disasterForm.location.trim(),
            latitude,
            longitude,
            severity: disasterForm.severity,
            status: disasterForm.status,
            ...(editingDisaster
                ? {}
                : {
                    startDate: new Date().toISOString(),
                    createdByUserId: userId,
                }),
        };

        setDisasterSaving(true);

        try {
            const isEditing = Boolean(editingDisaster);

            const url = isEditing
                ? `${API_URL}/api/Disasters/${editingDisaster.id}`
                : `${API_URL}/api/Disasters`;

            const response = await fetch(url, {
                method: isEditing ? "PUT" : "POST",
                headers: {
                    "Content-Type": "application/json",
                    Authorization: `Bearer ${token}`,
                },
                body: JSON.stringify(payload),
            });

            if (!response.ok) {
                const message = await response.text();
                throw new Error(
                    message || `Unable to ${isEditing ? "update" : "create"} disaster.`
                );
            }

            setShowDisasterForm(false);
            setEditingDisaster(null);
            setDisasterForm(emptyDisasterForm);

            setDisasterMessage(
                isEditing
                    ? "Disaster updated successfully."
                    : "Disaster created successfully."
            );

            await refreshDisasters();
        } catch (error) {
            setDisasterError(error.message);
        } finally {
            setDisasterSaving(false);
        }
    }

    // Delete disaster
    async function deleteDisaster(disaster) {
        const confirmed = window.confirm(
            `Are you sure you want to delete "${disaster.title}"?`
        );

        if (!confirmed) return;

        setDisasterError("");
        setDisasterMessage("");

        try {
            const response = await fetch(
                `${API_URL}/api/Disasters/${disaster.id}`,
                {
                    method: "DELETE",
                    headers: {
                        Authorization: `Bearer ${token}`,
                    },
                }
            );

            if (!response.ok) {
                const message = await response.text();
                throw new Error(
                    message || "Unable to delete this disaster."
                );
            }

            setDisasterMessage("Disaster deleted successfully.");

            if (selectedDisasterDetails?.id === disaster.id) {
                setSelectedDisasterDetails(null);
            }

            await refreshDisasters();
        } catch (error) {
            setDisasterError(error.message);
        }
    }

    // View disaster and its related aid requests
    async function viewDisasterDetails(disaster) {
        setSelectedDisasterDetails(disaster);
        setRelatedAidRequests([]);
        setDisasterSummary(null);
        setDetailsError("");
        setDetailsLoading(true);

        try {
            const headers = {
                Authorization: `Bearer ${token}`,
            };

            const [requestsResponse, summaryResponse] = await Promise.all([
                fetch(
                    `${API_URL}/api/Disasters/${disaster.id}/aid-requests`,
                    { headers }
                ),
                fetch(
                    `${API_URL}/api/Disasters/${disaster.id}/aid-request-summary`,
                    { headers }
                ),
            ]);

            if (!requestsResponse.ok || !summaryResponse.ok) {
                throw new Error("Could not load disaster details.");
            }

            const requestsData = await requestsResponse.json();
            const summaryData = await summaryResponse.json();

            setRelatedAidRequests(requestsData);
            setDisasterSummary(summaryData);
        } catch (error) {
            setDetailsError(error.message);
        } finally {
            setDetailsLoading(false);
        }
    }

    const filteredRequests = requests.filter((request) =>
        `${request.id} ${request.requestTitle} ${request.location} ${request.requestType}`
            .toLowerCase()
            .includes(search.toLowerCase())
    );

    const filteredDisasters = disasters.filter((item) =>
        `${item.id} ${item.title} ${item.disasterType} ${item.location} ${item.severity} ${item.status}`
            .toLowerCase()
            .includes(disasterSearch.toLowerCase())
    );

    const activeDisasters = disasters.filter(
        (item) => item.status?.toLowerCase() === "active"
    ).length;

    function renderNotifications() {
        return (
            <section className="panel" style={{ marginBottom: 20 }}>
                <div className="panel-heading">
                    <div>
                        <h2>
                            Notifications
                            {unreadCount > 0 && (
                                <span style={styles.unreadBadge}>
                                    {unreadCount} New
                                </span>
                            )}
                        </h2>
                        <p>Recent platform notifications</p>
                    </div>

                    <div style={{ display: "flex", gap: 10 }}>
                        <button className="text-button" onClick={loadNotifications}>
                            Refresh
                        </button>

                        {unreadCount > 0 && (
                            <button
                                className="text-button"
                                onClick={markAllNotificationsAsRead}
                            >
                                Mark all as read
                            </button>
                        )}
                    </div>
                </div>

                {notificationsLoading && (
                    <p className="empty-state">Loading notifications...</p>
                )}

                {notificationsError && (
                    <p style={{ color: "#c0392b" }}>
                        {notificationsError}
                    </p>
                )}

                {!notificationsLoading &&
                    !notificationsError &&
                    notifications.length === 0 && (
                        <p className="empty-state">
                            No notifications available.
                        </p>
                    )}

                {!notificationsLoading &&
                    notifications.map((item) => (
                        <div
                            key={item.id}
                            style={{
                                display: "flex",
                                justifyContent: "space-between",
                                alignItems: "center",
                                gap: 12,
                                padding: 13,
                                marginBottom: 8,
                                borderRadius: 8,
                                background: item.isRead ? "#f8fafc" : "#eff6ff",
                                borderLeft: item.isRead
                                    ? "3px solid #dce3ec"
                                    : "3px solid #2563eb",
                            }}
                        >
                            <div>
                                <strong>
                                    {item.title || item.notificationType || "Notification"}
                                </strong>
                                <p style={{
                                    fontSize: 12,
                                    color: "#64748b",
                                    margin: "5px 0",
                                }}>
                                    {item.message}
                                </p>
                                <small style={{ color: "#94a3b8" }}>
                                    {item.createdAt
                                        ? new Date(item.createdAt).toLocaleString()
                                        : ""}
                                </small>
                            </div>

                            {!item.isRead ? (
                                <button
                                    onClick={() => markNotificationAsRead(item.id)}
                                    style={styles.readButton}
                                >
                                    Mark read
                                </button>
                            ) : (
                                <span style={{ color: "#159b82", fontSize: 11 }}>
                                    Read
                                </span>
                            )}
                        </div>
                    ))}
            </section>
        );
    }


    function renderAidRequests() {
        return (
            <section className="panel">
                <div className="panel-heading">
                    <div>
                        <h2>All Aid Requests</h2>
                        <p>Manage humanitarian assistance requests</p>
                    </div>
                    <span className="map-tag">
                        {requests.length} TOTAL REQUESTS
                    </span>
                </div>

                <input
                    className="search-input"
                    type="search"
                    placeholder="Search by title, type or location..."
                    value={search}
                    onChange={(e) => setSearch(e.target.value)}
                />

                {requestsLoading && (
                    <p className="empty-state">Loading aid requests...</p>
                )}

                {requestsError && (
                    <p style={{ color: "#c0392b" }}>{requestsError}</p>
                )}

                {!requestsLoading && !requestsError && (
                    <div className="table-wrap">
                        <table>
                            <thead>
                                <tr>
                                    <th>REQUEST ID</th>
                                    <th>REQUEST TITLE</th>
                                    <th>TYPE</th>
                                    <th>LOCATION</th>
                                    <th>PEOPLE AFFECTED</th>
                                    <th>PRIORITY</th>
                                    <th>STATUS</th>
                                    <th>DATE</th>
                                    <th>ACTIONS</th>
                                </tr>
                            </thead>

                            <tbody>
                                {filteredRequests.map((item) => (
                                    <tr key={item.id}>
                                        <td>AC-{item.id}</td>

                                        <td>
                                            <strong>{item.requestTitle}</strong>
                                        </td>

                                        <td>{item.requestType || "—"}</td>

                                        <td>{item.location || "—"}</td>

                                        <td>{item.peopleAffected ?? "—"}</td>

                                        <td>{item.priority || "—"}</td>

                                        <td>{item.status || "—"}</td>

                                        <td>
                                            {item.createdAt
                                                ? new Date(item.createdAt).toLocaleDateString()
                                                : "—"}
                                        </td>

                                        <td>
                                            <button
                                                type="button"
                                                className="text-button"
                                                onClick={() => setSelectedAidRequest(item)}
                                            >
                                                View Details
                                            </button>
                                        </td>
                                    </tr>
                                ))}

                                {filteredRequests.length === 0 && (
                                    <tr>
                                        <td colSpan="9" className="empty-state">
                                            No aid requests found.
                                        </td>
                                    </tr>
                                )}
                            </tbody>
                        </table>
                    </div>
                )}

                {selectedAidRequest && (
                    <div style={styles.modalOverlay}>
                        <div style={styles.modal}>
                            <div className="panel-heading">
                                <div>
                                    <h2>Request Details</h2>
                                    <p>
                                        Request ID: AC-{selectedAidRequest.id}
                                    </p>
                                </div>

                                <button
                                    type="button"
                                    className="text-button"
                                    onClick={() => setSelectedAidRequest(null)}
                                >
                                    Close ×
                                </button>
                            </div>

                            <div style={{ lineHeight: 1.9 }}>
                                <p>
                                    <strong>Request Title:</strong>{" "}
                                    {selectedAidRequest.requestTitle}
                                </p>

                                <p>
                                    <strong>Category:</strong>{" "}
                                    {selectedAidRequest.requestType || "—"}
                                </p>

                                <p>
                                    <strong>Location:</strong>{" "}
                                    {selectedAidRequest.location || "—"}
                                </p>

                                <p>
                                    <strong>People Affected:</strong>{" "}
                                    {selectedAidRequest.peopleAffected ?? "—"}
                                </p>

                                <p>
                                    <strong>Priority:</strong>{" "}
                                    {selectedAidRequest.priority || "—"}
                                </p>

                                <p>
                                    <strong>Status:</strong>{" "}
                                    {selectedAidRequest.status || "—"}
                                </p>

                                <p>
                                    <strong>Created Date:</strong>{" "}
                                    {selectedAidRequest.createdAt
                                        ? new Date(
                                            selectedAidRequest.createdAt
                                        ).toLocaleString()
                                        : "—"}
                                </p>

                                <p>
                                    <strong>Description:</strong>
                                    <br />
                                    {selectedAidRequest.description || "No description available."}
                                </p>

                                <hr />

                                <h3>Requested Resources</h3>

                                {Array.isArray(selectedAidRequest.items) &&
                                    selectedAidRequest.items.length > 0 ? (
                                    <div className="table-wrap">
                                        <table>
                                            <thead>
                                                <tr>
                                                    <th>RESOURCE</th>
                                                    <th>QUANTITY REQUIRED</th>
                                                </tr>
                                            </thead>

                                            <tbody>
                                                {selectedAidRequest.items.map((item) => (
                                                    <tr key={item.id}>
                                                        <td>
                                                            {item.resource?.resourceName ||
                                                                item.resourceName ||
                                                                `Resource ID: ${item.resourceId}`}
                                                        </td>
                                                        <td>{item.quantityRequired}</td>
                                                    </tr>
                                                ))}
                                            </tbody>
                                        </table>
                                    </div>
                                ) : (
                                    <p className="empty-state">
                                        Resource details are not available.
                                    </p>
                                )}
                            </div>

                            {aidStatusError && (
                                <p style={{ color: "#c0392b" }}>{aidStatusError}</p>
                            )}

                            {aidStatusMessage && (
                                <p style={{ color: "#16845d" }}>{aidStatusMessage}</p>
                            )}

                            <div style={{
                                display: "flex",
                                justifyContent: "flex-end",
                                gap: 10,
                                flexWrap: "wrap",
                                marginTop: 20
                            }}>
                                {canManageAidRequests &&
                                    ["Pending", "Under Review"].includes(selectedAidRequest.status) && (
                                        <>
                                            <button
                                                type="button"
                                                className="primary-button"
                                                disabled={aidStatusUpdating}
                                                onClick={() => changeAidRequestStatus("Approved")}
                                            >
                                                {aidStatusUpdating ? "Updating..." : "Approve"}
                                            </button>

                                            <button
                                                type="button"
                                                style={styles.deleteButton}
                                                disabled={aidStatusUpdating}
                                                onClick={() => changeAidRequestStatus("Rejected")}
                                            >
                                                Reject
                                            </button>
                                        </>
                                    )}

                                <button
                                    type="button"
                                    className="text-button"
                                    onClick={() => setSelectedAidRequest(null)}
                                >
                                    Close
                                </button>
                            </div>
                        </div>
                    </div>
                )}
            </section>
        );
    }


    function renderDisasters() {
        return (
            <section className="panel">
                <div className="panel-heading">
                    <div>
                        <h2>Disaster Management</h2>
                        <p>Monitor and manage reported disasters</p>
                    </div>

                    {canManageDisasters && (
                        <button
                            className="primary-button"
                            onClick={openCreateDisasterForm}
                        >
                            + Create Disaster
                        </button>
                    )}
                </div>

                {disasterMessage && (
                    <div style={styles.successMessage}>
                        {disasterMessage}
                    </div>
                )}

                {disasterError && (
                    <div style={styles.errorMessage}>
                        {disasterError}
                    </div>
                )}

                <input
                    className="search-input"
                    type="search"
                    placeholder="Search disasters by title, type or location..."
                    value={disasterSearch}
                    onChange={(e) => setDisasterSearch(e.target.value)}
                />

                {disastersLoading && (
                    <p className="empty-state">Loading disasters...</p>
                )}

                {disastersError && (
                    <p style={{ color: "#c0392b" }}>{disastersError}</p>
                )}

                {!disastersLoading && !disastersError && (
                    <div className="table-wrap">
                        <table>
                            <thead>
                                <tr>
                                    <th>ID</th>
                                    <th>TITLE</th>
                                    <th>TYPE</th>
                                    <th>LOCATION</th>
                                    <th>SEVERITY</th>
                                    <th>STATUS</th>
                                    <th>ACTIONS</th>
                                </tr>
                            </thead>

                            <tbody>
                                {filteredDisasters.map((item) => (
                                    <tr key={item.id}>
                                        <td>DS-{item.id}</td>
                                        <td>
                                            <strong>{item.title}</strong>
                                        </td>
                                        <td>{item.disasterType}</td>
                                        <td>{item.location}</td>
                                        <td>{item.severity}</td>
                                        <td>
                                            <span className={`request-status ${(item.status || "unknown").toLowerCase().replace(" ", "-")}`}>
                                                {item.status}
                                            </span>
                                        </td>
                                        <td>
                                            <div style={styles.actionButtons}>
                                                <button
                                                    className="text-button"
                                                    onClick={() => viewDisasterDetails(item)}
                                                >
                                                    View
                                                </button>

                                                {canManageDisasters && (
                                                    <button
                                                        className="text-button"
                                                        onClick={() => openEditDisasterForm(item)}
                                                    >
                                                        Edit
                                                    </button>
                                                )}

                                                {isAdmin && (
                                                    <button
                                                        onClick={() => deleteDisaster(item)}
                                                        style={styles.deleteButton}
                                                    >
                                                        Delete
                                                    </button>
                                                )}
                                            </div>
                                        </td>
                                    </tr>
                                ))}

                                {filteredDisasters.length === 0 && (
                                    <tr>
                                        <td colSpan="7" className="empty-state">
                                            No disasters found.
                                        </td>
                                    </tr>
                                )}
                            </tbody>
                        </table>
                    </div>
                )}

                {showDisasterForm && (
                    <div style={styles.modalOverlay}>
                        <div style={styles.modal}>
                            <div className="panel-heading">
                                <div>
                                    <h2>
                                        {editingDisaster
                                            ? "Edit Disaster"
                                            : "Create New Disaster"}
                                    </h2>
                                    <p>Enter disaster information below</p>
                                </div>
                                <button
                                    className="text-button"
                                    onClick={() => setShowDisasterForm(false)}
                                >
                                    Close ×
                                </button>
                            </div>

                            {disasterError && (
                                <div style={styles.errorMessage}>
                                    {disasterError}
                                </div>
                            )}

                            <form onSubmit={saveDisaster} className="disaster-form">
                                <label style={styles.label}>Disaster Title *</label>
                                <input
                                    style={styles.formInput}
                                    value={disasterForm.title}
                                    onChange={(e) =>
                                        setDisasterForm({
                                            ...disasterForm,
                                            title: e.target.value,
                                        })
                                    }
                                    required
                                />

                                <label style={styles.label}>Disaster Type *</label>
                                <select
                                    style={styles.formInput}
                                    value={disasterForm.disasterType}
                                    onChange={(e) =>
                                        setDisasterForm({
                                            ...disasterForm,
                                            disasterType: e.target.value,
                                        })
                                    }
                                    required
                                >
                                    <option value="">Select type</option>
                                    <option value="Flood">Flood</option>
                                    <option value="Landslide">Landslide</option>
                                    <option value="Cyclone">Cyclone</option>
                                    <option value="Drought">Drought</option>
                                    <option value="Fire">Fire</option>
                                    <option value="Earthquake">Earthquake</option>
                                    <option value="Other">Other</option>
                                </select>

                                <label style={styles.label}>Description</label>
                                <textarea
                                    style={{
                                        ...styles.formInput,
                                        minHeight: 75,
                                        resize: "vertical",
                                    }}
                                    value={disasterForm.description}
                                    onChange={(e) =>
                                        setDisasterForm({
                                            ...disasterForm,
                                            description: e.target.value,
                                        })
                                    }
                                />

                                <label style={styles.label}>Location *</label>
                                <input
                                    style={styles.formInput}
                                    value={disasterForm.location}
                                    onChange={(e) =>
                                        setDisasterForm({
                                            ...disasterForm,
                                            location: e.target.value,
                                        })
                                    }
                                    required
                                />

                                <div style={styles.formGrid}>
                                    <div>
                                        <label style={styles.label}>Latitude *</label>
                                        <input
                                            type="number"
                                            step="any"
                                            style={styles.formInput}
                                            value={disasterForm.latitude}
                                            onChange={(e) =>
                                                setDisasterForm({
                                                    ...disasterForm,
                                                    latitude: e.target.value,
                                                })
                                            }
                                            required
                                        />
                                    </div>

                                    <div>
                                        <label style={styles.label}>Longitude *</label>
                                        <input
                                            type="number"
                                            step="any"
                                            style={styles.formInput}
                                            value={disasterForm.longitude}
                                            onChange={(e) =>
                                                setDisasterForm({
                                                    ...disasterForm,
                                                    longitude: e.target.value,
                                                })
                                            }
                                            required
                                        />
                                    </div>
                                </div>

                                <label style={styles.label}>Severity</label>
                                <select
                                    style={styles.formInput}
                                    value={disasterForm.severity}
                                    onChange={(e) =>
                                        setDisasterForm({
                                            ...disasterForm,
                                            severity: e.target.value,
                                        })
                                    }
                                >
                                    <option value="Low">Low</option>
                                    <option value="Medium">Medium</option>
                                    <option value="High">High</option>
                                    <option value="Critical">Critical</option>
                                </select>

                                <label style={styles.label}>Status</label>
                                <select
                                    style={styles.formInput}
                                    value={disasterForm.status}
                                    onChange={(e) =>
                                        setDisasterForm({
                                            ...disasterForm,
                                            status: e.target.value,
                                        })
                                    }
                                >
                                    <option value="Active">Active</option>
                                    <option value="Under Control">Under Control</option>
                                    <option value="Resolved">Resolved</option>
                                </select>

                                <div style={{
                                    display: "flex",
                                    justifyContent: "flex-end",
                                    gap: 10,
                                    marginTop: 18,
                                }}>
                                    <button
                                        type="button"
                                        className="text-button"
                                        onClick={() => setShowDisasterForm(false)}
                                    >
                                        Cancel
                                    </button>

                                    <button
                                        type="submit"
                                        className="primary-button"
                                        disabled={disasterSaving}
                                    >
                                        {disasterSaving
                                            ? "Saving..."
                                            : editingDisaster
                                                ? "Update Disaster"
                                                : "Create Disaster"}
                                    </button>
                                </div>
                            </form>
                        </div>
                    </div>
                )}

                {selectedDisasterDetails && (
                    <div style={styles.detailsPanel}>
                        <div className="panel-heading">
                            <div>
                                <h2>{selectedDisasterDetails.title}</h2>
                                <p>Disaster details and related aid requests</p>
                            </div>

                            <button
                                className="text-button"
                                onClick={() => setSelectedDisasterDetails(null)}
                            >
                                Close ×
                            </button>
                        </div>

                        <p>
                            <strong>Type:</strong>{" "}
                            {selectedDisasterDetails.disasterType}
                        </p>
                        <p>
                            <strong>Location:</strong>{" "}
                            {selectedDisasterDetails.location}
                        </p>
                        <p>
                            <strong>Description:</strong>{" "}
                            {selectedDisasterDetails.description || "—"}
                        </p>
                        <p>
                            <strong>Severity:</strong>{" "}
                            {selectedDisasterDetails.severity}
                        </p>
                        <p>
                            <strong>Status:</strong>{" "}
                            {selectedDisasterDetails.status}
                        </p>

                        {detailsLoading && <p>Loading details...</p>}

                        {detailsError && (
                            <p style={{ color: "#c0392b" }}>{detailsError}</p>
                        )}

                        {!detailsLoading && !detailsError && disasterSummary && (
                            <>
                                <div className="stats-grid">
                                    <StatCard
                                        label="Total Requests"
                                        value={disasterSummary.totalRequests}
                                        color="blue"
                                        icon="▤"
                                    />
                                    <StatCard
                                        label="Pending"
                                        value={disasterSummary.pendingRequests}
                                        color="red"
                                        icon="!"
                                    />
                                    <StatCard
                                        label="Approved"
                                        value={disasterSummary.approvedRequests}
                                        color="green"
                                        icon="✓"
                                    />
                                    <StatCard
                                        label="People Affected"
                                        value={disasterSummary.totalPeopleAffected}
                                        color="purple"
                                        icon="♙"
                                    />
                                </div>

                                <h3 style={{ marginTop: 20 }}>
                                    Related Aid Requests
                                </h3>

                                <div className="table-wrap">
                                    <table>
                                        <thead>
                                            <tr>
                                                <th>REQUEST</th>
                                                <th>LOCATION</th>
                                                <th>PEOPLE AFFECTED</th>
                                                <th>PRIORITY</th>
                                                <th>STATUS</th>
                                            </tr>
                                        </thead>
                                        <tbody>
                                            {relatedAidRequests.map((request) => (
                                                <tr key={request.id}>
                                                    <td>{request.requestTitle}</td>
                                                    <td>{request.location || "—"}</td>
                                                    <td>{request.peopleAffected ?? "—"}</td>
                                                    <td>{request.priority || "—"}</td>
                                                    <td>{request.status || "—"}</td>
                                                </tr>
                                            ))}

                                            {relatedAidRequests.length === 0 && (
                                                <tr>
                                                    <td colSpan="5" className="empty-state">
                                                        No related aid requests.
                                                    </td>
                                                </tr>
                                            )}
                                        </tbody>
                                    </table>
                                </div>
                            </>
                        )}
                    </div>
                )}
            </section>
        );
    }

    if (!user || !token) {
        return (
            <div className="auth-page">
                <div className="auth-showcase">

                    <div className="auth-logo">
                        <div className="auth-logo-text">
                            <strong>AidConnect</strong>
                            <small>Humanitarian response network</small>
                        </div>
                    </div>

                    <div className="auth-showcase-copy">
                        <p className="auth-kicker">WHEN EVERY MINUTE MATTERS</p>
                        <h1>Help reaches people faster when everyone works together.</h1>
                        <p>Coordinate emergency requests, resources, shelters and volunteers through one accountable platform.</p>
                    </div>
                    <div className="auth-feature-row">
                        <div><strong>01</strong><span>Coordinate response</span></div>
                        <div><strong>02</strong><span>Prioritise real needs</span></div>
                        <div><strong>03</strong><span>Track every action</span></div>
                    </div>
                    <span className="auth-watermark">AIDCONNECT · CRISIS RESPONSE</span>
                </div>
                <div className="auth-form-side">
                    <div className="auth-form-card">
                        <p className="auth-kicker">SECURE ACCESS</p>
                        <h2>{showRegister ? "Create your account" : "Welcome back"}</h2>
                        <p className="auth-form-subtitle">{showRegister ? "Register as an affected person / Citizen." : "Sign in with the account assigned to your role."}</p>
                        {registerMessage && <div className="auth-message success">{registerMessage}</div>}
                        {loginError && <div className="auth-message error">{loginError}</div>}
                        {showRegister ? (
                            <form onSubmit={handleRegister} className="auth-fields">
                                <label>Full name<input type="text" value={registerForm.fullName} onChange={e => setRegisterForm({ ...registerForm, fullName: e.target.value })} required /></label>
                                <label>Email address<input type="email" value={registerForm.email} onChange={e => setRegisterForm({ ...registerForm, email: e.target.value })} required /></label>
                                <label>Phone number<input type="tel" value={registerForm.phoneNumber} onChange={e => setRegisterForm({ ...registerForm, phoneNumber: e.target.value })} required /></label>
                                <label>Password<input type="password" minLength="8" value={registerForm.password} onChange={e => setRegisterForm({ ...registerForm, password: e.target.value })} required /></label>
                                <button className="auth-submit" type="submit" disabled={loading}>{loading ? "Creating account..." : "Create Citizen account"}</button>
                                <button className="auth-switch" type="button" onClick={() => { setShowRegister(false); setLoginError(""); }}>Already have an account? Sign in</button>
                            </form>
                        ) : (
                            <form onSubmit={handleLogin} className="auth-fields">
                                <label>Email address<input type="email" placeholder="name@example.com" value={email} onChange={e => setEmail(e.target.value)} required /></label>
                                <label>Password<input type="password" placeholder="Enter your password" value={password} onChange={e => setPassword(e.target.value)} required /></label>
                                <button className="auth-submit" type="submit" disabled={loading}>{loading ? "Signing in..." : "Sign in to AidConnect"}</button>
                                <button className="auth-switch" type="button" onClick={() => { setShowRegister(true); setLoginError(""); }}>New Citizen? Create an account</button>
                            </form>
                        )}
                        <div className="auth-security-note"><span>●</span> Staff access is provisioned by the System Administrator. Public registration creates a Citizen account only.</div>
                        <p className="auth-copyright">© 2026 AidConnect · Humanitarian Crisis Management</p>
                    </div>
                </div>
            </div>
        );
    }

    return (
        <div className="app">
            <aside className="sidebar">
                <div className="brand">
                    <div className="brand-icon">A</div>
                    <div>
                        <h2>AidConnect</h2>
                        <span>Disaster Management</span>
                    </div>
                </div>

                <div className="menu-label">MAIN MENU</div>

                <nav>
                    {menuItems.map((item) => (
                        <button
                            key={item}
                            className={`nav-item ${activeMenu === item ? "active" : ""}`}
                            onClick={() => setActiveMenu(item)}
                        >
                            <span className="nav-icon">
                                {NAV_ICON_BY_PAGE[item] || "•"}
                            </span>

                            {item}

                            {item === "Notifications" && unreadCount > 0 && (
                                <span style={styles.menuBadge}>
                                    {unreadCount}
                                </span>
                            )}
                        </button>
                    ))}
                </nav>

                <div className="sidebar-bottom">
                    <div className="help-box">
                        <div className="help-icon">?</div>
                        <strong>Need help?</strong>
                        <p>Contact the AidConnect support team.</p>
                    </div>

                    <div className="profile">
                        <div className="avatar">
                            {user.fullName?.substring(0, 2).toUpperCase()}
                        </div>
                        <div>
                            <strong>{user.fullName}</strong>
                            <span>{user.role}</span>
                        </div>
                    </div>
                </div>
            </aside>

            <main className="main-content">
                <header className="topbar">
                    <div className="breadcrumb">
                        AidConnect / {activeMenu}
                    </div>

                    <div className="topbar-right">
                        <span className="system-status">
                            <span className="status-dot"></span>
                            System Online
                        </span>

                        <button
                            className="notification-button"
                            onClick={() => setActiveMenu("Notifications")}
                            style={{ position: "relative" }}
                        >
                            ♧
                            {unreadCount > 0 && (
                                <span style={styles.topBadge}>
                                    {unreadCount}
                                </span>
                            )}
                        </button>

                        <div className="top-avatar">
                            {user.fullName?.substring(0, 2).toUpperCase()}
                        </div>

                        <button
                            onClick={handleLogout}
                            style={loginStyles.logout}
                        >
                            Logout
                        </button>
                    </div>
                </header>

                <section className="page-content">
                    <div className="welcome-row">
                        <div>
                            <p className="eyebrow">
                                HUMANITARIAN CRISIS MANAGEMENT
                            </p>
                            <h1>{activeMenu}</h1>
                            <p className="subtitle">
                                Welcome, {user.fullName}. Monitor emergencies and
                                coordinate humanitarian assistance.
                            </p>
                        </div>

                        <button
                            className="primary-button"
                            onClick={() => setActiveMenu(menuItems.includes("Aid Requests") ? "Aid Requests" : (menuItems.includes("My Aid Requests") ? "My Aid Requests" : menuItems[0]))}
                        >
                            + View Requests
                        </button>
                    </div>

                    {activeMenu === "Dashboard" && (
                        <>
                            <div className="alert-banner">
                                <div className="alert-symbol">!</div>
                                <div>
                                    <strong>Emergency Coordination Centre</strong>
                                    <p>
                                        Stay updated on active disasters and urgent
                                        assistance requests.
                                    </p>
                                </div>
                                <span className="alert-label">LIVE MONITORING</span>
                            </div>

                            <div className="section-heading">
                                <div>
                                    <h2>Overview</h2>
                                    <p>Current platform statistics</p>
                                </div>
                            </div>

                            <div className="stats-grid">
                                <StatCard
                                    icon="⚠"
                                    label="Active Disasters"
                                    value={disastersLoading ? "..." : disastersError ? "—" : String(activeDisasters).padStart(2, "0")}
                                    note={disastersError || "From database"}
                                    color="red"
                                />
                                <StatCard
                                    icon="▤"
                                    label="Aid Requests"
                                    value={requestsLoading ? "..." : requestsError ? "—" : String(requests.length).padStart(2, "0")}
                                    note={requestsError || "From database"}
                                    color="blue"
                                />
                                <StatCard
                                    icon="⌂"
                                    label="Available Shelters"
                                    value={sheltersLoading ? "..." : sheltersError ? "—" : String(shelters.length).padStart(2, "0")}
                                    note={sheltersError || "From database"}
                                    color="green"
                                />
                                <StatCard
                                    icon="♙"
                                    label="Active Volunteers"
                                    value={volunteersLoading ? "..." : volunteersError ? "—" : String(volunteers.length).padStart(2, "0")}
                                    note={volunteersError || "From database"}
                                    color="purple"
                                />
                            </div>

                            <div className="content-grid">
                                <section className="panel requests-panel">
                                    <div className="panel-heading">
                                        <div>
                                            <h2>Recent Aid Requests</h2>
                                            <p>Requests loaded from the database</p>
                                        </div>
                                        <button
                                            className="text-button"
                                            onClick={() => setActiveMenu("Aid Requests")}
                                        >
                                            View all →
                                        </button>
                                    </div>

                                    <input
                                        className="search-input"
                                        type="search"
                                        placeholder="Search requests..."
                                        value={search}
                                        onChange={(e) => setSearch(e.target.value)}
                                    />

                                    {requestsLoading && (
                                        <p className="empty-state">
                                            Loading aid requests...
                                        </p>
                                    )}

                                    {requestsError && (
                                        <p style={{ color: "#c0392b" }}>
                                            {requestsError}
                                        </p>
                                    )}

                                    {!requestsLoading && !requestsError && (
                                        <div className="table-wrap">
                                            <table>
                                                <thead>
                                                    <tr>
                                                        <th>REQUEST</th>
                                                        <th>LOCATION</th>
                                                        <th>PRIORITY</th>
                                                        <th>STATUS</th>
                                                    </tr>
                                                </thead>
                                                <tbody>
                                                    {filteredRequests.map((item) => (
                                                        <tr key={item.id}>
                                                            <td>
                                                                <strong>{item.requestTitle}</strong>
                                                                <span className="request-id">
                                                                    AC-{item.id}
                                                                </span>
                                                            </td>
                                                            <td>{item.location}</td>
                                                            <td>{item.priority || "—"}</td>
                                                            <td>{item.status || "—"}</td>
                                                        </tr>
                                                    ))}

                                                    {filteredRequests.length === 0 && (
                                                        <tr>
                                                            <td colSpan="4" className="empty-state">
                                                                No aid requests found.
                                                            </td>
                                                        </tr>
                                                    )}
                                                </tbody>
                                            </table>
                                        </div>
                                    )}
                                </section>

                                <section className="panel map-panel">
                                    <div className="panel-heading">
                                        <div>
                                            <h2>Disaster Locations</h2>
                                            <p>Geographical monitoring</p>
                                        </div>
                                        <span className="map-tag">OPENSTREETMAP</span>
                                    </div>

                                    {disastersLoading || sheltersLoading ? (
                                        <p className="empty-state">
                                            Loading map locations...
                                        </p>
                                    ) : (
                                        <DisasterMap
                                            disasters={disasters}
                                            shelters={shelters}
                                        />
                                    )}

                                    <div className="map-footer">
                                        <span>
                                            <i className="legend-dot red-dot"></i>
                                            Disaster areas
                                        </span>
                                        <span>
                                            <i className="legend-dot green-dot"></i>
                                            Shelters
                                        </span>
                                    </div>
                                </section>
                            </div>

                            {renderNotifications()}

                            <div className="bottom-grid">
                                <section className="panel quick-panel">
                                    <h2>Quick Actions</h2>
                                    <p>Access important platform features</p>

                                    <div className="quick-actions">
                                        <QuickAction
                                            icon="+"
                                            title="Aid Requests"
                                            onClick={() => setActiveMenu("Aid Requests")}
                                        />
                                        <QuickAction
                                            icon="⚠"
                                            title="Disasters"
                                            onClick={() => setActiveMenu("Disasters")}
                                        />
                                        <QuickAction
                                            icon="⌂"
                                            title="Shelters"
                                            onClick={() => setActiveMenu("Shelters")}
                                        />
                                        <QuickAction
                                            icon="♙"
                                            title="Volunteers"
                                            onClick={() => setActiveMenu("Volunteers")}
                                        />
                                    </div>
                                </section>

                                <section className="panel system-panel">
                                    <h2>Platform Status</h2>
                                    <p>System service overview</p>

                                    {[
                                        ["Backend API", "Connected"],
                                        ["Database", "Configured"],
                                        ["Mapping Service", "OpenStreetMap"],
                                        ["Geocoding Service", "Nominatim"],
                                        ["Routing Service", "OSRM"],
                                    ].map(([name, status]) => (
                                        <div className="service-row" key={name}>
                                            <span>{name}</span>
                                            <strong>{status}</strong>
                                        </div>
                                    ))}
                                </section>
                            </div>
                        </>
                    )}

                    {activeMenu === "Aid Requests" && renderAidRequests()}

                    {activeMenu === "Disasters" && renderDisasters()}

                    {activeMenu === "Notifications" && renderNotifications()}

                    {["Resources", "Shelters", "Volunteers", "AI Recommendations"].includes(activeMenu) && (
                        <AdditionalManagementPages
                            page={activeMenu}
                            token={token}
                            user={user}
                            requests={requests}
                        />
                    )}

                    {["Citizen Portal", "My Profile", "My Aid Requests", "Find Shelters", "Volunteer Registration",
                        "My Volunteer Tasks", "Volunteer Availability", "Volunteer Availability Management", "User Management", "Organizations", "Donors",
                        "Donations", "Donation Allocations", "Resource Allocations", "Volunteer Tasks",
                        "Partner Coordination"].includes(activeMenu) && (
                        <RoleModulePage page={activeMenu} token={token} user={user} userId={userId}
                            onRefresh={() => { if (user?.role !== "Citizen") refreshDisasters(); }} />
                    )}

                    <footer>
                        © 2026 AidConnect · Humanitarian Crisis Management Platform
                    </footer>
                </section>
            </main>
        </div>
    );
}

function StatCard({ icon, label, value, note, color }) {
    return (
        <div className="stat-card">
            <div className={`stat-icon ${color}`}>{icon}</div>
            <p>{label}</p>
            <h2>{value}</h2>
            {note && <span>{note}</span>}
        </div>
    );
}

function QuickAction({ icon, title, onClick }) {
    return (
        <button className="quick-action" onClick={onClick}>
            <span>{icon}</span>
            <strong>{title}</strong>
            <small>Open section →</small>
        </button>
    );
}

const styles = {
    unreadBadge: {
        marginLeft: 10,
        background: "#e74c3c",
        color: "white",
        borderRadius: 20,
        padding: "3px 9px",
        fontSize: 11,
    },
    menuBadge: {
        marginLeft: "auto",
        background: "#e74c3c",
        color: "white",
        borderRadius: 20,
        padding: "2px 7px",
        fontSize: 10,
    },
    topBadge: {
        position: "absolute",
        top: -5,
        right: -5,
        background: "#e74c3c",
        color: "white",
        borderRadius: 20,
        padding: "2px 5px",
        fontSize: 9,
    },
    readButton: {
        border: "none",
        background: "#159b82",
        color: "white",
        borderRadius: 6,
        padding: "7px 10px",
        cursor: "pointer",
        fontSize: 11,
        whiteSpace: "nowrap",
    },
    actionButtons: {
        display: "flex",
        gap: 9,
        alignItems: "center",
        flexWrap: "wrap",
    },
    deleteButton: {
        border: "none",
        background: "#fff0ed",
        color: "#c0392b",
        borderRadius: 5,
        padding: "6px 8px",
        cursor: "pointer",
        fontSize: 11,
    },
    modalOverlay: {
        position: "fixed",
        inset: 0,
        zIndex: 1000,
        background: "rgba(15, 23, 42, 0.55)",
        display: "flex",
        alignItems: "center",
        justifyContent: "center",
        padding: 15,
    },
    modal: {
        background: "white",
        width: "100%",
        maxWidth: 600,
        maxHeight: "90vh",
        overflowY: "auto",
        borderRadius: 12,
        padding: 22,
        boxShadow: "0 15px 40px rgba(0,0,0,0.2)",
    },
    label: {
        display: "block",
        fontSize: 12,
        fontWeight: 600,
        color: "#34435a",
        marginBottom: 6,
        marginTop: 12,
    },
    formInput: {
        width: "100%",
        boxSizing: "border-box",
        padding: 10,
        border: "1px solid #dce3ec",
        borderRadius: 6,
        fontSize: 13,
        background: "white",
        color: "#17233b",
    },
    formGrid: {
        display: "grid",
        gridTemplateColumns: "1fr 1fr",
        gap: 12,
    },
    successMessage: {
        background: "#e9f8f1",
        color: "#16845d",
        padding: 11,
        borderRadius: 7,
        marginBottom: 12,
        fontSize: 12,
    },
    errorMessage: {
        background: "#fff0ed",
        color: "#bd4438",
        padding: 11,
        borderRadius: 7,
        marginBottom: 12,
        fontSize: 12,
    },
    detailsPanel: {
        marginTop: 25,
        padding: 18,
        background: "#f8fafc",
        borderRadius: 10,
    },
};

const loginStyles = {
    page: {
        minHeight: "100vh",
        background: "#edf2f7",
        display: "flex",
        alignItems: "center",
        justifyContent: "center",
        padding: 20,
        fontFamily: '"Segoe UI", Arial, sans-serif',
    },
    card: {
        background: "#ffffff",
        width: "100%",
        maxWidth: 430,
        padding: 38,
        borderRadius: 15,
        boxShadow: "0 12px 40px rgba(20, 40, 70, 0.10)",
    },
    logo: {
        width: 52,
        height: 52,
        borderRadius: 13,
        background: "#159b82",
        color: "#ffffff",
        display: "grid",
        placeItems: "center",
        fontSize: 29,
        fontWeight: 800,
        margin: "0 auto 14px",
    },
    title: {
        textAlign: "center",
        color: "#14213d",
        fontSize: 25,
    },
    subtitle: {
        textAlign: "center",
        color: "#8995a8",
        fontSize: 11,
        marginTop: 6,
        marginBottom: 32,
    },
    heading: {
        color: "#17233b",
        fontSize: 21,
        marginBottom: 7,
    },
    description: {
        color: "#8995a8",
        fontSize: 12,
        lineHeight: 1.5,
        marginBottom: 23,
    },
    label: {
        display: "block",
        color: "#34435a",
        fontSize: 12,
        fontWeight: 600,
        marginBottom: 8,
    },
    input: {
        display: "block",
        width: "100%",
        boxSizing: "border-box",
        padding: 13,
        border: "1px solid #dce3ec",
        borderRadius: 7,
        marginBottom: 19,
        fontSize: 13,
        outlineColor: "#159b82",
    },
    button: {
        width: "100%",
        padding: 13,
        background: "#159b82",
        color: "#ffffff",
        border: "none",
        borderRadius: 7,
        fontSize: 13,
        fontWeight: 700,
        cursor: "pointer",
        marginTop: 5,
    },
    error: {
        background: "#fff0ed",
        color: "#bd4438",
        borderRadius: 6,
        padding: 10,
        fontSize: 11,
        marginBottom: 12,
    },
    footer: {
        color: "#a0aabb",
        fontSize: 10,
        textAlign: "center",
        marginTop: 28,
    },
    logout: {
        border: "1px solid #e1e7ef",
        borderRadius: 6,
        padding: "7px 11px",
        background: "#ffffff",
        color: "#52627a",
        fontSize: 11,
        cursor: "pointer",
    },
};

export default App;
