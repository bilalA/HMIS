IF DB_ID('EhrPlatform') IS NULL
BEGIN
    CREATE DATABASE EhrPlatform;
END;
GO

USE EhrPlatform;
GO

/* =============================================================
   Core hierarchical master data
   ============================================================= */
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'Core')
BEGIN
    EXEC('CREATE SCHEMA Core');
END;
GO

IF OBJECT_ID('Core.Organizations', 'U') IS NOT NULL DROP TABLE Core.Organizations;
CREATE TABLE Core.Organizations (
    OrganizationId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Core_Organizations_Id DEFAULT NEWSEQUENTIALID(),
    Code NVARCHAR(32) NOT NULL,
    Name NVARCHAR(256) NOT NULL,
    Timezone NVARCHAR(64) NOT NULL,
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Core_Organizations_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Core_Organizations_UpdatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Core_Organizations PRIMARY KEY (OrganizationId),
    CONSTRAINT UQ_Core_Organizations_Code UNIQUE (Code)
);
GO

IF OBJECT_ID('Core.Facilities', 'U') IS NOT NULL DROP TABLE Core.Facilities;
CREATE TABLE Core.Facilities (
    FacilityId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Core_Facilities_Id DEFAULT NEWSEQUENTIALID(),
    OrganizationId UNIQUEIDENTIFIER NOT NULL,
    Code NVARCHAR(64) NOT NULL,
    Name NVARCHAR(256) NOT NULL,
    Type NVARCHAR(64) NOT NULL,
    AddressLine1 NVARCHAR(256) NULL,
    City NVARCHAR(128) NULL,
    State NVARCHAR(128) NULL,
    Country NVARCHAR(128) NULL,
    Timezone NVARCHAR(64) NOT NULL,
    IsActive BIT NOT NULL CONSTRAINT DF_Core_Facilities_IsActive DEFAULT 1,
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Core_Facilities_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Core_Facilities_UpdatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Core_Facilities PRIMARY KEY (FacilityId),
    CONSTRAINT FK_Core_Facilities_Organizations FOREIGN KEY (OrganizationId) REFERENCES Core.Organizations(OrganizationId),
    CONSTRAINT UQ_Core_Facilities_Code UNIQUE (OrganizationId, Code)
);
GO

IF OBJECT_ID('Core.Departments', 'U') IS NOT NULL DROP TABLE Core.Departments;
CREATE TABLE Core.Departments (
    DepartmentId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Core_Departments_Id DEFAULT NEWSEQUENTIALID(),
    FacilityId UNIQUEIDENTIFIER NOT NULL,
    Name NVARCHAR(256) NOT NULL,
    Code NVARCHAR(64) NOT NULL,
    Specialty NVARCHAR(128) NULL,
    IsClinical BIT NOT NULL CONSTRAINT DF_Core_Departments_IsClinical DEFAULT 1,
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Core_Departments_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Core_Departments_UpdatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Core_Departments PRIMARY KEY (DepartmentId),
    CONSTRAINT FK_Core_Departments_Facilities FOREIGN KEY (FacilityId) REFERENCES Core.Facilities(FacilityId)
);
GO

IF OBJECT_ID('Core.Units', 'U') IS NOT NULL DROP TABLE Core.Units;
CREATE TABLE Core.Units (
    UnitId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Core_Units_Id DEFAULT NEWSEQUENTIALID(),
    DepartmentId UNIQUEIDENTIFIER NOT NULL,
    Name NVARCHAR(256) NOT NULL,
    Code NVARCHAR(64) NOT NULL,
    BedCount INT NOT NULL CONSTRAINT DF_Core_Units_BedCount DEFAULT 0,
    CONSTRAINT PK_Core_Units PRIMARY KEY (UnitId),
    CONSTRAINT FK_Core_Units_Departments FOREIGN KEY (DepartmentId) REFERENCES Core.Departments(DepartmentId),
    CONSTRAINT UQ_Core_Units_Code UNIQUE (DepartmentId, Code)
);
GO

