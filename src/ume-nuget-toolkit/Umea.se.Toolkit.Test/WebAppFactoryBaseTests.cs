using Shouldly;
using Umea.se.TestToolkit.TestInfrastructure;

namespace Umea.se.Toolkit.Test;

public sealed class WebAppFactoryBaseTests
{
    [Fact]
    public void CreatingAFactory_SwitchesFileWatchingToPolling_SoTestHostsDoNotExhaustInotifyInstances()
    {
        Environment.SetEnvironmentVariable("DOTNET_USE_POLLING_FILE_WATCHER", null);

        using WebAppFactoryBase<WebAppFactoryBaseTests, NoClients> factory = new();

        Environment.GetEnvironmentVariable("DOTNET_USE_POLLING_FILE_WATCHER").ShouldBe("true");
    }

    private sealed class NoClients;
}
