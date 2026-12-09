using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;
using ServisniEvidence.Connections;
using ServisniEvidence.Dao.Models;

namespace ServisniEvidence.Dao.Mappers
{
    public static class RepairDataMapper
    {
        public static RepairData FromSql(SqlDataReader reader)
        {
            RepairData repair = new RepairData();
            repair.Uuid = (Guid)reader["uuid"];
            repair.DeviceUuid = (Guid)reader["deviceUuid"];
            repair.WorkOrder = (string)reader["workOrder"];
            repair.Fault = reader["fault"] as string;
            repair.InDate = (DateTime)reader["inDate"];
            repair.OutDate = reader["outDate"] as DateTime?;
            repair.IsClosed = (bool)reader["isClosed"];
            return repair;
        }

        public static RepairData FromJson(JsonNode? node)
        {
            RepairData? repair = node.Deserialize<RepairData>(JsonUnitOfWork.ReadOptions);
            if (repair == null)
            {
                throw new JsonException("Neplatný záznam opravy v JSON.");
            }

            return repair;
        }

        public static JsonNode ToJson(RepairData repair)
        {
            JsonNode? node = JsonSerializer.SerializeToNode(repair, JsonUnitOfWork.WriteOptions);
            if (node == null)
            {
                throw new JsonException("Nepodařilo se převést opravu do JSON.");
            }

            return node;
        }
    }
}
