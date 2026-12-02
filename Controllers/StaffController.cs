using Microsoft.AspNetCore.Mvc;
using SanBongMVC.Filters;
using SanBongMVC.Models;
using SanBongMVC.Services;

namespace SanBongMVC.Controllers;

[RoleAuthorize(UserRole.Staff, UserRole.Manager)]
public class StaffController : Controller
{
    private readonly MockDataService _data;
    private readonly UserContextService _userContext;

    public StaffController(MockDataService data, UserContextService userContext)
    {
        _data = data;
        _userContext = userContext;
    }

    [HttpGet]
    public IActionResult PendingBookings()
    {
        ViewBag.Pitches = _data.Pitches;
        ViewBag.Slots = _data.TimeSlotPrices;
        var list = _data.Bookings
            .OrderBy(b => b.Status == BookingStatus.Pending ? 0 : 1)
            .ThenByDescending(b => b.CreatedAt)
            .ToList();
        return View(list);
    }

    [HttpPost]
    public IActionResult ConfirmBooking(int bookingId)
    {
        var res = _data.UpdateBookingStatus(bookingId, BookingStatus.Confirmed);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(PendingBookings));
    }

    [HttpPost]
    public IActionResult RejectBooking(int bookingId)
    {
        var res = _data.CancelBooking(bookingId);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(PendingBookings));
    }

    [HttpGet]
    public IActionResult WalkInBooking()
    {
        var pitches = _data.Pitches.Where(p => p.Status != PitchStatus.Maintenance).ToList();
        var vm = new StaffWalkInBookingViewModel
        {
            BookingDate = DateTime.Today,
            PitchId = pitches.FirstOrDefault()?.Id ?? 1,
            Pitches = pitches,
            PitchTypes = _data.PitchTypes.ToList(),
            TimeSlots = _data.TimeSlotPrices.OrderBy(s => s.StartHour).ToList()
        };
        return View(vm);
    }

    [HttpPost]
    public IActionResult WalkInBooking(StaffWalkInBookingViewModel model)
    {
        var res = _data.CreateBooking(
            customerId: null,
            customerName: string.IsNullOrWhiteSpace(model.CustomerName) ? "Khách lẻ tại sân" : model.CustomerName.Trim(),
            customerPhone: model.CustomerPhone ?? "",
            pitchId: model.PitchId,
            date: model.BookingDate,
            timeSlotId: model.TimeSlotId,
            serviceIds: null,
            promoCode: null,
            notes: model.Notes ?? "",
            payDepositNow: false,
            createdByStaff: true,
            checkInImmediately: model.CheckInImmediately
        );

        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return res.Success ? RedirectToAction(nameof(FieldSchedule), new { date = model.BookingDate.ToString("yyyy-MM-dd") }) : RedirectToAction(nameof(WalkInBooking));
    }

    [HttpGet]
    public IActionResult FieldSchedule(DateTime? date)
    {
        var targetDate = date?.Date ?? DateTime.Today;
        var vm = new StaffScheduleViewModel
        {
            SelectedDate = targetDate,
            Pitches = _data.Pitches.ToList(),
            PitchTypes = _data.PitchTypes.ToList(),
            TimeSlots = _data.TimeSlotPrices.OrderBy(s => s.StartHour).ToList(),
            DayBookings = _data.Bookings.Where(b => b.BookingDate.Date == targetDate && b.Status != BookingStatus.Cancelled).ToList()
        };
        return View(vm);
    }

    [HttpPost]
    public IActionResult UpdateBookingStatus(int bookingId, BookingStatus status, DateTime? returnDate)
    {
        var res = _data.UpdateBookingStatus(bookingId, status);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(FieldSchedule), new { date = (returnDate ?? DateTime.Today).ToString("yyyy-MM-dd") });
    }

    [HttpGet]
    public IActionResult PitchStatuses()
    {
        ViewBag.PitchTypes = _data.PitchTypes;
        return View(_data.Pitches.ToList());
    }

    [HttpPost]
    public IActionResult UpdatePitchStatus(int pitchId, PitchStatus status)
    {
        var res = _data.UpdatePitchStatus(pitchId, status);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(PitchStatuses));
    }

    [HttpGet]
    public IActionResult ExtraServices()
    {
        ViewBag.Pitches = _data.Pitches;
        ViewBag.Slots = _data.TimeSlotPrices;
        ViewBag.Services = _data.ExtraServices.Where(s => s.IsActive).ToList();
        var activeBookings = _data.Bookings
            .Where(b => b.Status is BookingStatus.Confirmed or BookingStatus.CheckedIn)
            .OrderByDescending(b => b.Status == BookingStatus.CheckedIn)
            .ThenBy(b => b.BookingDate)
            .ToList();
        return View(activeBookings);
    }

    [HttpPost]
    public IActionResult AddBookingService(int bookingId, int serviceId, int quantity)
    {
        var res = _data.AddServiceToBooking(bookingId, serviceId, quantity);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return RedirectToAction(nameof(ExtraServices));
    }

    [HttpGet]
    public IActionResult Invoices()
    {
        var vm = new StaffInvoicesViewModel
        {
            ReadyForInvoiceBookings = _data.Bookings
                .Where(b => b.Status != BookingStatus.Cancelled && b.PaymentStatus != PaymentStatus.Paid)
                .OrderByDescending(b => b.Status == BookingStatus.CheckedIn)
                .ThenBy(b => b.BookingDate)
                .ToList(),
            Invoices = _data.Invoices.OrderByDescending(i => i.IssuedAt).ToList(),
            Pitches = _data.Pitches.ToList()
        };
        return View(vm);
    }

    [HttpPost]
    public IActionResult CreateOrSettleInvoice(int bookingId, string paymentMethod)
    {
        var staffName = _userContext.DisplayName;
        var res = _data.CreateOrSettleInvoice(bookingId, staffName, paymentMethod);
        TempData[res.Success ? "Success" : "Error"] = res.Message;
        return res.Success && res.Invoice != null
            ? RedirectToAction(nameof(InvoiceDetails), new { id = res.Invoice.Id })
            : RedirectToAction(nameof(Invoices));
    }

    [HttpGet]
    public IActionResult InvoiceDetails(int id)
    {
        var invoice = _data.Invoices.FirstOrDefault(i => i.Id == id);
        if (invoice == null) return NotFound();
        ViewBag.Booking = _data.Bookings.FirstOrDefault(b => b.Id == invoice.BookingId);
        ViewBag.Config = _data.Config;
        return View(invoice);
    }
}
