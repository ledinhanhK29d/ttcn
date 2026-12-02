using Microsoft.AspNetCore.Mvc;
using SanBongMVC.Models;
using SanBongMVC.Services;

namespace SanBongMVC.Controllers;

public class AccountController : Controller
{
    private readonly MockDataService _data;
    private readonly UserContextService _userContext;

    public AccountController(MockDataService data, UserContextService userContext)
    {
        _data = data;
        _userContext = userContext;
    }

    [HttpGet]
    public IActionResult Login()
    {
        return View(new LoginViewModel
        {
            DemoAccounts = _data.Accounts.ToList()
        });
    }

    [HttpPost]
    public IActionResult Login(LoginViewModel model)
    {
        var acc = _data.Accounts.FirstOrDefault(a =>
            a.Username.Equals(model.Username.Trim(), StringComparison.OrdinalIgnoreCase)
            && a.Password == model.Password);

        if (acc == null)
        {
            model.ErrorMessage = "Tên đăng nhập hoặc mật khẩu không đúng.";
            model.DemoAccounts = _data.Accounts.ToList();
            return View(model);
        }

        if (acc.IsLocked)
        {
            model.ErrorMessage = "Tài khoản này đang bị khóa. Vui lòng liên hệ Quản trị viên.";
            model.DemoAccounts = _data.Accounts.ToList();
            return View(model);
        }

        _userContext.SignIn(acc);
        TempData["Success"] = $"Đăng nhập thành công với vai trò {acc.Role.ToVietnamese()} ({acc.FullName}).";
        return RedirectToRoleHome(acc.Role);
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View(new RegisterViewModel());
    }

    [HttpPost]
    public IActionResult Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = _data.RegisterCustomerAccount(model);
        if (!result.Success || result.Account == null)
        {
            model.ErrorMessage = result.Message;
            return View(model);
        }

        _userContext.SignIn(result.Account);
        TempData["Success"] = $"{result.Message} Bạn đã được đăng nhập với vai trò Khách hàng.";
        return RedirectToAction("BookPitch", "Customer");
    }

    [HttpPost]
    public IActionResult SwitchRole(UserRole role)
    {
        _userContext.SwitchToRole(role);
        TempData["Success"] = $"Đã chuyển sang giao diện vai trò: {role.ToVietnamese()}";
        return RedirectToRoleHome(role);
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
