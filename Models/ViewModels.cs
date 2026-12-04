using System.ComponentModel.DataAnnotations;

namespace SanBongMVC.Models;

public class SanCardItem
{
    public SanBong San { get; set; } = new();
    public string TenLoai { get; set; } = string.Empty;
    public int SoNguoi { get; set; }
    public double DiemTrungBinh { get; set; }
    public int SoDanhGia { get; set; }
    public decimal GiaThapNhat { get; set; }
    public decimal GiaCaoNhat { get; set; }
}

public class SanListViewModel
{
    public string? Keyword { get; set; }
    public int? LoaiSanID { get; set; }
    public string? TrangThai { get; set; }
    public decimal? MaxPrice { get; set; }
    public List<LoaiSan> LoaiSans { get; set; } = new();
    public List<SanCardItem> Sans { get; set; } = new();
    public string TenWebsite { get; set; } = "Website sân bóng Demo";
    public string GioMoCua { get; set; } = "06:00";
    public string GioDongCua { get; set; } = "22:00";
}

public class SanReviewDisplay
{
    public DanhGia DanhGia { get; set; } = new();
    public string TenKhachHang { get; set; } = string.Empty;
    public DateTime NgaySuDung { get; set; }
}

public class SanDetailsViewModel
{
    public SanBong San { get; set; } = new();
    public LoaiSan LoaiSan { get; set; } = new();
    public List<KhungGio> KhungGios { get; set; } = new();
    public List<BangGia> BangGias { get; set; } = new();
    public List<PitchRateRule> PitchRates { get; set; } = new();
    public List<SanReviewDisplay> DanhGias { get; set; } = new();
    public double DiemTrungBinh { get; set; }
    public List<DichVu> DichVus { get; set; } = new();
    public List<BaoTri> BaoTriSapToi { get; set; } = new();
}

public class HourlySlotCell
{
    public int SanID { get; set; }
    public TimeSpan Start { get; set; }
    public decimal? DonGiaGio { get; set; }
    public bool IsBooked { get; set; }
    public bool IsMaintenance { get; set; }
    public string? StatusLabel { get; set; }
    public int? DatSanID { get; set; }
}

public class PricingScheduleViewModel
{
    public DateTime SelectedDate { get; set; } = new(2026, 12, 4);
    public int? FilterLoaiSanID { get; set; }
    public byte ThuTrongTuan { get; set; }
    public List<LoaiSan> LoaiSans { get; set; } = new();
    public List<SanBong> Sans { get; set; } = new();
    public List<KhungGio> KhungGios { get; set; } = new();
    public List<BangGia> BangGias { get; set; } = new();
    public TimeSpan[] Times { get; set; } = Array.Empty<TimeSpan>();
    public List<HourlySlotCell> Cells { get; set; } = new();
}

public class BookPitchViewModel
{
    public int SanID { get; set; }
    public DateTime NgayDat { get; set; } = new(2026, 12, 5);
    public string GioBatDau { get; set; } = "18:00";
    public string GioKetThuc { get; set; } = "19:00";
    public string? MaKhuyenMai { get; set; }
    public string? GhiChu { get; set; }
    public decimal SoTienDatCoc { get; set; } = 100000;
    public string PhuongThucCoc { get; set; } = PhuongThucThanhToan.ChuyenKhoan;
    public bool DatCocNgay { get; set; } = true;
    public List<int> SelectedDichVuIDs { get; set; } = new();

    public List<SanBong> Sans { get; set; } = new();
    public List<LoaiSan> LoaiSans { get; set; } = new();
    public List<KhungGio> KhungGios { get; set; } = new();
    public List<BangGia> BangGias { get; set; } = new();
    public List<DichVu> DichVus { get; set; } = new();
    public List<KhuyenMai> KhuyenMais { get; set; } = new();
    public Dictionary<int, int[]?> PromotionPitches { get; set; } = new();
}

