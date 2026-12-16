using JobHub.Application.Common.Interfaces;
using JobHub.Domain.Common;
using Microsoft.EntityFrameworkCore.Storage;

namespace JobHub.Infrastructure.Persistence;

internal sealed class UnitOfWork(
    ApplicationDbContext dbContext,
    IDomainEventDispatcher domainEventDispatcher) : IUnitOfWork
{
    public async Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken)
    {
        var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        return new UnitOfWorkTransaction(dbContext, domainEventDispatcher, transaction);
    }

    private sealed class UnitOfWorkTransaction(
        ApplicationDbContext dbContext,
        IDomainEventDispatcher domainEventDispatcher,
        IDbContextTransaction transaction) : IUnitOfWorkTransaction
    {
        private bool _completed;
        private bool _disposed;

        public async Task CommitAsync(CancellationToken cancellationToken)
        {
            if (_completed)
            {
                throw new InvalidOperationException("The transaction has already completed.");
            }

            var entitiesWithEvents = dbContext.ChangeTracker.Entries<BaseEntity>()
                .Select(entry => entry.Entity)
                .Where(entity => entity.DomainEvents.Count != 0)
                .ToArray();
            var pendingEvents = entitiesWithEvents
                .SelectMany(entity => entity.DomainEvents.Select(domainEvent => (entity, domainEvent)))
                .ToArray();

            foreach (var pendingEvent in pendingEvents)
            {
                await domainEventDispatcher.DispatchAsync(pendingEvent.domainEvent, cancellationToken);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            _completed = true;
            await DisposeTransactionAsync();

            foreach (var entity in entitiesWithEvents)
            {
                entity.ClearDomainEvents();
            }
        }

        public async Task RollbackAsync(CancellationToken cancellationToken)
        {
            if (_completed)
            {
                return;
            }

            await transaction.RollbackAsync(cancellationToken);
            _completed = true;
        }

        public async ValueTask DisposeAsync()
        {
            if (!_completed)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                _completed = true;
            }

            await DisposeTransactionAsync();
        }

        private async ValueTask DisposeTransactionAsync()
        {
            if (_disposed)
            {
                return;
            }

            await transaction.DisposeAsync();
            _disposed = true;
        }
    }
}
