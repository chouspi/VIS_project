using System.Data;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;
using ServisniEvidence.Connections;
using ServisniEvidence.Dao;
using ServisniEvidence.Models;
using ServisniEvidence.Services;

namespace SmokeTest
{
    internal class Program
    {
        private const string DefaultSqlConnectionString =
            @"Data Source=localhost\SQLEXPRESS01;Integrated Security=True;TrustServerCertificate=True";

        private const string TestDbName = "VisDbTest";

        private static readonly Guid Device1Uuid = Guid.Parse("30000000-0000-0000-0000-000000000001");
        private static readonly Guid Device2Uuid = Guid.Parse("30000000-0000-0000-0000-000000000002");
        private static readonly Guid Device4Uuid = Guid.Parse("30000000-0000-0000-0000-000000000004");
        private static readonly Guid Project1Uuid = Guid.Parse("20000000-0000-0000-0000-000000000001");
        private static readonly Guid OpenRepairUuid = Guid.Parse("40000000-0000-0000-0000-000000000001");
        private static readonly Guid ClosedRepairUuid = Guid.Parse("40000000-0000-0000-0000-000000000002");
        private static readonly Guid Device1SecondRepairUuid = Guid.Parse("40000000-0000-0000-0000-000000000004");

        private static int passedCount = 0;
        private static int failedCount = 0;

        private static int Main(string[] args)
        {
            string mode = args.Length > 0 ? args[0].Trim().ToLowerInvariant() : "sql";
            if (mode != "json" && mode != "sql")
            {
                Console.WriteLine("Pouziti:");
                Console.WriteLine("  dotnet run -- json");
                Console.WriteLine("  dotnet run -- sql [\"<connection string>\"] [--keep]");
                return 1;
            }

            string visProjektDir;
            try
            {
                visProjektDir = FindVisProjektDirectory();
            }
            catch (Exception ex)
            {
                Console.WriteLine("[CHYBA] Nalezeni slozky VIS Projekt -> " + ex.GetType().Name + ": " + ex.Message);
                return 1;
            }

            Console.WriteLine("Rezim: " + mode.ToUpperInvariant());
            Console.WriteLine("Podklady: " + visProjektDir);
            Console.WriteLine();

            if (mode == "json")
            {
                RunJsonMode(visProjektDir);
            }
            else
            {
                RunSqlMode(visProjektDir, args);
            }

            Console.WriteLine();
            Console.WriteLine("Celkem: " + passedCount + " OK, " + failedCount + " CHYBA");
            return failedCount == 0 ? 0 : 1;
        }

        private static void RunJsonMode(string visProjektDir)
        {
            string sourceJson = Path.Combine(visProjektDir, "SRC", "App", "data.json");
            if (!File.Exists(sourceJson))
            {
                ReportFailure("JSON: priprava dat", "Soubor nebyl nalezen: " + sourceJson);
                return;
            }

            string tempJson = Path.Combine(
                Path.GetTempPath(),
                "vis_smoketest_" + Guid.NewGuid().ToString("N") + ".json");

            try
            {
                File.Copy(sourceJson, tempJson, true);

                ConnectionConfig config = new ConnectionConfig();
                config.Type = ConnectionType.Json;
                config.JsonFilePath = tempJson;

                RunCommonScenarios(config);

                RunStep("JSON: soubor je po operacich platny a jde znovu nacist", () =>
                {
                    string rawJson = File.ReadAllText(tempJson);
                    JsonNode? node = JsonNode.Parse(rawJson);
                    JsonObject? root = node as JsonObject;
                    Assert(root != null, "Korenovy uzel neni JSON objekt.");
                    Assert(root!["users"] is JsonArray, "Chybi pole users.");
                    Assert(root["customers"] is JsonArray, "Chybi pole customers.");
                    Assert(root["projects"] is JsonArray, "Chybi pole projects.");
                    Assert(root["deviceTypes"] is JsonArray, "Chybi pole deviceTypes.");
                    Assert(root["devices"] is JsonArray, "Chybi pole devices.");
                    Assert(root["repairs"] is JsonArray, "Chybi pole repairs.");
                    Assert(root["repairWorks"] is JsonArray, "Chybi pole repairWorks.");

                    UnitOfWorkFactory reloadFactory = new UnitOfWorkFactory(config);
                    RepairsService reloadRepairs = new RepairsService(reloadFactory);
                    List<RepairDetails> reloaded = reloadRepairs.GetOverview();
                    Assert(reloaded.Count == 4, "Ocekavano 4 oprav po znovunacteni, nalezeno " + reloaded.Count);
                });
            }
            catch (Exception ex)
            {
                ReportFailure("JSON: priprava behu", ex.GetType().Name + ": " + ex.Message);
            }
            finally
            {
                if (File.Exists(tempJson))
                {
                    try
                    {
                        File.Delete(tempJson);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine("Upozorneni: nepodarilo se smazat docasny soubor " + tempJson + ": " + ex.Message);
                    }
                }
            }
        }

