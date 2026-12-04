using Microsoft.AspNetCore.Mvc;
using SanBongMVC.Models;
using SanBongMVC.Services;

namespace SanBongMVC.Controllers;

public class AccountController : Controller
{
    private readonly QuanLySanBongService _db;
    private readonly UserContextService _userContext;

    public AccountController(QuanLySanBongService db, UserContextService userContext)
    {
        _db = db;
        _userContext = userContext;
    }

    private List<(NguoiDung User, VaiTro Role)> GetDemoAccounts()
    {
        return _userContext.SampleAccounts
            .Select(u => (u, _db.VaiTros.First(v => v.VaiTroID == u.VaiTroID)))
            .ToList();
    }

    [HttpGet]
    public IActionResult Login()
    {
        return View(new LoginViewModel { DemoAccounts = GetDemoAccounts() });
    }

    [HttpPost]
    public IActionResult Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.DemoAccounts = GetDemoAccounts();
            return View(model);
        }

        var sample = model.Password == "123"
            ? _userContext.SampleAccounts.FirstOrDefault(u => u.Email.Equals(model.Email.Trim(), StringComparison.OrdinalIgnoreCase))
            : null;
        var res = sample is null ? _db.Authenticate(model.Email, model.Password) : (Success: true, Message: "Đăng nhập mẫu thành công.", User: sample);
        if (!res.Success || res.User == null)
        {
            model.ErrorMessage = res.Message;
            model.DemoAccounts = GetDemoAccounts();
            return View(model);
        }

        _userContext.SignIn(res.User);
        var role = _db.ResolveRole(res.User.VaiTroID);
        TempData["Success"] = $"Đăng nhập thành công ({res.User.HoTen} - {role.ToVietnamese()}).";
        return RedirectToRoleHome(role);
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View(new RegisterViewModel());
    }

    [HttpPost]
    public IActionResult Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var res = _db.RegisterCustomer(model);
        if (!res.Success || res.User == null)
        {
            model.ErrorMessage = res.Message;
            return View(model);
        }

        _userContext.SignIn(res.User);
        TempData["Success"] = $"{res.Message} Bạn đã được đăng nhập với vai trò Khách hàng.";
        return RedirectToAction("BookPitch", "Customer");
    }

    [HttpPost]
    public IActionResult Logout()
    {
        _userContext.SignOut();
        TempData["Success"] = "Đã đăng xuất về chế độ Khách vãng lai.";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AccessDenied(string? required)
    {
        ViewBag.RequiredRole = required;
        return View();
    }

    private IActionResult RedirectToRoleHome(UserRole role) => role switch
    {
        UserRole.Customer => RedirectToAction("BookPitch", "Customer"),
        UserRole.Staff => RedirectToAction("PendingBookings", "Staff"),
        UserRole.Manager => RedirectToAction("RevenueReport", "Manager"),
        UserRole.Admin => RedirectToAction("Accounts", "Admin"),
        _ => RedirectToAction("Index", "Home")
    };
}
