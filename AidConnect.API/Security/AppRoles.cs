namespace AidConnect.API.Security;

/// <summary>
/// Canonical role names used by the coursework's nine principal actors.
/// "Admin" is retained as a legacy alias for existing installations.
/// </summary>
public static class AppRoles
{
    public const string Citizen = "Citizen";
    public const string EmergencyCoordinator = "Emergency Coordinator";
    public const string IncidentCaseManager = "Incident Case Manager";
    public const string ResourceLogisticsManager = "Resource and Logistics Manager";
    public const string ShelterAdministrator = "Shelter Administrator";
    public const string VolunteerCoordinator = "Volunteer Coordinator";
    public const string DonorFundingOfficer = "Donor / Funding Officer";
    public const string PartnerOrganisationOfficer = "Partner Organisation Officer";
    public const string SystemAdministrator = "System Administrator";

    public const string SystemAdministrators = "Admin,System Administrator";
    public const string CrisisManagers = "Admin,System Administrator,Emergency Coordinator,Incident Case Manager";
    public const string AidRequestManagers = "Admin,System Administrator,Emergency Coordinator,Incident Case Manager";
    public const string AidRequestReaders = "Admin,System Administrator,Emergency Coordinator,Incident Case Manager,Resource and Logistics Manager";
    public const string ResourceManagers = "Admin,System Administrator,Emergency Coordinator,Resource and Logistics Manager";
    public const string ShelterManagers = "Admin,System Administrator,Emergency Coordinator,Shelter Administrator";
    public const string VolunteerManagers = "Admin,System Administrator,Emergency Coordinator,Volunteer Coordinator";
    public const string DonorManagers = "Admin,System Administrator,Emergency Coordinator,Donor / Funding Officer";
    public const string PartnerManagers = "Admin,System Administrator,Emergency Coordinator,Partner Organisation Officer";
    public const string VolunteerTaskActors = "Admin,System Administrator,Emergency Coordinator,Volunteer Coordinator,Citizen";

    public static readonly string[] All =
    [
        Citizen,
        EmergencyCoordinator,
        IncidentCaseManager,
        ResourceLogisticsManager,
        ShelterAdministrator,
        VolunteerCoordinator,
        DonorFundingOfficer,
        PartnerOrganisationOfficer,
        SystemAdministrator
    ];

    public static readonly string[] Staff =
    [
        EmergencyCoordinator,
        IncidentCaseManager,
        ResourceLogisticsManager,
        ShelterAdministrator,
        VolunteerCoordinator,
        DonorFundingOfficer,
        PartnerOrganisationOfficer,
        SystemAdministrator
    ];

    public static bool IsSystemAdministrator(string? role) =>
        string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(role, SystemAdministrator, StringComparison.OrdinalIgnoreCase);
}