        private static void RunSqlMode(string visProjektDir, string[] args)
        {
            string baseConnectionString = DefaultSqlConnectionString;
            bool keepDatabase = false;

            if (args.Length >= 2)
            {
                if (string.Equals(args[1], "--keep", StringComparison.OrdinalIgnoreCase))
                {
                    keepDatabase = true;
                }
                else
                {
                    baseConnectionString = args[1];
                }
            }

            if (args.Length >= 3 && string.Equals(args[2], "--keep", StringComparison.OrdinalIgnoreCase))
            {
                keepDatabase = true;
            }

            string createScriptPath = Path.Combine(visProjektDir, "create_mssql.sql");
            string seedScriptPath = Path.Combine(visProjektDir, "seed_mssql.sql");
            if (!File.Exists(createScriptPath) || !File.Exists(seedScriptPath))
            {
                ReportFailure("SQL: priprava skriptu", "Chybi create_mssql.sql nebo seed_mssql.sql v " + visProjektDir);
                return;
            }

            string masterConnectionString;
            string testConnectionString;
            try
            {
                SqlConnectionStringBuilder masterBuilder = new SqlConnectionStringBuilder(baseConnectionString);
                masterBuilder.InitialCatalog = "master";
                masterConnectionString = masterBuilder.ConnectionString;

                SqlConnectionStringBuilder testBuilder = new SqlConnectionStringBuilder(baseConnectionString);
                testBuilder.InitialCatalog = TestDbName;
                testConnectionString = testBuilder.ConnectionString;
            }
            catch (Exception ex)
            {
                ReportFailure("SQL: pripojovaci retezec", ex.GetType().Name + ": " + ex.Message);
                return;
            }

            bool databaseCreated = false;
            try
            {
                RecreateTestDatabase(masterConnectionString);
                databaseCreated = true;

                using (SqlConnection conn = new SqlConnection(testConnectionString))
                {
                    conn.Open();
                    ExecuteSqlScript(conn, createScriptPath, false);
                    ExecuteSqlScript(conn, seedScriptPath, true);
                }

                ConnectionConfig config = new ConnectionConfig();
                config.Type = ConnectionType.SQL;
                config.SqlConnectionString = testConnectionString;

                RunCommonScenarios(config);

                RunStep("SQL: v tabulce RepairWorks nezustaly prace smazanych oprav", () =>
                {
                    using (SqlConnection conn = new SqlConnection(testConnectionString))
                    {
                        conn.Open();

                        int deletedRepairWorksCount;
                        const string sqlDeleted =
                            "SELECT COUNT(*) FROM dbo.RepairWorks WHERE repairUuid IN (@repair1, @repair4)";
                        using (SqlCommand cmd = new SqlCommand(sqlDeleted, conn))
                        {
                            cmd.Parameters.Add("@repair1", SqlDbType.UniqueIdentifier).Value = OpenRepairUuid;
                            cmd.Parameters.Add("@repair4", SqlDbType.UniqueIdentifier).Value = Device1SecondRepairUuid;
                            deletedRepairWorksCount = Convert.ToInt32(cmd.ExecuteScalar());
                        }
                        Assert(deletedRepairWorksCount == 0, "Zustaly prace smazanych oprav: " + deletedRepairWorksCount);

                        int orphanWorksCount;
                        const string sqlOrphans =
                            "SELECT COUNT(*) FROM dbo.RepairWorks w " +
                            "LEFT JOIN dbo.Repairs r ON r.uuid = w.repairUuid " +
                            "WHERE r.uuid IS NULL";
                        using (SqlCommand cmd = new SqlCommand(sqlOrphans, conn))
                        {
                            orphanWorksCount = Convert.ToInt32(cmd.ExecuteScalar());
                        }
                        Assert(orphanWorksCount == 0, "Nalezeny osirele radky v RepairWorks: " + orphanWorksCount);

                        int remainingWorksCount;
                        const string sqlTotal = "SELECT COUNT(*) FROM dbo.RepairWorks";
                        using (SqlCommand cmd = new SqlCommand(sqlTotal, conn))
                        {
                            remainingWorksCount = Convert.ToInt32(cmd.ExecuteScalar());
                        }
                        Assert(remainingWorksCount == 4, "Ocekavano 4 zbyvajicich praci, nalezeno " + remainingWorksCount);
                    }
                });
            }
            catch (Exception ex)
            {
                ReportFailure("SQL: priprava databaze", ex.GetType().Name + ": " + ex.Message);
            }
            finally
            {
                if (databaseCreated)
                {
                    if (keepDatabase)
                    {
                        Console.WriteLine();
                        Console.WriteLine("Databaze " + TestDbName + " byla ponechana (--keep).");
                    }
                    else
                    {
                        try
                        {
                            SqlConnection.ClearAllPools();
                            DropTestDatabase(masterConnectionString);
                        }
                        catch (Exception ex)
                        {
                            ReportFailure("SQL: smazani testovaci databaze", ex.GetType().Name + ": " + ex.Message);
                        }
                    }
                }
            }
        }

