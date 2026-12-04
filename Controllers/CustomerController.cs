using Microsoft.AspNetCore.Mvc;
using SanBongMVC.Filters;
using SanBongMVC.Models;
using SanBongMVC.Services;

namespace SanBongMVC.Controllers;

[RoleAuthorize(UserRole.Customer)]
public class CustomerController : Controller
{
    private readonly QuanLySanBongService _db;
    private readonly UserContextService _userContext;

    public CustomerController(QuanLySanBongService db, UserContextService userContext)
    {
        _db = db;
        _userContext = userContext;
    }

    private NguoiDung ActiveCustomer()
        => _userContext.CurrentUser ?? throw new InvalidOperationException("Yêu cầu đăng nhập.");

    [HttpGet]
    public IActionResult Profile()
    {
        var user = ActiveCustomer();
        var summaries = _db.GetBookingSummaries(user.NguoiDungID);
        ViewBag.SoDon = summaries.Count;
        ViewBag.DaChiTieu = summaries.Sum(s => s.DaThuRong);
        return View(user);
    }

    [HttpPost]
    public IActionResult Profile(NguoiDung model, string? newPassword)
    {
        var user = ActiveCustomer();
        model.NguoiDungID = user.NguoiDungID;
        model.VaiTroID = user.VaiTroID;
        model.Email = user.Email;
        var res = _db.SaveNguoiDung(model, newPassword, user.NguoiDungID);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public IActionResult BookPitch(int? sanId, DateTime? date, int? gio, TimeOnly? start, TimeOnly? end)
    {
        var sans = _db.SanBongs.Where(s => s.TrangThai != TrangThaiSan.NgungHoatDong).ToList();
        var startStr = start?.ToString("HH:mm") ?? (gio.HasValue ? $"{gio.Value:00}:00" : "18:00");
        var endStr = end?.ToString("HH:mm") ?? (gio.HasValue ? $"{Math.Min(22, gio.Value + 1):00}:00" : "19:00");
        var promotions = _db.GetActivePromotions(DateTime.Now);

        var vm = new BookPitchViewModel
        {
            SanID = sanId ?? sans.FirstOrDefault()?.SanID ?? 1,
            NgayDat = date ?? new DateTime(2026, 12, 5),
            GioBatDau = startStr,
            GioKetThuc = endStr,
            Sans = sans,
            LoaiSans = _db.LoaiSans.ToList(),
            KhungGios = _db.KhungGios.OrderBy(k => k.GioBatDau).ToList(),
            BangGias = _db.BangGias.ToList(),
            DichVus = _db.DichVus.Where(d => d.TrangThai).ToList(),
            KhuyenMais = promotions,
            PromotionPitches = promotions.ToDictionary(k => k.KhuyenMaiID, k => _db.GetPromotionPitches(k.KhuyenMaiID))
        };
        return View(vm);
    }

    [HttpPost]
    public IActionResult BookPitch(BookPitchViewModel model)
    {
        var user = ActiveCustomer();
        if (!TimeSpan.TryParse(model.GioBatDau, out var startT) || !TimeSpan.TryParse(model.GioKetThuc, out var endT))
        {
            TempData["Error"] = "Định dạng giờ không hợp lệ.";
            return RedirectToAction(nameof(BookPitch), new { sanId = model.SanID });
        }

        var res = _db.CreateDatSan(
            khachHangId: user.NguoiDungID,
            nguoiTaoId: user.NguoiDungID,
            sanId: model.SanID,
            ngayDat: model.NgayDat,
            gioBatDau: startT,
            gioKetThuc: endT,
            dichVuIds: model.SelectedDichVuIDs,
            maKhuyenMai: model.MaKhuyenMai,
            ghiChu: model.GhiChu,
            datCocNgay: model.DatCocNgay,
            soTienCoc: model.SoTienDatCoc,
            phuongThucCoc: model.PhuongThucCoc,
            isStaffCreated: false
        );

        if (!res.Success)
        {
            TempData["Error"] = res.Message;
            return RedirectToAction(nameof(BookPitch), new { sanId = model.SanID, date = model.NgayDat.ToString("yyyy-MM-dd") });
        }

        TempData["Success"] = res.Message;
        return RedirectToAction(nameof(MyBookings));
    }

    [HttpGet]
    public IActionResult RecurringBookings()
    {
        var user = ActiveCustomer();
        ViewBag.Sans = _db.SanBongs.ToList();
        var vm = new RecurringBookingViewModel
        {
            Sans = _db.SanBongs.Where(s => s.TrangThai == TrangThaiSan.HoatDong).ToList(),
            LoaiSans = _db.LoaiSans.ToList(),
            MyRecurringList = _db.DatSanDinhKys.Where(d => d.KhachHangID == user.NguoiDungID).OrderByDescending(d => d.DinhKyID).ToList()
        };
        return View(vm);
    }

    [HttpPost]
    public IActionResult CreateRecurring(RecurringBookingViewModel model)
    {
        var user = ActiveCustomer();
        var res = _db.CreateRecurringBooking(user.NguoiDungID, model);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(RecurringBookings));
    }

