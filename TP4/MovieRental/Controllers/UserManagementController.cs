using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieRental.Data.Seed;
using MovieRental.Identity;
using MovieRental.ViewModels;

namespace MovieRental.Controllers;

[Authorize(Roles = IdentitySeeder.Admin)]
public class UserManagementController : Controller
{
    private readonly UserManager<ApplicationUser> _users;

    public UserManagementController(UserManager<ApplicationUser> users) => _users = users;

    public async Task<IActionResult> Index()
    {
        var users = await _users.Users.OrderBy(u => u.Email).ToListAsync();
        var list = new List<UserListItemVm>();
        foreach (var u in users)
        {
            var roles = await _users.GetRolesAsync(u);
            list.Add(new UserListItemVm(u.Id, u.Email ?? "", u.City, u.CustomerId, string.Join(", ", roles)));
        }
        return View(list);
    }
}
