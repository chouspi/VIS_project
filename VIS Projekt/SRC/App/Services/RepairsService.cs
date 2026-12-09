using ServisniEvidence.Connections;
using ServisniEvidence.Dao;
using ServisniEvidence.Dao.Interfaces;
using ServisniEvidence.Models;

namespace ServisniEvidence.Services
{
    public class RepairsService
    {
        private readonly IUnitOfWorkFactory factory;

        public RepairsService(IUnitOfWorkFactory factory)
        {
            this.factory = factory;
        }

        public static bool CanUnlock(User? user)
        {
            return user != null && user.IsAdmin;
        }

        public List<RepairDetails> GetOverview()
        {
            using (IUnitOfWork unitOfWork = factory.Create())
            {
                DaoFactory daos = new DaoFactory(unitOfWork);

                List<Repair> repairs = daos.CreateRepairDao().GetAll();

                Dictionary<Guid, Device> devices = new Dictionary<Guid, Device>();
                foreach (Device device in daos.CreateDeviceDao().GetAll())
                {
                    devices[device.Uuid] = device;
                }

                Dictionary<int, DeviceType> types = new Dictionary<int, DeviceType>();
                foreach (DeviceType deviceType in daos.CreateDeviceTypeDao().GetAll())
                {
                    types[deviceType.Id] = deviceType;
                }

                Dictionary<Guid, Project> projects = new Dictionary<Guid, Project>();
                foreach (Project project in daos.CreateProjectDao().GetAll())
                {
                    projects[project.Uuid] = project;
                }

                Dictionary<Guid, Customer> customers = new Dictionary<Guid, Customer>();
                foreach (Customer customer in daos.CreateCustomerDao().GetAll())
                {
                    customers[customer.Uuid] = customer;
                }

                List<RepairDetails> result = new List<RepairDetails>();
                foreach (Repair repair in repairs)
                {
                    Device? device = null;
                    devices.TryGetValue(repair.DeviceUuid, out device);

                    DeviceType? deviceType = null;
                    Project? project = null;
                    Customer? customer = null;

                    if (device != null)
                    {
                        types.TryGetValue(device.DeviceTypeId, out deviceType);
                        projects.TryGetValue(device.ProjectUuid, out project);

                        if (project != null)
                        {
                            customers.TryGetValue(project.CustomerUuid, out customer);
                        }
                    }

                    result.Add(BuildDetails(repair, device, deviceType, project, customer));
                }

                return result;
            }
        }

        public RepairDetails? GetDetailById(Guid uuid)
        {
            using (IUnitOfWork unitOfWork = factory.Create())
            {
                DaoFactory daos = new DaoFactory(unitOfWork);

                Repair? repair = daos.CreateRepairDao().GetById(uuid);
                if (repair == null)
                {
                    return null;
                }

                Device? device = daos.CreateDeviceDao().GetById(repair.DeviceUuid);
                DeviceType? deviceType = null;
                Project? project = null;
                Customer? customer = null;

                if (device != null)
                {
                    deviceType = daos.CreateDeviceTypeDao().GetById(device.DeviceTypeId);
                    project = daos.CreateProjectDao().GetById(device.ProjectUuid);

                    if (project != null)
                    {
                        customer = daos.CreateCustomerDao().GetById(project.CustomerUuid);
                    }
                }

                return BuildDetails(repair, device, deviceType, project, customer);
            }
        }

        public List<RepairWork> GetWorks(Guid repairUuid)
        {
            using (IUnitOfWork unitOfWork = factory.Create())
            {
                DaoFactory daos = new DaoFactory(unitOfWork);
                return daos.CreateRepairWorkDao().GetByRepairId(repairUuid);
            }
        }

        public Guid ReceiveRepair(Repair repair)
        {
            string workOrder = repair.WorkOrder.Trim();
            if (workOrder.Length < 1 || workOrder.Length > 20)
            {
                throw new ArgumentException("Číslo zakázky musí mít 1 až 20 znaků.");
            }

            string? fault = null;
            if (repair.Fault != null)
            {
                string trimmedFault = repair.Fault.Trim();
                if (trimmedFault.Length > 500)
                {
                    throw new ArgumentException("Popis závady může mít nejvýše 500 znaků.");
                }

                if (trimmedFault.Length > 0)
                {
                    fault = trimmedFault;
                }
            }

            if (repair.InDate == DateTime.MinValue)
            {
                throw new ArgumentException("Zadejte datum příjmu.");
            }

            using (IUnitOfWork unitOfWork = factory.Create())
            {
                unitOfWork.BeginTransaction();
                DaoFactory daos = new DaoFactory(unitOfWork);
                IDeviceDao deviceDao = daos.CreateDeviceDao();
                IRepairDao repairDao = daos.CreateRepairDao();

                if (repair.DeviceUuid == Guid.Empty || deviceDao.GetById(repair.DeviceUuid) == null)
                {
                    throw new ArgumentException("Vyberte zařízení.");
                }

                if (repairDao.ExistsByWorkOrder(workOrder))
                {
                    throw new InvalidOperationException("Oprava s tímto číslem zakázky už existuje.");
                }

                repair.Uuid = Guid.NewGuid();
                repair.WorkOrder = workOrder;
                repair.Fault = fault;
                repair.InDate = repair.InDate.Date;
                repair.IsClosed = false;
                repair.OutDate = null;

                repairDao.Insert(repair);
                unitOfWork.Commit();
                return repair.Uuid;
            }
        }

