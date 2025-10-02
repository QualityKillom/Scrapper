using Domain.UsersEntities;
using Infrastructure.DAL.WebDto;

namespace Infrastructure.Interfaces
{
    public interface IAuthService
    {
        Task<User> RegisterAsync(RegisterDto model);
        Task<User> LoginAsync(LoginDto model);
        Task LogoutAsync();
    }
}