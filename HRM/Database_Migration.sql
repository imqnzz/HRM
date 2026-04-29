USE master;
GO

IF DB_ID('HRM') IS NOT NULL
BEGIN
    ALTER DATABASE HRM SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE HRM;
END
GO

CREATE DATABASE HRM;
GO

USE HRM;
GO

DROP TABLE IF EXISTS dbo.EmployerRecommendations;
DROP TABLE IF EXISTS dbo.TimeManagement;
DROP TABLE IF EXISTS dbo.Salary;
DROP TABLE IF EXISTS dbo.Absence;
DROP TABLE IF EXISTS dbo.AbsenceType;
DROP TABLE IF EXISTS dbo.Note;
DROP TABLE IF EXISTS dbo.Employee;
GO

----------------------------------------------


CREATE TABLE dbo.Employee
(
	EmployeeId		INT IDENTITY(1,1)	NOT NULL,
	FirstName		NVARCHAR(50)		NOT NULL,
	LastName		NVARCHAR(50)		NOT NULL,
	MiddleName		NVARCHAR(50)		NULL,
	Email			NVARCHAR(100)		NULL,
	PhoneNumber		NVARCHAR(20)		NULL,
	Picture			NVARCHAR(255)		NULL,
	DateOfBirth		DATE				NULL,
	Gender			BIT					NULL,
	HireDate		DATE				NOT NULL,
	DepartmentID	INT					NULL,
	JobTitle		NVARCHAR(100)		NULL,
	IsActive		BIT					NOT NULL,
	CreatedDate		DATETIME			NOT NULL,
	ModifiedDate	DATETIME			NULL,
	CONSTRAINT PK_Employee PRIMARY KEY CLUSTERED 
	(
		EmployeeId ASC
	)
)
GO

ALTER TABLE dbo.Employee ADD  DEFAULT ((1)) FOR IsActive
GO

ALTER TABLE dbo.Employee ADD  DEFAULT (getdate()) FOR CreatedDate
GO




