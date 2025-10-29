using Xunit;

namespace Tests;

[CollectionDefinition("Database collection")]
public class DatabaseCollection : ICollectionFixture<DatabaseFixture>
{
    // This class has no code, and is never created. Its purpose is simply
    // to be the place to apply [CollectionDefinition] and all the
    // ICollectionFixture<> interfaces.
}

public class DatabaseFixture
{
    // Shared setup for all tests in the collection
    // Currently empty, but could contain shared database initialization
}