        public void AddWork(Guid repairUuid, RepairWork work)
        {
            string description = work.Description.Trim();
            if (description.Length < 1 || description.Length > 200)
            {
                throw new ArgumentException("Popis práce musí mít 1 až 200 znaků.");
            }

            if (work.Hours <= 0)
            {
                throw new ArgumentException("Počet hodin musí být větší než 0.");
            }

            if (work.Price < 0)
            {
                throw new ArgumentException("Cena nesmí být záporná.");
            }

            if (work.DoneAt == DateTime.MinValue)
            {
                throw new ArgumentException("Zadejte datum práce.");
            }

            using (IUnitOfWork unitOfWork = factory.Create())
            {
                DaoFactory daos = new DaoFactory(unitOfWork);
                IRepairDao repairDao = daos.CreateRepairDao();
                Repair? repair = repairDao.GetById(repairUuid);

                if (repair == null)
                {
                    throw new InvalidOperationException("Oprava nebyla nalezena.");
                }

                if (repair.IsClosed)
                {
                    throw new InvalidOperationException("Do uzavřené opravy nelze přidávat práce.");
                }

                work.Uuid = Guid.NewGuid();
                work.RepairUuid = repairUuid;
                work.Description = description;
                work.DoneAt = work.DoneAt.Date;

                IRepairWorkDao workDao = daos.CreateRepairWorkDao();
                workDao.Insert(work);
            }
        }

        public void ChangeStatus(Guid uuid, bool expectedIsClosed, bool close, DateTime? outDate, User? user)
        {
            if (!close)
            {
                RequireAdmin(user);
            }

            using (IUnitOfWork unitOfWork = factory.Create())
            {
                DaoFactory daos = new DaoFactory(unitOfWork);
                IRepairDao repairDao = daos.CreateRepairDao();
                Repair? repair = repairDao.GetById(uuid);

                if (repair == null)
                {
                    throw new InvalidOperationException("Oprava nebyla nalezena.");
                }

                if (repair.IsClosed == close)
                {
                    if (close)
                    {
                        throw new InvalidOperationException("Oprava už je uzavřená.");
                    }

                    throw new InvalidOperationException("Oprava je už otevřená.");
                }

                DateTime? newOutDate = null;
                if (close)
                {
                    if (!outDate.HasValue || outDate.Value.Date < repair.InDate.Date)
                    {
                        throw new ArgumentException("Zadejte datum výdeje stejné nebo pozdější než datum příjmu.");
                    }

                    newOutDate = outDate.Value.Date;
                }

                bool updated = repairDao.SetStatus(uuid, expectedIsClosed, close, newOutDate);
                if (!updated)
                {
                    throw new InvalidOperationException("Opravu mezitím někdo změnil. Obnovte přehled a zkuste to znovu.");
                }
            }
        }

        private static RepairDetails BuildDetails(
            Repair repair,
            Device? device,
            DeviceType? deviceType,
            Project? project,
            Customer? customer)
        {
            RepairDetails details = new RepairDetails();
            details.Repair = repair;

            if (device != null)
            {
                details.DeviceSerialNumber = device.SerialNumber;
                details.DeviceInstalledAt = device.InstalledAt;
            }

            if (deviceType != null)
            {
                details.DeviceTypeName = deviceType.Name;
            }

            if (project != null)
            {
                details.ProjectName = project.Name;
            }

            if (customer != null)
            {
                details.CustomerName = customer.Name;
                details.CustomerEmail = customer.Email;
                details.CustomerTown = customer.Town;
            }

            return details;
        }

        private static void RequireAdmin(User? user)
        {
            if (!CanUnlock(user))
            {
                throw new UnauthorizedAccessException("Uzavřenou opravu může znovu otevřít pouze administrátor.");
            }
        }
    }
}
