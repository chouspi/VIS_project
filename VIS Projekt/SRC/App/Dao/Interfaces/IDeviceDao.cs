using ServisniEvidence.Models;

namespace ServisniEvidence.Dao.Interfaces
{
    public interface IDeviceDao
    {
        List<Device> GetAll();
        Device? GetById(Guid uuid);
        bool ExistsByTypeAndSerial(int deviceTypeId, string serialNumber);
        void Insert(Device device);
        void DeleteById(Guid uuid);
    }
}
