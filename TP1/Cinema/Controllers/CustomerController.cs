using Cinema.Data;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Controllers;

public class CustomerController : Controller
{
    public IActionResult Index() => View(FakeStore.Customers);

    public IActionResult Details(int id)
    {
        var customer = FakeStore.Customers.SingleOrDefault(c => c.Id == id);
        return customer is null ? NotFound() : View(customer);
    }
}
