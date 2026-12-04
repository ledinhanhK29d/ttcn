using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Mvc;
using SanBongMVC.Filters;
using SanBongMVC.Models;
using SanBongMVC.Services;

namespace SanBongMVC.Controllers;

[RoleAuthorize(UserRole.Staff, UserRole.Manager)]
public class StaffController : Controller
{
    private readonly QuanLySanBongService _db;
    private readonly UserContextService _userContext;
    private readonly SqlBillingService _billing;
    private readonly ILogger<StaffController> _logger;

    public StaffController(QuanLySanBongService db, UserContextService userContext, SqlBillingService billing, ILogger<StaffController> logger)
    {
        _db = db;
        _userContext = userContext;
        _billing = billing;
        _logger = logger;
    }

    private int StaffId => (_userContext.CurrentUser ?? throw new InvalidOperationException("Yêu cầu đăng nhập.")).NguoiDungID;

    [HttpGet]
    public IActionResult PendingBookings()
    {
        var list = _db.GetBookingSummaries()
            .OrderBy(s => s.DatSan.TrangThai == TrangThaiDatSan.ChoXacNhan ? 0 : 1)
            .ThenByDescending(s => s.DatSan.NgayDat)
            .ToList();
        return View(list);
    }

    [HttpPost]
    public IActionResult ConfirmBooking(int datSanId)
    {
        var res = _db.UpdateDatSanStatus(datSanId, TrangThaiDatSan.DaXacNhan, StaffId);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(PendingBookings));
    }

    [HttpPost]
    public IActionResult RejectBooking(int datSanId)
    {
        var res = _db.CancelBooking(datSanId, StaffId, isCustomerSelf: false);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(PendingBookings));
    }

    [HttpGet]
    public IActionResult WalkInBooking()
    {
        int custRoleId = _db.ResolveVaiTroId(UserRole.Customer);
        var vm = new StaffWalkInBookingViewModel
        {
            Customers = _db.NguoiDungs.Where(u => u.VaiTroID == custRoleId && u.TrangThai).ToList(),
            Sans = _db.SanBongs.Where(s => s.TrangThai == TrangThaiSan.HoatDong).ToList(),
            LoaiSans = _db.LoaiSans.ToList(),
            SanID = _db.SanBongs.FirstOrDefault(s => s.TrangThai == TrangThaiSan.HoatDong)?.SanID ?? 1
        };
        return View(vm);
    }

    [HttpPost]
    public IActionResult WalkInBooking(StaffWalkInBookingViewModel model)
    {
        int khId;
        if (model.KhachHangID.HasValue && model.KhachHangID.Value > 0)
        {
            khId = model.KhachHangID.Value;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(model.NewCustomerName) || string.IsNullOrWhiteSpace(model.NewCustomerEmail))
            {
                TempData["Error"] = "Vui lòng chọn khách hàng hoặc nhập Họ tên & Email khách mới.";
                return RedirectToAction(nameof(WalkInBooking));
            }
            var contactPassword = Guid.NewGuid().ToString("N");
            var reg = _db.RegisterCustomer(new RegisterViewModel
            {
                HoTen = model.NewCustomerName,
                Email = model.NewCustomerEmail,
                SoDienThoai = model.NewCustomerPhone,
                Password = contactPassword,
                ConfirmPassword = contactPassword
            });
            if (!reg.Success || reg.User == null)
            {
                TempData["Error"] = reg.Message;
                return RedirectToAction(nameof(WalkInBooking));
            }
            khId = reg.User.NguoiDungID;
        }

        if (!TimeSpan.TryParse(model.GioBatDau, out var startT) || !TimeSpan.TryParse(model.GioKetThuc, out var endT))
        {
            TempData["Error"] = "Giờ không hợp lệ.";
            return RedirectToAction(nameof(WalkInBooking));
        }

        var res = _db.CreateDatSan(khId, StaffId, model.SanID, model.NgayDat, startT, endT,
            null, null, model.GhiChu, false, 0, PhuongThucThanhToan.TienMat, true, model.CheckInNgay);

        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return res.Success
            ? RedirectToAction(nameof(FieldSchedule), new { date = model.NgayDat.ToString("yyyy-MM-dd") })
            : RedirectToAction(nameof(WalkInBooking));
    }

    [HttpGet]
    public IActionResult FieldSchedule(DateTime? date)
    {
        var targetDate = date?.Date ?? new DateTime(2026, 12, 4);
        var slots = _db.ChiTietDatSans
            .Where(c => c.BatDau.Date == targetDate && c.TrangThai != TrangThaiDatSan.DaHuy && c.TrangThai != TrangThaiDatSan.TuChoi)
            .OrderBy(c => c.BatDau)
            .Select(c =>
            {
                var ds = _db.DatSans.First(d => d.DatSanID == c.DatSanID);
                var kh = _db.NguoiDungs.First(u => u.NguoiDungID == ds.KhachHangID);
                var san = _db.SanBongs.First(s => s.SanID == c.SanID);
                return (c, ds, kh, san);
            }).ToList();

        return View(new StaffScheduleViewModel
        {
            SelectedDate = targetDate,
            Sans = _db.SanBongs.ToList(),
            LoaiSans = _db.LoaiSans.ToList(),
            Slots = slots
        });
    }

    [HttpPost]
    public IActionResult UpdateBookingStatus(int datSanId, string status, DateTime? returnDate)
    {
        var res = _db.UpdateDatSanStatus(datSanId, status, StaffId);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(FieldSchedule), new { date = (returnDate ?? new DateTime(2026, 12, 4)).ToString("yyyy-MM-dd") });
    }

    [HttpGet]
    public IActionResult PitchStatuses()
    {
        ViewBag.LoaiSans = _db.LoaiSans.ToList();
        return View(_db.SanBongs.OrderBy(s => s.SanID).ToList());
    }

    [HttpPost]
    public IActionResult UpdatePitchStatus(int sanId, string trangThai)
    {
        var res = _db.UpdateSanStatus(sanId, trangThai, StaffId);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(PitchStatuses));
    }

    [HttpGet]
    public IActionResult ExtraServices()
    {
        ViewBag.DichVus = _db.DichVus.Where(d => d.TrangThai).Select(d => (d, _db.GetCurrentStock(d.DichVuID))).ToList();
        var active = _db.GetBookingSummaries()
            .Where(s => s.DatSan.TrangThai is TrangThaiDatSan.DaXacNhan or TrangThaiDatSan.DangSuDung)
            .ToList();
        return View(active);
    }

    [HttpPost]
    public IActionResult AddBookingService(int datSanId, int dichVuId, int soLuong)
    {
        var res = _db.AddServiceToBooking(datSanId, dichVuId, soLuong, StaffId, markProvidedAndExportStock: true);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(ExtraServices));
    }

    [HttpPost]
    public IActionResult ProvideService(int chiTietDichVuId)
    {
        var res = _db.ProvideServiceItem(chiTietDichVuId, StaffId);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(ExtraServices));
    }

    [HttpGet]
    public async Task<IActionResult> Invoices(CancellationToken ct)
    {
        var email = BillingEmail;
        if (email is null)
        {
            ViewBag.BillingError = "Vui lòng đăng nhập bằng tài khoản Nhân viên hoặc Quản lý.";
            return View(new StaffInvoicesViewModel());
        }

        try
        {
            var entries = await _billing.ReadAsync(email, null, ct);
            return View(new StaffInvoicesViewModel
            {
                UnsettledBookings = entries.Select(entry => entry.Summary)
                    .Where(s => s.DatSan.TrangThai is not (TrangThaiDatSan.DaHuy or TrangThaiDatSan.TuChoi)
                        && s.HoaDon?.TrangThai != TrangThaiHoaDon.DaHuy && (s.HoaDon is null || s.HoaDon.TongTien > s.DaThuRong)).ToList(),
                PendingPayments = entries.SelectMany(entry => entry.Summary.ThanhToans)
                    .Where(payment => payment.TrangThai == TrangThaiGiaoDich.ChoXuLy
                        && payment.LoaiGiaoDich is LoaiGiaoDich.DatCoc or LoaiGiaoDich.ThanhToan)
                    .OrderBy(payment => payment.ThoiGian).ToList(),
                Invoices = entries.Where(e => e.Summary.HoaDon is not null)
                    .OrderByDescending(e => e.Summary.HoaDon!.NgayLap)
                    .Select(e => (e.Summary.HoaDon!, e.Summary, e.StaffName ?? "Nhân viên")).ToList()
            });
        }
        catch (Exception exception) when (IsBillingFailure(exception))
        {
            Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            ViewBag.BillingError = BillingFailureMessage(exception);
            return View(new StaffInvoicesViewModel());
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateOrSettleInvoice(int datSanId, string phuongThuc, CancellationToken ct)
    {
        var email = BillingEmail;
        if (email is null) return StatusCode(StatusCodes.Status403Forbidden);
        if (!ModelState.IsValid) return BadRequest();

        try
        {
            var id = await _billing.SettleAsync(email, datSanId, phuongThuc, ct);
            TempData["Success"] = $"Đã lưu hóa đơn #{id} và số tiền thu vào SQL Server.";
            return RedirectToAction(nameof(InvoiceDetails), new { id });
        }
        catch (Exception exception) when (IsBillingFailure(exception))
        {
            TempData["Error"] = BillingFailureMessage(exception);
            return RedirectToAction(nameof(Invoices));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RefundPayment(int datSanId, int giaoDichGocId, decimal soTien, string phuongThuc, Guid requestId, CancellationToken ct)
    {
        var email = BillingEmail;
        if (email is null) return StatusCode(StatusCodes.Status403Forbidden);
        if (!ModelState.IsValid) return BadRequest();

        try
        {
            await _billing.RefundAsync(email, datSanId, phuongThuc, giaoDichGocId, soTien, requestId, ct);
            TempData["Success"] = "Đã lưu giao dịch hoàn tiền vào SQL Server.";
        }
        catch (Exception exception) when (IsBillingFailure(exception))
        {
            TempData["Error"] = BillingFailureMessage(exception);
        }
        return RedirectToAction(nameof(Invoices));
    }

    [HttpPost]
    public IActionResult ResolveCustomerPayment(int paymentId, bool accepted)
    {
        if (!ModelState.IsValid || paymentId <= 0 || !Request.Form.ContainsKey("accepted")) return BadRequest();
        if (!_userContext.HasPermission("QL_HOA_DON")) return StatusCode(StatusCodes.Status403Forbidden);
        var result = _db.ResolveCustomerPayment(paymentId, StaffId, accepted);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Invoices));
    }

    [HttpGet]
    public async Task<IActionResult> InvoiceDetails(int id, CancellationToken ct)
    {
        var email = BillingEmail;
        if (email is null) return StatusCode(StatusCodes.Status403Forbidden);

        try
        {
            var entry = (await _billing.ReadAsync(email, id, ct)).SingleOrDefault();
            if (entry?.Summary.HoaDon is not HoaDon invoice) return NotFound();
            ViewBag.Summary = entry.Summary;
            ViewBag.NhanVien = entry.StaffName ?? "Nhân viên";
            ViewBag.TenWebsite = "QuanLySanBong";
            return View(invoice);
        }
        catch (Exception exception) when (IsBillingFailure(exception))
        {
            TempData["Error"] = BillingFailureMessage(exception);
            return RedirectToAction(nameof(Invoices));
        }
    }

    private string? BillingEmail => _userContext.CurrentUser?.Email;

    private static bool IsBillingFailure(Exception exception) =>
        exception is SqlException or InvalidOperationException or BillingRuleException;

    private string BillingFailureMessage(Exception exception)
    {
        if (exception is BillingRuleException rule) return rule.Message;
        _logger.LogError(exception, "SQL Server invoice operation failed.");
        return "SQL Server chưa xác nhận thao tác. Kiểm tra lại trạng thái hóa đơn trước khi thực hiện lại.";
    }

    [HttpGet]
    public IActionResult MyShifts()
    {
        var shifts = _db.PhanCas
            .Where(p => p.NhanVienID == StaffId)
            .OrderByDescending(p => p.NgayLam)
            .Select(p => (p, _db.CaLams.First(c => c.CaLamID == p.CaLamID)))
            .ToList();

        var reviews = _db.DanhGias.OrderByDescending(r => r.NgayDanhGia).Select(r =>
        {
            var ct = _db.ChiTietDatSans.First(c => c.ChiTietDatSanID == r.ChiTietDatSanID);
            var san = _db.SanBongs.First(s => s.SanID == ct.SanID);
            var ds = _db.DatSans.First(d => d.DatSanID == ct.DatSanID);
            var kh = _db.NguoiDungs.First(u => u.NguoiDungID == ds.KhachHangID);
            return (r, ct, san, kh);
        }).ToList();

        return View(new StaffShiftsViewModel { MyShifts = shifts, PendingReviews = reviews });
    }

    [HttpPost]
    public IActionResult ReplyReview(int danhGiaId, string phanHoi)
    {
        _db.ReplyReview(danhGiaId, phanHoi, StaffId);
        TempData["Success"] = "Đã gửi phản hồi đánh giá.";
        return RedirectToAction(nameof(MyShifts));
    }
}
