using System.Data;
using Microsoft.Data.SqlClient;
using ServisniEvidence.Connections;
using ServisniEvidence.Dao.Interfaces;
using ServisniEvidence.Models;

namespace ServisniEvidence.Dao.Sql
{
    public class DeviceTypeSqlDao : IDeviceTypeDao
    {
        private readonly SqlUnitOfWork unitOfWork;

        public DeviceTypeSqlDao(SqlUnitOfWork unitOfWork)
        {
            this.unitOfWork = unitOfWork;
        }

        public List<DeviceType> GetAll()
        {
            const string sql =
                "SELECT id, name, manufacturer, model, warrantyMonths, isActive " +
                "FROM dbo.DeviceTypes ORDER BY name";

            List<DeviceType> types = new List<DeviceType>();
            unitOfWork.Open();
            using (SqlCommand command = new SqlCommand(sql, unitOfWork.Connection, unitOfWork.Transaction))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    types.Add(ReadDeviceType(reader));
                }
            }

            return types;
        }

        public DeviceType? GetById(int id)
        {
            const string sql =
                "SELECT id, name, manufacturer, model, warrantyMonths, isActive " +
                "FROM dbo.DeviceTypes WHERE id = @id";

            unitOfWork.Open();
            using (SqlCommand command = new SqlCommand(sql, unitOfWork.Connection, unitOfWork.Transaction))
            {
                command.Parameters.Add("@id", SqlDbType.Int).Value = id;
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return ReadDeviceType(reader);
                    }
                }
            }

            return null;
        }

        private static DeviceType ReadDeviceType(SqlDataReader reader)
        {
            DeviceType deviceType = new DeviceType();
            deviceType.Id = reader.GetInt32(0);
            deviceType.Name = reader.GetString(1);
            deviceType.Manufacturer = reader.GetString(2);
            deviceType.Model = reader.IsDBNull(3) ? null : reader.GetString(3);
            deviceType.WarrantyMonths = reader.GetInt32(4);
            deviceType.IsActive = reader.GetBoolean(5);
            return deviceType;
        }
    }
}
