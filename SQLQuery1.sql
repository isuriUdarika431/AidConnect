INSERT INTO Shelters
(
    ShelterName,
    Address,
    Location,
    Latitude,
    Longitude,
    TotalCapacity,
    AvailableCapacity,
    ContactNumber,
    Status,
    CreatedAt
)
VALUES
(
    'Negombo Community Shelter',
    'Main Street, Negombo',
    'Negombo',
    7.2083,
    79.8358,
    100,
    75,
    '0312222222',
    'Open',
    GETUTCDATE()
),
(
    'Colombo Relief Shelter',
    'Colombo 07',
    'Colombo',
    6.9061,
    79.8612,
    150,
    100,
    '0112222222',
    'Open',
    GETUTCDATE()
),
(
    'Gampaha Emergency Shelter',
    'Main Road, Gampaha',
    'Gampaha',
    7.0917,
    80.0000,
    80,
    50,
    '0332222222',
    'Open',
    GETUTCDATE()
);