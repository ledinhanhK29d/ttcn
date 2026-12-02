namespace SanBongMVC.Models;

public class PitchCardItem
{
    public Pitch Pitch { get; set; } = new();
    public string PitchTypeName { get; set; } = string.Empty;
    public int PlayerCount { get; set; }
    public double AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public decimal MinSlotPrice { get; set; }
    public decimal MaxSlotPrice { get; set; }
}

public class PitchListViewModel
{
    public string? Keyword { get; set; }
    public int? PitchTypeId { get; set; }
    public PitchStatus? Status { get; set; }
    public decimal? MaxPrice { get; set; }
    public List<PitchType> PitchTypes { get; set; } = new();
    public List<PitchCardItem> Pitches { get; set; } = new();
    public SystemConfig Config { get; set; } = new();
}

public class PitchDetailsViewModel
{
    public Pitch Pitch { get; set; } = new();
    public PitchType PitchType { get; set; } = new();
    public List<TimeSlotPrice> SlotPrices { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();
    public double AverageRating { get; set; }
    public List<ExtraService> AvailableServices { get; set; } = new();
}

public class ScheduleCell
{
    public int PitchId { get; set; }
    public int TimeSlotId { get; set; }
    public decimal Price { get; set; }
    public bool IsBooked { get; set; }
    public bool IsMaintenance { get; set; }
    public Booking? Booking { get; set; }
}

public class PricingScheduleViewModel
{
    public DateTime SelectedDate { get; set; } = DateTime.Today;
    public int? FilterPitchTypeId { get; set; }
    public List<PitchType> PitchTypes { get; set; } = new();
    public List<Pitch> Pitches { get; set; } = new();
    public List<TimeSlotPrice> AllTimeSlots { get; set; } = new();
    public List<string> DistinctTimeRanges { get; set; } = new();
    public List<ScheduleCell> Cells { get; set; } = new();
}

public class BookPitchViewModel
{
    public int PitchId { get; set; }
    public DateTime BookingDate { get; set; } = DateTime.Today;
    public int TimeSlotId { get; set; }
    public string? PromoCode { get; set; }
    public string Notes { get; set; } = string.Empty;
    public bool PayDepositNow { get; set; } = true;
    public List<int> SelectedServiceIds { get; set; } = new();
    public List<Pitch> Pitches { get; set; } = new();
    public List<PitchType> PitchTypes { get; set; } = new();
    public List<TimeSlotPrice> TimeSlots { get; set; } = new();
    public List<ExtraService> Services { get; set; } = new();
    public List<Promotion> ActivePromotions { get; set; } = new();
    public int DepositPercent { get; set; }
}

public class CustomerBookingItemViewModel
{
    public Booking Booking { get; set; } = new();
    public string PitchName { get; set; } = string.Empty;
    public string PitchCode { get; set; } = string.Empty;
    public string PitchTypeName { get; set; } = string.Empty;
    public string TimeRange { get; set; } = string.Empty;
    public bool HasReviewed { get; set; }
}

public class CustomerBookingsViewModel
{
    public string ActiveTab { get; set; } = "all";
    public List<CustomerBookingItemViewModel> Items { get; set; } = new();
    public List<TimeSlotPrice> TimeSlots { get; set; } = new();
    public List<ExtraService> Services { get; set; } = new();
}

public class StaffScheduleViewModel
{
    public DateTime SelectedDate { get; set; } = DateTime.Today;
    public List<Pitch> Pitches { get; set; } = new();
    public List<PitchType> PitchTypes { get; set; } = new();
    public List<TimeSlotPrice> TimeSlots { get; set; } = new();
    public List<Booking> DayBookings { get; set; } = new();
}

public class StaffWalkInBookingViewModel
{
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public int PitchId { get; set; }
    public DateTime BookingDate { get; set; } = DateTime.Today;
    public int TimeSlotId { get; set; }
    public bool CheckInImmediately { get; set; }
    public string Notes { get; set; } = string.Empty;
    public List<Pitch> Pitches { get; set; } = new();
    public List<PitchType> PitchTypes { get; set; } = new();
    public List<TimeSlotPrice> TimeSlots { get; set; } = new();
}

public class StaffInvoicesViewModel
{
    public List<Booking> ReadyForInvoiceBookings { get; set; } = new();
    public List<Invoice> Invoices { get; set; } = new();
    public List<Pitch> Pitches { get; set; } = new();
}

public class RevenueByDayItem
{
    public string Label { get; set; } = string.Empty;
    public decimal PitchRevenue { get; set; }
    public decimal ServiceRevenue { get; set; }
    public decimal Total => PitchRevenue + ServiceRevenue;
}

public class RevenueByPitchItem
{
    public string PitchName { get; set; } = string.Empty;
    public string PitchTypeName { get; set; } = string.Empty;
    public int BookingCount { get; set; }
    public decimal Revenue { get; set; }
}

public class ManagerRevenueViewModel
{
    public DateTime FromDate { get; set; } = DateTime.Today.AddDays(-6);
    public DateTime ToDate { get; set; } = DateTime.Today;
    public decimal TotalRevenue { get; set; }
    public decimal PitchRevenue { get; set; }
    public decimal ServiceRevenue { get; set; }
    public decimal TotalDiscount { get; set; }
    public int TotalBookings { get; set; }
    public int CompletedBookings { get; set; }
    public int CancelledBookings { get; set; }
    public double OccupancyRatePercent { get; set; }
    public List<RevenueByDayItem> DailyChart { get; set; } = new();
    public List<RevenueByPitchItem> PitchBreakdown { get; set; } = new();
}

public class ManagerCustomerStat
{
    public UserAccount Account { get; set; } = new();
    public int TotalBookings { get; set; }
    public decimal TotalSpent { get; set; }
    public DateTime? LastBookingDate { get; set; }
}

public class AdminPermissionsViewModel
{
    public List<string> AllPermissions { get; set; } = new();
    public Dictionary<string, string> PermissionLabels { get; set; } = new();
    public List<RoleDefinition> Roles { get; set; } = new();
    public List<UserAccount> Accounts { get; set; } = new();
    public int? SelectedUserId { get; set; }
}

public class AdminBackupViewModel
{
    public List<BackupRecord> Backups { get; set; } = new();
    public int TotalPitches { get; set; }
    public int TotalBookings { get; set; }
    public int TotalAccounts { get; set; }
    public int TotalInvoices { get; set; }
}

public class LoginViewModel
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
    public List<UserAccount> DemoAccounts { get; set; } = new();
}

public class RegisterViewModel
{
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Vui lòng nhập tên đăng nhập.")]
    [System.ComponentModel.DataAnnotations.MinLength(4, ErrorMessage = "Tên đăng nhập tối thiểu 4 ký tự.")]
    public string Username { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Vui lòng nhập họ và tên.")]
    public string FullName { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [System.ComponentModel.DataAnnotations.Phone(ErrorMessage = "Số điện thoại không hợp lệ.")]
    public string Phone { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Vui lòng nhập email.")]
    [System.ComponentModel.DataAnnotations.EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string Email { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [System.ComponentModel.DataAnnotations.MinLength(3, ErrorMessage = "Mật khẩu tối thiểu 3 ký tự.")]
    public string Password { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Vui lòng xác nhận mật khẩu.")]
    [System.ComponentModel.DataAnnotations.Compare(nameof(Password), ErrorMessage = "Mật khẩu xác nhận không khớp.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    public string? ErrorMessage { get; set; }
}
