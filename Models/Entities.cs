namespace SanBongMVC.Models;

public class PitchType
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int PlayerCount { get; set; }
    public string Dimensions { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public class Pitch
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int PitchTypeId { get; set; }
    public string SurfaceType { get; set; } = "Cỏ nhân tạo FIFA Quality";
    public string Zone { get; set; } = "Khu A";
    public PitchStatus Status { get; set; } = PitchStatus.Available;
    public decimal BasePricePerHour { get; set; }
    public string Amenities { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string AccentColor { get; set; } = "#059669";
}

public class TimeSlotPrice
{
    public int Id { get; set; }
    public string SlotName { get; set; } = string.Empty;
    public int StartHour { get; set; }
    public int EndHour { get; set; }
    public int PitchTypeId { get; set; }
    public decimal Price { get; set; }
    public bool IsPeakHour { get; set; }
    public string Note { get; set; } = string.Empty;

    public string TimeRange => $"{StartHour:00}:00 - {EndHour:00}:00";
}

public class ExtraService
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Promotion
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int DiscountPercent { get; set; }
    public decimal MaxDiscount { get; set; }
    public decimal MinOrderAmount { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool IsActive { get; set; } = true;
}

public class BookingServiceItem
{
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal => Quantity * UnitPrice;
}

public class Booking
{
    public int Id { get; set; }
    public string BookingCode { get; set; } = string.Empty;
    public int? CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public int PitchId { get; set; }
    public DateTime BookingDate { get; set; }
    public int TimeSlotId { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Pending;
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;
    public decimal PitchPrice { get; set; }
    public decimal ServicesTotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount => Math.Max(0, PitchPrice + ServicesTotal - DiscountAmount);
    public decimal PaidAmount { get; set; }
    public decimal RemainingAmount => Math.Max(0, TotalAmount - PaidAmount);
    public string? PromoCode { get; set; }
    public string Notes { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = "Customer";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public List<BookingServiceItem> Services { get; set; } = new();
}

public class Invoice
{
    public int Id { get; set; }
    public string InvoiceCode { get; set; } = string.Empty;
    public int BookingId { get; set; }
    public string BookingCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string PitchName { get; set; } = string.Empty;
    public DateTime IssuedAt { get; set; } = DateTime.Now;
    public string IssuedByStaff { get; set; } = string.Empty;
    public decimal PitchAmount { get; set; }
    public decimal ServiceAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public string PaymentMethod { get; set; } = "Tiền mặt";
    public bool IsSettled { get; set; }
}

public class Review
{
    public int Id { get; set; }
    public int PitchId { get; set; }
    public int? BookingId { get; set; }
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public class MaintenanceRecord
{
    public int Id { get; set; }
    public int PitchId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime ScheduledDate { get; set; }
    public decimal EstimatedCost { get; set; }
    public MaintenanceStatus Status { get; set; } = MaintenanceStatus.Scheduled;
    public string AssignedTeam { get; set; } = string.Empty;
}

public class UserAccount
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = "123456";
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Customer;
    public bool IsLocked { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? LastLoginAt { get; set; }
    public List<string> CustomPermissions { get; set; } = new();
}

public class RoleDefinition
{
    public UserRole Role { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<string> Permissions { get; set; } = new();
}

public class SystemConfig
{
    public string SystemName { get; set; } = "GreenPitch Arena - Hệ thống Quản lý Sân bóng";
    public string Hotline { get; set; } = "0901 234 567";
    public string Address { get; set; } = "128 Nguyễn Văn Linh, Quận 7, TP. HCM";
    public string OpenTime { get; set; } = "05:30";
    public string CloseTime { get; set; } = "23:00";
    public int DefaultDepositPercent { get; set; } = 30;
    public int CancelBeforeHours { get; set; } = 4;
    public string BannerNotice { get; set; } = "Ưu đãi 15% khung giờ sáng khi nhập mã SANGSOM15!";
    public int BackupRetentionDays { get; set; } = 30;
}

public class BackupRecord
{
    public int Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public string CreatedBy { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
    public string SizeLabel { get; set; } = string.Empty;
    public string JsonSnapshot { get; set; } = string.Empty;
}

public class DataSnapshotPayload
{
    public List<PitchType> PitchTypes { get; set; } = new();
    public List<Pitch> Pitches { get; set; } = new();
    public List<TimeSlotPrice> TimeSlotPrices { get; set; } = new();
    public List<ExtraService> ExtraServices { get; set; } = new();
    public List<Promotion> Promotions { get; set; } = new();
    public List<Booking> Bookings { get; set; } = new();
    public List<Invoice> Invoices { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();
    public List<MaintenanceRecord> MaintenanceRecords { get; set; } = new();
    public List<UserAccount> Accounts { get; set; } = new();
    public List<RoleDefinition> Roles { get; set; } = new();
    public SystemConfig Config { get; set; } = new();
}
