namespace ServisniEvidence.Connections
{
    public interface IUnitOfWorkFactory
    {
        IUnitOfWork Create();
        IUnitOfWork Create(ConnectionType type);
    }
}
