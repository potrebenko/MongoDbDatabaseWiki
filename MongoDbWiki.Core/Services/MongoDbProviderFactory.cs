using Microsoft.Extensions.Options;
using MongoDbWiki.Core.Configuration;

namespace MongoDbWiki.Core.Services;

public class MongoDbProviderFactory : IMongoDbProviderFactory
{
    private readonly ConnectionOptions _connectionOptions;

    public MongoDbProviderFactory(IOptions<ConnectionOptions> options)
    {
        _connectionOptions = options.Value;
    }

    public List<MongoDbProvider> CreateProviders()
    {
        var providers = new List<MongoDbProvider>();

        foreach (var mongoDbConnectionSetting in _connectionOptions.ConnectionStrings)
        {
            providers.Add(new MongoDbProvider(mongoDbConnectionSetting.ConnectionString));
        }
        
        return providers;
    }
}
