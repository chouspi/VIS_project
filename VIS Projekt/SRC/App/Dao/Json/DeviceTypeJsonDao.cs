using System.Text.Json;
using System.Text.Json.Nodes;
using ServisniEvidence.Connections;
using ServisniEvidence.Dao.Interfaces;
using ServisniEvidence.Models;

namespace ServisniEvidence.Dao.Json
{
    public class DeviceTypeJsonDao : IDeviceTypeDao
    {
        private readonly JsonUnitOfWork unitOfWork;

        public DeviceTypeJsonDao(JsonUnitOfWork unitOfWork)
        {
            this.unitOfWork = unitOfWork;
        }

        public List<DeviceType> GetAll()
        {
            return Load();
        }

        public DeviceType? GetById(int id)
        {
            foreach (DeviceType deviceType in Load())
            {
                if (deviceType.Id == id)
                {
                    return deviceType;
                }
            }

            return null;
        }

        private List<DeviceType> Load()
        {
            JsonArray array = unitOfWork.GetArray("deviceTypes");
            return array.Deserialize<List<DeviceType>>(JsonUnitOfWork.ReadOptions) ?? new List<DeviceType>();
        }
    }
}
