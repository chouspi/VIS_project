using ServisniEvidence.Connections;
using ServisniEvidence.Dao;
using ServisniEvidence.Dao.Interfaces;
using ServisniEvidence.Models;

namespace ServisniEvidence.Services
{
    public class AuthenticationService
    {
        private readonly IUnitOfWorkFactory factory;

        public AuthenticationService(IUnitOfWorkFactory factory)
        {
            this.factory = factory;
        }

        public User? Authenticate(ConnectionType storage, string username, string password)
        {
            username = username.Trim();
            if (username.Length < 1 || username.Length > 50 || password.Length < 1 || password.Length > 100)
            {
                return null;
            }

            using (IUnitOfWork unitOfWork = factory.Create(storage))
            {
                DaoFactory daos = new DaoFactory(unitOfWork);
                IUserDao userDao = daos.CreateUserDao();
                User? user = userDao.GetByUsername(username);

                if (user == null)
                {
                    return null;
                }

                if (!string.Equals(user.Username, username, StringComparison.Ordinal) ||
                    !string.Equals(user.Password, password, StringComparison.Ordinal))
                {
                    return null;
                }

                // Heslo nepredavame dal do aplikace.
                user.Password = "";
                return user;
            }
        }
    }
}
