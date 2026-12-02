using Cinema.Data;
using Cinema.Models;
using Cinema.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Controllers;

public class CustomerController : Controller
{
    private readonly RentalDbContext _db;

    public CustomerController(RentalDbContext db) => _db = db;

    // mode = include (entites completes) ou select (projection vers un ViewModel)
    public async Task<IActionResult> Index(string mode = "include")
    {
        List<CustomerListItemVm> items;
        string sql;

        if (mode == "select")
        {
            var query = _db.Customers
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new CustomerListItemVm
                {
                    Id = c.Id,
                    Name = c.Name,
                    Email = c.Email,
                    MembershipName = c.MembershipType!.Name,
                    DiscountPercent = c.MembershipType.DiscountPercent
                });
            sql = query.ToQueryString();
            items = await query.ToListAsync();
        }
        else
        {
            mode = "include";
            var query = _db.Customers
                .AsNoTracking()
                .Include(c => c.MembershipType)
                .OrderBy(c => c.Name);
            sql = query.ToQueryString();
            var customers = await query.ToListAsync();
            items = customers.Select(c => new CustomerListItemVm
            {
                Id = c.Id,
                Name = c.Name,
                Email = c.Email,
                MembershipName = c.MembershipType?.Name ?? "",
                DiscountPercent = c.MembershipType?.DiscountPercent ?? 0
            }).ToList();
        }

        ViewData["Mode"] = mode;
        ViewData["Sql"] = sql;
        return View(items);
    }

    public IActionResult Create()
    {
        LoadMemberships();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create([Bind("Name,Email,MembershipTypeId")] Customer c)
    {
        if (!ModelState.IsValid)
        {
            // toutes les erreurs de liaison et de validation, a plat
            ViewBag.Errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();
            LoadMemberships();
            return View(c);
        }
        _db.Customers.Add(c);
        _db.SaveChanges();
        return RedirectToAction(nameof(Index));
    }

    private void LoadMemberships()
    {
        ViewBag.Memberships = _db.MembershipTypes
            .AsNoTracking()
            .OrderBy(m => m.Id)
            .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
            .ToList();
    }
}
