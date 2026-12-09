using System.Data;
using Microsoft.Data.SqlClient;
using ServisniEvidence.Connections;
using ServisniEvidence.Dao.Interfaces;
using ServisniEvidence.Models;

namespace ServisniEvidence.Dao.Sql
{
    public class RepairSqlDao : IRepairDao
    {
        private readonly SqlUnitOfWork unitOfWork;

        public RepairSqlDao(SqlUnitOfWork unitOfWork)
        {
            this.unitOfWork = unitOfWork;
        }

        public List<Repair> GetAll()
        {
            const string sql =
                "SELECT uuid, deviceUuid, workOrder, fault, inDate, outDate, isClosed " +
                "FROM dbo.Repairs ORDER BY inDate DESC";

            List<Repair> repairs = new List<Repair>();
            unitOfWork.Open();
            using (SqlCommand command = new SqlCommand(sql, unitOfWork.Connection, unitOfWork.Transaction))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    repairs.Add(ReadRepair(reader));
                }
            }

            return repairs;
        }

        public Repair? GetById(Guid uuid)
        {
            const string sql =
                "SELECT uuid, deviceUuid, workOrder, fault, inDate, outDate, isClosed " +
                "FROM dbo.Repairs WHERE uuid = @uuid";

            unitOfWork.Open();
            using (SqlCommand command = new SqlCommand(sql, unitOfWork.Connection, unitOfWork.Transaction))
            {
                command.Parameters.Add("@uuid", SqlDbType.UniqueIdentifier).Value = uuid;
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return ReadRepair(reader);
                    }
                }
            }

            return null;
        }

        public List<Repair> GetByDeviceId(Guid deviceUuid)
        {
            const string sql =
                "SELECT uuid, deviceUuid, workOrder, fault, inDate, outDate, isClosed " +
                "FROM dbo.Repairs WHERE deviceUuid = @deviceUuid ORDER BY inDate DESC";

            List<Repair> repairs = new List<Repair>();
            unitOfWork.Open();
            using (SqlCommand command = new SqlCommand(sql, unitOfWork.Connection, unitOfWork.Transaction))
            {
                command.Parameters.Add("@deviceUuid", SqlDbType.UniqueIdentifier).Value = deviceUuid;
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        repairs.Add(ReadRepair(reader));
                    }
                }
            }

            return repairs;
        }

        public bool ExistsByWorkOrder(string workOrder)
        {
            const string sql = "SELECT COUNT(1) FROM dbo.Repairs WHERE workOrder = @workOrder";

            unitOfWork.Open();
            using (SqlCommand command = new SqlCommand(sql, unitOfWork.Connection, unitOfWork.Transaction))
            {
                command.Parameters.Add("@workOrder", SqlDbType.VarChar, 20).Value = workOrder;
                int count = Convert.ToInt32(command.ExecuteScalar());
                return count > 0;
            }
        }

        public void Insert(Repair repair)
        {
            const string sql =
                "INSERT INTO dbo.Repairs (uuid, deviceUuid, workOrder, fault, inDate, outDate, isClosed) " +
                "VALUES (@uuid, @deviceUuid, @workOrder, @fault, @inDate, @outDate, @isClosed)";

            unitOfWork.Open();
            using (SqlCommand command = new SqlCommand(sql, unitOfWork.Connection, unitOfWork.Transaction))
            {
                command.Parameters.Add("@uuid", SqlDbType.UniqueIdentifier).Value = repair.Uuid;
                command.Parameters.Add("@deviceUuid", SqlDbType.UniqueIdentifier).Value = repair.DeviceUuid;
                command.Parameters.Add("@workOrder", SqlDbType.VarChar, 20).Value = repair.WorkOrder;
                command.Parameters.Add("@fault", SqlDbType.NVarChar, 500).Value = ToDbValue(repair.Fault);
                command.Parameters.Add("@inDate", SqlDbType.Date).Value = repair.InDate;
                command.Parameters.Add("@outDate", SqlDbType.Date).Value = ToDbValue(repair.OutDate);
                command.Parameters.Add("@isClosed", SqlDbType.Bit).Value = repair.IsClosed;

                try
                {
                    command.ExecuteNonQuery();
                }
                catch (SqlException ex)
                {
                    if (ex.Number == 2601 || ex.Number == 2627)
                    {
                        throw new InvalidOperationException("Oprava s tímto číslem zakázky už existuje.", ex);
                    }

                    throw;
                }
            }
        }

        public bool SetStatus(Guid uuid, bool expectedIsClosed, bool isClosed, DateTime? outDate)
        {
            const string sql =
                "UPDATE dbo.Repairs " +
                "SET isClosed = @isClosed, outDate = @outDate " +
                "WHERE uuid = @uuid AND isClosed = @expectedIsClosed";

            unitOfWork.Open();
            using (SqlCommand command = new SqlCommand(sql, unitOfWork.Connection, unitOfWork.Transaction))
            {
                command.Parameters.Add("@uuid", SqlDbType.UniqueIdentifier).Value = uuid;
                command.Parameters.Add("@expectedIsClosed", SqlDbType.Bit).Value = expectedIsClosed;
                command.Parameters.Add("@isClosed", SqlDbType.Bit).Value = isClosed;
                command.Parameters.Add("@outDate", SqlDbType.Date).Value = ToDbValue(outDate);

                return command.ExecuteNonQuery() == 1;
            }
        }

        public void DeleteByDeviceId(Guid deviceUuid)
        {
            const string sql = "DELETE FROM dbo.Repairs WHERE deviceUuid = @deviceUuid";

            unitOfWork.Open();
            using (SqlCommand command = new SqlCommand(sql, unitOfWork.Connection, unitOfWork.Transaction))
            {
                command.Parameters.Add("@deviceUuid", SqlDbType.UniqueIdentifier).Value = deviceUuid;
                command.ExecuteNonQuery();
            }
        }

        private static Repair ReadRepair(SqlDataReader reader)
        {
            Repair repair = new Repair();
            repair.Uuid = reader.GetGuid(0);
            repair.DeviceUuid = reader.GetGuid(1);
            repair.WorkOrder = reader.GetString(2);
            repair.Fault = reader.IsDBNull(3) ? null : reader.GetString(3);
            repair.InDate = reader.GetDateTime(4);
            repair.OutDate = reader.IsDBNull(5) ? null : reader.GetDateTime(5);
            repair.IsClosed = reader.GetBoolean(6);
            return repair;
        }

        private static object ToDbValue(object? value)
        {
            if (value == null)
            {
                return DBNull.Value;
            }

            return value;
        }
    }
}