IF OBJECT_ID('Core.Roles', 'U') IS NOT NULL DROP TABLE Core.Roles;
CREATE TABLE Core.Roles (
    RoleId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Core_Roles_Id DEFAULT NEWSEQUENTIALID(),
    OrganizationId UNIQUEIDENTIFIER NOT NULL,
    Name NVARCHAR(128) NOT NULL,
    NormalizedName NVARCHAR(128) NOT NULL,
    ScopeLevel NVARCHAR(32) NOT NULL, -- Organization|Facility|Department|Unit
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Core_Roles_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Core_Roles PRIMARY KEY (RoleId),
    CONSTRAINT FK_Core_Roles_Organizations FOREIGN KEY (OrganizationId) REFERENCES Core.Organizations(OrganizationId),
    CONSTRAINT UQ_Core_Roles_Name UNIQUE (OrganizationId, NormalizedName)
);
GO

IF OBJECT_ID('Core.Users', 'U') IS NOT NULL DROP TABLE Core.Users;
CREATE TABLE Core.Users (
    UserId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Core_Users_Id DEFAULT NEWSEQUENTIALID(),
    OrganizationId UNIQUEIDENTIFIER NOT NULL,
    DisplayName NVARCHAR(256) NOT NULL,
    Email NVARCHAR(320) NOT NULL,
    NormalizedEmail NVARCHAR(320) NOT NULL,
    PasswordHash NVARCHAR(512) NOT NULL,
    IsActive BIT NOT NULL CONSTRAINT DF_Core_Users_IsActive DEFAULT 1,
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Core_Users_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Core_Users_UpdatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Core_Users PRIMARY KEY (UserId),
    CONSTRAINT FK_Core_Users_Organizations FOREIGN KEY (OrganizationId) REFERENCES Core.Organizations(OrganizationId),
    CONSTRAINT UQ_Core_Users_Email UNIQUE (OrganizationId, NormalizedEmail)
);
GO

IF OBJECT_ID('Core.UserAssignments', 'U') IS NOT NULL DROP TABLE Core.UserAssignments;
CREATE TABLE Core.UserAssignments (
    AssignmentId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Core_UserAssignments_Id DEFAULT NEWSEQUENTIALID(),
    UserId UNIQUEIDENTIFIER NOT NULL,
    RoleId UNIQUEIDENTIFIER NOT NULL,
    ScopeLevel NVARCHAR(32) NOT NULL,
    ScopeId UNIQUEIDENTIFIER NOT NULL,
    IsPrimary BIT NOT NULL CONSTRAINT DF_Core_UserAssignments_IsPrimary DEFAULT 0,
    CONSTRAINT PK_Core_UserAssignments PRIMARY KEY (AssignmentId),
    CONSTRAINT FK_Core_UserAssignments_Users FOREIGN KEY (UserId) REFERENCES Core.Users(UserId),
    CONSTRAINT FK_Core_UserAssignments_Roles FOREIGN KEY (RoleId) REFERENCES Core.Roles(RoleId)
);
GO

IF OBJECT_ID('Core.Patients', 'U') IS NOT NULL DROP TABLE Core.Patients;
CREATE TABLE Core.Patients (
    PatientId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Core_Patients_Id DEFAULT NEWSEQUENTIALID(),
    OrganizationId UNIQUEIDENTIFIER NOT NULL,
    FacilityId UNIQUEIDENTIFIER NOT NULL,
    MedicalRecordNumber NVARCHAR(64) NOT NULL,
    FirstName NVARCHAR(128) NOT NULL,
    LastName NVARCHAR(128) NOT NULL,
    DateOfBirth DATE NOT NULL,
    SexAtBirth NVARCHAR(16) NULL,
    Phone NVARCHAR(32) NULL,
    Email NVARCHAR(320) NULL,
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Core_Patients_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Core_Patients PRIMARY KEY (PatientId),
    CONSTRAINT FK_Core_Patients_Organizations FOREIGN KEY (OrganizationId) REFERENCES Core.Organizations(OrganizationId),
    CONSTRAINT FK_Core_Patients_Facilities FOREIGN KEY (FacilityId) REFERENCES Core.Facilities(FacilityId),
    CONSTRAINT UQ_Core_Patients_Mrn UNIQUE (OrganizationId, MedicalRecordNumber)
);
GO

/* =============================================================
   Scheduling module
   ============================================================= */
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'Scheduling')
BEGIN
    EXEC('CREATE SCHEMA Scheduling');
