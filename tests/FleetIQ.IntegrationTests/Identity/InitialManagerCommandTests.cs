using FleetIQ.Web.Provisioning;

namespace FleetIQ.IntegrationTests.Identity;

public class InitialManagerCommandTests
{
    [Fact]
    public void NormalStartup_DoesNotSelectProvisioning()
    {
        Assert.False(InitialManagerCommand.IsRequested([]));
        Assert.False(InitialManagerCommand.IsRequested(["--urls", "https://localhost:7255"]));
        Assert.True(InitialManagerCommand.IsRequested([InitialManagerCommand.Switch]));
    }

    [Fact]
    public async Task CredentialArguments_AreRejectedBeforeConfigurationOrDatabaseAccess()
    {
        Assert.Equal(2, await InitialManagerCommand.RunAsync([InitialManagerCommand.Switch, "--password", "synthetic"]));
        Assert.Equal(2, await InitialManagerCommand.RunAsync([InitialManagerCommand.Switch + "=true"]));
    }
}