INSERT INTO dbo.Employee 
(FirstName, LastName, MiddleName, Email, PhoneNumber, DateOfBirth, Gender, HireDate, DepartmentID, JobTitle, IsActive)
VALUES
('James', 'Anderson', 'Michael', 'james.anderson@hrm.com', '+1 555 101 2001', '1985-03-15', 1, '2020-01-10', 1, 'Software Engineer', 1),
('Emily', 'Johnson', 'Rose', 'emily.johnson@hrm.com', '+1 555 102 2002', '1990-07-22', 0, '2019-05-15', 2, 'HR Manager', 1),
('Michael', 'Williams', NULL, 'michael.williams@hrm.com', '+1 555 103 2003', '1988-11-30', 1, '2021-03-20', 1, 'Senior Developer', 1),
('Sarah', 'Brown', 'Elizabeth', 'sarah.brown@hrm.com', '+1 555 104 2004', '1992-01-05', 0, '2022-06-01', 3, 'Marketing Specialist', 1),
('David', 'Jones', 'Robert', 'david.jones@hrm.com', '+1 555 105 2005', '1987-09-12', 1, '2018-02-28', 4, 'Sales Director', 1),
('Jessica', 'Garcia', NULL, 'jessica.garcia@hrm.com', '+1 555 106 2006', '1995-04-18', 0, '2023-01-15', 2, 'Recruiter', 1),
('Christopher', 'Miller', 'James', 'christopher.miller@hrm.com', '+1 555 107 2007', '1989-12-25', 1, '2020-09-10', 1, 'Full Stack Developer', 1),
('Ashley', 'Davis', 'Marie', 'ashley.davis@hrm.com', '+1 555 108 2008', '1991-06-08', 0, '2021-11-05', 3, 'Content Manager', 1),
('Matthew', 'Rodriguez', NULL, 'matthew.rodriguez@hrm.com', '+1 555 109 2009', '1986-02-14', 1, '2019-07-20', 5, 'Financial Analyst', 1),
('Amanda', 'Martinez', 'Lynn', 'amanda.martinez@hrm.com', '+1 555 110 2010', '1993-10-03', 0, '2022-04-12', 2, 'Training Coordinator', 1),
('Daniel', 'Hernandez', 'Alexander', 'daniel.hernandez@hrm.com', '+1 555 111 2011', '1984-08-19', 1, '2017-12-01', 1, 'Tech Lead', 1),
('Jennifer', 'Lopez', NULL, 'jennifer.lopez@hrm.com', '+1 555 112 2012', '1994-05-27', 0, '2023-08-22', 4, 'Account Manager', 1),
('Joshua', 'Wilson', 'Thomas', 'joshua.wilson@hrm.com', '+1 555 113 2013', '1990-03-11', 1, '2020-10-15', 5, 'Accountant', 1),
('Michelle', 'Moore', 'Ann', 'michelle.moore@hrm.com', '+1 555 114 2014', '1988-07-07', 0, '2019-01-30', 3, 'Social Media Manager', 1),
('Andrew', 'Taylor', NULL, 'andrew.taylor@hrm.com', '+1 555 115 2015', '1992-11-16', 1, '2021-05-18', 1, 'DevOps Engineer', 1),
('Lauren', 'Thomas', 'Nicole', 'lauren.thomas@hrm.com', '+1 555 116 2016', '1987-01-23', 0, '2018-08-09', 2, 'HR Specialist', 1),
('Brandon', 'Jackson', 'Lee', 'brandon.jackson@hrm.com', '+1 555 117 2017', '1985-09-29', 1, '2017-04-14', 4, 'Business Development Manager', 1),
('Stephanie', 'White', NULL, 'stephanie.white@hrm.com', '+1 555 118 2018', '1996-12-01', 0, '2024-02-20', 3, 'Junior Copywriter', 1),
('Ryan', 'Harris', 'Patrick', 'ryan.harris@hrm.com', '+1 555 119 2019', '1989-04-06', 1, '2020-06-25', 1, 'QA Engineer', 1),
('Nicole', 'Martin', 'Grace', 'nicole.martin@hrm.com', '+1 555 120 2020', '1991-08-14', 0, '2021-09-12', 5, 'Budget Analyst', 1),
('Kevin', 'Thompson', NULL, 'kevin.thompson@hrm.com', '+1 555 121 2021', '1986-02-28', 1, '2019-03-07', 1, 'Solutions Architect', 1),
('Rachel', 'Garcia', 'Christine', 'rachel.garcia@hrm.com', '+1 555 122 2022', '1993-06-20', 0, '2022-11-28', 2, 'Payroll Specialist', 1),
('Justin', 'Martinez', 'David', 'justin.martinez@hrm.com', '+1 555 123 2023', '1990-10-09', 1, '2020-12-03', 4, 'Regional Sales Manager', 1),
('Megan', 'Robinson', NULL, 'megan.robinson@hrm.com', '+1 555 124 2024', '1995-03-17', 0, '2023-07-15', 3, 'SEO Specialist', 1),
('Eric', 'Clark', 'William', 'eric.clark@hrm.com', '+1 555 125 2025', '1987-12-12', 1, '2018-10-22', 5, 'Tax Consultant', 1),
('Samantha', 'Lewis', 'Joy', 'samantha.lewis@hrm.com', '+1 555 126 2026', '1992-05-04', 0, '2021-02-17', 1, 'Frontend Developer', 1),
('Brian', 'Lee', NULL, 'brian.lee@hrm.com', '+1 555 127 2027', '1988-09-21', 1, '2019-11-08', 4, 'Key Account Manager', 1),
('Angela', 'Walker', 'Dawn', 'angela.walker@hrm.com', '+1 555 128 2028', '1994-01-30', 0, '2022-08-05', 2, 'Benefits Administrator', 1),
('Tyler', 'Hall', 'James', 'tyler.hall@hrm.com', '+1 555 129 2029', '1986-07-18', 1, '2018-05-11', 1, 'Backend Developer', 1),
('Kimberly', 'Allen', NULL, 'kimberly.allen@hrm.com', '+1 555 130 2030', '1991-11-26', 0, '2020-03-29', 3, 'Brand Manager', 1);
GO


---------------------------------------------

CREATE TABLE dbo.Note
(
	NoteId			INT IDENTITY(1,1)	NOT NULL,
	EmployeeId		INT					NOT NULL,
	[Subject]		NVARCHAR(300)		NOT NULL,
	[Text]			NVARCHAR(4000)		NULL,
	CreatedDate		DATETIME			NOT NULL,
	ModifiedDate	DATETIME			NULL,
	CONSTRAINT PK_Note PRIMARY KEY CLUSTERED 
	(
		NoteId ASC
	)
)
GO

ALTER TABLE dbo.Note ADD  DEFAULT (getdate()) FOR CreatedDate
GO


--------------------------------------

