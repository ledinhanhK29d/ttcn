namespace SanBongMVC.Models;

public enum UserRole
{
    Guest = 0,
    Customer = 1,
    Staff = 2,
    Manager = 3,
    Admin = 4
}

public static class TrangThaiSan
{
    public const string HoatDong = "HoatDong";
    public const string BaoTri = "BaoTri";
    public const string NgungHoatDong = "NgungHoatDong";

    public static readonly string[] All = { HoatDong, BaoTri, NgungHoatDong };
}

public static class TrangThaiDatSan
{
    public const string ChoXacNhan = "ChoXacNhan";
    public const string DaXacNhan = "DaXacNhan";
    public const string DangSuDung = "DangSuDung";
    public const string HoanThanh = "HoanThanh";
    public const string DaHuy = "DaHuy";
    public const string TuChoi = "TuChoi";

    public static readonly string[] All = { ChoXacNhan, DaXacNhan, DangSuDung, HoanThanh, DaHuy, TuChoi };
}

public static class TrangThaiHoaDon
{
    public const string ChuaThanhToan = "ChuaThanhToan";
    public const string ThanhToanMotPhan = "ThanhToanMotPhan";
    public const string DaThanhToan = "DaThanhToan";
    public const string DaHuy = "DaHuy";
}

public static class LoaiGiaoDich
{
    public const string DatCoc = "DatCoc";
    public const string ThanhToan = "ThanhToan";
    public const string HoanTien = "HoanTien";
}

public static class PhuongThucThanhToan
{
    public const string TienMat = "TienMat";
    public const string ChuyenKhoan = "ChuyenKhoan";
    public const string The = "The";
    public const string ViDienTu = "ViDienTu";

    public static readonly string[] All = { TienMat, ChuyenKhoan, The, ViDienTu };
}

public static class TrangThaiGiaoDich
{
    public const string ChoXuLy = "ChoXuLy";
    public const string ThanhCong = "ThanhCong";
    public const string ThatBai = "ThatBai";
    public const string DaHuy = "DaHuy";
}

public static class LoaiDichVu
{
    public const string HangHoa = "HangHoa";
    public const string ChoThue = "ChoThue";
    public const string DichVuKhac = "DichVuKhac";

    public static readonly string[] All = { HangHoa, ChoThue, DichVuKhac };
}

public static class TrangThaiChiTietDichVu
{
    public const string DaDat = "DaDat";
    public const string DaCungCap = "DaCungCap";
    public const string DaHuy = "DaHuy";
}

public static class LoaiPhieuKho
{
    public const string Nhap = "Nhap";
    public const string Xuat = "Xuat";
}

public static class LoaiGiamGia
{
    public const string PhanTram = "PhanTram";
    public const string SoTien = "SoTien";
}

public static class TanSuatDinhKy
{
    public const string HangNgay = "HangNgay";
    public const string HangTuan = "HangTuan";
}

public static class TrangThaiDinhKy
{
    public const string HoatDong = "HoatDong";
    public const string TamDung = "TamDung";
    public const string KetThuc = "KetThuc";
    public const string DaHuy = "DaHuy";
}

public static class TrangThaiPhanCa
{
    public const string DaPhanCa = "DaPhanCa";
    public const string DaLam = "DaLam";
    public const string Vang = "Vang";
    public const string DaHuy = "DaHuy";

    public static readonly string[] All = { DaPhanCa, DaLam, Vang, DaHuy };
}

public static class TrangThaiBaoTri
{
    public const string DuKien = "DuKien";
    public const string DangBaoTri = "DangBaoTri";
    public const string HoanThanh = "HoanThanh";
    public const string DaHuy = "DaHuy";

    public static readonly string[] All = { DuKien, DangBaoTri, HoanThanh, DaHuy };
}

public static class LoaiPhieuThuChi
{
    public const string Thu = "Thu";
    public const string Chi = "Chi";
}