public class RecurringBookingViewModel
{
    public int SanID { get; set; }
    public string TanSuat { get; set; } = TanSuatDinhKy.HangTuan;
    public DateTime TuNgay { get; set; } = new(2026, 12, 7);
    public DateTime DenNgay { get; set; } = new(2026, 12, 28);
    public string GioBatDau { get; set; } = "19:00";
    public string GioKetThuc { get; set; } = "20:00";
    public List<SanBong> Sans { get; set; } = new();
    public List<LoaiSan> LoaiSans { get; set; } = new();
    public List<DatSanDinhKy> MyRecurringList { get; set; } = new();
}

public class BookingSummaryItem
{
    public DatSan DatSan { get; set; } = new();
    public string TenKhachHang { get; set; } = string.Empty;
    public string EmailKhachHang { get; set; } = string.Empty;
    public string? SoDienThoai { get; set; }
    public string? TenNguoiTao { get; set; }
    public string? TenNguoiXacNhan { get; set; }
    public string? MaKhuyenMai { get; set; }
    public List<(ChiTietDatSan ChiTiet, SanBong San, DanhGia? DanhGia)> ChiTiets { get; set; } = new();
    public List<(ChiTietDichVu ChiTiet, DichVu DichVu)> DichVus { get; set; } = new();
    public List<ThanhToan> ThanhToans { get; set; } = new();
    public HoaDon? HoaDon { get; set; }
    public decimal TongTienSan => ChiTiets.Sum(c => c.ChiTiet.ThanhTien);
    public decimal TongTienDichVu => DichVus.Where(d => d.ChiTiet.TrangThai != TrangThaiChiTietDichVu.DaHuy).Sum(d => d.ChiTiet.ThanhTien);
    public decimal TongCong => Math.Max(0, TongTienSan + TongTienDichVu - DatSan.TienGiam);
    public decimal DaThuRong => ThanhToans
        .Where(t => t.TrangThai == TrangThaiGiaoDich.ThanhCong)
        .Sum(t => t.LoaiGiaoDich == LoaiGiaoDich.HoanTien ? -t.SoTien : t.SoTien);
    public decimal ConPhaiThu => Math.Max(0, TongCong - DaThuRong);
}

public class CustomerBookingsViewModel
{
    public string ActiveTab { get; set; } = "all";
    public List<BookingSummaryItem> Items { get; set; } = new();
    public List<DichVu> DichVus { get; set; } = new();
}

public class StaffWalkInBookingViewModel
{
    public int? KhachHangID { get; set; }
    public string? NewCustomerName { get; set; }
    public string? NewCustomerEmail { get; set; }
    public string? NewCustomerPhone { get; set; }
    public int SanID { get; set; }
    public DateTime NgayDat { get; set; } = new(2026, 12, 4);
    public string GioBatDau { get; set; } = "18:00";
    public string GioKetThuc { get; set; } = "19:00";
    public bool CheckInNgay { get; set; }
    public string? GhiChu { get; set; }

    public List<NguoiDung> Customers { get; set; } = new();
    public List<SanBong> Sans { get; set; } = new();
    public List<LoaiSan> LoaiSans { get; set; } = new();
}

public class StaffScheduleViewModel
{
    public DateTime SelectedDate { get; set; } = new(2026, 12, 4);
    public List<SanBong> Sans { get; set; } = new();
    public List<LoaiSan> LoaiSans { get; set; } = new();
    public List<(ChiTietDatSan ChiTiet, DatSan DatSan, NguoiDung KhachHang, SanBong San)> Slots { get; set; } = new();
}

public class StaffInvoicesViewModel
{
    public List<BookingSummaryItem> UnsettledBookings { get; set; } = new();
    public List<(HoaDon HoaDon, BookingSummaryItem Summary, string TenNhanVien)> Invoices { get; set; } = new();
    public List<ThanhToan> PendingPayments { get; set; } = new();
}

