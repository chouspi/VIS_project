using ServisniEvidence.Models;

namespace ServisniEvidence.Dao.Interfaces
{
    public interface IRepairDao
    {
        List<Repair> GetAll();
        Repair? GetById(Guid uuid);
        List<Repair> GetByDeviceId(Guid deviceUuid);
        bool ExistsByWorkOrder(string workOrder);
        void Insert(Repair repair);
        bool SetStatus(Guid uuid, bool expectedIsClosed, bool isClosed, DateTime? outDate);
        void DeleteByDeviceId(Guid deviceUuid);
    }
}
