using System.Text.Json;
using System.Text.Json.Nodes;
using ServisniEvidence.Connections;
using ServisniEvidence.Dao.Interfaces;
using ServisniEvidence.Models;

namespace ServisniEvidence.Dao.Json
{
    public class RepairJsonDao : IRepairDao
    {
        private readonly JsonUnitOfWork unitOfWork;

        public RepairJsonDao(JsonUnitOfWork unitOfWork)
        {
            this.unitOfWork = unitOfWork;
        }

        public List<Repair> GetAll()
        {
            return Load();
        }

        public Repair? GetById(Guid uuid)
        {
            foreach (Repair repair in Load())
            {
                if (repair.Uuid == uuid)
                {
                    return repair;
                }
            }

            return null;
        }

        public List<Repair> GetByDeviceId(Guid deviceUuid)
        {
            List<Repair> result = new List<Repair>();
            foreach (Repair repair in Load())
            {
                if (repair.DeviceUuid == deviceUuid)
                {
                    result.Add(repair);
                }
            }

            return result;
        }

        public bool ExistsByWorkOrder(string workOrder)
        {
            foreach (Repair repair in Load())
            {
                if (string.Equals(repair.WorkOrder, workOrder, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public void Insert(Repair repair)
        {
            if (ExistsByWorkOrder(repair.WorkOrder))
            {
                throw new InvalidOperationException("Oprava s tímto číslem zakázky už existuje.");
            }

            List<Repair> repairs = Load();
            repairs.Add(repair);
            Store(repairs);
        }

        public bool SetStatus(Guid uuid, bool expectedIsClosed, bool isClosed, DateTime? outDate)
        {
            List<Repair> repairs = Load();
            for (int i = 0; i < repairs.Count; i++)
            {
                if (repairs[i].Uuid != uuid)
                {
                    continue;
                }

                if (repairs[i].IsClosed != expectedIsClosed)
                {
                    return false;
                }

                repairs[i].IsClosed = isClosed;
                repairs[i].OutDate = outDate;
                Store(repairs);
                return true;
            }

            return false;
        }

        public void DeleteByDeviceId(Guid deviceUuid)
        {
            List<Guid> deletedRepairIds = new List<Guid>();
            List<Repair> repairs = Load();

            for (int i = repairs.Count - 1; i >= 0; i--)
            {
                if (repairs[i].DeviceUuid == deviceUuid)
                {
                    deletedRepairIds.Add(repairs[i].Uuid);
                    repairs.RemoveAt(i);
                }
            }

            // V SQL maze prace kaskada, v JSON je odstranime rucne.
            List<RepairWork> works = LoadRepairWorks();
            for (int i = works.Count - 1; i >= 0; i--)
            {
                if (deletedRepairIds.Contains(works[i].RepairUuid))
                {
                    works.RemoveAt(i);
                }
            }

            StoreRepairWorks(works);
            Store(repairs);
        }

        private List<Repair> Load()
        {
            JsonArray array = unitOfWork.GetArray("repairs");
            return array.Deserialize<List<Repair>>(JsonUnitOfWork.ReadOptions) ?? new List<Repair>();
        }

        private void Store(List<Repair> repairs)
        {
            unitOfWork.Document["repairs"] = JsonSerializer.SerializeToNode(repairs, JsonUnitOfWork.WriteOptions);
            unitOfWork.Save();
        }

        private List<RepairWork> LoadRepairWorks()
        {
            JsonArray array = unitOfWork.GetArray("repairWorks");
            return array.Deserialize<List<RepairWork>>(JsonUnitOfWork.ReadOptions) ?? new List<RepairWork>();
        }

        private void StoreRepairWorks(List<RepairWork> works)
        {
            unitOfWork.Document["repairWorks"] = JsonSerializer.SerializeToNode(works, JsonUnitOfWork.WriteOptions);
        }
    }
}
