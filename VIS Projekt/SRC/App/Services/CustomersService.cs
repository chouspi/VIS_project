using System.Net.Mail;
using ServisniEvidence.Connections;
using ServisniEvidence.Dao;
using ServisniEvidence.Dao.Interfaces;
using ServisniEvidence.Models;

namespace ServisniEvidence.Services
{
    public class CustomersService
    {
        private readonly IUnitOfWorkFactory factory;

        public CustomersService(IUnitOfWorkFactory factory)
        {
            this.factory = factory;
        }

        public static bool CanManageCustomers(User? user)
        {
            return user != null && user.IsAdmin;
        }

        public List<Customer> GetCustomers(User? user)
        {
            RequireAdmin(user);

            using (IUnitOfWork unitOfWork = factory.Create())
            {
                DaoFactory daos = new DaoFactory(unitOfWork);
                return daos.CreateCustomerDao().GetAll();
            }
        }

        public Guid Save(Customer customer, User? user)
        {
            RequireAdmin(user);

            string? name = Clean(customer.Name, 100, "Jméno");
            if (name == null)
            {
                throw new ArgumentException("Zadejte jméno zákazníka.");
            }
            customer.Name = name;

            customer.Email = Clean(customer.Email, 255, "E-mail");
            if (customer.Email != null)
            {
                MailAddress? address;
                if (!MailAddress.TryCreate(customer.Email, out address) || address.Address != customer.Email)
                {
                    throw new ArgumentException("Zadejte platný e-mail.");
                }
            }

            customer.Phone = Clean(customer.Phone, 20, "Telefon");
            customer.Street = Clean(customer.Street, 100, "Ulice");
            customer.Town = Clean(customer.Town, 50, "Město");

            using (IUnitOfWork unitOfWork = factory.Create())
            {
                DaoFactory daos = new DaoFactory(unitOfWork);
                ICustomerDao customerDao = daos.CreateCustomerDao();

                if (customer.Uuid == Guid.Empty)
                {
                    customer.Uuid = Guid.NewGuid();
                    customerDao.Insert(customer);
                }
                else
                {
                    Customer? existing = customerDao.GetById(customer.Uuid);
                    if (existing == null)
                    {
                        throw new InvalidOperationException("Zákazník nebyl nalezen.");
                    }

                    // Optimisticke zamykani proti soubeznym upravam.
                    DateTime expected = customer.UpdatedAt;
                    bool updated = customerDao.Update(customer, expected);
                    if (!updated)
                    {
                        throw new InvalidOperationException("Zákazníka mezitím někdo upravil. Obnovte seznam a otevřete ho znovu.");
                    }
                }

                return customer.Uuid;
            }
        }

        public List<Project> GetProjectsForCustomer(Guid customerUuid, User? user)
        {
            RequireAdmin(user);

            using (IUnitOfWork unitOfWork = factory.Create())
            {
                DaoFactory daos = new DaoFactory(unitOfWork);
                List<Project> result = new List<Project>();
                foreach (Project project in daos.CreateProjectDao().GetAll())
                {
                    if (project.CustomerUuid == customerUuid)
                    {
                        result.Add(project);
                    }
                }

                return result;
            }
        }

        public Guid AddProject(Guid customerUuid, string name, User? user)
        {
            RequireAdmin(user);

            string? cleanedName = Clean(name, 50, "Název projektu");
            if (cleanedName == null)
            {
                throw new ArgumentException("Zadejte název projektu.");
            }

            using (IUnitOfWork unitOfWork = factory.Create())
            {
                DaoFactory daos = new DaoFactory(unitOfWork);
                if (customerUuid == Guid.Empty || daos.CreateCustomerDao().GetById(customerUuid) == null)
                {
                    throw new InvalidOperationException("Zákazník nebyl nalezen.");
                }

                Project project = new Project();
                project.Uuid = Guid.NewGuid();
                project.CustomerUuid = customerUuid;
                project.Name = cleanedName;
                project.Place = null;
                project.StartDate = DateTime.Today;
                project.EndDate = null;

                daos.CreateProjectDao().Insert(project);
                return project.Uuid;
            }
        }

        private static string? Clean(string? value, int maxLength, string fieldName)
        {
            if (value == null)
            {
                return null;
            }

            string trimmed = value.Trim();
            if (trimmed.Length == 0)
            {
                return null;
            }

            if (trimmed.Length > maxLength)
            {
                throw new ArgumentException("Pole " + fieldName + " může mít nejvýše " + maxLength + " znaků.");
            }

            return trimmed;
        }

        private static void RequireAdmin(User? user)
        {
            if (!CanManageCustomers(user))
            {
                throw new UnauthorizedAccessException("Zákazníky může spravovat pouze administrátor.");
            }
        }
    }
}
