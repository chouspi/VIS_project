using System.Text.Json;
using System.Text.Json.Nodes;
using ServisniEvidence.Connections;
using ServisniEvidence.Dao.Interfaces;
using ServisniEvidence.Models;

namespace ServisniEvidence.Dao.Json
{
    public class UserJsonDao : IUserDao
    {
        private readonly JsonUnitOfWork unitOfWork;

        public UserJsonDao(JsonUnitOfWork unitOfWork)
        {
            this.unitOfWork = unitOfWork;
        }

        public User? GetByUsername(string username)
        {
            foreach (User user in Load())
            {
                if (string.Equals(user.Username, username, StringComparison.Ordinal))
                {
                    return user;
                }
            }

            return null;
        }

        private List<User> Load()
        {
            JsonArray array = unitOfWork.GetArray("users");
            return array.Deserialize<List<User>>(JsonUnitOfWork.ReadOptions) ?? new List<User>();
        }
    }
}
