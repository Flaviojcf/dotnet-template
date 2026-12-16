using Company.SampleService.Domain.Items;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Company.SampleService.Infrastructure.PostgreSql.Persistence.Repositories;

public sealed class ItemRepository : IItemRepository
{
    private readonly CleanApiDbContext _dbContext;
    private readonly ILogger<ItemRepository> _logger;

    public ItemRepository(CleanApiDbContext dbContext, ILogger<ItemRepository> logger)
    {
        _dbContext = dbContext;

        _logger = logger;
    }

    public async Task AddAsync(Item item, CancellationToken cancellationToken = default)
    {
        await _dbContext.Items.AddAsync(item, cancellationToken);

        _logger.LogItemStaged(item.Id);
    }

    public async Task<Item?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var item = await _dbContext.Items.AsNoTracking().FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken);

        _logger.LogItemLookedUp(id, item is not null);

        return item;
    }

    public async Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        var exists = await _dbContext.Items.AnyAsync(entity => entity.Name == name, cancellationToken);

        _logger.LogItemNameChecked(exists);

        return exists;
    }
}
