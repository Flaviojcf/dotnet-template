namespace Company.SampleService.Application.UseCases.Items.CreateItem;

/// <summary>Integration event published after an item is created.</summary>
public sealed record ItemCreatedMessage(Guid Id, string Name, decimal Price, DateTime CreatedAt);