        private static void RunCommonScenarios(ConnectionConfig config)
        {
            UnitOfWorkFactory factory = new UnitOfWorkFactory(config);
            AuthenticationService authService = new AuthenticationService(factory);
            RepairsService repairsService = new RepairsService(factory);
            CustomersService customersService = new CustomersService(factory);
            DevicesService devicesService = new DevicesService(factory);

            // 1. AuthenticationService
            User? adminUser = null;
            User? regularUser = null;

            RunStep("Auth: admin/admin vrati admina bez hesla", () =>
            {
                adminUser = authService.Authenticate(config.Type, "admin", "admin");
                Assert(adminUser != null, "Authenticate vratilo null.");
                Assert(adminUser!.IsAdmin, "Uzivatel admin nema IsAdmin=true.");
                Assert(adminUser.Password == "", "Heslo nebylo vymazano.");
                Assert(adminUser.FirstName == "Admin", "Neocekavane jmeno: " + adminUser.FirstName);
            });

            RunStep("Auth: spatne heslo vrati null", () =>
            {
                User? wrongPass = authService.Authenticate(config.Type, "admin", "spatne");
                Assert(wrongPass == null, "Prihlaseni se spatnym heslem nevratilo null.");
            });

            RunStep("Auth: user/user neni admin a nema heslo", () =>
            {
                regularUser = authService.Authenticate(config.Type, "user", "user");
                Assert(regularUser != null, "Authenticate vratilo null.");
                Assert(!regularUser!.IsAdmin, "Uzivatel user ma IsAdmin=true.");
                Assert(regularUser.Password == "", "Heslo nebylo vymazano.");
                Assert(regularUser.FirstName == "Jan", "Neocekavane jmeno: " + regularUser.FirstName);
            });

            // 2. RepairsService: GetOverview a GetDetailById
            RunStep("Repairs: GetOverview vrati vsech 5 oprav se zakaznikem a SN", () =>
            {
                List<RepairDetails> overview = repairsService.GetOverview();
                Assert(overview.Count == 5, "Ocekavano 5 oprav, nalezeno " + overview.Count);
                foreach (RepairDetails item in overview)
                {
                    Assert(!string.IsNullOrEmpty(item.CustomerName), "Chybi jmeno zakaznika u " + item.Repair.WorkOrder);
                    Assert(!string.IsNullOrEmpty(item.DeviceSerialNumber), "Chybi seriove cislo u " + item.Repair.WorkOrder);
                }
            });

            RunStep("Repairs: GetDetailById vrati detail opravy", () =>
            {
                RepairDetails? detail = repairsService.GetDetailById(OpenRepairUuid);
                Assert(detail != null, "Detail nebyl nalezen.");
                Assert(detail!.Repair.WorkOrder == "OPR-26-001", "Nesedi cislo zakazky.");
                Assert(detail.CustomerName == "Třinecké železárny, a.s.", "Nesedi zakaznik: " + detail.CustomerName);
                Assert(detail.DeviceSerialNumber == "SM-24018", "Nesedi SN: " + detail.DeviceSerialNumber);
            });

            // 3. RepairsService: ReceiveRepair
            Guid newRepairUuid = Guid.Empty;

            RunStep("Repairs: ReceiveRepair vytvori novou opravu", () =>
            {
                Repair newRepair = new Repair();
                newRepair.DeviceUuid = Device4Uuid;
                newRepair.WorkOrder = "OPR-26-900";
                newRepair.Fault = "Testovaci zavada";
                newRepair.InDate = new DateTime(2026, 10, 10);

                newRepairUuid = repairsService.ReceiveRepair(newRepair);
                Assert(newRepairUuid != Guid.Empty, "Nevratilo nove UUID.");

                RepairDetails? created = repairsService.GetDetailById(newRepairUuid);
                Assert(created != null, "Vytvorena oprava nebyla nalezena.");
                Assert(created!.Repair.WorkOrder == "OPR-26-900", "Nesedi cislo zakazky.");
                Assert(!created.Repair.IsClosed && created.Repair.OutDate == null, "Nova oprava neni otevrena.");
            });

            RunStep("Repairs: duplicitni cislo zakazky vyhodi InvalidOperationException", () =>
            {
                ExpectException<InvalidOperationException>(() =>
                {
                    Repair dupRepair = new Repair();
                    dupRepair.DeviceUuid = Device4Uuid;
                    dupRepair.WorkOrder = "OPR-26-900";
                    dupRepair.Fault = "Duplicitni zakazka";
                    dupRepair.InDate = new DateTime(2026, 10, 11);
                    repairsService.ReceiveRepair(dupRepair);
                }, "Duplicitni cislo zakazky nevyhodilo InvalidOperationException.");
            });

            RunStep("Repairs: neexistujici zarizeni vyhodi ArgumentException", () =>
            {
                ExpectException<ArgumentException>(() =>
                {
                    Repair badRepair = new Repair();
                    badRepair.DeviceUuid = Guid.NewGuid();
                    badRepair.WorkOrder = "OPR-26-901";
                    badRepair.Fault = "Neexistujici zarizeni";
                    badRepair.InDate = new DateTime(2026, 10, 11);
                    repairsService.ReceiveRepair(badRepair);
                }, "Neexistujici zarizeni nevyhodilo ArgumentException.");
            });

            // 4. RepairsService: AddWork a GetWorks
            RunStep("Repairs: AddWork k otevrene oprave a GetWorks", () =>
            {
                Assert(newRepairUuid != Guid.Empty, "Chybi oprava z predchoziho kroku.");

                RepairWork work = new RepairWork();
                work.Description = "Testovaci diagnostika";
                work.Hours = 1.5m;
                work.Price = 1500m;
                work.DoneAt = new DateTime(2026, 10, 11);

                repairsService.AddWork(newRepairUuid, work);
                List<RepairWork> works = repairsService.GetWorks(newRepairUuid);
                Assert(works.Count == 1, "Ocekavana 1 prace, nalezeno " + works.Count);
                Assert(works[0].Description == "Testovaci diagnostika", "Nesedi popis prace.");
                Assert(works[0].Hours == 1.5m && works[0].Price == 1500m, "Nesedi hodiny nebo cena.");
            });

            RunStep("Repairs: AddWork k uzavrene oprave vyhodi InvalidOperationException", () =>
            {
                ExpectException<InvalidOperationException>(() =>
                {
                    RepairWork workClosed = new RepairWork();
                    workClosed.Description = "Prace do uzavrene";
                    workClosed.Hours = 1m;
                    workClosed.Price = 500m;
                    workClosed.DoneAt = new DateTime(2026, 10, 11);
                    repairsService.AddWork(ClosedRepairUuid, workClosed);
                }, "Pridani prace do uzavrene opravy nevyhodilo InvalidOperationException.");
            });

            RunStep("Repairs: AddWork s neplatnymi hodinami vyhodi ArgumentException", () =>
            {
                Assert(newRepairUuid != Guid.Empty, "Chybi oprava z predchoziho kroku.");

                ExpectException<ArgumentException>(() =>
                {
                    RepairWork badHours = new RepairWork();
                    badHours.Description = "Neplatne hodiny";
                    badHours.Hours = 0m;
                    badHours.Price = 500m;
                    badHours.DoneAt = new DateTime(2026, 10, 11);
                    repairsService.AddWork(newRepairUuid, badHours);
                }, "Neplatne hodiny nevyhodily ArgumentException.");
            });

            // 5. RepairsService: ChangeStatus
            DateTime closeDate = new DateTime(2026, 10, 12);

            RunStep("Repairs: ChangeStatus datum vydeje pred prijmem vyhodi ArgumentException", () =>
            {
                Assert(newRepairUuid != Guid.Empty, "Chybi oprava z predchoziho kroku.");

                ExpectException<ArgumentException>(() =>
                {
                    repairsService.ChangeStatus(newRepairUuid, false, true, new DateTime(2026, 10, 9), regularUser);
                }, "Datum vydeje pred prijmem nevyhodilo ArgumentException.");
            });

            RunStep("Repairs: ChangeStatus uzavreni s datem vydeje", () =>
            {
                Assert(newRepairUuid != Guid.Empty, "Chybi oprava z predchoziho kroku.");

                repairsService.ChangeStatus(newRepairUuid, false, true, closeDate, regularUser);
                RepairDetails? afterClose = repairsService.GetDetailById(newRepairUuid);
                Assert(afterClose != null, "Oprava nebyla nalezena.");
                Assert(afterClose!.Repair.IsClosed, "Oprava se neuzavrela.");
                Assert(afterClose.Repair.OutDate == closeDate, "Nesedi datum vydeje.");
            });

            RunStep("Repairs: ChangeStatus uzavreni uz uzavrene vyhodi InvalidOperationException", () =>
            {
                Assert(newRepairUuid != Guid.Empty, "Chybi oprava z predchoziho kroku.");

                ExpectException<InvalidOperationException>(() =>
                {
                    repairsService.ChangeStatus(newRepairUuid, true, true, closeDate, adminUser);
                }, "Uzavreni uz uzavrene opravy nevyhodilo InvalidOperationException.");
            });

            RunStep("Repairs: ChangeStatus znovuotevreni jako user vyhodi UnauthorizedAccessException", () =>
            {
                Assert(newRepairUuid != Guid.Empty, "Chybi oprava z predchoziho kroku.");

                ExpectException<UnauthorizedAccessException>(() =>
                {
                    repairsService.ChangeStatus(newRepairUuid, true, false, null, regularUser);
                }, "Znovuotevreni jako user nevyhodilo UnauthorizedAccessException.");
            });

            RunStep("Repairs: ChangeStatus znovuotevreni jako admin smaze datum vydeje", () =>
            {
                Assert(newRepairUuid != Guid.Empty, "Chybi oprava z predchoziho kroku.");

                repairsService.ChangeStatus(newRepairUuid, true, false, null, adminUser);
                RepairDetails? afterReopen = repairsService.GetDetailById(newRepairUuid);
                Assert(afterReopen != null, "Oprava nebyla nalezena.");
                Assert(!afterReopen!.Repair.IsClosed, "Oprava se znovu neotevrela.");
                Assert(afterReopen.Repair.OutDate == null, "Datum vydeje nebylo smazano.");
            });

            // 6. CustomersService
            Guid newCustUuid = Guid.Empty;
            DateTime firstUpdatedAt = DateTime.MinValue;

            RunStep("Customers: Save vytvori noveho zakaznika", () =>
            {
                Customer newCustomer = new Customer();
                newCustomer.Name = "Test Zakaznik s.r.o.";
                newCustomer.Email = "test@zakaznik.cz";
                newCustomer.Phone = "+420 777 888 999";
                newCustomer.Street = "Nova 1";
                newCustomer.Town = "Plzen";

                newCustUuid = customersService.Save(newCustomer, adminUser);
                Assert(newCustUuid != Guid.Empty, "Nevratilo UUID noveho zakaznika.");

                Customer? savedCustomer = FindCustomer(customersService.GetCustomers(adminUser), newCustUuid);
                Assert(savedCustomer != null, "Ulozeny zakaznik nebyl nalezen.");
                Assert(savedCustomer!.Name == "Test Zakaznik s.r.o.", "Nesedi jmeno zakaznika.");
                firstUpdatedAt = savedCustomer.UpdatedAt;
            });

            RunStep("Customers: Save upravi zakaznika a posune UpdatedAt", () =>
            {
                Assert(newCustUuid != Guid.Empty, "Chybi zakaznik z predchoziho kroku.");

                // Pauza, aby nove UpdatedAt melo jinou hodnotu nez puvodni.
                Thread.Sleep(50);

                Customer editCustomer = new Customer();
                editCustomer.Uuid = newCustUuid;
                editCustomer.Name = "Test Zakaznik upraveny s.r.o.";
                editCustomer.Email = "test@zakaznik.cz";
                editCustomer.Phone = "+420 777 888 999";
                editCustomer.Street = "Nova 2";
                editCustomer.Town = "Plzen";
                editCustomer.UpdatedAt = firstUpdatedAt;

                customersService.Save(editCustomer, adminUser);

                Customer? updatedCustomer = FindCustomer(customersService.GetCustomers(adminUser), newCustUuid);
                Assert(updatedCustomer != null, "Upraveny zakaznik nebyl nalezen.");
                Assert(updatedCustomer!.Name == "Test Zakaznik upraveny s.r.o.", "Jmeno se neulozilo.");
                Assert(updatedCustomer.UpdatedAt != firstUpdatedAt, "UpdatedAt se nezmenilo.");
            });

            RunStep("Customers: Save se starym UpdatedAt vyhodi InvalidOperationException", () =>
            {
                Assert(newCustUuid != Guid.Empty, "Chybi zakaznik z predchoziho kroku.");

                ExpectException<InvalidOperationException>(() =>
                {
                    Customer staleCustomer = new Customer();
                    staleCustomer.Uuid = newCustUuid;
                    staleCustomer.Name = "Stara uprava";
                    staleCustomer.UpdatedAt = firstUpdatedAt;
                    customersService.Save(staleCustomer, adminUser);
                }, "Uprava se starym UpdatedAt nevyhodila InvalidOperationException.");
            });

            RunStep("Customers: Save jako user vyhodi UnauthorizedAccessException", () =>
            {
                ExpectException<UnauthorizedAccessException>(() =>
                {
                    Customer userCustomer = new Customer();
                    userCustomer.Name = "Nepovoleny zakaznik";
                    customersService.Save(userCustomer, regularUser);
                }, "Ulozeni zakaznika jako user nevyhodilo UnauthorizedAccessException.");
            });

            RunStep("Customers: Save s neplatnym e-mailem vyhodi ArgumentException", () =>
            {
                ExpectException<ArgumentException>(() =>
                {
                    Customer badEmailCustomer = new Customer();
                    badEmailCustomer.Name = "Spatny Email s.r.o.";
                    badEmailCustomer.Email = "neplatny-email";
                    customersService.Save(badEmailCustomer, adminUser);
                }, "Neplatny e-mail nevyhodil ArgumentException.");
            });

            // 7. DevicesService
            RunStep("Devices: GetOverview vrati zarizeni a pocty oprav", () =>
            {
                List<DeviceOverview> devOverview = devicesService.GetOverview();
                Assert(devOverview.Count == 5, "Ocekavano 5 zarizeni, nalezeno " + devOverview.Count);

                int dev1Repairs = -1;
                int dev4Repairs = -1;
                foreach (DeviceOverview item in devOverview)
                {
                    if (item.Device.Uuid == Device1Uuid)
                    {
                        dev1Repairs = item.RepairCount;
                    }
                    else if (item.Device.Uuid == Device4Uuid)
                    {
                        dev4Repairs = item.RepairCount;
                    }
                }

                Assert(dev1Repairs == 2, "Ocekavany 2 opravy u device1, nalezeno " + dev1Repairs);
                Assert(dev4Repairs == 1, "Ocekavana 1 oprava u device4, nalezeno " + dev4Repairs);
            });

            RunStep("Devices: AddDevice vytvori nove zarizeni", () =>
            {
                Guid addedUuid = devicesService.AddDevice("SM-99999", 1, Project1Uuid, new DateTime(2026, 10, 10), adminUser);
                Assert(addedUuid != Guid.Empty, "AddDevice nevratilo UUID.");

                bool found = false;
                foreach (DeviceOverview item in devicesService.GetOverview())
                {
                    if (item.Device.Uuid == addedUuid && item.Device.SerialNumber == "SM-99999")
                    {
                        found = true;
                        break;
                    }
                }
                Assert(found, "Nove zarizeni nebylo nalezeno v GetOverview.");
            });

            RunStep("Devices: AddDevice duplicita typ+serial vyhodi InvalidOperationException", () =>
            {
                ExpectException<InvalidOperationException>(() =>
                {
                    devicesService.AddDevice("SM-99999", 1, Project1Uuid, new DateTime(2026, 10, 10), adminUser);
                }, "Duplicitni zarizeni nevyhodilo InvalidOperationException.");
            });

            RunStep("Devices: AddDevice neaktivni typ vyhodi ArgumentException", () =>
            {
                ExpectException<ArgumentException>(() =>
                {
                    devicesService.AddDevice("FM-99999", 3, Project1Uuid, new DateTime(2026, 10, 10), adminUser);
                }, "Neaktivni typ zarizeni nevyhodil ArgumentException.");
            });

            RunStep("Devices: nepotvrzena transakce pri mazani vrati zmeny zpet (atomicita)", () =>
            {
                using (IUnitOfWork unitOfWork = factory.Create())
                {
                    unitOfWork.BeginTransaction();
                    DaoFactory daos = new DaoFactory(unitOfWork);
                    daos.CreateRepairDao().DeleteByDeviceId(Device2Uuid);
                    // Zamerne nevolame Commit(), transakce se musi vratit zpet.
                }

                RepairDetails? repairAfterRollback = repairsService.GetDetailById(ClosedRepairUuid);
                List<RepairWork> worksAfterRollback = repairsService.GetWorks(ClosedRepairUuid);
                bool dev2Present = false;
                foreach (DeviceOverview item in devicesService.GetOverview())
                {
                    if (item.Device.Uuid == Device2Uuid)
                    {
                        dev2Present = true;
                        break;
                    }
                }

                Assert(dev2Present, "Zarizeni device2 zmizelo po rollbacku.");
                Assert(repairAfterRollback != null, "Oprava OPR-26-002 nebyla vracena zpet.");
                Assert(worksAfterRollback.Count == 2, "Prace opravy OPR-26-002 nebyly vraceny zpet.");
            });

            RunStep("Devices: DeleteDeviceWithRepairs smaze zarizeni, opravy i prace", () =>
            {
                devicesService.DeleteDeviceWithRepairs(Device1Uuid, adminUser);

                List<DeviceOverview> afterDeleteDevs = devicesService.GetOverview();
                bool dev1StillExists = false;
                foreach (DeviceOverview item in afterDeleteDevs)
                {
                    if (item.Device.Uuid == Device1Uuid)
                    {
                        dev1StillExists = true;
                        break;
                    }
                }
                Assert(!dev1StillExists, "Smazane zarizeni stale existuje v GetOverview.");
                Assert(afterDeleteDevs.Count == 5, "Ocekavano 5 zarizeni po smazani, nalezeno " + afterDeleteDevs.Count);

                RepairDetails? deletedRepair1 = repairsService.GetDetailById(OpenRepairUuid);
                RepairDetails? deletedRepair4 = repairsService.GetDetailById(Device1SecondRepairUuid);
                Assert(deletedRepair1 == null && deletedRepair4 == null, "Smazane opravy stale existuji.");

                List<RepairWork> worksRepair1 = repairsService.GetWorks(OpenRepairUuid);
                List<RepairWork> worksRepair4 = repairsService.GetWorks(Device1SecondRepairUuid);
                Assert(worksRepair1.Count == 0 && worksRepair4.Count == 0, "Prace smazanych oprav stale existuji.");

                List<RepairDetails> remainingRepairs = repairsService.GetOverview();
                Assert(remainingRepairs.Count == 4, "Ocekavano 4 oprav v GetOverview, nalezeno " + remainingRepairs.Count);
                foreach (RepairDetails item in remainingRepairs)
                {
                    Assert(item.Repair.Uuid != OpenRepairUuid && item.Repair.Uuid != Device1SecondRepairUuid,
                        "Smazana oprava zustala v GetOverview.");
                }
            });
        }

