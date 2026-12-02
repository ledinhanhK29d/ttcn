using System.Text.Json;
using SanBongMVC.Models;

namespace SanBongMVC.Services;

public class MockDataService
{
    private readonly object _lock = new();

    public List<PitchType> PitchTypes { get; private set; } = new();
    public List<Pitch> Pitches { get; private set; } = new();
    public List<TimeSlotPrice> TimeSlotPrices { get; private set; } = new();
    public List<ExtraService> ExtraServices { get; private set; } = new();
    public List<Promotion> Promotions { get; private set; } = new();
    public List<Booking> Bookings { get; private set; } = new();
    public List<Invoice> Invoices { get; private set; } = new();
    public List<Review> Reviews { get; private set; } = new();
    public List<MaintenanceRecord> MaintenanceRecords { get; private set; } = new();
    public List<UserAccount> Accounts { get; private set; } = new();
    public List<RoleDefinition> Roles { get; private set; } = new();
    public SystemConfig Config { get; private set; } = new();
    public List<BackupRecord> Backups { get; private set; } = new();

    public static readonly Dictionary<string, string> AllPermissionsCatalog = new()
    {
        ["Pitch.View"] = "Xem danh sách & thông tin sân",
        ["Booking.CreateOnline"] = "Đặt sân trực tuyến & thêm dịch vụ",
        ["Booking.ManageOwn"] = "Thay đổi, hủy lịch & thanh toán cọc",
        ["Review.Create"] = "Đánh giá chất lượng sân bóng",
        ["Booking.Confirm"] = "Tiếp nhận & xác nhận đơn đặt sân",
        ["Booking.WalkIn"] = "Đặt sân trực tiếp cho khách",
        ["Schedule.Manage"] = "Quản lý lịch sử dụng & trạng thái sân",
        ["Service.Charge"] = "Ghi nhận dịch vụ phát sinh",
        ["Invoice.Collect"] = "Lập hóa đơn & thu tiền",
        ["Catalog.Manage"] = "Quản lý sân, loại sân, khung giờ, giá",
        ["Operations.Manage"] = "Quản lý dịch vụ, khuyến mãi, bảo trì",
        ["Staff.Manage"] = "Quản lý nhân sự & danh sách khách hàng",
        ["Report.View"] = "Thống kê, báo cáo doanh thu",
        ["Account.Manage"] = "Quản lý tài khoản & khóa/mở khóa",
        ["Role.Permission"] = "Quản lý vai trò & phân quyền",
        ["System.Admin"] = "Cấu hình hệ thống & sao lưu/phục hồi"
    };

    public MockDataService()
    {
        SeedData();
    }

