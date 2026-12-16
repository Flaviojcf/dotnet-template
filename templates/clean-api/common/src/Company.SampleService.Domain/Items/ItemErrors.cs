namespace Company.SampleService.Domain.Items;

public static class ItemErrors
{
    public static readonly Error NameRequired = Error.Validation("Item.NameRequired", "Item name is required.");

    public static readonly Error InvalidPrice = Error.Validation("Item.InvalidPrice", "Item price must be greater than zero.");

    public static readonly Error AlreadyExists = Error.Conflict("Item.AlreadyExists", "An item with the same name already exists.");

    public static readonly Error NotFound = Error.NotFound("Item.NotFound", "Item not found.");
}