-- Use CASCADE so that deleting an employee automatically removes their notes,
-- consistent with the Absence, TimeManagement, Salary, and EmployerRecommendations tables.
-- The application-layer delete in Employee.cs also deletes notes explicitly, so both paths work.
ALTER TABLE dbo.Note
ADD CONSTRAINT FK_Note_Employee
FOREIGN KEY (EmployeeId)
REFERENCES dbo.Employee(EmployeeId)
ON DELETE CASCADE
ON UPDATE NO ACTION;

--------------------------------------

INSERT INTO dbo.Note 
(EmployeeId, [Subject], [Text])
VALUES
(1, 'Performance Review - Q4 2025', 'Excellent performance this quarter. Exceeded sales targets by 15%. Recommended for promotion consideration.'),
(1, 'Training Completion', 'Successfully completed Advanced Excel and Data Analysis training on January 15, 2026.'),
(1, 'Sick Leave', 'Employee called in sick on January 20-22, 2026. Medical certificate provided.'),
(1, 'Equipment Request', 'Requested new laptop due to performance issues with current device. Approved by IT department.'),
(1, 'Disciplinary Action', 'Verbal warning issued for repeated tardiness. Discussed punctuality expectations and improvement plan.'),
(3, 'Recognition', 'Received Employee of the Month award for December 2025. Outstanding customer service feedback.'),
(4, 'Salary Adjustment', 'Annual salary review completed. 5% increase approved effective February 1, 2026.'),
(4, 'Project Assignment', 'Assigned to lead the new CRM implementation project starting February 2026.'),
(5, 'Onboarding Progress', 'Completed first week orientation. All required documentation submitted. Assigned mentor: Jane Smith.'),
(5, 'Emergency Contact Update', 'Updated emergency contact information per employee request on January 10, 2026.'),
(6, 'Conference Attendance', 'Approved to attend Tech Conference 2026 in Vienna, March 15-17. Travel arrangements pending.'),
(6, 'Certification Achieved', 'Obtained Microsoft Azure Fundamentals certification. Certificate added to personnel file.'),
(7, 'Probation Review', 'Three-month probation review scheduled for February 5, 2026. Supervisor feedback requested.'),
(8, 'Vacation Request', 'Annual leave approved for February 10-20, 2026. Coverage arranged with team members.'),
(9, 'Performance Improvement Plan', 'PIP initiated due to missed deadlines. Weekly check-ins scheduled with manager for next 60 days.'),
(30, 'Promotion Announcement', 'Promoted to Senior Developer effective January 1, 2026. Salary and benefits updated accordingly.');

GO


--------------------------------------

CREATE TABLE dbo.AbsenceType
(
	AbsenceTypeId	INT IDENTITY(1,1)	NOT NULL,
	Title			NVARCHAR(100)		NOT NULL,
	[Text]			NVARCHAR(250)		NULL,
	CONSTRAINT PK_AbsenceType PRIMARY KEY CLUSTERED
	(
		AbsenceTypeId ASC
	)
)
GO

SET IDENTITY_INSERT dbo.AbsenceType ON;

INSERT INTO dbo.AbsenceType 
(AbsenceTypeId, Title, [Text])
VALUES
(1, N'Godišnji odmor', N''),
(2, N'Plaćeno odsustvo', N''),
(3, N'Bolovanje', N''),
(4, N'Poslovno putovanje', N''),
(5, N'Neplaćeno odsustvo', N''),
(6, N'Edukacija', N''),
(7, N'Team building', N'')

SET IDENTITY_INSERT dbo.AbsenceType OFF;

--------------------------------------

CREATE TABLE dbo.Absence
(
	AbsenceId		INT IDENTITY(1,1)	NOT NULL,
	EmployeeId		INT					NOT NULL,
	AbsenceTypeId	INT					NOT NULL,
	Title			NVARCHAR(100)		NOT NULL,
	StartDate		DATE				NOT NULL,
	EndDate			DATE				NOT NULL,
	NumberOfDays	INT					NOT NULL DEFAULT(1),
	Status			NVARCHAR(50)		NOT NULL DEFAULT(N'Na čekanju'),
	Note			NVARCHAR(1000)		NULL,
	CreatedDate		DATETIME			NOT NULL DEFAULT(GETDATE()),
	CONSTRAINT PK_Absence PRIMARY KEY CLUSTERED 
	(
		AbsenceId ASC
	)
)
GO

ALTER TABLE dbo.Absence
ADD CONSTRAINT FK_Absence_Employee
FOREIGN KEY (EmployeeId)
REFERENCES dbo.Employee(EmployeeId)
ON DELETE CASCADE
ON UPDATE NO ACTION;
GO

