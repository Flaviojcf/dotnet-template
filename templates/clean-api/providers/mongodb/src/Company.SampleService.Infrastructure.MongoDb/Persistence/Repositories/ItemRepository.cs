using Company.SampleService.Domain.Items;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;

namespace Company.SampleService.Infrastructure.MongoDb.Persistence.Repositories;

public sealed class ItemRepository : IItemRepository
{
    private readonly MongoDbContext _context;
    private readonly ILogger<ItemRepository> _logger;

    public ItemRepository(MongoDbContext context, ILogger<ItemRepository> logger)
    {
        _context = context;

        _logger = logger;
    }

    public async Task AddAsync(Item item, CancellationToken cancellationToken = default)
    {
        await _context.Items.InsertOneAsync(item, cancellationToken: cancellationToken);

        _logger.LogItemInserted(item.Id);
    }

    public async Task<Item?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var item = await _context.Items.Find(entity => entity.Id == id).FirstOrDefaultAsync(cancellationToken);

        _logger.LogItemLookedUp(id, item is not null);

        return item;
    }

    public async Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        var exists = await _context.Items.Find(entity => entity.Name == name).AnyAsync(cancellationToken);

        _logger.LogItemNameChecked(exists);

        return exists;
    }
}