        private static Customer? FindCustomer(List<Customer> customers, Guid uuid)
        {
            foreach (Customer customer in customers)
            {
                if (customer.Uuid == uuid)
                {
                    return customer;
                }
            }

            return null;
        }

        private static string FindVisProjektDirectory()
        {
            string? found = SearchUpwardsForVisProjekt(Directory.GetCurrentDirectory());
            if (found != null)
            {
                return found;
            }

            found = SearchUpwardsForVisProjekt(AppContext.BaseDirectory);
            if (found != null)
            {
                return found;
            }

            throw new DirectoryNotFoundException("Slozka 'VIS Projekt' nebyla nalezena nad aktualni ani spusteci slozkou.");
        }

        private static string? SearchUpwardsForVisProjekt(string startPath)
        {
            DirectoryInfo? dir = new DirectoryInfo(startPath);
            while (dir != null)
            {
                if (string.Equals(dir.Name, "VIS Projekt", StringComparison.OrdinalIgnoreCase))
                {
                    return dir.FullName;
                }

                string candidate = Path.Combine(dir.FullName, "VIS Projekt");
                if (Directory.Exists(candidate))
                {
                    return candidate;
                }

                dir = dir.Parent;
            }

            return null;
        }

        private static void RecreateTestDatabase(string masterConnectionString)
        {
            using (SqlConnection conn = new SqlConnection(masterConnectionString))
            {
                conn.Open();
                ExecuteDropDatabaseSql(conn);

                const string createSql = "CREATE DATABASE [" + TestDbName + "];";
                using (SqlCommand cmd = new SqlCommand(createSql, conn))
                {
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private static void DropTestDatabase(string masterConnectionString)
        {
            using (SqlConnection conn = new SqlConnection(masterConnectionString))
            {
                conn.Open();
                ExecuteDropDatabaseSql(conn);
            }
        }

        private static void ExecuteDropDatabaseSql(SqlConnection masterConnection)
        {
            const string dropSql =
                "IF DB_ID(N'" + TestDbName + "') IS NOT NULL " +
                "BEGIN " +
                "  ALTER DATABASE [" + TestDbName + "] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; " +
                "  DROP DATABASE [" + TestDbName + "]; " +
                "END";

            using (SqlCommand cmd = new SqlCommand(dropSql, masterConnection))
            {
                cmd.ExecuteNonQuery();
            }
        }

        private static void ExecuteSqlScript(SqlConnection connection, string filePath, bool replaceUseDb)
        {
            string[] lines = File.ReadAllLines(filePath);
            List<string> currentBatch = new List<string>();

            foreach (string rawLine in lines)
            {
                string trimmed = rawLine.Trim();
                if (string.Equals(trimmed, "GO", StringComparison.OrdinalIgnoreCase))
                {
                    ExecuteBatch(connection, currentBatch);
                    currentBatch.Clear();
                    continue;
                }

                if (replaceUseDb &&
                    (string.Equals(trimmed, "USE VisDb;", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(trimmed, "USE VisDb", StringComparison.OrdinalIgnoreCase)))
                {
                    currentBatch.Add("USE [" + TestDbName + "];");
                    continue;
                }

                currentBatch.Add(rawLine);
            }

            ExecuteBatch(connection, currentBatch);
        }

        private static void ExecuteBatch(SqlConnection connection, List<string> lines)
        {
            string sql = string.Join(Environment.NewLine, lines).Trim();
            if (sql.Length == 0)
            {
                return;
            }

            using (SqlCommand cmd = new SqlCommand(sql, connection))
            {
                cmd.ExecuteNonQuery();
            }
        }

        private static void RunStep(string name, Action action)
        {
            try
            {
                action();
                passedCount++;
                Console.WriteLine("[OK] " + name);
            }
            catch (StepFailedException ex)
            {
                ReportFailure(name, ex.Message);
            }
            catch (Exception ex)
            {
                ReportFailure(name, ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static void ReportFailure(string name, string detail)
        {
            failedCount++;
            Console.WriteLine("[CHYBA] " + name + (string.IsNullOrEmpty(detail) ? "" : " -> " + detail));
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new StepFailedException(message);
            }
        }

        private static void ExpectException<TException>(Action action, string message) where TException : Exception
        {
            try
            {
                action();
            }
            catch (TException)
            {
                return;
            }
            catch (Exception ex)
            {
                throw new StepFailedException(
                    "Ocekavana " + typeof(TException).Name + ", ale vyhozena " + ex.GetType().Name + ": " + ex.Message);
            }

            throw new StepFailedException(message);
        }

        private sealed class StepFailedException : Exception
        {
            public StepFailedException(string message) : base(message)
            {
            }
        }
    }
}