ALTER TABLE dbo.Absence
ADD CONSTRAINT FK_Absence_AbsenceType
FOREIGN KEY (AbsenceTypeId)
REFERENCES dbo.AbsenceType(AbsenceTypeId)
ON DELETE NO ACTION
ON UPDATE NO ACTION;
GO

--------------------------------------


--------------------------------------
-- EmployerRecommendations
--------------------------------------

CREATE TABLE dbo.EmployerRecommendations
(
    RecommendationId    INT IDENTITY(1,1)   NOT NULL,
    EmployeeId          INT                 NOT NULL,
    RecommenderName     NVARCHAR(120)       NOT NULL,
    RecommenderTitle    NVARCHAR(120)       NULL,
    RecommenderCompany  NVARCHAR(150)       NULL,
    RecommenderEmail    NVARCHAR(200)       NULL,
    RecommenderPhone    NVARCHAR(50)        NULL,
    RecommendationType  NVARCHAR(50)        NOT NULL DEFAULT(N'Pisana'),
    Content             NVARCHAR(MAX)       NULL,
    Rating              INT                 NOT NULL DEFAULT(5)
                            CONSTRAINT CHK_Recommendation_Rating CHECK (Rating BETWEEN 1 AND 5),
    Status              NVARCHAR(50)        NOT NULL DEFAULT(N'Primljeno'),
    DateReceived        DATE                NULL,
    Notes               NVARCHAR(1000)      NULL,
    CreatedDate         DATETIME            NOT NULL DEFAULT(GETDATE()),
    CONSTRAINT PK_EmployerRecommendations PRIMARY KEY CLUSTERED
    (
        RecommendationId ASC
    )
)
GO

ALTER TABLE dbo.EmployerRecommendations
ADD CONSTRAINT FK_EmployerRecommendations_Employee
FOREIGN KEY (EmployeeId)
REFERENCES dbo.Employee(EmployeeId)
ON DELETE CASCADE
ON UPDATE NO ACTION;
GO

--------------------------------------
--------------------------------------
-- TimeManagement
--------------------------------------

CREATE TABLE dbo.TimeManagement
(
    TimeManagementId    INT IDENTITY(1,1)       NOT NULL,
    EmployeeId          INT                     NOT NULL,
    WorkDate            DATE                    NOT NULL,
    CheckIn             TIME(0)                 NULL,
    CheckOut            TIME(0)                 NULL,
    BreakMinutes        INT                     NOT NULL DEFAULT(0),
    -- Computed in application layer and stored for reporting:
    RegularHours        DECIMAL(5,2)            NOT NULL DEFAULT(0),
    OvertimeHours       DECIMAL(5,2)            NOT NULL DEFAULT(0),
    TotalHours          DECIMAL(5,2)            NOT NULL DEFAULT(0),
    WorkType            NVARCHAR(50)            NOT NULL DEFAULT(N'Radno'),
    OvertimeType        NVARCHAR(50)            NULL,
    OvertimeStatus      NVARCHAR(50)            NULL,
    Status              NVARCHAR(50)            NOT NULL DEFAULT(N'Prisutan'),
    Notes               NVARCHAR(500)           NULL,
    CreatedDate         DATETIME                NOT NULL DEFAULT(GETDATE()),
    CONSTRAINT PK_TimeManagement PRIMARY KEY CLUSTERED
    (
        TimeManagementId ASC
    ),
    CONSTRAINT UQ_TimeManagement_EmployeeDate UNIQUE (EmployeeId, WorkDate),
    CONSTRAINT CHK_TimeManagement_WorkType CHECK
        (WorkType IN (N'Radno', N'Vikend', N'Praznik', N'Slobodan dan')),
    CONSTRAINT CHK_TimeManagement_Status CHECK
        (Status IN (N'Prisutan', N'Odsutan', N'Poslovno putovanje', N'Rad od kuće', N'Prekovremeni')),
    CONSTRAINT CHK_TimeManagement_OvertimeStatus CHECK
        (OvertimeStatus IS NULL OR OvertimeStatus IN (N'Na čekanju', N'Odobreno', N'Odbijeno', N'Iskorišteno')),
    CONSTRAINT CHK_TimeManagement_OvertimeType CHECK
        (OvertimeType IS NULL OR OvertimeType IN (N'Plaćeni prekovremeni', N'Slobodni dani', N'Kompenzacija'))
)
GO

ALTER TABLE dbo.TimeManagement
ADD CONSTRAINT FK_TimeManagement_Employee
FOREIGN KEY (EmployeeId)
REFERENCES dbo.Employee(EmployeeId)
ON DELETE CASCADE
ON UPDATE NO ACTION;
GO

