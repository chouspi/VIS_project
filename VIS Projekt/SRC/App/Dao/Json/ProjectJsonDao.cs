using System.Text.Json;
using System.Text.Json.Nodes;
using ServisniEvidence.Connections;
using ServisniEvidence.Dao.Interfaces;
using ServisniEvidence.Models;

namespace ServisniEvidence.Dao.Json
{
    public class ProjectJsonDao : IProjectDao
    {
        private readonly JsonUnitOfWork unitOfWork;

        public ProjectJsonDao(JsonUnitOfWork unitOfWork)
        {
            this.unitOfWork = unitOfWork;
        }

        public List<Project> GetAll()
        {
            return Load();
        }

        public Project? GetById(Guid uuid)
        {
            foreach (Project project in Load())
            {
                if (project.Uuid == uuid)
                {
                    return project;
                }
            }

            return null;
        }

        private List<Project> Load()
        {
            JsonArray array = unitOfWork.GetArray("projects");
            return array.Deserialize<List<Project>>(JsonUnitOfWork.ReadOptions) ?? new List<Project>();
        }
    }
}
