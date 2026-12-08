namespace FleetIQ.Application.Identity;

public interface IAccountAuthentication
{
    Task<bool> SignInAsync(string email, string password);
    Task SignOutAsync();
}
