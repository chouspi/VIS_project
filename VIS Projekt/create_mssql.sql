-- SQL dump generated using DBML (dbml.dbdiagram.io)
-- Database: SQL Server
-- Generated at: 2026-12-09T20:27:08.465Z

CREATE TABLE [Users] (
  [id] int PRIMARY KEY IDENTITY(1, 1),
  [username] nvarchar(50) UNIQUE NOT NULL,
  [password] nvarchar(100) NOT NULL,
  [firstName] nvarchar(50) NOT NULL,
  [lastName] nvarchar(50) NOT NULL,
  [isAdmin] bit NOT NULL DEFAULT (0)
)
GO

CREATE TABLE [Customers] (
  [uuid] uniqueidentifier PRIMARY KEY,
  [name] nvarchar(100) NOT NULL,
  [email] varchar(255),
  [phone] varchar(20),
  [street] nvarchar(100),
  [town] nvarchar(50),
  [updatedAt] datetime2 NOT NULL
)
GO

CREATE TABLE [Projects] (
  [uuid] uniqueidentifier PRIMARY KEY,
  [customerUuid] uniqueidentifier NOT NULL,
  [name] nvarchar(50) NOT NULL,
  [place] nvarchar(100),
  [startDate] date NOT NULL,
  [endDate] date
)
GO

CREATE TABLE [DeviceTypes] (
  [id] int PRIMARY KEY IDENTITY(1, 1),
  [name] nvarchar(50) NOT NULL,
  [manufacturer] nvarchar(50) NOT NULL,
  [model] varchar(30),
  [warrantyMonths] int NOT NULL DEFAULT (24),
  [isActive] bit NOT NULL DEFAULT (1)
)
GO

CREATE TABLE [Devices] (
  [uuid] uniqueidentifier PRIMARY KEY,
  [deviceTypeId] int NOT NULL,
  [projectUuid] uniqueidentifier NOT NULL,
  [serialNumber] varchar(50) NOT NULL,
  [installedAt] date NOT NULL,
  [updatedAt] datetime2 NOT NULL
)
GO

CREATE TABLE [Repairs] (
  [uuid] uniqueidentifier PRIMARY KEY,
  [deviceUuid] uniqueidentifier NOT NULL,
  [workOrder] varchar(20) UNIQUE NOT NULL,
  [fault] nvarchar(500),
  [inDate] date NOT NULL,
  [outDate] date,
  [isClosed] bit NOT NULL DEFAULT (0)
)
GO

CREATE TABLE [RepairWorks] (
  [uuid] uniqueidentifier PRIMARY KEY,
  [repairUuid] uniqueidentifier NOT NULL,
  [description] nvarchar(200) NOT NULL,
  [hours] decimal(5,2) NOT NULL,
  [price] decimal(10,2) NOT NULL,
  [doneAt] date NOT NULL
)
GO

CREATE UNIQUE INDEX [Devices_index_0] ON [Devices] ("deviceTypeId", "serialNumber")
GO

ALTER TABLE [Projects] ADD FOREIGN KEY ([customerUuid]) REFERENCES [Customers] ([uuid])
GO

ALTER TABLE [Devices] ADD FOREIGN KEY ([deviceTypeId]) REFERENCES [DeviceTypes] ([id])
GO

ALTER TABLE [Devices] ADD FOREIGN KEY ([projectUuid]) REFERENCES [Projects] ([uuid])
GO

ALTER TABLE [Repairs] ADD FOREIGN KEY ([deviceUuid]) REFERENCES [Devices] ([uuid])
GO

ALTER TABLE [RepairWorks] ADD FOREIGN KEY ([repairUuid]) REFERENCES [Repairs] ([uuid]) ON DELETE CASCADE
GO
