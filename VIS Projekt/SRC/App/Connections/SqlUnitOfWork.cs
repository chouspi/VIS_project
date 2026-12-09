using System.Data;
using Microsoft.Data.SqlClient;

namespace ServisniEvidence.Connections
{
    public class SqlUnitOfWork : IUnitOfWork
    {
        private bool disposed;

        public SqlConnection Connection { get; }
        public SqlTransaction? Transaction { get; private set; }

        public SqlUnitOfWork(string connectionString)
        {
            Connection = new SqlConnection(connectionString);
        }

        public void Open()
        {
            if (Connection.State == ConnectionState.Closed)
            {
                Connection.Open();
            }
        }

        public void BeginTransaction()
        {
            Open();
            Transaction = Connection.BeginTransaction();
        }

        public void Commit()
        {
            if (Transaction != null)
            {
                Transaction.Commit();
                Transaction.Dispose();
                Transaction = null;
            }
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;

            // Nepotvrzena transakce se pri uvolneni sama vrati zpet (rollback).
            if (Transaction != null)
            {
                Transaction.Dispose();
                Transaction = null;
            }

            Connection.Dispose();
        }
    }
}
