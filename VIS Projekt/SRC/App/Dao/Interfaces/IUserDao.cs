using ServisniEvidence.Models;

namespace ServisniEvidence.Dao.Interfaces
{
    public interface IUserDao
    {
        User? GetByUsername(string username);
    }
}
