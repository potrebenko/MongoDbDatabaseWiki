using Microsoft.Extensions.Options;
using MongoDbWiki.Core.Configuration;
using MongoDbWiki.Core.Services;

namespace MongoDbWiki.Core.Tests;

public class FileWriterTests
{
    [Fact]
    public void Write_ShouldPropagateFailureWhenDirectoryDoesNotExist()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString(), "schema.json");
        var writer = new FileWriter(Options.Create(new OutputOptions { OutputFile = path }));

        Assert.Throws<DirectoryNotFoundException>(() => writer.Write("schema"));
    }
}
