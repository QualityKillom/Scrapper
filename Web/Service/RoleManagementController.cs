using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Web.Identity.Entities;

namespace Web.Service;

/// <summary>
/// Управление пользователями и ролями — доступно только Admin.
/// </summary>
[Authorize(Roles = "Admin")]
public class RoleManagementController : Controller
{
    private readonly UserManager<WebUser> _userManager;
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;

    public RoleManagementController(
        UserManager<WebUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    // GET /RoleManagement/Index — список всех пользователей с ролями
    public async Task<IActionResult> Index(string? search)
    {
        var usersQuery = _userManager.Users.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            usersQuery = usersQuery.Where(u =>
                (u.Email != null && u.Email.Contains(search)) ||
                (u.Nick  != null && u.Nick.Contains(search)));

        var users = await usersQuery.OrderBy(u => u.Email).ToListAsync();
        var allRoles = await _roleManager.Roles.Select(r => r.Name!).ToListAsync();

        var rows = new List<UserRoleRow>();
        foreach (var u in users)
        {
            var roles = await _userManager.GetRolesAsync(u);
            rows.Add(new UserRoleRow
            {
                Id       = u.Id,
                Email    = u.Email ?? "",
                Nick     = u.Nick ?? u.UserName ?? "",
                Avatar   = u.Avatar,
                Roles    = roles.ToList(),
                IsActive = u.IsActive,
            });
        }

        ViewBag.AllRoles = allRoles;
        ViewBag.Search   = search;
        return View(rows);
    }

    // POST /RoleManagement/SetRole
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetRole(Guid userId, string role, bool assign)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null) { TempData["Error"] = "Пользователь не найден."; return RedirectToAction(nameof(Index)); }

        if (!await _roleManager.RoleExistsAsync(role))
        { TempData["Error"] = $"Роль '{role}' не существует."; return RedirectToAction(nameof(Index)); }

        // Нельзя снять роль Admin у себя
        var currentUser = await _userManager.GetUserAsync(User);
        if (currentUser?.Id == userId && role == "Admin" && !assign)
        { TempData["Error"] = "Нельзя снять роль Admin у самого себя."; return RedirectToAction(nameof(Index)); }

        IdentityResult result;
        if (assign)
            result = await _userManager.AddToRoleAsync(user, role);
        else
            result = await _userManager.RemoveFromRoleAsync(user, role);

        TempData[result.Succeeded ? "Success" : "Error"] =
            result.Succeeded
                ? $"Роль '{role}' {(assign ? "назначена" : "снята")} для {user.Email}."
                : string.Join("; ", result.Errors.Select(e => e.Description));

        return RedirectToAction(nameof(Index));
    }

    // POST /RoleManagement/ToggleActive — заблокировать/разблокировать пользователя
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(Guid userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null) { TempData["Error"] = "Пользователь не найден."; return RedirectToAction(nameof(Index)); }

        var currentUser = await _userManager.GetUserAsync(User);
        if (currentUser?.Id == userId)
        { TempData["Error"] = "Нельзя заблокировать самого себя."; return RedirectToAction(nameof(Index)); }

        user.IsActive  = !user.IsActive;
        user.UpdatedAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        // Через LockoutEnd блокируем вход в Identity (на 100 лет если IsActive=false)
        if (!user.IsActive)
            await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));
        else
            await _userManager.SetLockoutEndDateAsync(user, null);

        TempData["Success"] = user.IsActive ? $"{user.Email} разблокирован." : $"{user.Email} заблокирован.";
        return RedirectToAction(nameof(Index));
    }

    // POST /RoleManagement/DeleteUser
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUser(Guid userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null) { TempData["Error"] = "Пользователь не найден."; return RedirectToAction(nameof(Index)); }

        var currentUser = await _userManager.GetUserAsync(User);
        if (currentUser?.Id == userId)
        { TempData["Error"] = "Нельзя удалить самого себя."; return RedirectToAction(nameof(Index)); }

        var result = await _userManager.DeleteAsync(user);
        TempData[result.Succeeded ? "Success" : "Error"] =
            result.Succeeded ? $"Пользователь {user.Email} удалён." :
            string.Join("; ", result.Errors.Select(e => e.Description));

        return RedirectToAction(nameof(Index));
    }
}

public class UserRoleRow
{
    public Guid Id { get; set; }
    public string Email { get; set; } = "";
    public string Nick  { get; set; } = "";
    public string? Avatar { get; set; }
    public List<string> Roles { get; set; } = new();
    public bool IsActive { get; set; }
}
