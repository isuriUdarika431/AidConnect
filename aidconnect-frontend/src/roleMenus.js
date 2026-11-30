export const ROLE_MENUS = {
    Admin: ["Dashboard", "User Management", "Organizations", "Aid Requests", "Disasters", "Resources", "Resource Allocations", "Shelters", "Volunteers", "Volunteer Tasks", "Donors", "Donations", "Donation Allocations", "AI Recommendations", "Partner Coordination", "Notifications"],
    "System Administrator": ["Dashboard", "User Management", "Organizations", "Aid Requests", "Disasters", "Resources", "Resource Allocations", "Shelters", "Volunteers", "Volunteer Tasks", "Donors", "Donations", "Donation Allocations", "AI Recommendations", "Partner Coordination", "Notifications"],
    "Emergency Coordinator": ["Dashboard", "Aid Requests", "Disasters", "AI Recommendations", "Resources", "Resource Allocations", "Shelters", "Volunteers", "Volunteer Tasks", "Donors", "Donations", "Donation Allocations", "Partner Coordination", "Notifications"],
    "Incident Case Manager": ["Dashboard", "Aid Requests", "Disasters", "AI Recommendations", "Notifications"],
    "Resource and Logistics Manager": ["Dashboard", "Resources", "Resource Allocations", "Aid Requests", "Disasters", "Notifications"],
    "Shelter Administrator": ["Dashboard", "Shelters", "Notifications"],
    "Volunteer Coordinator": ["Dashboard", "Volunteers", "Volunteer Tasks", "Volunteer Availability Management", "Notifications"],
    "Donor / Funding Officer": ["Dashboard", "Donors", "Donations", "Donation Allocations", "Notifications"],
    "Partner Organisation Officer": ["Dashboard", "Partner Coordination", "Disasters", "Resources", "Notifications"],
    Citizen: ["Citizen Portal", "My Profile", "My Aid Requests", "Find Shelters", "Volunteer Registration", "My Volunteer Tasks", "Volunteer Availability", "Notifications"],
};

export function getRoleMenu(role) {
    return ROLE_MENUS[role] || ROLE_MENUS.Citizen;
}

export const STAFF_ROLES = [
    "Emergency Coordinator",
    "Incident Case Manager",
    "Resource and Logistics Manager",
    "Shelter Administrator",
    "Volunteer Coordinator",
    "Donor / Funding Officer",
    "Partner Organisation Officer",
    "System Administrator",
];
