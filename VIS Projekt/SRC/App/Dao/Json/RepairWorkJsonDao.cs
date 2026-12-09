using System.Text.Json;
using System.Text.Json.Nodes;
using ServisniEvidence.Connections;
using ServisniEvidence.Dao.Interfaces;
using ServisniEvidence.Models;

namespace ServisniEvidence.Dao.Json
{
    public class RepairWorkJsonDao : IRepairWorkDao
    {
        private readonly JsonUnitOfWork unitOfWork;

        public RepairWorkJsonDao(JsonUnitOfWork unitOfWork)
        {
            this.unitOfWork = unitOfWork;
        }

        public List<RepairWork> GetByRepairId(Guid repairUuid)
        {
            List<RepairWork> result = new List<RepairWork>();
            foreach (RepairWork work in Load())
            {
                if (work.RepairUuid == repairUuid)
                {
                    result.Add(work);
                }
            }

            return result;
        }

        public void Insert(RepairWork repairWork)
        {
            List<RepairWork> works = Load();
            works.Add(repairWork);
            Store(works);
        }

        public void DeleteByRepairId(Guid repairUuid)
        {
            List<RepairWork> works = Load();
            for (int i = works.Count - 1; i >= 0; i--)
            {
                if (works[i].RepairUuid == repairUuid)
                {
                    works.RemoveAt(i);
                }
            }

            Store(works);
        }

        private List<RepairWork> Load()
        {
            JsonArray array = unitOfWork.GetArray("repairWorks");
            return array.Deserialize<List<RepairWork>>(JsonUnitOfWork.ReadOptions) ?? new List<RepairWork>();
        }

        private void Store(List<RepairWork> works)
        {
            unitOfWork.Document["repairWorks"] = JsonSerializer.SerializeToNode(works, JsonUnitOfWork.WriteOptions);
            unitOfWork.Save();
        }
    }
}
