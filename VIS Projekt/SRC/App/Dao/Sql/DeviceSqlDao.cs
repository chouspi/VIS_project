using System.Data;
using Microsoft.Data.SqlClient;
using ServisniEvidence.Connections;
using ServisniEvidence.Dao.Interfaces;
using ServisniEvidence.Models;

namespace ServisniEvidence.Dao.Sql
{
    public class DeviceSqlDao : IDeviceDao
    {
        private readonly SqlUnitOfWork unitOfWork;

        public DeviceSqlDao(SqlUnitOfWork unitOfWork)
        {
            this.unitOfWork = unitOfWork;
        }

        public List<Device> GetAll()
        {
            const string sql =
                "SELECT uuid, deviceTypeId, projectUuid, serialNumber, installedAt, updatedAt " +
                "FROM dbo.Devices";

            List<Device> devices = new List<Device>();
            unitOfWork.Open();
            using (SqlCommand command = new SqlCommand(sql, unitOfWork.Connection, unitOfWork.Transaction))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    devices.Add(ReadDevice(reader));
                }
            }

            return devices;
        }

        public Device? GetById(Guid uuid)
        {
            const string sql =
                "SELECT uuid, deviceTypeId, projectUuid, serialNumber, installedAt, updatedAt " +
                "FROM dbo.Devices WHERE uuid = @uuid";

            unitOfWork.Open();
            using (SqlCommand command = new SqlCommand(sql, unitOfWork.Connection, unitOfWork.Transaction))
            {
                command.Parameters.Add("@uuid", SqlDbType.UniqueIdentifier).Value = uuid;
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return ReadDevice(reader);
                    }
                }
            }

            return null;
        }

        public bool ExistsByTypeAndSerial(int deviceTypeId, string serialNumber)
        {
            const string sql =
                "SELECT COUNT(1) FROM dbo.Devices " +
                "WHERE deviceTypeId = @deviceTypeId AND serialNumber = @serialNumber";

            unitOfWork.Open();
            using (SqlCommand command = new SqlCommand(sql, unitOfWork.Connection, unitOfWork.Transaction))
            {
                command.Parameters.Add("@deviceTypeId", SqlDbType.Int).Value = deviceTypeId;
                command.Parameters.Add("@serialNumber", SqlDbType.VarChar, 50).Value = serialNumber;
                int count = Convert.ToInt32(command.ExecuteScalar());
                return count > 0;
            }
        }

        public void Insert(Device device)
        {
            const string sql =
                "INSERT INTO dbo.Devices (uuid, deviceTypeId, projectUuid, serialNumber, installedAt, updatedAt) " +
                "VALUES (@uuid, @deviceTypeId, @projectUuid, @serialNumber, @installedAt, @updatedAt)";

            device.UpdatedAt = DateTime.UtcNow;

            unitOfWork.Open();
            using (SqlCommand command = new SqlCommand(sql, unitOfWork.Connection, unitOfWork.Transaction))
            {
                command.Parameters.Add("@uuid", SqlDbType.UniqueIdentifier).Value = device.Uuid;
                command.Parameters.Add("@deviceTypeId", SqlDbType.Int).Value = device.DeviceTypeId;
                command.Parameters.Add("@projectUuid", SqlDbType.UniqueIdentifier).Value = device.ProjectUuid;
                command.Parameters.Add("@serialNumber", SqlDbType.VarChar, 50).Value = device.SerialNumber;
                command.Parameters.Add("@installedAt", SqlDbType.Date).Value = device.InstalledAt;
                command.Parameters.Add("@updatedAt", SqlDbType.DateTime2).Value = device.UpdatedAt;

                try
                {
                    command.ExecuteNonQuery();
                }
                catch (SqlException ex)
                {
                    if (ex.Number == 2601 || ex.Number == 2627)
                    {
                        throw new InvalidOperationException("Zařízení tohoto typu se stejným sériovým číslem už existuje.", ex);
                    }

                    throw;
                }
            }
        }

        public void DeleteById(Guid uuid)
        {
            const string sql = "DELETE FROM dbo.Devices WHERE uuid = @uuid";

            unitOfWork.Open();
            using (SqlCommand command = new SqlCommand(sql, unitOfWork.Connection, unitOfWork.Transaction))
            {
                command.Parameters.Add("@uuid", SqlDbType.UniqueIdentifier).Value = uuid;
                command.ExecuteNonQuery();
            }
        }

        private static Device ReadDevice(SqlDataReader reader)
        {
            Device device = new Device();
            device.Uuid = reader.GetGuid(0);
            device.DeviceTypeId = reader.GetInt32(1);
            device.ProjectUuid = reader.GetGuid(2);
            device.SerialNumber = reader.GetString(3);
            device.InstalledAt = reader.GetDateTime(4);
            device.UpdatedAt = reader.GetDateTime(5);
            return device;
        }
    }
}
