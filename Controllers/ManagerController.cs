using Microsoft.AspNetCore.Mvc;
using SanBongMVC.Filters;
using SanBongMVC.Models;
using SanBongMVC.Services;

namespace SanBongMVC.Controllers;

[RoleAuthorize(UserRole.Manager)]
public class ManagerController : Controller
{
    private readonly QuanLySanBongService _db;
    private readonly UserContextService _userContext;

    public ManagerController(QuanLySanBongService db, UserContextService userContext)
    {
        _db = db;
        _userContext = userContext;
    }

    private int ManagerId => (_userContext.CurrentUser ?? throw new InvalidOperationException("Yêu cầu đăng nhập.")).NguoiDungID;

    // 1. SanBong
    [HttpGet]
    public IActionResult Pitches()
    {
        ViewBag.LoaiSans = _db.LoaiSans.ToList();
        ViewBag.BaoTris = _db.BaoTris.OrderByDescending(b => b.BatDau).ToList();
        return View(_db.SanBongs.OrderBy(s => s.SanID).ToList());
    }

    [HttpPost]
    public IActionResult SavePitch(SanBong model)
    {
        _db.SaveSanBong(model, ManagerId);
        TempData["Success"] = $"Đã lưu thông tin {model.TenSan}.";
        return RedirectToAction(nameof(Pitches));
    }

