using System.Text.Json;
using System.Text.Json.Nodes;
using ServisniEvidence.Connections;
using ServisniEvidence.Dao.Interfaces;
using ServisniEvidence.Models;

namespace ServisniEvidence.Dao.Json
{
    public class CustomerJsonDao : ICustomerDao
    {
        private readonly JsonUnitOfWork unitOfWork;

        public CustomerJsonDao(JsonUnitOfWork unitOfWork)
        {
            this.unitOfWork = unitOfWork;
        }

        public List<Customer> GetAll()
        {
            return Load();
        }

        public Customer? GetById(Guid uuid)
        {
            foreach (Customer customer in Load())
            {
                if (customer.Uuid == uuid)
                {
                    return customer;
                }
            }

            return null;
        }

        public void Insert(Customer customer)
        {
            customer.UpdatedAt = DateTime.UtcNow;

            List<Customer> customers = Load();
            customers.Add(customer);
            Store(customers);
        }

        public bool Update(Customer customer, DateTime expectedUpdatedAt)
        {
            List<Customer> customers = Load();
            for (int i = 0; i < customers.Count; i++)
            {
                if (customers[i].Uuid != customer.Uuid)
                {
                    continue;
                }

                if (customers[i].UpdatedAt != expectedUpdatedAt)
                {
                    return false;
                }

                customer.UpdatedAt = DateTime.UtcNow;
                customers[i] = customer;
                Store(customers);
                return true;
            }

            return false;
        }

        private List<Customer> Load()
        {
            JsonArray array = unitOfWork.GetArray("customers");
            return array.Deserialize<List<Customer>>(JsonUnitOfWork.ReadOptions) ?? new List<Customer>();
        }

        private void Store(List<Customer> customers)
        {
            unitOfWork.Document["customers"] = JsonSerializer.SerializeToNode(customers, JsonUnitOfWork.WriteOptions);
            unitOfWork.Save();
        }
    }
}
