using System.IO;

namespace ServisniEvidence.Connections
{
    public class UnitOfWorkFactory : IUnitOfWorkFactory
    {
        private readonly ConnectionConfig config;

        public UnitOfWorkFactory(ConnectionConfig config)
        {
            this.config = config;
        }

        public IUnitOfWork Create()
        {
            return Create(config.Type);
        }

        public IUnitOfWork Create(ConnectionType type)
        {
            if (type == ConnectionType.SQL)
            {
                return new SqlUnitOfWork(config.SqlConnectionString);
            }

            string path = Path.GetFullPath(config.JsonFilePath, AppContext.BaseDirectory);
            return new JsonUnitOfWork(path);
        }
    }
}
