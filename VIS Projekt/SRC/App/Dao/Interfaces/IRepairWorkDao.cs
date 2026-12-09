using ServisniEvidence.Models;

namespace ServisniEvidence.Dao.Interfaces
{
    public interface IRepairWorkDao
    {
        List<RepairWork> GetByRepairId(Guid repairUuid);
        void Insert(RepairWork repairWork);
        void DeleteByRepairId(Guid repairUuid);
    }
}
