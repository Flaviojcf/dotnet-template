using Company.SampleService.Domain.Abstractions;

namespace Company.SampleService.CommonTestsUtilities.TestDoubles;

public sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveChangesCalls { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCalls++;

        return Task.FromResult(1);
    }
}
