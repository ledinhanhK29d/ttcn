using System.Text;
using Microsoft.AspNetCore.Mvc;
using SanBongMVC.Filters;
using SanBongMVC.Models;
using SanBongMVC.Services;

namespace SanBongMVC.Controllers;

[RoleAuthorize(UserRole.Admin)]
public class AdminController : Controller
{
    private readonly MockDataService _data;
    private readonly UserContextService _userContext;

    public AdminController(MockDataService data, UserContextService userContext)
    {
        _data = data;
        _userContext = userContext;
    }

    // 1. Quản lý tài khoản & 4. Khóa, mở khóa tài khoản
    [HttpGet]
    public IActionResult Accounts(UserRole? role, string? keyword)
    {
        ViewBag.FilterRole = role;
        ViewBag.Keyword = keyword;
        var query = _data.Accounts.AsEnumerable();
        if (role.HasValue)
            query = query.Where(a => a.Role == role.Value);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim().ToLowerInvariant();
            query = query.Where(a => a.Username.ToLowerInvariant().Contains(kw)
                || a.FullName.ToLowerInvariant().Contains(kw)
                || a.Email.ToLowerInvariant().Contains(kw));
        }
        return View(query.OrderByDescending(a => a.Role).ThenBy(a => a.Id).ToList());
    }

    [HttpPost]
    public IActionResult SaveAccount(UserAccount model)
    {
        if (model.Id == 0 && string.IsNullOrWhiteSpace(model.Password))
            model.Password = "123";
        var res = _data.SaveAccount(model);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(Accounts));
    }

    [HttpPost]
    public IActionResult ToggleLock(int id)
    {
        var res = _data.ToggleAccountLock(id);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(Accounts));
    }

    // 2. Quản lý vai trò
    [HttpGet]
    public IActionResult Roles()
    {
        ViewBag.Accounts = _data.Accounts.ToList();
        return View(_data.Roles.ToList());
    }

    [HttpPost]
    public IActionResult SaveRole(UserRole role, string displayName, string description)
    {
        _data.UpdateRoleDefinition(role, displayName, description);
        TempData["Success"] = $"Đã cập nhật thông tin vai trò {displayName}.";
        return RedirectToAction(nameof(Roles));
    }

    // 3. Phân quyền người dùng
    [HttpGet]
    public IActionResult Permissions(int? userId)
    {
        var vm = new AdminPermissionsViewModel
        {
            AllPermissions = MockDataService.AllPermissionsCatalog.Keys.ToList(),
            PermissionLabels = MockDataService.AllPermissionsCatalog,
            Roles = _data.Roles.ToList(),
            Accounts = _data.Accounts.ToList(),
            SelectedUserId = userId ?? _data.Accounts.FirstOrDefault()?.Id
        };
        return View(vm);
    }

    [HttpPost]
    public IActionResult SaveRolePermissions(UserRole role, List<string>? permissions)
    {
        _data.SaveRolePermissions(role, permissions ?? new List<string>());
        TempData["Success"] = $"Đã cập nhật ma trận quyền cho vai trò {role.ToVietnamese()}.";
        return RedirectToAction(nameof(Permissions));
    }

    [HttpPost]
    public IActionResult SaveUserPermissions(int userId, List<string>? permissions)
    {
        _data.SaveUserCustomPermissions(userId, permissions ?? new List<string>());
        TempData["Success"] = "Đã lưu quyền bổ sung riêng cho người dùng.";
        return RedirectToAction(nameof(Permissions), new { userId });
    }

    // 5. Quản lý cấu hình hệ thống
    [HttpGet]
    public IActionResult SystemConfig()
    {
        return View(_data.Config);
    }

    [HttpPost]
    public IActionResult SystemConfig(SystemConfig model)
    {
        _data.SaveConfig(model);
        TempData["Success"] = "Đã lưu cấu hình hệ thống.";
        return RedirectToAction(nameof(SystemConfig));
    }

    // 6. Sao lưu và phục hồi dữ liệu
    [HttpGet]
    public IActionResult BackupRestore()
    {
        var vm = new AdminBackupViewModel
        {
            Backups = _data.Backups.ToList(),
            TotalPitches = _data.Pitches.Count,
            TotalBookings = _data.Bookings.Count,
            TotalAccounts = _data.Accounts.Count,
            TotalInvoices = _data.Invoices.Count
        };
        return View(vm);
    }

    [HttpPost]
    public IActionResult CreateBackup(string note)
    {
        var record = _data.CreateBackup(_userContext.DisplayName, note);
        TempData["Success"] = $"Đã tạo bản sao lưu {record.FileName} ({record.SizeLabel}).";
        return RedirectToAction(nameof(BackupRestore));
    }

    [HttpGet]
    public IActionResult DownloadBackup(int id)
    {
        var record = _data.Backups.FirstOrDefault(b => b.Id == id);
        if (record == null) return NotFound();
        var bytes = Encoding.UTF8.GetBytes(record.JsonSnapshot);
        return File(bytes, "application/json", record.FileName);
    }

    [HttpPost]
    public IActionResult RestoreBackup(int id)
    {
        var res = _data.RestoreFromBackupId(id);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(BackupRestore));
    }

    [HttpPost]
    public async Task<IActionResult> RestoreFromFile(IFormFile? backupFile)
    {
        if (backupFile == null || backupFile.Length == 0)
        {
            TempData["Error"] = "Vui lòng chọn file sao lưu (.json).";
            return RedirectToAction(nameof(BackupRestore));
        }

        using var reader = new StreamReader(backupFile.OpenReadStream(), Encoding.UTF8);
        var json = await reader.ReadToEndAsync();
        var res = _data.RestoreFromJson(json);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(BackupRestore));
    }
}
