using FleetIQ.Infrastructure.Identity;

namespace FleetIQ.UnitTests.Infrastructure;

public class ProvisioningInputTests
{
    [Theory]
    [InlineData("", "synthetic@example.invalid", "Synthetic!Manager92", false)]
    [InlineData("Synthetic Manager", "invalid", "Synthetic!Manager92", false)]
    [InlineData("Synthetic\nManager", "synthetic@example.invalid", "Synthetic!Manager92", false)]
    [InlineData("Synthetic Manager", "synthetic@example.invalid", "", false)]
    [InlineData("Synthetic Manager", "synthetic@example.invalid", "Synthetic!Manager92", true)]
    public void ValidatesBoundedNonSecretInput(string name, string email, string password, bool expected)
    {
        Assert.Equal(expected, InitialManagerProvisioning.IsValidInput(name, email, password));
        Assert.False(InitialManagerProvisioning.IsValidInput(new string('x', 151), email, password));
        Assert.False(InitialManagerProvisioning.IsValidInput(name, new string('x', 257), password));
        Assert.False(InitialManagerProvisioning.IsValidInput(name, email, new string('x', 1025)));
    }
}
