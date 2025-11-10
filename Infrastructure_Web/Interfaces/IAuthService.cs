using Domain_Web.UsersEntities;
using Infrastructure_Web.WebDto;

namespace Infrastructure_Web.Interfaces
{
    public interface IAuthService
    {
        Task<User> RegisterAsync(RegisterDto model);
        Task<User> LoginAsync(LoginDto model);
        Task LogoutAsync();
    }
}