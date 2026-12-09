using ServisniEvidence.Models;

namespace ServisniEvidence.Dao.Interfaces
{
    public interface IProjectDao
    {
        List<Project> GetAll();
        Project? GetById(Guid uuid);
        void Insert(Project project);
    }
}