END;
GO

IF OBJECT_ID('Scheduling.ProviderSchedules', 'U') IS NOT NULL DROP TABLE Scheduling.ProviderSchedules;
CREATE TABLE Scheduling.ProviderSchedules (
    ProviderScheduleId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Scheduling_ProviderSchedules_Id DEFAULT NEWSEQUENTIALID(),
    ProviderId UNIQUEIDENTIFIER NOT NULL,
    DepartmentId UNIQUEIDENTIFIER NOT NULL,
    DayOfWeek TINYINT NOT NULL,
    StartTime TIME(0) NOT NULL,
    EndTime TIME(0) NOT NULL,
    SlotDurationMinutes INT NOT NULL CONSTRAINT DF_Scheduling_ProviderSchedules_Slot DEFAULT 20,
    EffectiveFrom DATE NOT NULL,
    EffectiveTo DATE NULL,
    CONSTRAINT PK_Scheduling_ProviderSchedules PRIMARY KEY (ProviderScheduleId),
    CONSTRAINT FK_Scheduling_ProviderSchedules_Departments FOREIGN KEY (DepartmentId) REFERENCES Core.Departments(DepartmentId)
);
GO

IF OBJECT_ID('Scheduling.Rooms', 'U') IS NOT NULL DROP TABLE Scheduling.Rooms;
CREATE TABLE Scheduling.Rooms (
    RoomId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Scheduling_Rooms_Id DEFAULT NEWSEQUENTIALID(),
    FacilityId UNIQUEIDENTIFIER NOT NULL,
    Name NVARCHAR(128) NOT NULL,
    DepartmentId UNIQUEIDENTIFIER NULL,
    Capacity INT NOT NULL CONSTRAINT DF_Scheduling_Rooms_Capacity DEFAULT 1,
    CONSTRAINT PK_Scheduling_Rooms PRIMARY KEY (RoomId),
    CONSTRAINT FK_Scheduling_Rooms_Facilities FOREIGN KEY (FacilityId) REFERENCES Core.Facilities(FacilityId)
);
GO

IF OBJECT_ID('Scheduling.AppointmentStatuses', 'U') IS NOT NULL DROP TABLE Scheduling.AppointmentStatuses;
CREATE TABLE Scheduling.AppointmentStatuses (
    StatusCode NVARCHAR(32) NOT NULL,
    Name NVARCHAR(128) NOT NULL,
    IsTerminal BIT NOT NULL CONSTRAINT DF_Scheduling_AppointmentStatuses_IsTerminal DEFAULT 0,
    CONSTRAINT PK_Scheduling_AppointmentStatuses PRIMARY KEY (StatusCode)
);
GO

IF OBJECT_ID('Scheduling.Appointments', 'U') IS NOT NULL DROP TABLE Scheduling.Appointments;
CREATE TABLE Scheduling.Appointments (
    AppointmentId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Scheduling_Appointments_Id DEFAULT NEWSEQUENTIALID(),
    OrganizationId UNIQUEIDENTIFIER NOT NULL,
    FacilityId UNIQUEIDENTIFIER NOT NULL,
    DepartmentId UNIQUEIDENTIFIER NOT NULL,
    PatientId UNIQUEIDENTIFIER NOT NULL,
    ProviderId UNIQUEIDENTIFIER NOT NULL,
    RoomId UNIQUEIDENTIFIER NULL,
    StartTime DATETIME2(0) NOT NULL,
    EndTime DATETIME2(0) NOT NULL,
    StatusCode NVARCHAR(32) NOT NULL CONSTRAINT DF_Scheduling_Appointments_Status DEFAULT 'SCHEDULED',
    Reason NVARCHAR(256) NULL,
    Notes NVARCHAR(MAX) NULL,
    CreatedBy UNIQUEIDENTIFIER NOT NULL,
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Scheduling_Appointments_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Scheduling_Appointments_UpdatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Scheduling_Appointments PRIMARY KEY (AppointmentId),
    CONSTRAINT FK_Scheduling_Appointments_Organizations FOREIGN KEY (OrganizationId) REFERENCES Core.Organizations(OrganizationId),
    CONSTRAINT FK_Scheduling_Appointments_Facilities FOREIGN KEY (FacilityId) REFERENCES Core.Facilities(FacilityId),
    CONSTRAINT FK_Scheduling_Appointments_Departments FOREIGN KEY (DepartmentId) REFERENCES Core.Departments(DepartmentId),
    CONSTRAINT FK_Scheduling_Appointments_Patients FOREIGN KEY (PatientId) REFERENCES Core.Patients(PatientId),
    CONSTRAINT FK_Scheduling_Appointments_Rooms FOREIGN KEY (RoomId) REFERENCES Scheduling.Rooms(RoomId),
    CONSTRAINT FK_Scheduling_Appointments_Status FOREIGN KEY (StatusCode) REFERENCES Scheduling.AppointmentStatuses(StatusCode)
);
GO

