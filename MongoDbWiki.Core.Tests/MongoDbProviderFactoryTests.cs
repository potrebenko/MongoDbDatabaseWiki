using Microsoft.Extensions.Options;
using MongoDbWiki.Core.Configuration;
using MongoDbWiki.Core.Services;

namespace MongoDbWiki.Core.Tests;

[Collection("Process state")]
public class MongoDbProviderFactoryTests
{
    [Fact]
    public void CreateProviders_ShouldKeepUnavailableDatabaseForScannerToReject()
    {
        var options = new ConnectionOptions
        {
            ConnectionStrings =
            [
                new MongoDbConnectionString
                {
                    ConnectionString = "mongodb://audit-user:audit-password@127.0.0.1:1/audit?serverSelectionTimeoutMS=1"
                }
            ]
        };
        var factory = new MongoDbProviderFactory(Options.Create(options));

        var previousOutput = Console.Out;
        using var output = new StringWriter();
        try
        {
            Console.SetOut(output);
            var provider = Assert.Single(factory.CreateProviders());

            Assert.Equal("audit", provider.DatabaseName);
            Assert.DoesNotContain("audit-password", output.ToString());
        }
        finally
        {
            Console.SetOut(previousOutput);
        }
    }
}
