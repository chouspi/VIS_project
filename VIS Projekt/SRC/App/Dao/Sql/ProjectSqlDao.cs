using System.Data;
using Microsoft.Data.SqlClient;
using ServisniEvidence.Connections;
using ServisniEvidence.Dao.Interfaces;
using ServisniEvidence.Models;

namespace ServisniEvidence.Dao.Sql
{
    public class ProjectSqlDao : IProjectDao
    {
        private readonly SqlUnitOfWork unitOfWork;

        public ProjectSqlDao(SqlUnitOfWork unitOfWork)
        {
            this.unitOfWork = unitOfWork;
        }

        public List<Project> GetAll()
        {
            const string sql =
                "SELECT uuid, customerUuid, name, place, startDate, endDate " +
                "FROM dbo.Projects ORDER BY name";

            List<Project> projects = new List<Project>();
            unitOfWork.Open();
            using (SqlCommand command = new SqlCommand(sql, unitOfWork.Connection, unitOfWork.Transaction))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    projects.Add(ReadProject(reader));
                }
            }

            return projects;
        }

        public Project? GetById(Guid uuid)
        {
            const string sql =
                "SELECT uuid, customerUuid, name, place, startDate, endDate " +
                "FROM dbo.Projects WHERE uuid = @uuid";

            unitOfWork.Open();
            using (SqlCommand command = new SqlCommand(sql, unitOfWork.Connection, unitOfWork.Transaction))
            {
                command.Parameters.Add("@uuid", SqlDbType.UniqueIdentifier).Value = uuid;
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return ReadProject(reader);
                    }
                }
            }

            return null;
        }

        public void Insert(Project project)
        {
            const string sql =
                "INSERT INTO dbo.Projects (uuid, customerUuid, name, place, startDate, endDate) " +
                "VALUES (@uuid, @customerUuid, @name, @place, @startDate, @endDate)";

            unitOfWork.Open();
            using (SqlCommand command = new SqlCommand(sql, unitOfWork.Connection, unitOfWork.Transaction))
            {
                command.Parameters.Add("@uuid", SqlDbType.UniqueIdentifier).Value = project.Uuid;
                command.Parameters.Add("@customerUuid", SqlDbType.UniqueIdentifier).Value = project.CustomerUuid;
                command.Parameters.Add("@name", SqlDbType.NVarChar, 50).Value = project.Name;
                command.Parameters.Add("@place", SqlDbType.NVarChar, 100).Value = (object?)project.Place ?? DBNull.Value;
                command.Parameters.Add("@startDate", SqlDbType.Date).Value = project.StartDate.Date;
                command.Parameters.Add("@endDate", SqlDbType.Date).Value = project.EndDate.HasValue ? project.EndDate.Value.Date : DBNull.Value;
                command.ExecuteNonQuery();
            }
        }

        private static Project ReadProject(SqlDataReader reader)
        {
            Project project = new Project();
            project.Uuid = reader.GetGuid(0);
            project.CustomerUuid = reader.GetGuid(1);
            project.Name = reader.GetString(2);
            project.Place = reader.IsDBNull(3) ? null : reader.GetString(3);
            project.StartDate = reader.GetDateTime(4);
            project.EndDate = reader.IsDBNull(5) ? null : reader.GetDateTime(5);
            return project;
        }
    }
}
