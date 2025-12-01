using System;
using System.Threading.Tasks;
using Npgsql;

namespace OvrikaStokTakip.DAL
{
    /// <summary>
    /// Unit of Work implementation using PostgreSQL transactions
    /// </summary>
    public class UnitOfWork : IUnitOfWork
    {
        private NpgsqlConnection? _connection;
        private NpgsqlTransaction? _transaction;
        private bool _disposed = false;

        public bool HasActiveTransaction => _transaction != null;

        public async Task BeginTransactionAsync()
        {
            if (_transaction != null)
            {
                throw new InvalidOperationException("A transaction is already active.");
            }

            _connection = DatabaseConnection.CreateConnection();
            await _connection.OpenAsync().ConfigureAwait(false);
            _transaction = await _connection.BeginTransactionAsync().ConfigureAwait(false);
        }

        public async Task CommitTransactionAsync()
        {
            if (_transaction == null)
            {
                throw new InvalidOperationException("No active transaction to commit.");
            }

            try
            {
                await _transaction.CommitAsync().ConfigureAwait(false);
            }
            finally
            {
                await CleanupAsync().ConfigureAwait(false);
            }
        }

        public async Task RollbackTransactionAsync()
        {
            if (_transaction == null)
            {
                return; // Nothing to rollback
            }

            try
            {
                await _transaction.RollbackAsync().ConfigureAwait(false);
            }
            finally
            {
                await CleanupAsync().ConfigureAwait(false);
            }
        }

        private async Task CleanupAsync()
        {
            if (_transaction != null)
            {
                await _transaction.DisposeAsync().ConfigureAwait(false);
                _transaction = null;
            }

            if (_connection != null)
            {
                await _connection.CloseAsync().ConfigureAwait(false);
                await _connection.DisposeAsync().ConfigureAwait(false);
                _connection = null;
            }
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                if (_transaction != null)
                {
                    _transaction.Rollback();
                    _transaction.Dispose();
                }

                if (_connection != null)
                {
                    _connection.Close();
                    _connection.Dispose();
                }

                _disposed = true;
            }
        }
    }
}