    [HttpPost]
    public IActionResult DeletePitch(int id)
    {
        var res = _db.DeleteSanBong(id, ManagerId);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(Pitches));
    }

    [HttpGet]
    public IActionResult TimeSlotPrices(int? sanId, byte? thu, Guid? edit)
    {
        var pitches = _db.SanBongs.OrderBy(p => p.TenSan).ToList();
        var selected = sanId.HasValue ? pitches.Find(p => p.SanID == sanId.Value) : pitches.FirstOrDefault();
        if (sanId.HasValue && selected is null)
            return NotFound();

        var rules = selected is null ? new List<PitchRateRule>() : _db.GetPitchRates(selected.SanID);
        var defaults = _db.BangGias.Where(p => p.LoaiSanID == selected?.LoaiSanID && (!thu.HasValue || p.ThuTrongTuan == thu))
            .Join(_db.KhungGios, p => p.KhungGioID, slot => slot.KhungGioID, (p, slot) => (Price: p, Slot: slot))
            .OrderBy(p => p.Slot.GioBatDau).ThenBy(p => p.Price.ThuTrongTuan).ThenByDescending(p => p.Price.TuNgay).ToList();
        return View(new ManagerPitchPricesViewModel
        {
            Pitches = pitches,
            SelectedPitch = selected,
            Weekday = thu,
            EditingRule = rules.Find(r => r.Id == edit),
            Rules = rules.Where(r => !thu.HasValue || r.Weekday is null || r.Weekday == thu)
                .OrderBy(r => r.Start).ThenBy(r => r.Weekday).ThenBy(r => r.EffectiveFrom).ToList(),
            DefaultRates = defaults
        });
    }

    [HttpPost]
    public IActionResult SavePitchRate(int sanId, byte? thu, PitchRateRule model)
    {
        var result = ModelState.IsValid ? _db.SavePitchRate(sanId, model, ManagerId)
            : (Success: false, Message: "Kiểm tra dữ liệu khung giờ và đơn giá.");
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(TimeSlotPrices), new { sanId, thu, edit = !result.Success && model.Id != Guid.Empty ? model.Id : (Guid?)null });
    }

    [HttpPost]
    public IActionResult DeletePitchRate(int sanId, Guid ruleId, byte? thu)
    {
        var result = _db.DeletePitchRate(sanId, ruleId, ManagerId);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(TimeSlotPrices), new { sanId, thu });
    }
    // 4. DatSan & DatSanDinhKy
    [HttpGet]
    public IActionResult AllBookings(string? status, string? keyword)
    {
        ViewBag.FilterStatus = status;
        ViewBag.Keyword = keyword;
        ViewBag.RecurringCount = _db.DatSanDinhKys.Count;

        var items = _db.GetBookingSummaries().AsEnumerable();
        if (!string.IsNullOrWhiteSpace(status)) items = items.Where(i => i.DatSan.TrangThai == status);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim().ToLowerInvariant();
            items = items.Where(i => i.TenKhachHang.ToLowerInvariant().Contains(kw)
                || i.EmailKhachHang.ToLowerInvariant().Contains(kw)
                || i.DatSan.DatSanID.ToString() == kw);
        }
        return View(items.ToList());
    }

    [HttpPost]
    public IActionResult UpdateBookingStatus(int datSanId, string status)
    {
        var res = _db.UpdateDatSanStatus(datSanId, status, ManagerId);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(AllBookings));
    }

    // 5. NhanVien, CaLam & PhanCa
    [HttpGet]
    public IActionResult StaffList()
    {
        int staffRoleId = _db.ResolveVaiTroId(UserRole.Staff);
        var list = _db.NguoiDungs.Where(u => u.VaiTroID == staffRoleId).OrderBy(u => u.NguoiDungID).ToList();
        return View(list);
    }

    [HttpPost]
    public IActionResult SaveStaff(NguoiDung model, string? password)
    {
        model.VaiTroID = _db.ResolveVaiTroId(UserRole.Staff);
        if (model.NguoiDungID != 0 && !_db.NguoiDungs.Any(user => user.NguoiDungID == model.NguoiDungID && user.VaiTroID == model.VaiTroID))
            return NotFound();
        var res = _db.SaveNguoiDung(model, password, ManagerId);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(StaffList));
    }

    [HttpPost]
    public IActionResult ToggleStaffLock(int id)
    {
        var staffRoleId = _db.ResolveVaiTroId(UserRole.Staff);
        if (!_db.NguoiDungs.Any(user => user.NguoiDungID == id && user.VaiTroID == staffRoleId))
            return NotFound();
        var res = _db.ToggleNguoiDungLock(id, ManagerId);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(StaffList));
    }

    [HttpGet]
    public IActionResult Shifts(DateTime? weekDate)
    {
        var anchor = weekDate?.Date ?? DateTime.Today;
        int diffToMonday = ((int)anchor.DayOfWeek + 6) % 7;
        var monday = anchor.AddDays(-diffToMonday);

        int staffRoleId = _db.ResolveVaiTroId(UserRole.Staff);
        var vm = new ManagerShiftsViewModel
        {
            WeekStartDate = monday,
            CaLams = _db.CaLams.OrderBy(c => c.GioBatDau).ToList(),
            StaffMembers = _db.NguoiDungs.Where(u => u.VaiTroID == staffRoleId && u.TrangThai).ToList(),
            PhanCas = _db.PhanCas
                .Where(p => p.TrangThai != TrangThaiPhanCa.DaHuy && p.NgayLam.Date >= monday && p.NgayLam.Date <= monday.AddDays(6))
                .OrderBy(p => p.NgayLam)
                .Select(p =>
                    (p, _db.NguoiDungs.First(u => u.NguoiDungID == p.NhanVienID), _db.CaLams.First(c => c.CaLamID == p.CaLamID))
                ).ToList()
        };
        return View(vm);
    }

    [HttpPost]
    public IActionResult AssignPhanCa(int nhanVienId, int caLamId, DateTime ngayLam, DateTime? weekDate)
    {
        var res = ModelState.IsValid ? _db.AssignPhanCa(nhanVienId, caLamId, ngayLam)
            : (Success: false, Message: "Chọn nhân viên, ca và ngày làm hợp lệ.");
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(Shifts), new { weekDate = (weekDate ?? ngayLam).ToString("yyyy-MM-dd") });
    }

    [HttpPost]
    public IActionResult ReplaceShiftStaff(int phanCaId, int replacementId, DateTime? weekDate)
    {
        var result = _db.ReplaceShiftStaff(phanCaId, replacementId);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Shifts), new { weekDate = weekDate?.ToString("yyyy-MM-dd") });
    }

    [HttpPost]
    public IActionResult RemoveShiftStaff(int phanCaId, DateTime? weekDate)
    {
        var result = _db.RemoveShiftStaff(phanCaId);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Shifts), new { weekDate = weekDate?.ToString("yyyy-MM-dd") });
    }
    // 7. DichVu & NhapXuatKho
    [HttpGet]
    public IActionResult Services()
    {
        ViewBag.StockMap = _db.DichVus.ToDictionary(d => d.DichVuID, d => _db.GetCurrentStock(d.DichVuID));
        return View(_db.DichVus.OrderBy(d => d.DichVuID).ToList());
    }

    [HttpPost]
    public IActionResult SaveService(DichVu model)
    {
        _db.SaveDichVu(model);
        TempData["Success"] = $"Đã lưu dịch vụ {model.TenDichVu}.";
        return RedirectToAction(nameof(Services));
    }

    [HttpPost]
    public IActionResult DeleteService(int id)
    {
        var result = _db.DeleteService(id, ManagerId);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Services));
    }

    [HttpGet]
    public IActionResult Inventory()
    {
        return View(_db.GetInventoryViewModel());
    }

    [HttpPost]
    public IActionResult CreateInventoryEntry(int dichVuId, string loaiPhieu, int soLuong, decimal? donGiaNhap, string? ghiChu)
    {
        var res = _db.CreateInventoryEntry(dichVuId, ManagerId, loaiPhieu, soLuong, donGiaNhap, ghiChu);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(Inventory));
    }

    [HttpGet]
    public IActionResult Promotions(int? edit)
    {
        var promotions = _db.KhuyenMais.OrderByDescending(k => k.KhuyenMaiID).ToList();
        return View(new ManagerPromotionsViewModel
        {
            Pitches = _db.SanBongs.OrderBy(s => s.TenSan).ToList(),
            Promotions = promotions,
            PitchScopes = promotions.ToDictionary(k => k.KhuyenMaiID, k => _db.GetPromotionPitches(k.KhuyenMaiID)),
            EditingPromotion = promotions.Find(p => p.KhuyenMaiID == edit)
        });
    }

    [HttpPost]
    public IActionResult SavePromotion(KhuyenMai model, bool allPitches, int[]? pitchIds)
    {
        var result = ModelState.IsValid ? _db.SaveKhuyenMai(model, allPitches, pitchIds, ManagerId)
            : (Success: false, Message: "Kiểm tra dữ liệu khuyến mãi và các mốc thời gian.");
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Promotions), new { edit = !result.Success && model.KhuyenMaiID != 0 ? model.KhuyenMaiID : (int?)null });
    }

    [HttpPost]
    public IActionResult DeletePromotion(int id)
    {
        var result = _db.DeletePromotion(id, ManagerId);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Promotions));
    }

    [HttpPost]
    public IActionResult CreateBaoTri(BaoTri model)
    {
        var result = ModelState.IsValid ? _db.CreateBaoTri(model, ManagerId)
            : (Success: false, Message: "Kiểm tra dữ liệu lịch bảo trì.");
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Pitches), null, "maintenance");
    }

    [HttpPost]
    public IActionResult UpdateBaoTriStatus(int baoTriId, string status)
    {
        var result = _db.UpdateBaoTriStatus(baoTriId, status, ManagerId);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Pitches), null, "maintenance");
    }
    // 10. ThuChi & BaoCao DoanhThu
    [HttpGet]
    public IActionResult ThuChi()
    {
        ViewBag.Users = _db.NguoiDungs.ToDictionary(u => u.NguoiDungID, u => u.HoTen);
        return View(_db.ThuChis.OrderByDescending(t => t.NgayLap).ToList());
    }

    [HttpPost]
    public IActionResult CreateThuChi(string loaiPhieu, string noiDung, decimal soTien, DateTime ngayLap)
    {
        _db.AddThuChi(ManagerId, loaiPhieu, noiDung, soTien, ngayLap);
        TempData["Success"] = $"Đã lập phiếu {loaiPhieu} ({soTien:N0} đ).";
        return RedirectToAction(nameof(ThuChi));
    }

    [HttpGet]
    public IActionResult RevenueReport(DateTime? fromDate, DateTime? toDate)
    {
        var from = fromDate?.Date ?? new DateTime(2026, 11, 29);
        var to = toDate?.Date ?? new DateTime(2026, 12, 7);
        if (to < from) to = from;
        return View(_db.BuildRevenueReport(from, to));
    }
}
