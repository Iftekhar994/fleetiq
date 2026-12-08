using FleetIQ.Application.Identity;
using Microsoft.AspNetCore.Identity;

namespace FleetIQ.Infrastructure.Identity;

public sealed class AccountAuthentication(
    UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn,
    IPasswordHasher<ApplicationUser> hasher, LoginTimingProtection timing) : IAccountAuthentication
{
    public async Task<bool> SignInAsync(string email, string password)
    {
        var user = await users.FindByEmailAsync(email);
        if (user is null || !user.IsActive || await users.IsLockedOutAsync(user))
        {
            // Use the configured Identity hasher for rejected paths that skip password verification.
            // This reduces the dominant hashing timing difference; it is not constant-time authentication.
            hasher.VerifyHashedPassword(timing.User, timing.Hash, password);
            return false;
        }
        return (await signIn.PasswordSignInAsync(user, password,
            isPersistent: false, lockoutOnFailure: true)).Succeeded;
    }

    public Task SignOutAsync() => signIn.SignOutAsync();
}

public sealed class LoginTimingProtection
{
    internal ApplicationUser User { get; } = new() { FullName = "Timing placeholder" };
    internal string Hash { get; }

    public LoginTimingProtection(Microsoft.Extensions.Options.IOptions<PasswordHasherOptions> options)
    {
        Hash = new PasswordHasher<ApplicationUser>(options).HashPassword(User, Guid.NewGuid().ToString("N"));
    }
}
