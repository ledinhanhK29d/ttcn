using Microsoft.AspNetCore.Mvc;
using SanBongMVC.Filters;
using SanBongMVC.Models;
using SanBongMVC.Services;

namespace SanBongMVC.Controllers;

[RoleAuthorize(UserRole.Manager)]
public class ManagerController : Controller
{
    private readonly MockDataService _data;

    public ManagerController(MockDataService data)
    {
        _data = data;
    }

    // 1. Quản lý sân bóng
    [HttpGet]
    public IActionResult Pitches()
    {
        ViewBag.PitchTypes = _data.PitchTypes.ToList();
        return View(_data.Pitches.OrderBy(p => p.Id).ToList());
    }

    [HttpPost]
    public IActionResult SavePitch(Pitch model)
    {
        _data.SavePitch(model);
        TempData["Success"] = $"Đã lưu thông tin sân {model.Name}.";
        return RedirectToAction(nameof(Pitches));
    }

    [HttpPost]
    public IActionResult DeletePitch(int id)
    {
        var res = _data.DeletePitch(id);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(Pitches));
    }

    // 2. Quản lý loại sân
    [HttpGet]
    public IActionResult PitchTypes()
    {
        ViewBag.Pitches = _data.Pitches.ToList();
        return View(_data.PitchTypes.OrderBy(t => t.Id).ToList());
    }

    [HttpPost]
    public IActionResult SavePitchType(PitchType model)
    {
        _data.SavePitchType(model);
        TempData["Success"] = $"Đã lưu loại sân {model.Name}.";
        return RedirectToAction(nameof(PitchTypes));
    }

    [HttpPost]
    public IActionResult DeletePitchType(int id)
    {
        var res = _data.DeletePitchType(id);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(PitchTypes));
    }

    // 3. Quản lý khung giờ và bảng giá
    [HttpGet]
    public IActionResult TimeSlotPrices(int? pitchTypeId)
    {
        ViewBag.PitchTypes = _data.PitchTypes.ToList();
        ViewBag.FilterPitchTypeId = pitchTypeId;
        var list = _data.TimeSlotPrices
            .Where(s => !pitchTypeId.HasValue || s.PitchTypeId == pitchTypeId.Value)
            .OrderBy(s => s.PitchTypeId)
            .ThenBy(s => s.StartHour)
            .ToList();
        return View(list);
    }

    [HttpPost]
    public IActionResult SaveTimeSlotPrice(TimeSlotPrice model)
    {
        _data.SaveTimeSlotPrice(model);
        TempData["Success"] = $"Đã lưu khung giờ {model.SlotName} ({model.TimeRange}).";
        return RedirectToAction(nameof(TimeSlotPrices), new { pitchTypeId = model.PitchTypeId });
    }

    [HttpPost]
    public IActionResult DeleteTimeSlotPrice(int id)
    {
        _data.DeleteTimeSlotPrice(id);
        TempData["Success"] = "Đã xóa khung giờ giá.";
        return RedirectToAction(nameof(TimeSlotPrices));
    }

    // 4. Quản lý đơn đặt sân
    [HttpGet]
    public IActionResult AllBookings(BookingStatus? status, string? keyword)
    {
        ViewBag.Pitches = _data.Pitches.ToList();
        ViewBag.Slots = _data.TimeSlotPrices.ToList();
        ViewBag.FilterStatus = status;
        ViewBag.Keyword = keyword;

        var query = _data.Bookings.AsEnumerable();
        if (status.HasValue)
            query = query.Where(b => b.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim().ToLowerInvariant();
            query = query.Where(b => b.BookingCode.ToLowerInvariant().Contains(kw)
                || b.CustomerName.ToLowerInvariant().Contains(kw)
                || b.CustomerPhone.Contains(kw));
        }

        return View(query.OrderByDescending(b => b.CreatedAt).ToList());
    }

    [HttpPost]
    public IActionResult UpdateBookingStatus(int bookingId, BookingStatus status)
    {
        var res = _data.UpdateBookingStatus(bookingId, status);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(AllBookings));
    }

    // 5. Quản lý nhân viên
    [HttpGet]
    public IActionResult StaffList()
    {
        var staff = _data.Accounts.Where(a => a.Role == UserRole.Staff).OrderBy(a => a.Id).ToList();
        return View(staff);
    }

    [HttpPost]
    public IActionResult SaveStaff(UserAccount model)
    {
        model.Role = UserRole.Staff;
        if (model.Id == 0 && string.IsNullOrWhiteSpace(model.Password))
            model.Password = "123";
        var res = _data.SaveAccount(model);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(StaffList));
    }

    [HttpPost]
    public IActionResult ToggleStaffLock(int id)
    {
        var res = _data.ToggleAccountLock(id);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(StaffList));
    }

    // 6. Quản lý khách hàng
    [HttpGet]
    public IActionResult Customers(string? keyword)
    {
        ViewBag.Keyword = keyword;
        var customers = _data.Accounts.Where(a => a.Role == UserRole.Customer);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim().ToLowerInvariant();
            customers = customers.Where(c => c.FullName.ToLowerInvariant().Contains(kw)
                || c.Phone.Contains(kw)
                || c.Email.ToLowerInvariant().Contains(kw));
        }

        var stats = customers.Select(c =>
        {
            var cBookings = _data.Bookings.Where(b => b.CustomerId == c.Id && b.Status != BookingStatus.Cancelled).ToList();
            return new ManagerCustomerStat
            {
                Account = c,
                TotalBookings = cBookings.Count,
                TotalSpent = cBookings.Sum(b => b.PaidAmount),
                LastBookingDate = cBookings.OrderByDescending(b => b.BookingDate).FirstOrDefault()?.BookingDate
            };
        }).OrderByDescending(s => s.TotalSpent).ToList();

        return View(stats);
    }

    // 7. Quản lý dịch vụ
    [HttpGet]
    public IActionResult Services()
    {
        return View(_data.ExtraServices.OrderBy(s => s.Id).ToList());
    }

    [HttpPost]
    public IActionResult SaveService(ExtraService model)
    {
        _data.SaveService(model);
        TempData["Success"] = $"Đã lưu dịch vụ {model.Name}.";
        return RedirectToAction(nameof(Services));
    }

    [HttpPost]
    public IActionResult ToggleServiceStatus(int id)
    {
        var svc = _data.ExtraServices.FirstOrDefault(s => s.Id == id);
        if (svc != null)
        {
            svc.IsActive = !svc.IsActive;
            TempData["Success"] = $"Đã {(svc.IsActive ? "kích hoạt" : "tạm ngưng")} dịch vụ {svc.Name}.";
        }
        return RedirectToAction(nameof(Services));
    }

    // 8. Quản lý khuyến mãi
    [HttpGet]
    public IActionResult Promotions()
    {
        return View(_data.Promotions.OrderByDescending(p => p.Id).ToList());
    }

    [HttpPost]
    public IActionResult SavePromotion(Promotion model)
    {
        _data.SavePromotion(model);
        TempData["Success"] = $"Đã lưu mã khuyến mãi {model.Code.ToUpperInvariant()}.";
        return RedirectToAction(nameof(Promotions));
    }

    [HttpPost]
    public IActionResult TogglePromotionStatus(int id)
    {
        var promo = _data.Promotions.FirstOrDefault(p => p.Id == id);
        if (promo != null)
        {
            promo.IsActive = !promo.IsActive;
            TempData["Success"] = $"Đã {(promo.IsActive ? "bật" : "tắt")} khuyến mãi {promo.Code}.";
        }
        return RedirectToAction(nameof(Promotions));
    }

    // 9. Quản lý bảo trì sân
    [HttpGet]
    public IActionResult Maintenance()
    {
        ViewBag.Pitches = _data.Pitches.ToList();
        return View(_data.MaintenanceRecords.OrderByDescending(m => m.ScheduledDate).ToList());
    }

    [HttpPost]
    public IActionResult CreateMaintenance(MaintenanceRecord model)
    {
        _data.CreateMaintenance(model);
        TempData["Success"] = "Đã tạo lịch bảo trì sân.";
        return RedirectToAction(nameof(Maintenance));
    }

    [HttpPost]
    public IActionResult UpdateMaintenanceStatus(int id, MaintenanceStatus status)
    {
        _data.UpdateMaintenanceStatus(id, status);
        TempData["Success"] = $"Đã cập nhật tiến độ bảo trì sang: {status.ToVietnamese()}.";
        return RedirectToAction(nameof(Maintenance));
    }

    // 10. Thống kê, báo cáo doanh thu
    [HttpGet]
    public IActionResult RevenueReport(DateTime? fromDate, DateTime? toDate)
    {
        var from = fromDate?.Date ?? DateTime.Today.AddDays(-6);
        var to = toDate?.Date ?? DateTime.Today;
        if (to < from) to = from;
        var vm = _data.BuildRevenueReport(from, to);
        return View(vm);
    }
}
