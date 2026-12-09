using ServisniEvidence.Connections;
using ServisniEvidence.Dao;
using ServisniEvidence.Dao.Interfaces;
using ServisniEvidence.Models;

namespace ServisniEvidence.Services
{
    public class DevicesService
    {
        private readonly IUnitOfWorkFactory factory;

        public DevicesService(IUnitOfWorkFactory factory)
        {
            this.factory = factory;
        }

        public static bool CanAddDevice(User? user)
        {
            return user != null && user.IsAdmin;
        }

        public static bool CanDeleteDevice(User? user)
        {
            return user != null && user.IsAdmin;
        }

        public List<DeviceOverview> GetOverview()
        {
            using (IUnitOfWork unitOfWork = factory.Create())
            {
                DaoFactory daos = new DaoFactory(unitOfWork);

                List<Device> devices = daos.CreateDeviceDao().GetAll();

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

                Dictionary<Guid, int> repairCounts = new Dictionary<Guid, int>();
                foreach (Repair repair in daos.CreateRepairDao().GetAll())
                {
                    int count = 0;
                    repairCounts.TryGetValue(repair.DeviceUuid, out count);
                    repairCounts[repair.DeviceUuid] = count + 1;
                }

                List<DeviceOverview> result = new List<DeviceOverview>();
                foreach (Device device in devices)
                {
                    DeviceType? deviceType = null;
                    types.TryGetValue(device.DeviceTypeId, out deviceType);

                    Project? project = null;
                    projects.TryGetValue(device.ProjectUuid, out project);

                    Customer? customer = null;
                    if (project != null)
                    {
                        customers.TryGetValue(project.CustomerUuid, out customer);
                    }

                    int repairCount = 0;
                    repairCounts.TryGetValue(device.Uuid, out repairCount);

                    DeviceOverview overview = new DeviceOverview();
                    overview.Device = device;
                    if (deviceType != null)
                    {
                        overview.TypeName = deviceType.Name;
                    }
                    overview.Project = project;
                    overview.Customer = customer;
                    overview.RepairCount = repairCount;

                    result.Add(overview);
                }

                return result;
            }
        }

        public List<DeviceType> GetActiveDeviceTypes(User? user)
        {
            RequireAdmin(user);

            using (IUnitOfWork unitOfWork = factory.Create())
            {
                DaoFactory daos = new DaoFactory(unitOfWork);
                List<DeviceType> activeTypes = new List<DeviceType>();
                foreach (DeviceType deviceType in daos.CreateDeviceTypeDao().GetAll())
                {
                    if (deviceType.IsActive)
                    {
                        activeTypes.Add(deviceType);
                    }
                }

                return activeTypes;
            }
        }

        public List<Project> GetProjects(User? user)
        {
            RequireAdmin(user);

            using (IUnitOfWork unitOfWork = factory.Create())
            {
                DaoFactory daos = new DaoFactory(unitOfWork);
                return daos.CreateProjectDao().GetAll();
            }
        }

        public Guid AddDevice(string serial, int typeId, Guid projectUuid, DateTime installedAt, User? user)
        {
            RequireAdmin(user);

            string trimmedSerial = serial.Trim();
            if (trimmedSerial.Length < 1 || trimmedSerial.Length > 50)
            {
                throw new ArgumentException("Sériové číslo musí mít 1 až 50 znaků.");
            }

            if (installedAt == DateTime.MinValue)
            {
                throw new ArgumentException("Zadejte datum instalace.");
            }

            using (IUnitOfWork unitOfWork = factory.Create())
            {
                DaoFactory daos = new DaoFactory(unitOfWork);

                DeviceType? deviceType = daos.CreateDeviceTypeDao().GetById(typeId);
                if (deviceType == null || !deviceType.IsActive)
                {
                    throw new ArgumentException("Vyberte typ zařízení.");
                }

                if (projectUuid == Guid.Empty || daos.CreateProjectDao().GetById(projectUuid) == null)
                {
                    throw new ArgumentException("Vyberte projekt.");
                }

                IDeviceDao deviceDao = daos.CreateDeviceDao();
                if (deviceDao.ExistsByTypeAndSerial(typeId, trimmedSerial))
                {
                    throw new InvalidOperationException("Zařízení tohoto typu se stejným sériovým číslem už existuje.");
                }

                Device device = new Device();
                device.Uuid = Guid.NewGuid();
                device.DeviceTypeId = typeId;
                device.ProjectUuid = projectUuid;
                device.SerialNumber = trimmedSerial;
                device.InstalledAt = installedAt.Date;
                device.UpdatedAt = DateTime.UtcNow;

                deviceDao.Insert(device);
                return device.Uuid;
            }
        }

        public void DeleteDeviceWithRepairs(Guid uuid, User? user)
        {
            RequireAdmin(user);

            using (IUnitOfWork unitOfWork = factory.Create())
            {
                unitOfWork.BeginTransaction();
                DaoFactory daos = new DaoFactory(unitOfWork);
                IRepairDao repairDao = daos.CreateRepairDao();
                IDeviceDao deviceDao = daos.CreateDeviceDao();

                // Prace oprav maze v SQL kaskada, v JSON RepairJsonDao.
                repairDao.DeleteByDeviceId(uuid);
                deviceDao.DeleteById(uuid);
                unitOfWork.Commit();
            }
        }

        private static void RequireAdmin(User? user)
        {
            if (!CanAddDevice(user))
            {
                throw new UnauthorizedAccessException("Zařízení může spravovat pouze administrátor.");
            }
        }
    }
}
