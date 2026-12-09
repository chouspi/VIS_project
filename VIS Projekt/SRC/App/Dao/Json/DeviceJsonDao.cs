using System.Text.Json;
using System.Text.Json.Nodes;
using ServisniEvidence.Connections;
using ServisniEvidence.Dao.Interfaces;
using ServisniEvidence.Models;

namespace ServisniEvidence.Dao.Json
{
    public class DeviceJsonDao : IDeviceDao
    {
        private readonly JsonUnitOfWork unitOfWork;

        public DeviceJsonDao(JsonUnitOfWork unitOfWork)
        {
            this.unitOfWork = unitOfWork;
        }

        public List<Device> GetAll()
        {
            return Load();
        }

        public Device? GetById(Guid uuid)
        {
            foreach (Device device in Load())
            {
                if (device.Uuid == uuid)
                {
                    return device;
                }
            }

            return null;
        }

        public bool ExistsByTypeAndSerial(int deviceTypeId, string serialNumber)
        {
            foreach (Device device in Load())
            {
                if (device.DeviceTypeId == deviceTypeId &&
                    string.Equals(device.SerialNumber, serialNumber, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public void Insert(Device device)
        {
            if (ExistsByTypeAndSerial(device.DeviceTypeId, device.SerialNumber))
            {
                throw new InvalidOperationException("Zařízení tohoto typu se stejným sériovým číslem už existuje.");
            }

            device.UpdatedAt = DateTime.UtcNow;

            List<Device> devices = Load();
            devices.Add(device);
            Store(devices);
        }

        public void DeleteById(Guid uuid)
        {
            List<Device> devices = Load();
            for (int i = devices.Count - 1; i >= 0; i--)
            {
                if (devices[i].Uuid == uuid)
                {
                    devices.RemoveAt(i);
                }
            }

            Store(devices);
        }

        private List<Device> Load()
        {
            JsonArray array = unitOfWork.GetArray("devices");
            return array.Deserialize<List<Device>>(JsonUnitOfWork.ReadOptions) ?? new List<Device>();
        }

        private void Store(List<Device> devices)
        {
            unitOfWork.Document["devices"] = JsonSerializer.SerializeToNode(devices, JsonUnitOfWork.WriteOptions);
            unitOfWork.Save();
        }
    }
}