public class StaffShiftsViewModel
{
    public List<(PhanCa PhanCa, CaLam CaLam)> MyShifts { get; set; } = new();
    public List<(DanhGia DanhGia, ChiTietDatSan ChiTiet, SanBong San, NguoiDung Khach)> PendingReviews { get; set; } = new();
}

public class DichVuStockItem
{
    public DichVu DichVu { get; set; } = new();
    public int TongNhap { get; set; }
    public int TongXuat { get; set; }
    public int TonKho => TongNhap - TongXuat;
}

public class ManagerInventoryViewModel
{
    public List<DichVuStockItem> StockItems { get; set; } = new();
    public List<(NhapXuatKho Phieu, DichVu DichVu, NguoiDung NguoiLap)> Logs { get; set; } = new();
}

public class ManagerShiftsViewModel
{
    public DateTime WeekStartDate { get; set; } = new(2026, 11, 30);
    public List<CaLam> CaLams { get; set; } = new();
    public List<NguoiDung> StaffMembers { get; set; } = new();
    public List<(PhanCa PhanCa, NguoiDung NhanVien, CaLam CaLam)> PhanCas { get; set; } = new();
}

public class RevenueByDayItem
{
    public string Label { get; set; } = string.Empty;
    public decimal DoanhThuSan { get; set; }
    public decimal DoanhThuDichVu { get; set; }
    public decimal ThuKhac { get; set; }
    public decimal ChiKhac { get; set; }
    public decimal TongThu => DoanhThuSan + DoanhThuDichVu + ThuKhac;
}

public class RevenueByPitchItem
{
    public string TenSan { get; set; } = string.Empty;
    public string TenLoai { get; set; } = string.Empty;
    public int SoLuot { get; set; }
    public decimal DoanhThu { get; set; }
}

public class ManagerRevenueViewModel
{
    public DateTime FromDate { get; set; } = new(2026, 11, 29);
    public DateTime ToDate { get; set; } = new(2026, 12, 7);
    public decimal TongDoanhThuHoaDon { get; set; }
    public decimal TienSan { get; set; }
    public decimal TienDichVu { get; set; }
    public decimal TienGiam { get; set; }
    public decimal DaThuRongThanhToan { get; set; }
    public decimal TongThuKhac { get; set; }
    public decimal TongChiKhac { get; set; }
    public decimal LoiNhuanUocTinh => TongDoanhThuHoaDon + TongThuKhac - TongChiKhac;
    public int TongDon { get; set; }
    public int DonHoanThanh { get; set; }
    public int DonHuy { get; set; }
    public List<RevenueByDayItem> DailyChart { get; set; } = new();
    public List<RevenueByPitchItem> PitchBreakdown { get; set; } = new();
}

public class AdminPermissionsViewModel
{
    public List<VaiTro> VaiTros { get; set; } = new();
    public List<Quyen> Quyens { get; set; } = new();
    public List<VaiTroQuyen> VaiTroQuyens { get; set; } = new();
}

public class AdminBackupViewModel
{
    public List<BackupRecord> Backups { get; set; } = new();
    public int SoNguoiDung { get; set; }
    public int SoSanBong { get; set; }
    public int SoDatSan { get; set; }
    public int SoHoaDon { get; set; }
    public int SoNhatKy { get; set; }
}

public class LoginViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    public string Password { get; set; } = string.Empty;

    public string? ErrorMessage { get; set; }
    public List<(NguoiDung User, VaiTro Role)> DemoAccounts { get; set; } = new();
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập họ và tên.")]
    [StringLength(100)]
    public string HoTen { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Số điện thoại không hợp lệ.")]
    public string? SoDienThoai { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [MinLength(4, ErrorMessage = "Mật khẩu tối thiểu 4 ký tự.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu.")]
    [Compare(nameof(Password), ErrorMessage = "Mật khẩu xác nhận không khớp.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    public string? ErrorMessage { get; set; }
}
