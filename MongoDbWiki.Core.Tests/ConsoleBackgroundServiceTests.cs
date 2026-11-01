using Microsoft.Extensions.Hosting;
using MongoDatabaseWiki;
using MongoDbWiki.Core.Models;
using MongoDbWiki.Core.Services;
using NSubstitute;

namespace MongoDbWiki.Core.Tests;

[CollectionDefinition("Process state", DisableParallelization = true)]
public class ProcessStateCollection;

[Collection("Process state")]
public class ConsoleBackgroundServiceTests
{
    [Theory]
    [InlineData("scan")]
    [InlineData("write")]
    public async Task Failure_ShouldSetExitCodeAndStopApplication(string failure)
    {
        var factory = Substitute.For<IMongoDbProviderFactory>();
        var scanner = Substitute.For<IMongoDbSchemaScanner>();
        var builder = Substitute.For<IOutputBuilder>();
        var writer = Substitute.For<IWriter<string>>();
        var printer = Substitute.For<IStatisticPrinter>();
        var lifetime = Substitute.For<IHostApplicationLifetime>();
        var providers = new List<MongoDbProvider>();
        var schemas = new List<DatabaseSchema>();
        var statistics = new DocumentationStatistics();
        factory.CreateProviders().Returns(providers);
        scanner.ScanDatabaseSchema(providers).Returns(schemas);
        builder.BuildOutput(schemas).Returns(("schema", statistics));
        if (failure == "scan")
            scanner.ScanDatabaseSchema(providers).Returns(_ => throw new IOException("Scan failed"));
        else
            writer.When(x => x.Write("schema")).Do(_ => throw new IOException("Write failed"));

        using var service = new TestService(factory, scanner, builder, writer, printer, lifetime);
        var previousExitCode = Environment.ExitCode;
        var previousOutput = Console.Out;
        var previousError = Console.Error;
        using var output = new StringWriter();
        using var error = new StringWriter();
        try
        {
            Environment.ExitCode = 0;
            Console.SetOut(output);
            Console.SetError(error);
            await service.Run();

            Assert.Equal(1, Environment.ExitCode);
            Assert.Contains("failed", error.ToString());
            Assert.DoesNotContain("Completed processing", output.ToString());
            lifetime.Received(1).StopApplication();
            printer.DidNotReceive().Print(Arg.Any<DocumentationStatistics>());
            if (failure == "scan")
                writer.DidNotReceive().Write(Arg.Any<string>());
        }
        finally
        {
            Environment.ExitCode = previousExitCode;
            Console.SetOut(previousOutput);
            Console.SetError(previousError);
        }
    }

    [Fact]
    public async Task Success_ShouldWriteAndPrintBeforeStopping()
    {
        var factory = Substitute.For<IMongoDbProviderFactory>();
        var scanner = Substitute.For<IMongoDbSchemaScanner>();
        var builder = Substitute.For<IOutputBuilder>();
        var writer = Substitute.For<IWriter<string>>();
        var printer = Substitute.For<IStatisticPrinter>();
        var lifetime = Substitute.For<IHostApplicationLifetime>();
        var schemas = new List<DatabaseSchema>();
        var statistics = new DocumentationStatistics();
        scanner.ScanDatabaseSchema(Arg.Any<List<MongoDbProvider>>()).Returns(schemas);
        builder.BuildOutput(schemas).Returns(("schema", statistics));
        using var service = new TestService(factory, scanner, builder, writer, printer, lifetime);

        await service.Run();

        Received.InOrder(() =>
        {
            writer.Write("schema");
            printer.Print(statistics);
            lifetime.StopApplication();
        });
    }

    private sealed class TestService(
        IMongoDbProviderFactory factory, IMongoDbSchemaScanner scanner, IOutputBuilder builder,
        IWriter<string> writer, IStatisticPrinter printer, IHostApplicationLifetime lifetime)
        : ConsoleBackgroundService(factory, scanner, builder, writer, printer, lifetime)
    {
        public Task Run() => ExecuteAsync(CancellationToken.None);
    }
}
