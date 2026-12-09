using System.Data;
using Microsoft.Data.SqlClient;
using ServisniEvidence.Connections;
using ServisniEvidence.Dao.Interfaces;
using ServisniEvidence.Models;

namespace ServisniEvidence.Dao.Sql
{
    public class CustomerSqlDao : ICustomerDao
    {
        private readonly SqlUnitOfWork unitOfWork;

        public CustomerSqlDao(SqlUnitOfWork unitOfWork)
        {
            this.unitOfWork = unitOfWork;
        }

        public List<Customer> GetAll()
        {
            const string sql =
                "SELECT uuid, name, email, phone, street, town, updatedAt " +
                "FROM dbo.Customers ORDER BY name";

            List<Customer> customers = new List<Customer>();
            unitOfWork.Open();
            using (SqlCommand command = new SqlCommand(sql, unitOfWork.Connection, unitOfWork.Transaction))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    customers.Add(ReadCustomer(reader));
                }
            }

            return customers;
        }

        public Customer? GetById(Guid uuid)
        {
            const string sql =
                "SELECT uuid, name, email, phone, street, town, updatedAt " +
                "FROM dbo.Customers WHERE uuid = @uuid";

            unitOfWork.Open();
            using (SqlCommand command = new SqlCommand(sql, unitOfWork.Connection, unitOfWork.Transaction))
            {
                command.Parameters.Add("@uuid", SqlDbType.UniqueIdentifier).Value = uuid;
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return ReadCustomer(reader);
                    }
                }
            }

            return null;
        }

        public void Insert(Customer customer)
        {
            const string sql =
                "INSERT INTO dbo.Customers (uuid, name, email, phone, street, town, updatedAt) " +
                "VALUES (@uuid, @name, @email, @phone, @street, @town, @updatedAt)";

            customer.UpdatedAt = DateTime.UtcNow;

            unitOfWork.Open();
            using (SqlCommand command = new SqlCommand(sql, unitOfWork.Connection, unitOfWork.Transaction))
            {
                AddCommonParameters(command, customer);
                command.Parameters.Add("@updatedAt", SqlDbType.DateTime2).Value = customer.UpdatedAt;
                command.ExecuteNonQuery();
            }
        }

        public bool Update(Customer customer, DateTime expectedUpdatedAt)
        {
            const string sql =
                "UPDATE dbo.Customers " +
                "SET name = @name, email = @email, phone = @phone, street = @street, town = @town, updatedAt = @updatedAt " +
                "WHERE uuid = @uuid AND updatedAt = @expectedUpdatedAt";

            DateTime newUpdatedAt = DateTime.UtcNow;

            unitOfWork.Open();
            using (SqlCommand command = new SqlCommand(sql, unitOfWork.Connection, unitOfWork.Transaction))
            {
                AddCommonParameters(command, customer);
                command.Parameters.Add("@updatedAt", SqlDbType.DateTime2).Value = newUpdatedAt;
                command.Parameters.Add("@expectedUpdatedAt", SqlDbType.DateTime2).Value = expectedUpdatedAt;

                if (command.ExecuteNonQuery() == 1)
                {
                    customer.UpdatedAt = newUpdatedAt;
                    return true;
                }

                return false;
            }
        }

        private static void AddCommonParameters(SqlCommand command, Customer customer)
        {
            command.Parameters.Add("@uuid", SqlDbType.UniqueIdentifier).Value = customer.Uuid;
            command.Parameters.Add("@name", SqlDbType.NVarChar, 100).Value = customer.Name;
            command.Parameters.Add("@email", SqlDbType.VarChar, 255).Value = ToDbValue(customer.Email);
            command.Parameters.Add("@phone", SqlDbType.VarChar, 20).Value = ToDbValue(customer.Phone);
            command.Parameters.Add("@street", SqlDbType.NVarChar, 100).Value = ToDbValue(customer.Street);
            command.Parameters.Add("@town", SqlDbType.NVarChar, 50).Value = ToDbValue(customer.Town);
        }

        private static Customer ReadCustomer(SqlDataReader reader)
        {
            Customer customer = new Customer();
            customer.Uuid = reader.GetGuid(0);
            customer.Name = reader.GetString(1);
            customer.Email = reader.IsDBNull(2) ? null : reader.GetString(2);
            customer.Phone = reader.IsDBNull(3) ? null : reader.GetString(3);
            customer.Street = reader.IsDBNull(4) ? null : reader.GetString(4);
            customer.Town = reader.IsDBNull(5) ? null : reader.GetString(5);
            customer.UpdatedAt = reader.GetDateTime(6);
            return customer;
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
