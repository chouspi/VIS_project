using ServisniEvidence.Models;

namespace ServisniEvidence.Dao.Interfaces
{
    public interface IDeviceTypeDao
    {
        List<DeviceType> GetAll();
        DeviceType? GetById(int id);
    }
}
