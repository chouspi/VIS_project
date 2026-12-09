using System.Data;
using Microsoft.Data.SqlClient;
using ServisniEvidence.Connections;
using ServisniEvidence.Dao.Interfaces;
using ServisniEvidence.Models;

namespace ServisniEvidence.Dao.Sql
{
    public class UserSqlDao : IUserDao
    {
        private readonly SqlUnitOfWork unitOfWork;

        public UserSqlDao(SqlUnitOfWork unitOfWork)
        {
            this.unitOfWork = unitOfWork;
        }

        public User? GetByUsername(string username)
        {
            const string sql =
                "SELECT id, username, password, firstName, lastName, isAdmin " +
                "FROM dbo.Users WHERE username = @username";

            unitOfWork.Open();
            using (SqlCommand command = new SqlCommand(sql, unitOfWork.Connection, unitOfWork.Transaction))
            {
                command.Parameters.Add("@username", SqlDbType.NVarChar, 50).Value = username;
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return null;
                    }

                    User user = new User();
                    user.Id = reader.GetInt32(0);
                    user.Username = reader.GetString(1);
                    user.Password = reader.GetString(2);
                    user.FirstName = reader.GetString(3);
                    user.LastName = reader.GetString(4);
                    user.IsAdmin = reader.GetBoolean(5);

                    // Kontrola presne shody velikosti pismen nezavisle na kolaci SQL Serveru.
                    if (!string.Equals(user.Username, username, StringComparison.Ordinal))
                    {
                        return null;
                    }

                    return user;
                }
            }
        }
    }
}