    private void SeedData()
    {
        var today = DateTime.Today;

        PitchTypes = new List<PitchType>
        {
            new() { Id = 1, Name = "Sân 5 người", PlayerCount = 10, Dimensions = "40m x 20m", Description = "Phù hợp đá giao hữu nhóm nhỏ, mặt cỏ êm." },
            new() { Id = 2, Name = "Sân 7 người", PlayerCount = 14, Dimensions = "55m x 35m", Description = "Chuẩn thi đấu phong trào 7v7, đèn LED chống chói." },
            new() { Id = 3, Name = "Sân 11 người", PlayerCount = 22, Dimensions = "100m x 64m", Description = "Sân tiêu chuẩn giải đấu chuyên nghiệp, có khán đài." }
        };

        Pitches = new List<Pitch>
        {
            new() { Id = 1, Code = "S5-A1", Name = "Sân 5A - Thảo Điền", PitchTypeId = 1, SurfaceType = "Cỏ nhân tạo 50mm", Zone = "Khu A", Status = PitchStatus.Available, BasePricePerHour = 280_000, Amenities = "Đèn LED, Mái che 1 phần, Nước miễn phí", Description = "Sân 5 thoáng mát, gần khu vực giữ xe và căn tin.", AccentColor = "#059669" },
            new() { Id = 2, Code = "S5-A2", Name = "Sân 5B - Galaxy", PitchTypeId = 1, SurfaceType = "Cỏ nhân tạo FIFA", Zone = "Khu A", Status = PitchStatus.Occupied, BasePricePerHour = 300_000, Amenities = "Đèn LED cao áp, Khán đài mini, Wifi", Description = "Mặt cỏ mới thay năm 2026, độ nảy bóng chuẩn.", AccentColor = "#0d9488" },
            new() { Id = 3, Code = "S7-B1", Name = "Sân 7A - Champions", PitchTypeId = 2, SurfaceType = "Cỏ nhân tạo FIFA Quality", Zone = "Khu B", Status = PitchStatus.Available, BasePricePerHour = 500_000, Amenities = "Phòng thay đồ, Tủ locker, Camera highlight", Description = "Sân 7 bán chạy nhất hệ thống, hỗ trợ quay video trận đấu.", AccentColor = "#0284c7" },
            new() { Id = 4, Code = "S7-B2", Name = "Sân 7B - Premier", PitchTypeId = 2, SurfaceType = "Cỏ nhân tạo cao cấp", Zone = "Khu B", Status = PitchStatus.Available, BasePricePerHour = 480_000, Amenities = "Đèn pha 1000W, Ghế dự bị có mái che", Description = "Phù hợp đặt lịch cố định hàng tuần cho công ty.", AccentColor = "#2563eb" },
            new() { Id = 5, Code = "S7-B3", Name = "Sân 7C - Arena", PitchTypeId = 2, SurfaceType = "Cỏ nhân tạo hạt cao su EPDM", Zone = "Khu C", Status = PitchStatus.Maintenance, BasePricePerHour = 450_000, Amenities = "Tủ lạnh đồ uống, Bãi xe ô tô", Description = "Đang bảo dưỡng định kỳ hệ thống thoát nước.", AccentColor = "#d97706" },
            new() { Id = 6, Code = "S11-C1", Name = "Sân 11 - Đại Dương", PitchTypeId = 3, SurfaceType = "Cỏ tự nhiên lai nhân tạo", Zone = "Khu Trung Tâm", Status = PitchStatus.Available, BasePricePerHour = 1_200_000, Amenities = "Khán đài 300 chỗ, Phòng VIP, Bảng tỷ số điện tử", Description = "Sân 11 tổ chức giải đấu doanh nghiệp và sự kiện thể thao.", AccentColor = "#7c3aed" }
        };

        TimeSlotPrices = new List<TimeSlotPrice>
        {
            // Sân 5
            new() { Id = 1, SlotName = "Sáng sớm", StartHour = 6, EndHour = 8, PitchTypeId = 1, Price = 220_000, IsPeakHour = false, Note = "Giờ ưu đãi buổi sáng" },
            new() { Id = 2, SlotName = "Trưa - Chiều", StartHour = 14, EndHour = 16, PitchTypeId = 1, Price = 250_000, IsPeakHour = false, Note = "Khung giờ tiêu chuẩn" },
            new() { Id = 3, SlotName = "Chiều vàng", StartHour = 17, EndHour = 19, PitchTypeId = 1, Price = 380_000, IsPeakHour = true, Note = "Giờ cao điểm sau giờ làm" },
            new() { Id = 4, SlotName = "Tối vàng", StartHour = 19, EndHour = 21, PitchTypeId = 1, Price = 420_000, IsPeakHour = true, Note = "Giờ vàng buổi tối + đèn pha" },
            new() { Id = 5, SlotName = "Tối muộn", StartHour = 21, EndHour = 23, PitchTypeId = 1, Price = 300_000, IsPeakHour = false, Note = "Giảm giá khung khuya" },

            // Sân 7
            new() { Id = 6, SlotName = "Sáng sớm", StartHour = 6, EndHour = 8, PitchTypeId = 2, Price = 400_000, IsPeakHour = false, Note = "Giờ ưu đãi buổi sáng" },
            new() { Id = 7, SlotName = "Trưa - Chiều", StartHour = 14, EndHour = 16, PitchTypeId = 2, Price = 450_000, IsPeakHour = false, Note = "Khung giờ tiêu chuẩn" },
            new() { Id = 8, SlotName = "Chiều vàng", StartHour = 17, EndHour = 19, PitchTypeId = 2, Price = 650_000, IsPeakHour = true, Note = "Giờ cao điểm" },
            new() { Id = 9, SlotName = "Tối vàng", StartHour = 19, EndHour = 21, PitchTypeId = 2, Price = 750_000, IsPeakHour = true, Note = "Giờ vàng buổi tối" },
            new() { Id = 10, SlotName = "Tối muộn", StartHour = 21, EndHour = 23, PitchTypeId = 2, Price = 520_000, IsPeakHour = false, Note = "Khung tối muộn" },

            // Sân 11
            new() { Id = 11, SlotName = "Sáng sớm", StartHour = 6, EndHour = 8, PitchTypeId = 3, Price = 950_000, IsPeakHour = false, Note = "Đá giải buổi sáng" },
            new() { Id = 12, SlotName = "Trưa - Chiều", StartHour = 14, EndHour = 16, PitchTypeId = 3, Price = 1_100_000, IsPeakHour = false, Note = "Khung tiêu chuẩn" },
            new() { Id = 13, SlotName = "Chiều vàng", StartHour = 17, EndHour = 19, PitchTypeId = 3, Price = 1_500_000, IsPeakHour = true, Note = "Giờ cao điểm" },
            new() { Id = 14, SlotName = "Tối vàng", StartHour = 19, EndHour = 21, PitchTypeId = 3, Price = 1_750_000, IsPeakHour = true, Note = "Giờ vàng có đèn sân vận động" },
            new() { Id = 15, SlotName = "Tối muộn", StartHour = 21, EndHour = 23, PitchTypeId = 3, Price = 1_200_000, IsPeakHour = false, Note = "Khung tối muộn" }
        };

        ExtraServices = new List<ExtraService>
        {
            new() { Id = 1, Name = "Nước suối đóng chai (Thùng 24)", Category = "Đồ uống", Unit = "Thùng", Price = 110_000, Stock = 45, IsActive = true },
            new() { Id = 2, Name = "Nước tăng lực / Thể thao", Category = "Đồ uống", Unit = "Chai", Price = 15_000, Stock = 180, IsActive = true },
            new() { Id = 3, Name = "Thuê áo Bib chia đội (14 áo)", Category = "Dụng cụ", Unit = "Bộ", Price = 40_000, Stock = 25, IsActive = true },
            new() { Id = 4, Name = "Thuê bóng thi đấu Động Lực", Category = "Dụng cụ", Unit = "Quả", Price = 50_000, Stock = 30, IsActive = true },
            new() { Id = 5, Name = "Thuê trọng tài điều hành", Category = "Nhân sự", Unit = "Trận", Price = 250_000, Stock = 10, IsActive = true },
            new() { Id = 6, Name = "Thuê giày đinh TF", Category = "Dụng cụ", Unit = "Đôi", Price = 45_000, Stock = 40, IsActive = true }
        };

        Promotions = new List<Promotion>
        {
            new() { Id = 1, Code = "SANGSOM15", Title = "Giảm 15% đặt sân buổi sáng", DiscountPercent = 15, MaxDiscount = 150_000, MinOrderAmount = 200_000, StartDate = today.AddDays(-15), EndDate = today.AddDays(45), IsActive = true },
            new() { Id = 2, Code = "THANHVIEN10", Title = "Ưu đãi 10% khách hàng thân thiết", DiscountPercent = 10, MaxDiscount = 200_000, MinOrderAmount = 300_000, StartDate = today.AddDays(-30), EndDate = today.AddDays(60), IsActive = true },
            new() { Id = 3, Code = "GIAIDAU20", Title = "Giảm 20% đặt sân 11 người", DiscountPercent = 20, MaxDiscount = 400_000, MinOrderAmount = 900_000, StartDate = today.AddDays(-5), EndDate = today.AddDays(25), IsActive = true }
        };

        Roles = new List<RoleDefinition>
        {
            new()
            {
                Role = UserRole.Guest,
                DisplayName = "Khách vãng lai",
                Description = "Người dùng chưa đăng nhập, xem thông tin sân, tìm kiếm và xem bảng giá/lịch trống.",
                Permissions = new() { "Pitch.View" }
            },
            new()
            {
                Role = UserRole.Customer,
                DisplayName = "Khách hàng",
                Description = "Khách đặt sân trực tuyến, quản lý lịch đặt, đặt cọc, gọi thêm dịch vụ và đánh giá.",
                Permissions = new() { "Pitch.View", "Booking.CreateOnline", "Booking.ManageOwn", "Review.Create" }
            },
            new()
            {
                Role = UserRole.Staff,
                DisplayName = "Nhân viên sân",
                Description = "Tiếp nhận đơn, đặt hộ khách vãng lai, check-in sân, thêm dịch vụ phát sinh và thu tiền.",
                Permissions = new() { "Pitch.View", "Booking.Confirm", "Booking.WalkIn", "Schedule.Manage", "Service.Charge", "Invoice.Collect" }
            },
            new()
            {
                Role = UserRole.Manager,
                DisplayName = "Quản lý vận hành",
                Description = "Quản lý danh mục sân, bảng giá, khuyến mãi, bảo trì, nhân sự và xem báo cáo doanh thu.",
                Permissions = new() { "Pitch.View", "Booking.Confirm", "Schedule.Manage", "Catalog.Manage", "Operations.Manage", "Staff.Manage", "Report.View" }
            },
            new()
            {
                Role = UserRole.Admin,
                DisplayName = "Quản trị viên hệ thống",
                Description = "Toàn quyền quản trị tài khoản, vai trò, phân quyền, cấu hình và sao lưu/phục hồi.",
                Permissions = AllPermissionsCatalog.Keys.ToList()
            }
        };

        Accounts = new List<UserAccount>
        {
            new() { Id = 1, Username = "khachhang1", Password = "123", FullName = "Nguyễn Minh Tuấn", Email = "tuan.nguyen@gmail.com", Phone = "0909111222", Role = UserRole.Customer, IsLocked = false, CreatedAt = today.AddDays(-60), LastLoginAt = today.AddHours(-3) },
            new() { Id = 2, Username = "khachhang2", Password = "123", FullName = "Trần Hoàng Nam", Email = "nam.tran@gmail.com", Phone = "0912333444", Role = UserRole.Customer, IsLocked = false, CreatedAt = today.AddDays(-45), LastLoginAt = today.AddDays(-1) },
            new() { Id = 3, Username = "nhanvien1", Password = "123", FullName = "Lê Thị Thu Hà", Email = "ha.le@greenpitch.vn", Phone = "0988555666", Role = UserRole.Staff, IsLocked = false, CreatedAt = today.AddDays(-120), LastLoginAt = today.AddHours(-1) },
            new() { Id = 4, Username = "nhanvien2", Password = "123", FullName = "Phạm Văn Đức", Email = "duc.pham@greenpitch.vn", Phone = "0977888999", Role = UserRole.Staff, IsLocked = false, CreatedAt = today.AddDays(-90), LastLoginAt = today.AddDays(-2) },
            new() { Id = 5, Username = "quanly", Password = "123", FullName = "Võ Quốc Bảo", Email = "bao.vo@greenpitch.vn", Phone = "0903000111", Role = UserRole.Manager, IsLocked = false, CreatedAt = today.AddDays(-200), LastLoginAt = today },
            new() { Id = 6, Username = "admin", Password = "123", FullName = "Đặng Hữu Thắng", Email = "admin@greenpitch.vn", Phone = "0901234567", Role = UserRole.Admin, IsLocked = false, CreatedAt = today.AddDays(-365), LastLoginAt = today }
        };

        Bookings = new List<Booking>
        {
            new()
            {
                Id = 1, BookingCode = "SB-202601", CustomerId = 1, CustomerName = "Nguyễn Minh Tuấn", CustomerPhone = "0909111222",
                PitchId = 1, BookingDate = today, TimeSlotId = 3, Status = BookingStatus.Confirmed, PaymentStatus = PaymentStatus.Deposited,
                PitchPrice = 380_000, ServicesTotal = 110_000, DiscountAmount = 0, PaidAmount = 150_000,
                Notes = "Đội FC Thảo Điền đá giao hữu", CreatedBy = "Customer", CreatedAt = today.AddDays(-1),
                Services = new() { new() { ServiceId = 1, ServiceName = "Nước suối đóng chai (Thùng 24)", Unit = "Thùng", Quantity = 1, UnitPrice = 110_000 } }
            },
            new()
            {
                Id = 2, BookingCode = "SB-202602", CustomerId = 1, CustomerName = "Nguyễn Minh Tuấn", CustomerPhone = "0909111222",
                PitchId = 3, BookingDate = today, TimeSlotId = 9, Status = BookingStatus.Pending, PaymentStatus = PaymentStatus.Unpaid,
                PitchPrice = 750_000, ServicesTotal = 40_000, DiscountAmount = 75_000, PromoCode = "THANHVIEN10", PaidAmount = 0,
                Notes = "Cần chuẩn bị thêm áo bib", CreatedBy = "Customer", CreatedAt = today.AddHours(-2),
                Services = new() { new() { ServiceId = 3, ServiceName = "Thuê áo Bib chia đội (14 áo)", Unit = "Bộ", Quantity = 1, UnitPrice = 40_000 } }
            },
            new()
            {
                Id = 3, BookingCode = "SB-202603", CustomerId = 2, CustomerName = "Trần Hoàng Nam", CustomerPhone = "0912333444",
                PitchId = 2, BookingDate = today, TimeSlotId = 4, Status = BookingStatus.CheckedIn, PaymentStatus = PaymentStatus.Deposited,
                PitchPrice = 420_000, ServicesTotal = 155_000, DiscountAmount = 0, PaidAmount = 200_000,
                Notes = "Đã nhận sân", CreatedBy = "Staff", CreatedAt = today.AddHours(-4),
                Services = new()
                {
                    new() { ServiceId = 1, ServiceName = "Nước suối đóng chai (Thùng 24)", Unit = "Thùng", Quantity = 1, UnitPrice = 110_000 },
                    new() { ServiceId = 2, ServiceName = "Nước tăng lực / Thể thao", Unit = "Chai", Quantity = 3, UnitPrice = 15_000 }
                }
            },
            new()
            {
                Id = 4, BookingCode = "SB-202604", CustomerId = 1, CustomerName = "Nguyễn Minh Tuấn", CustomerPhone = "0909111222",
                PitchId = 3, BookingDate = today.AddDays(-2), TimeSlotId = 8, Status = BookingStatus.Completed, PaymentStatus = PaymentStatus.Paid,
                PitchPrice = 650_000, ServicesTotal = 290_000, DiscountAmount = 0, PaidAmount = 940_000,
                Notes = "Hoàn thành trận đấu", CreatedBy = "Customer", CreatedAt = today.AddDays(-4),
                Services = new()
                {
                    new() { ServiceId = 5, ServiceName = "Thuê trọng tài điều hành", Unit = "Trận", Quantity = 1, UnitPrice = 250_000 },
                    new() { ServiceId = 3, ServiceName = "Thuê áo Bib chia đội (14 áo)", Unit = "Bộ", Quantity = 1, UnitPrice = 40_000 }
                }
            },
            new()
            {
                Id = 5, BookingCode = "SB-202605", CustomerId = 2, CustomerName = "Trần Hoàng Nam", CustomerPhone = "0912333444",
                PitchId = 6, BookingDate = today.AddDays(-1), TimeSlotId = 14, Status = BookingStatus.Completed, PaymentStatus = PaymentStatus.Paid,
                PitchPrice = 1_750_000, ServicesTotal = 360_000, DiscountAmount = 350_000, PromoCode = "GIAIDAU20", PaidAmount = 1_760_000,
                Notes = "Giải giao hữu công ty ABC", CreatedBy = "Customer", CreatedAt = today.AddDays(-5),
                Services = new()
                {
                    new() { ServiceId = 1, ServiceName = "Nước suối đóng chai (Thùng 24)", Unit = "Thùng", Quantity = 1, UnitPrice = 110_000 },
                    new() { ServiceId = 5, ServiceName = "Thuê trọng tài điều hành", Unit = "Trận", Quantity = 1, UnitPrice = 250_000 }
                }
            },
            new()
            {
                Id = 6, BookingCode = "SB-202606", CustomerId = null, CustomerName = "Đoàn Thanh Niên P.5", CustomerPhone = "0933444555",
                PitchId = 4, BookingDate = today.AddDays(1), TimeSlotId = 8, Status = BookingStatus.Pending, PaymentStatus = PaymentStatus.Unpaid,
                PitchPrice = 650_000, ServicesTotal = 0, DiscountAmount = 0, PaidAmount = 0,
                Notes = "Khách gọi điện đặt trước", CreatedBy = "Staff", CreatedAt = today.AddHours(-1)
            },
            new()
            {
                Id = 7, BookingCode = "SB-202607", CustomerId = 1, CustomerName = "Nguyễn Minh Tuấn", CustomerPhone = "0909111222",
                PitchId = 1, BookingDate = today.AddDays(-4), TimeSlotId = 1, Status = BookingStatus.Completed, PaymentStatus = PaymentStatus.Paid,
                PitchPrice = 220_000, ServicesTotal = 50_000, DiscountAmount = 33_000, PromoCode = "SANGSOM15", PaidAmount = 237_000,
                Notes = "Đặt sân sáng sớm", CreatedBy = "Customer", CreatedAt = today.AddDays(-6),
                Services = new() { new() { ServiceId = 4, ServiceName = "Thuê bóng thi đấu Động Lực", Unit = "Quả", Quantity = 1, UnitPrice = 50_000 } }
            }
        };

        Invoices = new List<Invoice>
        {
            new() { Id = 1, InvoiceCode = "HD-202601", BookingId = 4, BookingCode = "SB-202604", CustomerName = "Nguyễn Minh Tuấn", PitchName = "Sân 7A - Champions", IssuedAt = today.AddDays(-2), IssuedByStaff = "Lê Thị Thu Hà", PitchAmount = 650_000, ServiceAmount = 290_000, DiscountAmount = 0, TotalAmount = 940_000, PaidAmount = 940_000, PaymentMethod = "Chuyển khoản QR", IsSettled = true },
            new() { Id = 2, InvoiceCode = "HD-202602", BookingId = 5, BookingCode = "SB-202605", CustomerName = "Trần Hoàng Nam", PitchName = "Sân 11 - Đại Dương", IssuedAt = today.AddDays(-1), IssuedByStaff = "Phạm Văn Đức", PitchAmount = 1_750_000, ServiceAmount = 360_000, DiscountAmount = 350_000, TotalAmount = 1_760_000, PaidAmount = 1_760_000, PaymentMethod = "Chuyển khoản QR", IsSettled = true },
            new() { Id = 3, InvoiceCode = "HD-202603", BookingId = 7, BookingCode = "SB-202607", CustomerName = "Nguyễn Minh Tuấn", PitchName = "Sân 5A - Thảo Điền", IssuedAt = today.AddDays(-4), IssuedByStaff = "Lê Thị Thu Hà", PitchAmount = 220_000, ServiceAmount = 50_000, DiscountAmount = 33_000, TotalAmount = 237_000, PaidAmount = 237_000, PaymentMethod = "Tiền mặt", IsSettled = true }
        };

        Reviews = new List<Review>
        {
            new() { Id = 1, PitchId = 1, BookingId = 7, CustomerId = 1, CustomerName = "Nguyễn Minh Tuấn", Rating = 5, Comment = "Mặt cỏ rất êm, nhân viên hỗ trợ nhiệt tình, nước uống lạnh sẵn sàng.", CreatedAt = today.AddDays(-4) },
            new() { Id = 2, PitchId = 3, BookingId = 4, CustomerId = 1, CustomerName = "Nguyễn Minh Tuấn", Rating = 5, Comment = "Sân 7 rộng rãi, đèn cực sáng vào buổi tối, có camera xem lại bàn thắng rất thích!", CreatedAt = today.AddDays(-2) },
            new() { Id = 3, PitchId = 6, BookingId = 5, CustomerId = 2, CustomerName = "Trần Hoàng Nam", Rating = 4, Comment = "Sân 11 tổ chức giải rất chuyên nghiệp, bãi giữ xe hơi rộng.", CreatedAt = today.AddDays(-1) }
        };

        MaintenanceRecords = new List<MaintenanceRecord>
        {
            new() { Id = 1, PitchId = 5, Title = "Bảo trì hệ thống thoát nước & trải hạt cao su", Description = "Bổ sung 400kg hạt cao su EPDM và thông cống rãnh khu C.", ScheduledDate = today, EstimatedCost = 4_500_000, Status = MaintenanceStatus.InProgress, AssignedTeam = "Đội kỹ thuật VietTurf" },
            new() { Id = 2, PitchId = 2, Title = "Kiểm tra & thay bóng đèn LED góc B", Description = "Thay 2 bộ đèn pha 400W bị mờ ánh sáng.", ScheduledDate = today.AddDays(3), EstimatedCost = 1_800_000, Status = MaintenanceStatus.Scheduled, AssignedTeam = "Tổ điện nội bộ" }
        };

        Backups = new List<BackupRecord>
        {
            new()
            {
                Id = 1,
                FileName = $"backup_greenpitch_{today.AddDays(-1):yyyyMMdd}_auto.json",
                CreatedAt = today.AddDays(-1).AddHours(23),
                CreatedBy = "Hệ thống (Tự động)",
                Note = "Sao lưu định kỳ cuối ngày",
                SizeLabel = "14.2 KB",
                JsonSnapshot = SerializeSnapshotInternal()
            }
        };
    }

