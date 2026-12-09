using ServisniEvidence.Connections;
using ServisniEvidence.Dao.Interfaces;
using ServisniEvidence.Dao.Json;
using ServisniEvidence.Dao.Sql;

namespace ServisniEvidence.Dao
{
    public class DaoFactory
    {
        private readonly IUnitOfWork unitOfWork;

        public DaoFactory(IUnitOfWork unitOfWork)
        {
            this.unitOfWork = unitOfWork;
        }

        public ICustomerDao CreateCustomerDao()
        {
            if (unitOfWork is SqlUnitOfWork)
            {
                return new CustomerSqlDao((SqlUnitOfWork)unitOfWork);
            }

            return new CustomerJsonDao((JsonUnitOfWork)unitOfWork);
        }

        public IDeviceDao CreateDeviceDao()
        {
            if (unitOfWork is SqlUnitOfWork)
            {
                return new DeviceSqlDao((SqlUnitOfWork)unitOfWork);
            }

            return new DeviceJsonDao((JsonUnitOfWork)unitOfWork);
        }

        public IDeviceTypeDao CreateDeviceTypeDao()
        {
            if (unitOfWork is SqlUnitOfWork)
            {
                return new DeviceTypeSqlDao((SqlUnitOfWork)unitOfWork);
            }

            return new DeviceTypeJsonDao((JsonUnitOfWork)unitOfWork);
        }

        public IProjectDao CreateProjectDao()
        {
            if (unitOfWork is SqlUnitOfWork)
            {
                return new ProjectSqlDao((SqlUnitOfWork)unitOfWork);
            }

            return new ProjectJsonDao((JsonUnitOfWork)unitOfWork);
        }

        public IRepairDao CreateRepairDao()
        {
            if (unitOfWork is SqlUnitOfWork)
            {
                return new RepairSqlDao((SqlUnitOfWork)unitOfWork);
            }

            return new RepairJsonDao((JsonUnitOfWork)unitOfWork);
        }

        public IRepairWorkDao CreateRepairWorkDao()
        {
            if (unitOfWork is SqlUnitOfWork)
            {
                return new RepairWorkSqlDao((SqlUnitOfWork)unitOfWork);
            }

            return new RepairWorkJsonDao((JsonUnitOfWork)unitOfWork);
        }

        public IUserDao CreateUserDao()
        {
            if (unitOfWork is SqlUnitOfWork)
            {
                return new UserSqlDao((SqlUnitOfWork)unitOfWork);
            }

            return new UserJsonDao((JsonUnitOfWork)unitOfWork);
        }
    }
}