IF OBJECT_ID('Scheduling.AppointmentParticipants', 'U') IS NOT NULL DROP TABLE Scheduling.AppointmentParticipants;
CREATE TABLE Scheduling.AppointmentParticipants (
    AppointmentParticipantId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Scheduling_AppointmentParticipants_Id DEFAULT NEWSEQUENTIALID(),
    AppointmentId UNIQUEIDENTIFIER NOT NULL,
    UserId UNIQUEIDENTIFIER NULL,
    Role NVARCHAR(64) NOT NULL,
    ParticipationStatus NVARCHAR(32) NOT NULL,
    CONSTRAINT PK_Scheduling_AppointmentParticipants PRIMARY KEY (AppointmentParticipantId),
    CONSTRAINT FK_Scheduling_AppointmentParticipants_Appointments FOREIGN KEY (AppointmentId) REFERENCES Scheduling.Appointments(AppointmentId)
);
GO

/* =============================================================
   Clinical module (encounter + orders backbone)
   ============================================================= */
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'Clinical')
BEGIN
    EXEC('CREATE SCHEMA Clinical');
END;
GO

IF OBJECT_ID('Clinical.Encounters', 'U') IS NOT NULL DROP TABLE Clinical.Encounters;
CREATE TABLE Clinical.Encounters (
    EncounterId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Clinical_Encounters_Id DEFAULT NEWSEQUENTIALID(),
    AppointmentId UNIQUEIDENTIFIER NULL,
    PatientId UNIQUEIDENTIFIER NOT NULL,
    FacilityId UNIQUEIDENTIFIER NOT NULL,
    DepartmentId UNIQUEIDENTIFIER NOT NULL,
    EncounterType NVARCHAR(64) NOT NULL,
    Status NVARCHAR(32) NOT NULL,
    AdmittedAt DATETIME2(0) NOT NULL,
    DischargedAt DATETIME2(0) NULL,
    AttendingProviderId UNIQUEIDENTIFIER NOT NULL,
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Clinical_Encounters_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Clinical_Encounters PRIMARY KEY (EncounterId),
    CONSTRAINT FK_Clinical_Encounters_Appointments FOREIGN KEY (AppointmentId) REFERENCES Scheduling.Appointments(AppointmentId),
    CONSTRAINT FK_Clinical_Encounters_Patients FOREIGN KEY (PatientId) REFERENCES Core.Patients(PatientId)
);
GO

IF OBJECT_ID('Clinical.EncounterNotes', 'U') IS NOT NULL DROP TABLE Clinical.EncounterNotes;
CREATE TABLE Clinical.EncounterNotes (
    EncounterNoteId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Clinical_EncounterNotes_Id DEFAULT NEWSEQUENTIALID(),
    EncounterId UNIQUEIDENTIFIER NOT NULL,
    AuthorId UNIQUEIDENTIFIER NOT NULL,
    NoteType NVARCHAR(64) NOT NULL,
    Body NVARCHAR(MAX) NOT NULL,
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Clinical_EncounterNotes_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Clinical_EncounterNotes PRIMARY KEY (EncounterNoteId),
    CONSTRAINT FK_Clinical_EncounterNotes_Encounters FOREIGN KEY (EncounterId) REFERENCES Clinical.Encounters(EncounterId)
);
GO

