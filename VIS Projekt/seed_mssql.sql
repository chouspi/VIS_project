-- Ukazkova data, spousti se nad prazdnymi tabulkami po create_mssql.sql.
USE VisDb;
GO

SET IDENTITY_INSERT dbo.Users ON;
INSERT INTO dbo.Users (id, username, password, firstName, lastName, isAdmin) VALUES
  (1, N'admin', N'admin', N'Admin', N'Systém', 1),
  (2, N'user', N'user', N'Jan', N'Technik', 0);
SET IDENTITY_INSERT dbo.Users OFF;
GO

INSERT INTO dbo.Customers (uuid, name, email, phone, street, town, updatedAt) VALUES
  ('10000000-0000-0000-0000-000000000001', N'Novák s.r.o.', 'novak@novak-servis.cz', '+420 602 111 222', N'Dlouhá 12', N'Praha', '2026-10-08T00:00:00'),
  ('10000000-0000-0000-0000-000000000002', N'Svoboda servis s.r.o.', 'info@svoboda-servis.cz', '+420 603 222 333', N'Krátká 5', N'Brno', '2026-10-08T00:00:00'),
  ('10000000-0000-0000-0000-000000000003', N'Kovář automatizace a.s.', 'servis@kovar-auto.cz', '+420 604 333 444', N'Nádražní 48', N'Ostrava', '2026-10-08T00:00:00');
GO

INSERT INTO dbo.Projects (uuid, customerUuid, name, place, startDate, endDate) VALUES
  ('20000000-0000-0000-0000-000000000001', '10000000-0000-0000-0000-000000000001', N'Linka Praha', N'Praha - Hostivař', '2025-01-01', NULL),
  ('20000000-0000-0000-0000-000000000002', '10000000-0000-0000-0000-000000000002', N'Provoz Brno', N'Brno - Slatina', '2025-02-15', NULL),
  ('20000000-0000-0000-0000-000000000003', '10000000-0000-0000-0000-000000000003', N'Hala Ostrava', N'Ostrava - Vítkovice', '2025-03-01', '2026-12-31');
GO

SET IDENTITY_INSERT dbo.DeviceTypes ON;
INSERT INTO dbo.DeviceTypes (id, name, manufacturer, model, warrantyMonths, isActive) VALUES
  (1, N'Servomotor', N'Siemens', '1FK7060', 24, 1),
  (2, N'Servopohon', N'Bosch Rexroth', 'HCS01', 36, 1),
  (3, N'Frekvenční měnič', N'ABB', 'ACS550', 24, 0);
SET IDENTITY_INSERT dbo.DeviceTypes OFF;
GO

INSERT INTO dbo.Devices (uuid, deviceTypeId, projectUuid, serialNumber, installedAt, updatedAt) VALUES
  ('30000000-0000-0000-0000-000000000001', 1, '20000000-0000-0000-0000-000000000001', 'SM-24018', '2025-01-15', '2026-10-08T00:00:00'),
  ('30000000-0000-0000-0000-000000000002', 2, '20000000-0000-0000-0000-000000000001', 'SP-24107', '2025-02-10', '2026-10-08T00:00:00'),
  ('30000000-0000-0000-0000-000000000003', 1, '20000000-0000-0000-0000-000000000002', 'SM-25032', '2025-03-05', '2026-10-08T00:00:00'),
  ('30000000-0000-0000-0000-000000000004', 2, '20000000-0000-0000-0000-000000000002', 'SP-25089', '2025-04-12', '2026-10-08T00:00:00'),
  ('30000000-0000-0000-0000-000000000005', 3, '20000000-0000-0000-0000-000000000003', 'FM-24005', '2025-03-20', '2026-10-08T00:00:00');
GO

INSERT INTO dbo.Repairs (uuid, deviceUuid, workOrder, fault, inDate, outDate, isClosed) VALUES
  ('40000000-0000-0000-0000-000000000001', '30000000-0000-0000-0000-000000000001', 'OPR-26-001', N'Vadný snímač polohy a hlučné ložisko', '2026-10-01', NULL, 0),
  ('40000000-0000-0000-0000-000000000002', '30000000-0000-0000-0000-000000000002', 'OPR-26-002', N'Přehřívání výkonového modulu', '2026-10-02', '2026-10-05', 1),
  ('40000000-0000-0000-0000-000000000003', '30000000-0000-0000-0000-000000000003', 'OPR-26-003', N'Přerušený napájecí kabel motoru', '2026-10-03', NULL, 0),
  ('40000000-0000-0000-0000-000000000004', '30000000-0000-0000-0000-000000000001', 'OPR-26-004', N'Seřízení brzdy po pravidelné údržbě', '2026-10-04', '2026-10-07', 1),
  ('40000000-0000-0000-0000-000000000005', '30000000-0000-0000-0000-000000000005', 'OPR-26-005', N'Chyba komunikace na sběrnici', '2026-10-06', NULL, 0);
GO

INSERT INTO dbo.RepairWorks (uuid, repairUuid, description, hours, price, doneAt) VALUES
  ('50000000-0000-0000-0000-000000000001', '40000000-0000-0000-0000-000000000001', N'Diagnostika motoru a demontáž ložiska', 1.50, 1800.00, '2026-10-02'),
  ('50000000-0000-0000-0000-000000000002', '40000000-0000-0000-0000-000000000002', N'Výměna výkonového modulu', 2.50, 6500.00, '2026-10-03'),
  ('50000000-0000-0000-0000-000000000003', '40000000-0000-0000-0000-000000000002', N'Zátěžová zkouška a měření teploty', 1.00, 1200.00, '2026-10-04'),
  ('50000000-0000-0000-0000-000000000004', '40000000-0000-0000-0000-000000000004', N'Seřízení a test elektromagnetické brzdy', 2.00, 2400.00, '2026-10-06'),
  ('50000000-0000-0000-0000-000000000005', '40000000-0000-0000-0000-000000000005', N'Kontrola komunikační karty a konektorů', 1.25, 1500.00, '2026-10-07');
GO
