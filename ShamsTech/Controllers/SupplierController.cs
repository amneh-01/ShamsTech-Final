using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ShamsTech.Controllers;

[Authorize(Roles = "Supplier")]
public class SupplierController : Controller
{
    public IActionResult Dashboard()
    {
        TempData["AccountMessage"] = "You are signed in as Supplier. Your dashboard page will be connected in the next stage.";
        return RedirectToAction("Index", "Home");
    }
}
