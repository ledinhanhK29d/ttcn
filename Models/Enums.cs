namespace SanBongMVC.Models;

public enum UserRole
{
    Guest = 0,
    Customer = 1,
    Staff = 2,
    Manager = 3,
    Admin = 4
}

public enum PitchStatus
{
    Available = 0,
    Occupied = 1,
    Maintenance = 2
}

public enum BookingStatus
{
    Pending = 0,
    Confirmed = 1,
    CheckedIn = 2,
    Completed = 3,
    Cancelled = 4
}

public enum PaymentStatus
{
    Unpaid = 0,
    Deposited = 1,
    Paid = 2
}

public enum MaintenanceStatus
{
    Scheduled = 0,
    InProgress = 1,
    Completed = 2
}

public static class EnumExtensions
{
    public static string ToVietnamese(this UserRole role) => role switch
    {
        UserRole.Guest => "Khách vãng lai",
        UserRole.Customer => "Khách hàng",
        UserRole.Staff => "Nhân viên",
        UserRole.Manager => "Quản lý",
        UserRole.Admin => "Quản trị viên",
        _ => role.ToString()
    };

    public static string ToBadgeClass(this UserRole role) => role switch
    {
        UserRole.Guest => "bg-secondary",
        UserRole.Customer => "bg-primary",
        UserRole.Staff => "bg-info text-dark",
        UserRole.Manager => "bg-warning text-dark",
        UserRole.Admin => "bg-danger",
        _ => "bg-secondary"
    };

    public static string ToVietnamese(this PitchStatus status) => status switch
    {
        PitchStatus.Available => "Sẵn sàng",
        PitchStatus.Occupied => "Đang sử dụng",
        PitchStatus.Maintenance => "Đang bảo trì",
        _ => status.ToString()
    };

    public static string ToBadgeClass(this PitchStatus status) => status switch
    {
        PitchStatus.Available => "badge-soft-success",
        PitchStatus.Occupied => "badge-soft-warning",
        PitchStatus.Maintenance => "badge-soft-danger",
        _ => "bg-secondary"
    };

    public static string ToVietnamese(this BookingStatus status) => status switch
    {
        BookingStatus.Pending => "Chờ xác nhận",
        BookingStatus.Confirmed => "Đã xác nhận",
        BookingStatus.CheckedIn => "Đang thi đấu",
        BookingStatus.Completed => "Hoàn thành",
        BookingStatus.Cancelled => "Đã hủy",
        _ => status.ToString()
    };

    public static string ToBadgeClass(this BookingStatus status) => status switch
    {
        BookingStatus.Pending => "badge-soft-warning",
        BookingStatus.Confirmed => "badge-soft-info",
        BookingStatus.CheckedIn => "badge-soft-primary",
        BookingStatus.Completed => "badge-soft-success",
        BookingStatus.Cancelled => "badge-soft-danger",
        _ => "bg-secondary"
    };

    public static string ToVietnamese(this PaymentStatus status) => status switch
    {
        PaymentStatus.Unpaid => "Chưa thanh toán",
        PaymentStatus.Deposited => "Đã đặt cọc",
        PaymentStatus.Paid => "Đã thanh toán",
        _ => status.ToString()
    };

    public static string ToBadgeClass(this PaymentStatus status) => status switch
    {
        PaymentStatus.Unpaid => "badge-soft-danger",
        PaymentStatus.Deposited => "badge-soft-warning",
        PaymentStatus.Paid => "badge-soft-success",
        _ => "bg-secondary"
    };

    public static string ToVietnamese(this MaintenanceStatus status) => status switch
    {
        MaintenanceStatus.Scheduled => "Đã lên lịch",
        MaintenanceStatus.InProgress => "Đang thực hiện",
        MaintenanceStatus.Completed => "Đã hoàn tất",
        _ => status.ToString()
    };

    public static string ToBadgeClass(this MaintenanceStatus status) => status switch
    {
        MaintenanceStatus.Scheduled => "badge-soft-info",
        MaintenanceStatus.InProgress => "badge-soft-warning",
        MaintenanceStatus.Completed => "badge-soft-success",
        _ => "bg-secondary"
    };
}
