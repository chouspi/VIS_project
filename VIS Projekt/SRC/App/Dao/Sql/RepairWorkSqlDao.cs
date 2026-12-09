using System.Data;
using Microsoft.Data.SqlClient;
using ServisniEvidence.Connections;
using ServisniEvidence.Dao.Interfaces;
using ServisniEvidence.Models;

namespace ServisniEvidence.Dao.Sql
{
    public class RepairWorkSqlDao : IRepairWorkDao
    {
        private readonly SqlUnitOfWork unitOfWork;

        public RepairWorkSqlDao(SqlUnitOfWork unitOfWork)
        {
            this.unitOfWork = unitOfWork;
        }

        public List<RepairWork> GetByRepairId(Guid repairUuid)
        {
            const string sql =
                "SELECT uuid, repairUuid, description, hours, price, doneAt " +
                "FROM dbo.RepairWorks WHERE repairUuid = @repairUuid ORDER BY doneAt";

            List<RepairWork> works = new List<RepairWork>();
            unitOfWork.Open();
            using (SqlCommand command = new SqlCommand(sql, unitOfWork.Connection, unitOfWork.Transaction))
            {
                command.Parameters.Add("@repairUuid", SqlDbType.UniqueIdentifier).Value = repairUuid;
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        works.Add(ReadRepairWork(reader));
                    }
                }
            }

            return works;
        }

        public void Insert(RepairWork repairWork)
        {
            const string sql =
                "INSERT INTO dbo.RepairWorks (uuid, repairUuid, description, hours, price, doneAt) " +
                "VALUES (@uuid, @repairUuid, @description, @hours, @price, @doneAt)";

            unitOfWork.Open();
            using (SqlCommand command = new SqlCommand(sql, unitOfWork.Connection, unitOfWork.Transaction))
            {
                command.Parameters.Add("@uuid", SqlDbType.UniqueIdentifier).Value = repairWork.Uuid;
                command.Parameters.Add("@repairUuid", SqlDbType.UniqueIdentifier).Value = repairWork.RepairUuid;
                command.Parameters.Add("@description", SqlDbType.NVarChar, 200).Value = repairWork.Description;

                SqlParameter hoursParam = command.Parameters.Add("@hours", SqlDbType.Decimal);
                hoursParam.Precision = 5;
                hoursParam.Scale = 2;
                hoursParam.Value = repairWork.Hours;

                SqlParameter priceParam = command.Parameters.Add("@price", SqlDbType.Decimal);
                priceParam.Precision = 10;
                priceParam.Scale = 2;
                priceParam.Value = repairWork.Price;

                command.Parameters.Add("@doneAt", SqlDbType.Date).Value = repairWork.DoneAt;
                command.ExecuteNonQuery();
            }
        }

        public void DeleteByRepairId(Guid repairUuid)
        {
            const string sql = "DELETE FROM dbo.RepairWorks WHERE repairUuid = @repairUuid";

            unitOfWork.Open();
            using (SqlCommand command = new SqlCommand(sql, unitOfWork.Connection, unitOfWork.Transaction))
            {
                command.Parameters.Add("@repairUuid", SqlDbType.UniqueIdentifier).Value = repairUuid;
                command.ExecuteNonQuery();
            }
        }

        private static RepairWork ReadRepairWork(SqlDataReader reader)
        {
            RepairWork work = new RepairWork();
            work.Uuid = reader.GetGuid(0);
            work.RepairUuid = reader.GetGuid(1);
            work.Description = reader.GetString(2);
            work.Hours = reader.GetDecimal(3);
            work.Price = reader.GetDecimal(4);
            work.DoneAt = reader.GetDateTime(5);
            return work;
        }
    }
}
