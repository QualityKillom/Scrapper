using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Web.Identity.Entities;

namespace Web.DAL;

public class WebDbContext : IdentityDbContext<WebUser, IdentityRole<Guid>, Guid>
{
    public WebDbContext(DbContextOptions<WebDbContext> options)
        : base(options)
    {
    }

    // Если хочешь отдельную таблицу для профиля — не нужно, всё уже в WebUser
    // Убрал ошибочный DbSet, потому что UserProfile не существует
    // Identity уже создаёт таблицу AspNetUsers с твоими дополнительными полями
}