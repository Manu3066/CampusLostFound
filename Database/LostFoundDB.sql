/* Campus Lost & Found - database script
   Run in Visual Studio: View > SQL Server Object Explorer > (localdb)\MSSQLLocalDB > New Query
   Connection string for C#:
   Server=(localdb)\MSSQLLocalDB;Database=LostFoundDB;Trusted_Connection=True;
*/

IF DB_ID('LostFoundDB') IS NULL CREATE DATABASE LostFoundDB;
GO
USE LostFoundDB;
GO

CREATE TABLE Users (
    UserID       INT IDENTITY(1,1) PRIMARY KEY,
    FullName     NVARCHAR(100) NOT NULL,
    Email        NVARCHAR(100) NOT NULL UNIQUE,
    Phone        NVARCHAR(20)  NULL,
    PasswordHash VARCHAR(64)   NOT NULL,          -- SHA-256 hex (uppercase)
    Role         VARCHAR(10)   NOT NULL DEFAULT 'Student'
                 CHECK (Role IN ('Student','Admin'))
);

CREATE TABLE Items (
    ItemID      INT IDENTITY(1,1) PRIMARY KEY,
    ItemName    NVARCHAR(100) NOT NULL,
    Category    NVARCHAR(50)  NOT NULL,
    Description NVARCHAR(500) NULL,
    Location    NVARCHAR(100) NOT NULL,
    ItemDate    DATE          NOT NULL,
    ItemType    VARCHAR(5)    NOT NULL CHECK (ItemType IN ('Lost','Found')),
    Status      VARCHAR(10)   NOT NULL DEFAULT 'Open'
                CHECK (Status IN ('Open','Claimed','Returned')),
    ContactInfo NVARCHAR(100) NULL,
    UserID      INT NOT NULL REFERENCES Users(UserID),
    CreatedAt   DATETIME NOT NULL DEFAULT GETDATE()
);

CREATE TABLE Claims (
    ClaimID     INT IDENTITY(1,1) PRIMARY KEY,
    ItemID      INT NOT NULL REFERENCES Items(ItemID) ON DELETE CASCADE,
    ClaimantID  INT NOT NULL REFERENCES Users(UserID),
    Explanation NVARCHAR(500) NOT NULL,
    Status      VARCHAR(10) NOT NULL DEFAULT 'Pending'
                CHECK (Status IN ('Pending','Approved','Rejected')),
    ClaimDate   DATETIME NOT NULL DEFAULT GETDATE()
);
GO

-- Seed: admin login  ->  admin@college.edu / admin123
INSERT INTO Users (FullName, Email, Phone, PasswordHash, Role)
VALUES ('Admin', 'admin@college.edu', '0000000000',
        CONVERT(VARCHAR(64), HASHBYTES('SHA2_256','admin123'), 2), 'Admin');

-- Seed: demo student  ->  student@college.edu / student123
INSERT INTO Users (FullName, Email, Phone, PasswordHash, Role)
VALUES ('Demo Student', 'student@college.edu', '9999999999',
        CONVERT(VARCHAR(64), HASHBYTES('SHA2_256','student123'), 2), 'Student');

-- Seed: one found item so Match Finder can be tested right away
INSERT INTO Items (ItemName, Category, Description, Location, ItemDate, ItemType, ContactInfo, UserID)
VALUES ('Black Wallet', 'Wallet', 'Black leather wallet', 'College Canteen', '2026-12-05', 'Found', '9999999999', 2);
GO