    private string SerializeSnapshotInternal()
    {
        var payload = new DataSnapshotPayload
        {
            PitchTypes = PitchTypes,
            Pitches = Pitches,
            TimeSlotPrices = TimeSlotPrices,
            ExtraServices = ExtraServices,
            Promotions = Promotions,
            Bookings = Bookings,
            Invoices = Invoices,
            Reviews = Reviews,
            MaintenanceRecords = MaintenanceRecords,
            Accounts = Accounts,
            Roles = Roles,
            Config = Config
        };
        return JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
    }

    // --- READ HELPERS ---
    public List<PitchCardItem> GetPitchCards(string? keyword = null, int? pitchTypeId = null, PitchStatus? status = null, decimal? maxPrice = null)
    {
        lock (_lock)
        {
            var query = Pitches.AsEnumerable();
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var kw = keyword.Trim().ToLowerInvariant();
                query = query.Where(p => p.Name.ToLowerInvariant().Contains(kw)
                    || p.Code.ToLowerInvariant().Contains(kw)
                    || p.Zone.ToLowerInvariant().Contains(kw)
                    || p.Amenities.ToLowerInvariant().Contains(kw));
            }
            if (pitchTypeId.HasValue)
                query = query.Where(p => p.PitchTypeId == pitchTypeId.Value);
            if (status.HasValue)
                query = query.Where(p => p.Status == status.Value);

            var cards = query.Select(p =>
            {
                var type = PitchTypes.FirstOrDefault(t => t.Id == p.PitchTypeId);
                var slots = TimeSlotPrices.Where(s => s.PitchTypeId == p.PitchTypeId).ToList();
                var pitchReviews = Reviews.Where(r => r.PitchId == p.Id).ToList();
                return new PitchCardItem
                {
                    Pitch = p,
                    PitchTypeName = type?.Name ?? "Khác",
                    PlayerCount = type?.PlayerCount ?? 10,
                    AverageRating = pitchReviews.Any() ? Math.Round(pitchReviews.Average(r => r.Rating), 1) : 5.0,
                    ReviewCount = pitchReviews.Count,
                    MinSlotPrice = slots.Any() ? slots.Min(s => s.Price) : p.BasePricePerHour,
                    MaxSlotPrice = slots.Any() ? slots.Max(s => s.Price) : p.BasePricePerHour
                };
            });

            if (maxPrice.HasValue)
                cards = cards.Where(c => c.MinSlotPrice <= maxPrice.Value);

            return cards.OrderBy(c => c.Pitch.Id).ToList();
        }
    }

    public PitchDetailsViewModel? GetPitchDetails(int id)
    {
        lock (_lock)
        {
            var pitch = Pitches.FirstOrDefault(p => p.Id == id);
            if (pitch == null) return null;
            var pitchType = PitchTypes.FirstOrDefault(t => t.Id == pitch.PitchTypeId) ?? new PitchType();
            var slots = TimeSlotPrices.Where(s => s.PitchTypeId == pitch.PitchTypeId).OrderBy(s => s.StartHour).ToList();
            var reviews = Reviews.Where(r => r.PitchId == id).OrderByDescending(r => r.CreatedAt).ToList();
            return new PitchDetailsViewModel
            {
                Pitch = pitch,
                PitchType = pitchType,
                SlotPrices = slots,
                Reviews = reviews,
                AverageRating = reviews.Any() ? Math.Round(reviews.Average(r => r.Rating), 1) : 5.0,
                AvailableServices = ExtraServices.Where(s => s.IsActive).ToList()
            };
        }
    }

    public PricingScheduleViewModel GetPricingAndSchedule(DateTime date, int? pitchTypeId = null)
    {
        lock (_lock)
        {
            var pitches = Pitches.Where(p => !pitchTypeId.HasValue || p.PitchTypeId == pitchTypeId.Value).ToList();
            var slots = TimeSlotPrices.OrderBy(s => s.StartHour).ToList();
            var distinctRanges = slots.Select(s => s.TimeRange).Distinct().ToList();
            var dayBookings = Bookings.Where(b => b.BookingDate.Date == date.Date && b.Status != BookingStatus.Cancelled).ToList();

            var cells = new List<ScheduleCell>();
            foreach (var pitch in pitches)
            {
                foreach (var range in distinctRanges)
                {
                    var slot = slots.FirstOrDefault(s => s.PitchTypeId == pitch.PitchTypeId && s.TimeRange == range);
                    if (slot == null) continue;
                    var booking = dayBookings.FirstOrDefault(b => b.PitchId == pitch.Id && b.TimeSlotId == slot.Id);
                    cells.Add(new ScheduleCell
                    {
                        PitchId = pitch.Id,
                        TimeSlotId = slot.Id,
                        Price = slot.Price,
                        IsMaintenance = pitch.Status == PitchStatus.Maintenance,
                        IsBooked = booking != null,
                        Booking = booking
                    });
                }
            }

            return new PricingScheduleViewModel
            {
                SelectedDate = date.Date,
                FilterPitchTypeId = pitchTypeId,
                PitchTypes = PitchTypes.ToList(),
                Pitches = pitches,
                AllTimeSlots = slots,
                DistinctTimeRanges = distinctRanges,
                Cells = cells
            };
        }
    }

    public bool IsSlotAvailable(int pitchId, DateTime date, int timeSlotId, int? ignoreBookingId = null)
    {
        lock (_lock)
        {
            var pitch = Pitches.FirstOrDefault(p => p.Id == pitchId);
            if (pitch == null || pitch.Status == PitchStatus.Maintenance) return false;
            return !Bookings.Any(b => b.Id != ignoreBookingId
                && b.PitchId == pitchId
                && b.BookingDate.Date == date.Date
                && b.TimeSlotId == timeSlotId
                && b.Status != BookingStatus.Cancelled);
        }
    }

    // --- CUSTOMER / BOOKING MUTATIONS ---
    public (bool Success, string Message, Booking? Booking) CreateBooking(
        int? customerId, string customerName, string customerPhone,
        int pitchId, DateTime date, int timeSlotId,
        List<int>? serviceIds, string? promoCode, string notes,
        bool payDepositNow, bool createdByStaff, bool checkInImmediately = false)
    {
        lock (_lock)
        {
            var pitch = Pitches.FirstOrDefault(p => p.Id == pitchId);
            if (pitch == null) return (false, "Không tìm thấy sân bóng.", null);
            if (pitch.Status == PitchStatus.Maintenance) return (false, "Sân hiện đang bảo trì, không thể đặt.", null);

            var slot = TimeSlotPrices.FirstOrDefault(s => s.Id == timeSlotId && s.PitchTypeId == pitch.PitchTypeId);
            if (slot == null) return (false, "Khung giờ không hợp lệ cho loại sân này.", null);

            var conflict = Bookings.Any(b => b.PitchId == pitchId
                && b.BookingDate.Date == date.Date
                && b.TimeSlotId == timeSlotId
                && b.Status != BookingStatus.Cancelled);
            if (conflict) return (false, $"Khung giờ {slot.TimeRange} ngày {date:dd/MM/yyyy} tại {pitch.Name} đã có người đặt.", null);

            var selectedServices = new List<BookingServiceItem>();
            if (serviceIds != null)
            {
                foreach (var sid in serviceIds.Distinct())
                {
                    var svc = ExtraServices.FirstOrDefault(s => s.Id == sid && s.IsActive);
                    if (svc != null)
                    {
                        selectedServices.Add(new BookingServiceItem
                        {
                            ServiceId = svc.Id,
                            ServiceName = svc.Name,
                            Unit = svc.Unit,
                            Quantity = 1,
                            UnitPrice = svc.Price
                        });
                    }
                }
            }

            decimal serviceTotal = selectedServices.Sum(s => s.LineTotal);
            decimal discount = 0;
            string? appliedPromo = null;

            if (!string.IsNullOrWhiteSpace(promoCode))
            {
                var promo = Promotions.FirstOrDefault(p => p.IsActive
                    && p.Code.Equals(promoCode.Trim(), StringComparison.OrdinalIgnoreCase)
                    && p.StartDate.Date <= DateTime.Today
                    && p.EndDate.Date >= DateTime.Today);
                if (promo != null && (slot.Price + serviceTotal) >= promo.MinOrderAmount)
                {
                    discount = Math.Min(promo.MaxDiscount, Math.Round((slot.Price + serviceTotal) * promo.DiscountPercent / 100m, 0));
                    appliedPromo = promo.Code;
                }
            }

            var total = Math.Max(0, slot.Price + serviceTotal - discount);
            decimal paid = 0;
            var payStatus = PaymentStatus.Unpaid;
            if (payDepositNow && total > 0)
            {
                paid = Math.Round(total * Config.DefaultDepositPercent / 100m, 0);
                payStatus = PaymentStatus.Deposited;
            }

            var nextId = Bookings.Any() ? Bookings.Max(b => b.Id) + 1 : 1;
            var booking = new Booking
            {
                Id = nextId,
                BookingCode = $"SB-{DateTime.Now:yyMM}{nextId:000}",
                CustomerId = customerId,
                CustomerName = customerName,
                CustomerPhone = customerPhone,
                PitchId = pitchId,
                BookingDate = date.Date,
                TimeSlotId = timeSlotId,
                Status = checkInImmediately ? BookingStatus.CheckedIn : (createdByStaff ? BookingStatus.Confirmed : BookingStatus.Pending),
                PaymentStatus = payStatus,
                PitchPrice = slot.Price,
                ServicesTotal = serviceTotal,
                DiscountAmount = discount,
                PaidAmount = paid,
                PromoCode = appliedPromo,
                Notes = notes,
                CreatedBy = createdByStaff ? "Staff" : "Customer",
                CreatedAt = DateTime.Now,
                Services = selectedServices
            };

            Bookings.Add(booking);
            if (checkInImmediately) pitch.Status = PitchStatus.Occupied;
            return (true, $"Đặt sân thành công! Mã đơn: {booking.BookingCode}", booking);
        }
    }

    public (bool Success, string Message) RescheduleBooking(int bookingId, int customerId, DateTime newDate, int newTimeSlotId)
    {
        lock (_lock)
        {
            var booking = Bookings.FirstOrDefault(b => b.Id == bookingId && b.CustomerId == customerId);
            if (booking == null) return (false, "Không tìm thấy đơn đặt sân.");
            if (booking.Status is BookingStatus.Completed or BookingStatus.Cancelled or BookingStatus.CheckedIn)
                return (false, "Không thể đổi lịch cho đơn ở trạng thái hiện tại.");

            var pitch = Pitches.FirstOrDefault(p => p.Id == booking.PitchId);
            var newSlot = TimeSlotPrices.FirstOrDefault(s => s.Id == newTimeSlotId && s.PitchTypeId == pitch?.PitchTypeId);
            if (newSlot == null) return (false, "Khung giờ không hợp lệ.");

            var conflict = Bookings.Any(b => b.Id != bookingId
                && b.PitchId == booking.PitchId
                && b.BookingDate.Date == newDate.Date
                && b.TimeSlotId == newTimeSlotId
                && b.Status != BookingStatus.Cancelled);
            if (conflict) return (false, "Khung giờ mới đã có người đặt.");

            booking.BookingDate = newDate.Date;
            booking.TimeSlotId = newTimeSlotId;
            booking.PitchPrice = newSlot.Price;
            return (true, $"Đã đổi lịch đơn {booking.BookingCode} sang {newDate:dd/MM/yyyy} ({newSlot.TimeRange}).");
        }
    }

    public (bool Success, string Message) CancelBooking(int bookingId, int? customerId = null)
    {
        lock (_lock)
        {
            var booking = Bookings.FirstOrDefault(b => b.Id == bookingId && (!customerId.HasValue || b.CustomerId == customerId.Value));
            if (booking == null) return (false, "Không tìm thấy đơn đặt sân.");
            if (booking.Status == BookingStatus.Completed) return (false, "Đơn đã hoàn thành không thể hủy.");
            booking.Status = BookingStatus.Cancelled;
            return (true, $"Đã hủy đơn {booking.BookingCode}.");
        }
    }

    public (bool Success, string Message) PayBooking(int bookingId, decimal amount, bool fullPayment)
    {
        lock (_lock)
        {
            var booking = Bookings.FirstOrDefault(b => b.Id == bookingId);
            if (booking == null) return (false, "Không tìm thấy đơn đặt sân.");
            if (fullPayment)
                booking.PaidAmount = booking.TotalAmount;
            else
                booking.PaidAmount = Math.Min(booking.TotalAmount, booking.PaidAmount + amount);

            booking.PaymentStatus = booking.PaidAmount >= booking.TotalAmount
                ? PaymentStatus.Paid
                : (booking.PaidAmount > 0 ? PaymentStatus.Deposited : PaymentStatus.Unpaid);

            return (true, $"Thanh toán thành công cho đơn {booking.BookingCode}. Tổng đã trả: {booking.PaidAmount:N0} đ.");
        }
    }

    public (bool Success, string Message) AddServiceToBooking(int bookingId, int serviceId, int quantity)
    {
        lock (_lock)
        {
            if (quantity <= 0) return (false, "Số lượng phải lớn hơn 0.");
            var booking = Bookings.FirstOrDefault(b => b.Id == bookingId);
            var service = ExtraServices.FirstOrDefault(s => s.Id == serviceId && s.IsActive);
            if (booking == null || service == null) return (false, "Không tìm thấy đơn đặt hoặc dịch vụ.");
            if (booking.Status == BookingStatus.Cancelled) return (false, "Đơn đã hủy không thể thêm dịch vụ.");

            var existing = booking.Services.FirstOrDefault(s => s.ServiceId == serviceId);
            if (existing != null)
            {
                existing.Quantity += quantity;
            }
            else
            {
                booking.Services.Add(new BookingServiceItem
                {
                    ServiceId = service.Id,
                    ServiceName = service.Name,
                    Unit = service.Unit,
                    Quantity = quantity,
                    UnitPrice = service.Price
                });
            }

            if (service.Stock >= quantity) service.Stock -= quantity;
            booking.ServicesTotal = booking.Services.Sum(s => s.LineTotal);
            if (booking.PaidAmount < booking.TotalAmount && booking.PaymentStatus == PaymentStatus.Paid)
                booking.PaymentStatus = PaymentStatus.Deposited;

            return (true, $"Đã thêm {quantity} {service.Unit} {service.Name} vào đơn {booking.BookingCode}.");
        }
    }

    public void AddReview(int pitchId, int? bookingId, int customerId, string customerName, int rating, string comment)
    {
        lock (_lock)
        {
            var nextId = Reviews.Any() ? Reviews.Max(r => r.Id) + 1 : 1;
            Reviews.Add(new Review
            {
                Id = nextId,
                PitchId = pitchId,
                BookingId = bookingId,
                CustomerId = customerId,
                CustomerName = customerName,
                Rating = Math.Clamp(rating, 1, 5),
                Comment = comment,
                CreatedAt = DateTime.Now
            });
        }
    }

    // --- STAFF MUTATIONS ---
    public (bool Success, string Message) UpdateBookingStatus(int bookingId, BookingStatus newStatus)
    {
        lock (_lock)
        {
            var booking = Bookings.FirstOrDefault(b => b.Id == bookingId);
            if (booking == null) return (false, "Không tìm thấy đơn đặt sân.");
            booking.Status = newStatus;
            var pitch = Pitches.FirstOrDefault(p => p.Id == booking.PitchId);
            if (pitch != null && pitch.Status != PitchStatus.Maintenance)
            {
                if (newStatus == BookingStatus.CheckedIn) pitch.Status = PitchStatus.Occupied;
                else if (newStatus is BookingStatus.Completed or BookingStatus.Cancelled) pitch.Status = PitchStatus.Available;
            }
            return (true, $"Đã cập nhật đơn {booking.BookingCode} sang trạng thái: {newStatus.ToVietnamese()}.");
        }
    }

    public (bool Success, string Message) UpdatePitchStatus(int pitchId, PitchStatus newStatus)
    {
        lock (_lock)
        {
            var pitch = Pitches.FirstOrDefault(p => p.Id == pitchId);
            if (pitch == null) return (false, "Không tìm thấy sân.");
            pitch.Status = newStatus;
            return (true, $"Đã chuyển {pitch.Name} sang trạng thái: {newStatus.ToVietnamese()}.");
        }
    }

    public (bool Success, string Message, Invoice? Invoice) CreateOrSettleInvoice(int bookingId, string staffName, string paymentMethod)
    {
        lock (_lock)
        {
            var booking = Bookings.FirstOrDefault(b => b.Id == bookingId);
            if (booking == null) return (false, "Không tìm thấy đơn đặt sân.", null);
            var pitch = Pitches.FirstOrDefault(p => p.Id == booking.PitchId);

            var invoice = Invoices.FirstOrDefault(i => i.BookingId == bookingId);
            if (invoice == null)
            {
                var nextId = Invoices.Any() ? Invoices.Max(i => i.Id) + 1 : 1;
                invoice = new Invoice
                {
                    Id = nextId,
                    InvoiceCode = $"HD-{DateTime.Now:yyMM}{nextId:000}",
                    BookingId = booking.Id,
                    BookingCode = booking.BookingCode,
                    CustomerName = booking.CustomerName,
                    PitchName = pitch?.Name ?? "Sân bóng",
                    IssuedAt = DateTime.Now,
                    IssuedByStaff = staffName,
                    PitchAmount = booking.PitchPrice,
                    ServiceAmount = booking.ServicesTotal,
                    DiscountAmount = booking.DiscountAmount,
                    TotalAmount = booking.TotalAmount,
                    PaidAmount = booking.TotalAmount,
                    PaymentMethod = paymentMethod,
                    IsSettled = true
                };
                Invoices.Add(invoice);
            }
            else
            {
                invoice.PitchAmount = booking.PitchPrice;
                invoice.ServiceAmount = booking.ServicesTotal;
                invoice.DiscountAmount = booking.DiscountAmount;
                invoice.TotalAmount = booking.TotalAmount;
                invoice.PaidAmount = booking.TotalAmount;
                invoice.PaymentMethod = paymentMethod;
                invoice.IsSettled = true;
            }

            booking.PaidAmount = booking.TotalAmount;
            booking.PaymentStatus = PaymentStatus.Paid;
            if (booking.Status != BookingStatus.Cancelled) booking.Status = BookingStatus.Completed;
            if (pitch != null && pitch.Status == PitchStatus.Occupied) pitch.Status = PitchStatus.Available;

            return (true, $"Đã lập hóa đơn {invoice.InvoiceCode} và thu đủ {invoice.TotalAmount:N0} đ.", invoice);
        }
    }

    // --- MANAGER CRUD ---
    public void SavePitch(Pitch model)
    {
        lock (_lock)
        {
            if (model.Id == 0)
            {
                model.Id = Pitches.Any() ? Pitches.Max(p => p.Id) + 1 : 1;
                Pitches.Add(model);
            }
            else
            {
                var existing = Pitches.FirstOrDefault(p => p.Id == model.Id);
                if (existing != null)
                {
                    existing.Code = model.Code;
                    existing.Name = model.Name;
                    existing.PitchTypeId = model.PitchTypeId;
                    existing.SurfaceType = model.SurfaceType;
                    existing.Zone = model.Zone;
                    existing.Status = model.Status;
                    existing.BasePricePerHour = model.BasePricePerHour;
                    existing.Amenities = model.Amenities;
                    existing.Description = model.Description;
                }
            }
        }
    }

    public (bool Success, string Message) DeletePitch(int id)
    {
        lock (_lock)
        {
            if (Bookings.Any(b => b.PitchId == id && b.Status != BookingStatus.Cancelled))
                return (false, "Sân đang có lịch đặt hoạt động, hãy chuyển sang bảo trì thay vì xóa.");
            Pitches.RemoveAll(p => p.Id == id);
            return (true, "Đã xóa sân bóng.");
        }
    }

    public void SavePitchType(PitchType model)
    {
        lock (_lock)
        {
            if (model.Id == 0)
            {
                model.Id = PitchTypes.Any() ? PitchTypes.Max(t => t.Id) + 1 : 1;
                PitchTypes.Add(model);
            }
            else
            {
                var existing = PitchTypes.FirstOrDefault(t => t.Id == model.Id);
                if (existing != null)
                {
                    existing.Name = model.Name;
                    existing.PlayerCount = model.PlayerCount;
                    existing.Dimensions = model.Dimensions;
                    existing.Description = model.Description;
                }
            }
        }
    }

    public (bool Success, string Message) DeletePitchType(int id)
    {
        lock (_lock)
        {
            if (Pitches.Any(p => p.PitchTypeId == id))
                return (false, "Không thể xóa loại sân đang được gán cho sân bóng.");
            PitchTypes.RemoveAll(t => t.Id == id);
            return (true, "Đã xóa loại sân.");
        }
    }

    public void SaveTimeSlotPrice(TimeSlotPrice model)
    {
        lock (_lock)
        {
            if (model.Id == 0)
            {
                model.Id = TimeSlotPrices.Any() ? TimeSlotPrices.Max(s => s.Id) + 1 : 1;
                TimeSlotPrices.Add(model);
            }
            else
            {
                var existing = TimeSlotPrices.FirstOrDefault(s => s.Id == model.Id);
                if (existing != null)
                {
                    existing.SlotName = model.SlotName;
                    existing.StartHour = model.StartHour;
                    existing.EndHour = model.EndHour;
                    existing.PitchTypeId = model.PitchTypeId;
                    existing.Price = model.Price;
                    existing.IsPeakHour = model.IsPeakHour;
                    existing.Note = model.Note;
                }
            }
        }
    }

    public void DeleteTimeSlotPrice(int id)
    {
        lock (_lock)
        {
            TimeSlotPrices.RemoveAll(s => s.Id == id);
        }
    }

    public void SaveService(ExtraService model)
    {
        lock (_lock)
        {
            if (model.Id == 0)
            {
                model.Id = ExtraServices.Any() ? ExtraServices.Max(s => s.Id) + 1 : 1;
                ExtraServices.Add(model);
            }
            else
            {
                var existing = ExtraServices.FirstOrDefault(s => s.Id == model.Id);
                if (existing != null)
                {
                    existing.Name = model.Name;
                    existing.Category = model.Category;
                    existing.Unit = model.Unit;
                    existing.Price = model.Price;
                    existing.Stock = model.Stock;
                    existing.IsActive = model.IsActive;
                }
            }
        }
    }

    public void SavePromotion(Promotion model)
    {
        lock (_lock)
        {
            if (model.Id == 0)
            {
                model.Id = Promotions.Any() ? Promotions.Max(p => p.Id) + 1 : 1;
                Promotions.Add(model);
            }
            else
            {
                var existing = Promotions.FirstOrDefault(p => p.Id == model.Id);
                if (existing != null)
                {
                    existing.Code = model.Code.ToUpperInvariant();
                    existing.Title = model.Title;
                    existing.DiscountPercent = model.DiscountPercent;
                    existing.MaxDiscount = model.MaxDiscount;
                    existing.MinOrderAmount = model.MinOrderAmount;
                    existing.StartDate = model.StartDate;
                    existing.EndDate = model.EndDate;
                    existing.IsActive = model.IsActive;
                }
            }
        }
    }

    public void CreateMaintenance(MaintenanceRecord record)
    {
        lock (_lock)
        {
            record.Id = MaintenanceRecords.Any() ? MaintenanceRecords.Max(m => m.Id) + 1 : 1;
            MaintenanceRecords.Add(record);
            if (record.Status == MaintenanceStatus.InProgress)
            {
                var pitch = Pitches.FirstOrDefault(p => p.Id == record.PitchId);
                if (pitch != null) pitch.Status = PitchStatus.Maintenance;
            }
        }
    }

    public void UpdateMaintenanceStatus(int id, MaintenanceStatus status)
    {
        lock (_lock)
        {
            var record = MaintenanceRecords.FirstOrDefault(m => m.Id == id);
            if (record == null) return;
            record.Status = status;
            var pitch = Pitches.FirstOrDefault(p => p.Id == record.PitchId);
            if (pitch != null)
            {
                pitch.Status = status == MaintenanceStatus.InProgress
                    ? PitchStatus.Maintenance
                    : (status == MaintenanceStatus.Completed ? PitchStatus.Available : pitch.Status);
            }
        }
    }

    public ManagerRevenueViewModel BuildRevenueReport(DateTime fromDate, DateTime toDate)
    {
        lock (_lock)
        {
            var rangeBookings = Bookings
                .Where(b => b.BookingDate.Date >= fromDate.Date && b.BookingDate.Date <= toDate.Date)
                .ToList();

            var activeBookings = rangeBookings.Where(b => b.Status != BookingStatus.Cancelled).ToList();
            var pitchRev = activeBookings.Sum(b => Math.Max(0, b.PitchPrice - b.DiscountAmount));
            var serviceRev = activeBookings.Sum(b => b.ServicesTotal);
            var totalRev = activeBookings.Sum(b => b.TotalAmount);
            var days = Math.Max(1, (toDate.Date - fromDate.Date).Days + 1);
            var totalPossibleSlots = Math.Max(1, Pitches.Count * 5 * days);

            var dailyChart = new List<RevenueByDayItem>();
            for (var d = fromDate.Date; d <= toDate.Date; d = d.AddDays(1))
            {
                var dayItems = activeBookings.Where(b => b.BookingDate.Date == d).ToList();
                dailyChart.Add(new RevenueByDayItem
                {
                    Label = d.ToString("dd/MM"),
                    PitchRevenue = dayItems.Sum(x => Math.Max(0, x.PitchPrice - x.DiscountAmount)),
                    ServiceRevenue = dayItems.Sum(x => x.ServicesTotal)
                });
            }

            var pitchBreakdown = Pitches.Select(p =>
            {
                var pType = PitchTypes.FirstOrDefault(t => t.Id == p.PitchTypeId);
                var pBookings = activeBookings.Where(b => b.PitchId == p.Id).ToList();
                return new RevenueByPitchItem
                {
                    PitchName = p.Name,
                    PitchTypeName = pType?.Name ?? "",
                    BookingCount = pBookings.Count,
                    Revenue = pBookings.Sum(b => b.TotalAmount)
                };
            }).OrderByDescending(x => x.Revenue).ToList();

            return new ManagerRevenueViewModel
            {
                FromDate = fromDate.Date,
                ToDate = toDate.Date,
                TotalRevenue = totalRev,
                PitchRevenue = pitchRev,
                ServiceRevenue = serviceRev,
                TotalDiscount = activeBookings.Sum(b => b.DiscountAmount),
                TotalBookings = rangeBookings.Count,
                CompletedBookings = rangeBookings.Count(b => b.Status == BookingStatus.Completed),
                CancelledBookings = rangeBookings.Count(b => b.Status == BookingStatus.Cancelled),
                OccupancyRatePercent = Math.Round(activeBookings.Count * 100.0 / totalPossibleSlots, 1),
                DailyChart = dailyChart,
                PitchBreakdown = pitchBreakdown
            };
        }
    }

    // --- ADMIN OPERATIONS ---
    public (bool Success, string Message) SaveAccount(UserAccount model)
    {
        lock (_lock)
        {
            if (model.Id == 0)
            {
                if (Accounts.Any(a => a.Username.Equals(model.Username.Trim(), StringComparison.OrdinalIgnoreCase)))
                    return (false, "Tên đăng nhập đã tồn tại.");
                model.Id = Accounts.Any() ? Accounts.Max(a => a.Id) + 1 : 1;
                model.Username = model.Username.Trim();
                model.CreatedAt = DateTime.Now;
                Accounts.Add(model);
                return (true, $"Đã tạo tài khoản {model.Username}.");
            }

            var existing = Accounts.FirstOrDefault(a => a.Id == model.Id);
            if (existing == null) return (false, "Không tìm thấy tài khoản.");
            existing.FullName = model.FullName;
            existing.Email = model.Email;
            existing.Phone = model.Phone;
            existing.Role = model.Role;
            if (!string.IsNullOrWhiteSpace(model.Password))
                existing.Password = model.Password;
            return (true, $"Đã cập nhật tài khoản {existing.Username}.");
        }
    }

    public (bool Success, string Message, UserAccount? Account) RegisterCustomerAccount(RegisterViewModel model)
    {
        lock (_lock)
        {
            var username = model.Username.Trim();
            if (Accounts.Any(a => a.Username.Equals(username, StringComparison.OrdinalIgnoreCase)))
                return (false, "Tên đăng nhập đã được sử dụng.", null);

            if (!string.IsNullOrWhiteSpace(model.Email) &&
                Accounts.Any(a => a.Email.Equals(model.Email.Trim(), StringComparison.OrdinalIgnoreCase)))
                return (false, "Email này đã được đăng ký cho tài khoản khác.", null);

            var account = new UserAccount
            {
                Id = Accounts.Any() ? Accounts.Max(a => a.Id) + 1 : 1,
                Username = username,
                Password = model.Password,
                FullName = model.FullName.Trim(),
                Email = model.Email.Trim(),
                Phone = model.Phone.Trim(),
                Role = UserRole.Customer,
                IsLocked = false,
                CreatedAt = DateTime.Now
            };
            Accounts.Add(account);
            return (true, $"Đăng ký thành công! Chào mừng {account.FullName}.", account);
        }
    }

    public (bool Success, string Message) ToggleAccountLock(int accountId)
    {
        lock (_lock)
        {
            var acc = Accounts.FirstOrDefault(a => a.Id == accountId);
            if (acc == null) return (false, "Không tìm thấy tài khoản.");
            if (acc.Username == "admin") return (false, "Không thể khóa tài khoản quản trị mặc định.");
            acc.IsLocked = !acc.IsLocked;
            return (true, acc.IsLocked ? $"Đã khóa tài khoản {acc.Username}." : $"Đã mở khóa tài khoản {acc.Username}.");
        }
    }

    public void UpdateRoleDefinition(UserRole role, string displayName, string description)
    {
        lock (_lock)
        {
            var def = Roles.FirstOrDefault(r => r.Role == role);
            if (def != null)
            {
                def.DisplayName = displayName;
                def.Description = description;
            }
        }
    }

    public void SaveRolePermissions(UserRole role, List<string> permissions)
    {
        lock (_lock)
        {
            var def = Roles.FirstOrDefault(r => r.Role == role);
            if (def != null)
                def.Permissions = permissions.Distinct().ToList();
        }
    }

    public void SaveUserCustomPermissions(int userId, List<string> permissions)
    {
        lock (_lock)
        {
            var acc = Accounts.FirstOrDefault(a => a.Id == userId);
            if (acc != null)
                acc.CustomPermissions = permissions.Distinct().ToList();
        }
    }

    public void SaveConfig(SystemConfig newConfig)
    {
        lock (_lock)
        {
            Config = newConfig;
        }
    }

    public BackupRecord CreateBackup(string createdBy, string note)
    {
        lock (_lock)
        {
            var json = SerializeSnapshotInternal();
            var nextId = Backups.Any() ? Backups.Max(b => b.Id) + 1 : 1;
            var record = new BackupRecord
            {
                Id = nextId,
                FileName = $"backup_greenpitch_{DateTime.Now:yyyyMMdd_HHmmss}.json",
                CreatedAt = DateTime.Now,
                CreatedBy = createdBy,
                Note = string.IsNullOrWhiteSpace(note) ? "Sao lưu thủ công" : note,
                SizeLabel = $"{Math.Max(1.0, json.Length / 1024.0):F1} KB",
                JsonSnapshot = json
            };
            Backups.Insert(0, record);
            return record;
        }
    }

    public (bool Success, string Message) RestoreFromBackupId(int backupId)
    {
        lock (_lock)
        {
            var record = Backups.FirstOrDefault(b => b.Id == backupId);
            if (record == null) return (false, "Không tìm thấy bản sao lưu.");
            return RestoreFromJsonInternal(record.JsonSnapshot);
        }
    }

    public (bool Success, string Message) RestoreFromJson(string json)
    {
        lock (_lock)
        {
            return RestoreFromJsonInternal(json);
        }
    }

    private (bool Success, string Message) RestoreFromJsonInternal(string json)
    {
        try
        {
            var payload = JsonSerializer.Deserialize<DataSnapshotPayload>(json);
            if (payload == null || !payload.Pitches.Any())
                return (false, "File sao lưu không hợp lệ hoặc bị rỗng.");

            PitchTypes = payload.PitchTypes;
            Pitches = payload.Pitches;
            TimeSlotPrices = payload.TimeSlotPrices;
            ExtraServices = payload.ExtraServices;
            Promotions = payload.Promotions;
            Bookings = payload.Bookings;
            Invoices = payload.Invoices;
            Reviews = payload.Reviews;
            MaintenanceRecords = payload.MaintenanceRecords;
            Accounts = payload.Accounts;
            Roles = payload.Roles;
            Config = payload.Config;
            return (true, "Phục hồi dữ liệu hệ thống thành công!");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi giải mã dữ liệu sao lưu: {ex.Message}");
        }
    }
}