public static class SqlLabelExtensions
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

    public static string SanStatusLabel(string? status) => status switch
    {
        TrangThaiSan.HoatDong => "Hoạt động",
        TrangThaiSan.BaoTri => "Đang bảo trì",
        TrangThaiSan.NgungHoatDong => "Ngưng hoạt động",
        _ => status ?? ""
    };

    public static string SanStatusBadge(string? status) => status switch
    {
        TrangThaiSan.HoatDong => "badge-soft-success",
        TrangThaiSan.BaoTri => "badge-soft-warning",
        TrangThaiSan.NgungHoatDong => "badge-soft-danger",
        _ => "bg-secondary"
    };

    public static string DatSanStatusLabel(string? status) => status switch
    {
        TrangThaiDatSan.ChoXacNhan => "Chờ xác nhận",
        TrangThaiDatSan.DaXacNhan => "Đã xác nhận",
        TrangThaiDatSan.DangSuDung => "Đang sử dụng",
        TrangThaiDatSan.HoanThanh => "Hoàn thành",
        TrangThaiDatSan.DaHuy => "Đã hủy",
        TrangThaiDatSan.TuChoi => "Từ chối",
        _ => status ?? ""
    };

    public static string DatSanStatusBadge(string? status) => status switch
    {
        TrangThaiDatSan.ChoXacNhan => "badge-soft-warning",
        TrangThaiDatSan.DaXacNhan => "badge-soft-info",
        TrangThaiDatSan.DangSuDung => "badge-soft-primary",
        TrangThaiDatSan.HoanThanh => "badge-soft-success",
        TrangThaiDatSan.DaHuy => "badge-soft-danger",
        TrangThaiDatSan.TuChoi => "badge-soft-danger",
        _ => "bg-secondary"
    };

    public static string HoaDonStatusLabel(string? status) => status switch
    {
        TrangThaiHoaDon.ChuaThanhToan => "Chưa thanh toán",
        TrangThaiHoaDon.ThanhToanMotPhan => "Thanh toán một phần",
        TrangThaiHoaDon.DaThanhToan => "Đã thanh toán",
        TrangThaiHoaDon.DaHuy => "Đã hủy",
        _ => status ?? ""
    };

    public static string HoaDonStatusBadge(string? status) => status switch
    {
        TrangThaiHoaDon.ChuaThanhToan => "badge-soft-danger",
        TrangThaiHoaDon.ThanhToanMotPhan => "badge-soft-warning",
        TrangThaiHoaDon.DaThanhToan => "badge-soft-success",
        TrangThaiHoaDon.DaHuy => "badge-soft-danger",
        _ => "bg-secondary"
    };

    public static string PhuongThucLabel(string? method) => method switch
    {
        PhuongThucThanhToan.TienMat => "Tiền mặt",
        PhuongThucThanhToan.ChuyenKhoan => "Chuyển khoản",
        PhuongThucThanhToan.The => "Thẻ",
        PhuongThucThanhToan.ViDienTu => "Ví điện tử",
        _ => method ?? ""
    };

    public static string LoaiGiaoDichLabel(string? type) => type switch
    {
        LoaiGiaoDich.DatCoc => "Đặt cọc",
        LoaiGiaoDich.ThanhToan => "Thanh toán",
        LoaiGiaoDich.HoanTien => "Hoàn tiền",
        _ => type ?? ""
    };

    public static string LoaiDichVuLabel(string? type) => type switch
    {
        LoaiDichVu.HangHoa => "Hàng hóa",
        LoaiDichVu.ChoThue => "Cho thuê",
        LoaiDichVu.DichVuKhac => "Dịch vụ khác",
        _ => type ?? ""
    };

    public static string BaoTriStatusLabel(string? status) => status switch
    {
        TrangThaiBaoTri.DuKien => "Dự kiến",
        TrangThaiBaoTri.DangBaoTri => "Đang bảo trì",
        TrangThaiBaoTri.HoanThanh => "Hoàn thành",
        TrangThaiBaoTri.DaHuy => "Đã hủy",
        _ => status ?? ""
    };

    public static string BaoTriStatusBadge(string? status) => status switch
    {
        TrangThaiBaoTri.DuKien => "badge-soft-info",
        TrangThaiBaoTri.DangBaoTri => "badge-soft-warning",
        TrangThaiBaoTri.HoanThanh => "badge-soft-success",
        TrangThaiBaoTri.DaHuy => "badge-soft-danger",
        _ => "bg-secondary"
    };

    public static string PhanCaStatusLabel(string? status) => status switch
    {
        TrangThaiPhanCa.DaPhanCa => "Đã phân ca",
        TrangThaiPhanCa.DaLam => "Đã làm",
        TrangThaiPhanCa.Vang => "Vắng",
        TrangThaiPhanCa.DaHuy => "Đã hủy",
        _ => status ?? ""
    };

    public static string ThuTrongTuanLabel(byte thu) => thu switch
    {
        2 => "Thứ Hai",
        3 => "Thứ Ba",
        4 => "Thứ Tư",
        5 => "Thứ Năm",
        6 => "Thứ Sáu",
        7 => "Thứ Bảy",
        8 => "Chủ Nhật",
        _ => $"Thứ {thu}"
    };

    public static byte ToSqlThuTrongTuan(this DayOfWeek dow) => dow switch
    {
        DayOfWeek.Monday => 2,
        DayOfWeek.Tuesday => 3,
        DayOfWeek.Wednesday => 4,
        DayOfWeek.Thursday => 5,
        DayOfWeek.Friday => 6,
        DayOfWeek.Saturday => 7,
        DayOfWeek.Sunday => 8,
        _ => 2
    };
}
