using Microsoft.AspNetCore.Mvc;
using SanBongMVC.Filters;
using SanBongMVC.Models;
using SanBongMVC.Services;

namespace SanBongMVC.Controllers;

[RoleAuthorize(UserRole.Customer)]
public class CustomerController : Controller
{
    private readonly MockDataService _data;
    private readonly UserContextService _userContext;

    public CustomerController(MockDataService data, UserContextService userContext)
    {
        _data = data;
        _userContext = userContext;
    }

    private UserAccount GetActiveCustomer()
    {
        return _userContext.CurrentUser ?? _data.Accounts.First(a => a.Role == UserRole.Customer);
    }

    [HttpGet]
    public IActionResult Profile()
    {
        var acc = GetActiveCustomer();
        ViewBag.TotalBookings = _data.Bookings.Count(b => b.CustomerId == acc.Id);
        ViewBag.TotalSpent = _data.Bookings.Where(b => b.CustomerId == acc.Id && b.Status != BookingStatus.Cancelled).Sum(b => b.PaidAmount);
        return View(acc);
    }

    [HttpPost]
    public IActionResult Profile(UserAccount model)
    {
        var acc = GetActiveCustomer();
        model.Id = acc.Id;
        model.Username = acc.Username;
        model.Role = acc.Role;
        var res = _data.SaveAccount(model);
        TempData[res.Success ? "Success" : "Error"] = "Đã cập nhật thông tin cá nhân.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public IActionResult BookPitch(int? pitchId, DateTime? date, int? timeSlotId)
    {
        var pitches = _data.Pitches.Where(p => p.Status != PitchStatus.Maintenance).ToList();
        var selectedPitchId = pitchId ?? pitches.FirstOrDefault()?.Id ?? 1;
        var selectedPitch = _data.Pitches.FirstOrDefault(p => p.Id == selectedPitchId);

        var vm = new BookPitchViewModel
        {
            PitchId = selectedPitchId,
            BookingDate = date ?? DateTime.Today,
            TimeSlotId = timeSlotId ?? _data.TimeSlotPrices.FirstOrDefault(s => s.PitchTypeId == selectedPitch?.PitchTypeId)?.Id ?? 1,
            Pitches = pitches,
            PitchTypes = _data.PitchTypes.ToList(),
            TimeSlots = _data.TimeSlotPrices.OrderBy(s => s.StartHour).ToList(),
            Services = _data.ExtraServices.Where(s => s.IsActive).ToList(),
            ActivePromotions = _data.Promotions.Where(p => p.IsActive && p.EndDate >= DateTime.Today).ToList(),
            DepositPercent = _data.Config.DefaultDepositPercent
        };
        return View(vm);
    }

    [HttpPost]
    public IActionResult BookPitch(BookPitchViewModel model)
    {
        var acc = GetActiveCustomer();
        var result = _data.CreateBooking(
            customerId: acc.Id,
            customerName: acc.FullName,
            customerPhone: acc.Phone,
            pitchId: model.PitchId,
            date: model.BookingDate,
            timeSlotId: model.TimeSlotId,
            serviceIds: model.SelectedServiceIds,
            promoCode: model.PromoCode,
            notes: model.Notes ?? string.Empty,
            payDepositNow: model.PayDepositNow,
            createdByStaff: false
        );

        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            return RedirectToAction(nameof(BookPitch), new { pitchId = model.PitchId, date = model.BookingDate.ToString("yyyy-MM-dd"), timeSlotId = model.TimeSlotId });
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(MyBookings));
    }

    [HttpGet]
    public IActionResult MyBookings(string tab = "all")
    {
        var acc = GetActiveCustomer();
        var bookings = _data.Bookings.Where(b => b.CustomerId == acc.Id).OrderByDescending(b => b.CreatedAt).AsEnumerable();

        bookings = tab switch
        {
            "upcoming" => bookings.Where(b => b.Status is BookingStatus.Pending or BookingStatus.Confirmed or BookingStatus.CheckedIn),
            "history" => bookings.Where(b => b.Status == BookingStatus.Completed),
            "cancelled" => bookings.Where(b => b.Status == BookingStatus.Cancelled),
            _ => bookings
        };

        var items = bookings.Select(b =>
        {
            var pitch = _data.Pitches.FirstOrDefault(p => p.Id == b.PitchId);
            var pType = _data.PitchTypes.FirstOrDefault(t => t.Id == pitch?.PitchTypeId);
            var slot = _data.TimeSlotPrices.FirstOrDefault(s => s.Id == b.TimeSlotId);
            return new CustomerBookingItemViewModel
            {
                Booking = b,
                PitchName = pitch?.Name ?? "Sân bóng",
                PitchCode = pitch?.Code ?? "",
                PitchTypeName = pType?.Name ?? "",
                TimeRange = slot?.TimeRange ?? "",
                HasReviewed = _data.Reviews.Any(r => r.BookingId == b.Id && r.CustomerId == acc.Id)
            };
        }).ToList();

        return View(new CustomerBookingsViewModel
        {
            ActiveTab = tab,
            Items = items,
            TimeSlots = _data.TimeSlotPrices.ToList(),
            Services = _data.ExtraServices.Where(s => s.IsActive).ToList()
        });
    }

    [HttpPost]
    public IActionResult RescheduleBooking(int bookingId, DateTime newDate, int newTimeSlotId)
    {
        var acc = GetActiveCustomer();
        var res = _data.RescheduleBooking(bookingId, acc.Id, newDate, newTimeSlotId);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(MyBookings));
    }

    [HttpPost]
    public IActionResult CancelBooking(int bookingId)
    {
        var acc = GetActiveCustomer();
        var res = _data.CancelBooking(bookingId, acc.Id);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(MyBookings));
    }

    [HttpPost]
    public IActionResult PayDeposit(int bookingId, decimal amount, bool fullPayment)
    {
        var res = _data.PayBooking(bookingId, amount, fullPayment);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(MyBookings));
    }

    [HttpPost]
    public IActionResult AddServiceToBooking(int bookingId, int serviceId, int quantity)
    {
        var res = _data.AddServiceToBooking(bookingId, serviceId, quantity);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(MyBookings));
    }

    [HttpPost]
    public IActionResult ReviewPitch(int pitchId, int? bookingId, int rating, string comment)
    {
        var acc = GetActiveCustomer();
        _data.AddReview(pitchId, bookingId, acc.Id, acc.FullName, rating, comment ?? "");
        TempData["Success"] = "Cảm ơn bạn đã gửi đánh giá sân bóng!";
        return bookingId.HasValue
            ? RedirectToAction(nameof(MyBookings), new { tab = "history" })
            : RedirectToAction("PitchDetails", "Home", new { id = pitchId });
    }
}