    [HttpPost]
    public IActionResult UpdateRecurringStatus(int dinhKyId, string status)
    {
        var user = ActiveCustomer();
        var res = _db.UpdateRecurringStatus(dinhKyId, user.NguoiDungID, status);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(RecurringBookings));
    }

    [HttpGet]
    public IActionResult MyBookings(string tab = "all")
    {
        var user = ActiveCustomer();
        var items = _db.GetBookingSummaries(user.NguoiDungID);

        items = tab switch
        {
            "upcoming" => items.Where(i => i.DatSan.TrangThai is TrangThaiDatSan.ChoXacNhan or TrangThaiDatSan.DaXacNhan or TrangThaiDatSan.DangSuDung).ToList(),
            "history" => items.Where(i => i.DatSan.TrangThai == TrangThaiDatSan.HoanThanh).ToList(),
            "cancelled" => items.Where(i => i.DatSan.TrangThai is TrangThaiDatSan.DaHuy or TrangThaiDatSan.TuChoi).ToList(),
            _ => items
        };

        return View(new CustomerBookingsViewModel
        {
            ActiveTab = tab,
            Items = items,
            DichVus = _db.DichVus.Where(d => d.TrangThai).ToList()
        });
    }

    [HttpPost]
    public IActionResult RescheduleBooking(int datSanId, DateTime newDate, string newStart, string newEnd)
    {
        var user = ActiveCustomer();
        if (!TimeSpan.TryParse(newStart, out var s) || !TimeSpan.TryParse(newEnd, out var e))
        {
            TempData["Error"] = "Giờ không hợp lệ.";
            return RedirectToAction(nameof(MyBookings));
        }
        var res = _db.RescheduleBooking(datSanId, user.NguoiDungID, newDate, s, e);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(MyBookings));
    }

    [HttpPost]
    public IActionResult CancelBooking(int datSanId)
    {
        var user = ActiveCustomer();
        var res = _db.CancelBooking(datSanId, user.NguoiDungID, isCustomerSelf: true);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(MyBookings));
    }

    [HttpPost]
    public IActionResult PayDeposit(int datSanId, decimal soTien, string phuongThuc, bool fullPayment)
    {
        if (!ModelState.IsValid) return BadRequest();
        var user = ActiveCustomer();
        var summary = _db.GetBookingSummary(datSanId);
        if (summary is null || summary.DatSan.KhachHangID != user.NguoiDungID) return NotFound();
        decimal amount = fullPayment ? (summary.HoaDon?.TongTien ?? summary.TongCong) - summary.DaThuRong : soTien;
        string loai = summary.DaThuRong == 0 && !fullPayment ? LoaiGiaoDich.DatCoc : LoaiGiaoDich.ThanhToan;
        var res = _db.RequestPayment(datSanId, user.NguoiDungID, loai, amount, phuongThuc);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(MyBookings));
    }

    [HttpPost]
    public IActionResult AddServiceToBooking(int datSanId, int dichVuId, int soLuong)
    {
        var user = ActiveCustomer();
        if (_db.GetBookingSummary(datSanId)?.DatSan.KhachHangID != user.NguoiDungID) return NotFound();
        var res = _db.AddServiceToBooking(datSanId, dichVuId, soLuong, user.NguoiDungID, markProvidedAndExportStock: false);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(MyBookings));
    }

    [HttpPost]
    public IActionResult ReviewPitch(int chiTietDatSanId, byte soSao, string? binhLuan)
    {
        var user = ActiveCustomer();
        var res = _db.AddReview(chiTietDatSanId, user.NguoiDungID, soSao, binhLuan);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(MyBookings), new { tab = "history" });
    }

    [HttpGet]
    public IActionResult Notifications()
    {
        var user = ActiveCustomer();
        var list = _db.ThongBaos.Where(t => t.NguoiDungID == user.NguoiDungID).OrderByDescending(t => t.NgayGui).ToList();
        return View(list);
    }

    [HttpPost]
    public IActionResult MarkAllRead()
    {
        var user = ActiveCustomer();
        foreach (var tb in _db.ThongBaos.Where(t => t.NguoiDungID == user.NguoiDungID))
            tb.DaDoc = true;
        TempData["Success"] = "Đã đánh dấu tất cả thông báo là đã đọc.";
        return RedirectToAction(nameof(Notifications));
    }
}