--------------------------------------

-- Salary (Plate)
--------------------------------------

CREATE TABLE dbo.Salary
(
    SalaryId                INT IDENTITY(1,1)   NOT NULL,
    EmployeeId              INT                 NOT NULL,

    -- Period
    PeriodMonth             INT                 NOT NULL
                                CONSTRAINT CHK_Salary_Month CHECK (PeriodMonth BETWEEN 1 AND 12),
    PeriodYear              INT                 NOT NULL
                                CONSTRAINT CHK_Salary_Year  CHECK (PeriodYear  BETWEEN 2000 AND 2100),

    -- Bruto i dodaci
    GrossSalary             DECIMAL(10,2)       NOT NULL DEFAULT(0),
    MealAllowance           DECIMAL(10,2)       NOT NULL DEFAULT(0),
    TransportAllowance      DECIMAL(10,2)       NOT NULL DEFAULT(0),
    Bonus                   DECIMAL(10,2)       NOT NULL DEFAULT(0),
    OtherAdditions          DECIMAL(10,2)       NOT NULL DEFAULT(0),

    -- Doprinosi (Federacija BiH)
    PensionContribution     DECIMAL(10,2)       NOT NULL DEFAULT(0),
    HealthContribution      DECIMAL(10,2)       NOT NULL DEFAULT(0),
    UnemploymentContribution DECIMAL(10,2)      NOT NULL DEFAULT(0),

    -- Porez
    IncomeTax               DECIMAL(10,2)       NOT NULL DEFAULT(0),

    -- Odbitci
    Deductions              DECIMAL(10,2)       NOT NULL DEFAULT(0),

    -- Neto (racunato u aplikaciji)
    NetSalary               DECIMAL(10,2)       NOT NULL DEFAULT(0),

    -- Isplata
    PaymentDate             DATE                NULL,
    PaymentMethod           NVARCHAR(50)        NOT NULL DEFAULT(N'Bankovni transfer'),
    Status                  NVARCHAR(50)        NOT NULL DEFAULT(N'Na čekanju')
                                CONSTRAINT CHK_Salary_Status CHECK
                                    (Status IN (N'Na čekanju', N'Isplaćeno', N'Otkazano')),

    Notes                   NVARCHAR(1000)      NULL,
    CreatedDate             DATETIME            NOT NULL DEFAULT(GETDATE()),
    ModifiedDate            DATETIME            NULL,

    CONSTRAINT PK_Salary PRIMARY KEY CLUSTERED (SalaryId ASC),
    CONSTRAINT UQ_Salary_EmployeePeriod UNIQUE (EmployeeId, PeriodYear, PeriodMonth)
)
GO

ALTER TABLE dbo.Salary
ADD CONSTRAINT FK_Salary_Employee
FOREIGN KEY (EmployeeId)
REFERENCES dbo.Employee(EmployeeId)
ON DELETE CASCADE
ON UPDATE NO ACTION;
GO

--------------------------------------
-- Performance indexes on FK columns
-- SQL Server does not automatically create indexes on foreign key columns.
-- Without these, any JOIN or FK-based lookup on a large table does a full scan.
--------------------------------------

CREATE NONCLUSTERED INDEX IX_Note_EmployeeId
    ON dbo.Note (EmployeeId ASC);
GO

CREATE NONCLUSTERED INDEX IX_Absence_EmployeeId
    ON dbo.Absence (EmployeeId ASC);
GO

CREATE NONCLUSTERED INDEX IX_Absence_AbsenceTypeId
    ON dbo.Absence (AbsenceTypeId ASC);
GO

CREATE NONCLUSTERED INDEX IX_EmployerRecommendations_EmployeeId
    ON dbo.EmployerRecommendations (EmployeeId ASC);
GO

CREATE NONCLUSTERED INDEX IX_TimeManagement_EmployeeId
    ON dbo.TimeManagement (EmployeeId ASC);
GO

-- Composite covering index — the most common query filters by employee + month + year
CREATE NONCLUSTERED INDEX IX_TimeManagement_EmployeeId_WorkDate
    ON dbo.TimeManagement (EmployeeId ASC, WorkDate ASC);
GO

CREATE NONCLUSTERED INDEX IX_Salary_EmployeeId
    ON dbo.Salary (EmployeeId ASC);
GO

-- Composite covering index — queries often filter by employee + period
CREATE NONCLUSTERED INDEX IX_Salary_EmployeeId_Period
    ON dbo.Salary (EmployeeId ASC, PeriodYear DESC, PeriodMonth DESC);
GO
