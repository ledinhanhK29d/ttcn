using System.Text;
using Microsoft.AspNetCore.Mvc;
using SanBongMVC.Filters;
using SanBongMVC.Models;
using SanBongMVC.Services;

namespace SanBongMVC.Controllers;

[RoleAuthorize(UserRole.Admin)]
public class AdminController : Controller
{
    private readonly QuanLySanBongService _db;
    private readonly UserContextService _userContext;

    public AdminController(QuanLySanBongService db, UserContextService userContext)
    {
        _db = db;
        _userContext = userContext;
    }

    private int AdminId => (_userContext.CurrentUser ?? throw new InvalidOperationException("Yêu cầu đăng nhập.")).NguoiDungID;

    // 1 & 4. NguoiDung (Quan ly & Khoa/Mo khoa)
    [HttpGet]
    public IActionResult Accounts(int? vaiTroId, string? keyword)
    {
        ViewBag.VaiTros = _db.VaiTros.ToList();
        ViewBag.FilterVaiTroID = vaiTroId;
        ViewBag.Keyword = keyword;

        var query = _db.NguoiDungs.AsEnumerable();
        if (vaiTroId.HasValue) query = query.Where(u => u.VaiTroID == vaiTroId.Value);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim().ToLowerInvariant();
            query = query.Where(u => u.HoTen.ToLowerInvariant().Contains(kw) || u.Email.ToLowerInvariant().Contains(kw));
        }

        return View(query.OrderByDescending(u => u.VaiTroID).ThenBy(u => u.NguoiDungID).ToList());
    }

    [HttpPost]
    public IActionResult SaveAccount(NguoiDung model, string? password)
    {
        var res = _db.SaveNguoiDung(model, password, AdminId);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(Accounts));
    }

    [HttpPost]
    public IActionResult ToggleLock(int id)
    {
        var res = _db.ToggleNguoiDungLock(id, AdminId);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(Accounts));
    }

    // 2. VaiTro
    [HttpGet]
    public IActionResult Roles()
    {
        ViewBag.NguoiDungs = _db.NguoiDungs.ToList();
        ViewBag.VaiTroQuyens = _db.VaiTroQuyens.ToList();
        return View(_db.VaiTros.ToList());
    }

    [HttpPost]
    public IActionResult SaveRole(int vaiTroId, string moTa)
    {
        _db.SaveVaiTro(vaiTroId, moTa, AdminId);
        TempData["Success"] = "Đã cập nhật mô tả vai trò.";
        return RedirectToAction(nameof(Roles));
    }

    // 3. Quyen & VaiTro_Quyen
    [HttpGet]
    public IActionResult Permissions()
    {
        return View(new AdminPermissionsViewModel
        {
            VaiTros = _db.VaiTros.ToList(),
            Quyens = _db.Quyens.ToList(),
            VaiTroQuyens = _db.VaiTroQuyens.ToList()
        });
    }

    [HttpPost]
    public IActionResult SaveRolePermissions(int vaiTroId, List<int>? quyenIds)
    {
        _db.SaveVaiTroPermissions(vaiTroId, quyenIds ?? new List<int>(), AdminId);
        TempData["Success"] = "Đã lưu phân quyền cho vai trò.";
        return RedirectToAction(nameof(Permissions));
    }

    // 5. CauHinh (Key-Value)
    [HttpGet]
    public IActionResult SystemConfig()
    {
        ViewBag.Users = _db.NguoiDungs.ToDictionary(u => u.NguoiDungID, u => u.HoTen);
        return View(_db.CauHinhs.Where(c => !QuanLySanBongService.IsOperationalSetting(c.MaCauHinh)).OrderBy(c => c.CauHinhID).ToList());
    }

    [HttpPost]
    public IActionResult SaveCauHinh(string maCauHinh, string giaTri)
    {
        if (string.IsNullOrWhiteSpace(maCauHinh) || QuanLySanBongService.IsOperationalSetting(maCauHinh))
        {
            TempData["Error"] = "Mã cấu hình trống hoặc thuộc phần quản lý sân và khuyến mãi.";
            return RedirectToAction(nameof(SystemConfig));
        }
        _db.SaveCauHinh(maCauHinh, giaTri, AdminId);
        TempData["Success"] = $"Đã lưu cấu hình {maCauHinh}.";
        return RedirectToAction(nameof(SystemConfig));
    }

    // NhatKy
    [HttpGet]
    public IActionResult AuditLogs(string? keyword)
    {
        ViewBag.Keyword = keyword;
        ViewBag.Users = _db.NguoiDungs.ToDictionary(u => u.NguoiDungID, u => u.HoTen);
        var logs = _db.NhatKys.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim().ToLowerInvariant();
            logs = logs.Where(n => n.HanhDong.ToLowerInvariant().Contains(kw)
                || (n.DoiTuong?.ToLowerInvariant().Contains(kw) ?? false)
                || (n.ChiTiet?.ToLowerInvariant().Contains(kw) ?? false));
        }
        return View(logs.OrderByDescending(n => n.ThoiGian).ToList());
    }

    // 6. Backup & Restore
    [HttpGet]
    public IActionResult BackupRestore()
    {
        return View(new AdminBackupViewModel
        {
            Backups = _db.Backups.ToList(),
            SoNguoiDung = _db.NguoiDungs.Count,
            SoSanBong = _db.SanBongs.Count,
            SoDatSan = _db.DatSans.Count,
            SoHoaDon = _db.HoaDons.Count,
            SoNhatKy = _db.NhatKys.Count
        });
    }

    [HttpPost]
    public IActionResult CreateBackup(string note)
    {
        var rec = _db.CreateBackup(_userContext.DisplayName, note, AdminId);
        TempData["Success"] = $"Đã tạo bản sao lưu {rec.FileName} ({rec.SizeLabel}).";
        return RedirectToAction(nameof(BackupRestore));
    }

    [HttpGet]
    public IActionResult DownloadBackup(int id)
    {
        var rec = _db.Backups.FirstOrDefault(b => b.Id == id);
        if (rec == null) return NotFound();
        return File(Encoding.UTF8.GetBytes(rec.JsonSnapshot), "application/json", rec.FileName);
    }

    [HttpPost]
    public IActionResult RestoreBackup(int id)
    {
        TempData["Error"] = "Khôi phục hàng loạt được thực hiện từ bản sao SQL Server đã kiểm tra.";
        return RedirectToAction(nameof(BackupRestore));
    }

    [HttpPost]
    public IActionResult RestoreFromFile(IFormFile? backupFile)
    {
        TempData["Error"] = "File JSON dùng để xem lại dữ liệu đã xuất. Khôi phục hàng loạt cần bản sao SQL Server.";
        return RedirectToAction(nameof(BackupRestore));
    }
}