IF OBJECT_ID('Clinical.Orders', 'U') IS NOT NULL DROP TABLE Clinical.Orders;
CREATE TABLE Clinical.Orders (
    OrderId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Clinical_Orders_Id DEFAULT NEWSEQUENTIALID(),
    EncounterId UNIQUEIDENTIFIER NOT NULL,
    OrderedBy UNIQUEIDENTIFIER NOT NULL,
    OrderType NVARCHAR(64) NOT NULL,
    Status NVARCHAR(32) NOT NULL,
    OrderedAt DATETIME2(0) NOT NULL,
    Details NVARCHAR(MAX) NULL,
    CONSTRAINT PK_Clinical_Orders PRIMARY KEY (OrderId),
    CONSTRAINT FK_Clinical_Orders_Encounters FOREIGN KEY (EncounterId) REFERENCES Clinical.Encounters(EncounterId)
);
GO

IF OBJECT_ID('Clinical.OrderResults', 'U') IS NOT NULL DROP TABLE Clinical.OrderResults;
CREATE TABLE Clinical.OrderResults (
    OrderResultId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Clinical_OrderResults_Id DEFAULT NEWSEQUENTIALID(),
    OrderId UNIQUEIDENTIFIER NOT NULL,
    ResultStatus NVARCHAR(32) NOT NULL,
    ObservedAt DATETIME2(0) NOT NULL,
    Payload NVARCHAR(MAX) NOT NULL,
    CONSTRAINT PK_Clinical_OrderResults PRIMARY KEY (OrderResultId),
    CONSTRAINT FK_Clinical_OrderResults_Orders FOREIGN KEY (OrderId) REFERENCES Clinical.Orders(OrderId)
);
GO

IF OBJECT_ID('Clinical.Vitals', 'U') IS NOT NULL DROP TABLE Clinical.Vitals;
CREATE TABLE Clinical.Vitals (
    VitalId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Clinical_Vitals_Id DEFAULT NEWSEQUENTIALID(),
    EncounterId UNIQUEIDENTIFIER NOT NULL,
    CollectedAt DATETIME2(0) NOT NULL,
    CollectedBy UNIQUEIDENTIFIER NOT NULL,
    VitalType NVARCHAR(64) NOT NULL,
    Value NVARCHAR(32) NOT NULL,
    Units NVARCHAR(16) NULL,
    CONSTRAINT PK_Clinical_Vitals PRIMARY KEY (VitalId),
    CONSTRAINT FK_Clinical_Vitals_Encounters FOREIGN KEY (EncounterId) REFERENCES Clinical.Encounters(EncounterId)
);
GO

/* =============================================================
   Reference data seed helpers
   ============================================================= */
MERGE Scheduling.AppointmentStatuses AS target
USING (VALUES
    ('SCHEDULED', 'Scheduled', 0),
    ('ARRIVED', 'Arrived', 0),
    ('IN_PROGRESS', 'In Progress', 0),
    ('COMPLETED', 'Completed', 1),
    ('CANCELLED', 'Cancelled', 1),
    ('NO_SHOW', 'No-show', 1)
) AS source (StatusCode, Name, IsTerminal)
ON target.StatusCode = source.StatusCode
WHEN MATCHED THEN UPDATE SET Name = source.Name, IsTerminal = source.IsTerminal
WHEN NOT MATCHED THEN
    INSERT (StatusCode, Name, IsTerminal)
    VALUES (source.StatusCode, source.Name, source.IsTerminal);
GO

CREATE OR ALTER VIEW Core.vwHierarchyAssignments AS
SELECT ua.AssignmentId,
       ua.UserId,
       u.DisplayName,
       u.Email,
       ua.RoleId,
       r.Name AS RoleName,
       ua.ScopeLevel,
       ua.ScopeId
FROM Core.UserAssignments ua
JOIN Core.Users u ON u.UserId = ua.UserId
JOIN Core.Roles r ON r.RoleId = ua.RoleId;
GO

/* Recommended indexes for high-volume tables */
CREATE INDEX IX_Core_Users_NormalizedEmail ON Core.Users (OrganizationId, NormalizedEmail);
CREATE INDEX IX_Scheduling_Appointments_Time ON Scheduling.Appointments (FacilityId, DepartmentId, StartTime, StatusCode);
CREATE INDEX IX_Clinical_Encounters_Patient ON Clinical.Encounters (PatientId, AdmittedAt);
GO
