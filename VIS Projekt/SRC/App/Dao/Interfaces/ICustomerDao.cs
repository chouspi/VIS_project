using ServisniEvidence.Models;

namespace ServisniEvidence.Dao.Interfaces
{
    public interface ICustomerDao
    {
        List<Customer> GetAll();
        Customer? GetById(Guid uuid);
        void Insert(Customer customer);
        bool Update(Customer customer, DateTime expectedUpdatedAt);
    }
}
