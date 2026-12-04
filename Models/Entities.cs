namespace SanBongMVC.Models;

// I. TAI KHOAN VA PHAN QUYEN (4 bang)
public class VaiTro
{
    public int VaiTroID { get; set; }
    public string TenVaiTro { get; set; } = string.Empty;
    public string? MoTa { get; set; }
}

public class Quyen
{
    public int QuyenID { get; set; }
    public string MaQuyen { get; set; } = string.Empty;
    public string TenQuyen { get; set; } = string.Empty;
}

public class VaiTroQuyen
{
    public int VaiTroID { get; set; }
    public int QuyenID { get; set; }
}

public class NguoiDung
{
    public int NguoiDungID { get; set; }
    public int VaiTroID { get; set; }
    public string HoTen { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? SoDienThoai { get; set; }
    public string MatKhauHash { get; set; } = string.Empty;
    public bool TrangThai { get; set; } = true;
    public DateTime NgayTao { get; set; } = DateTime.Now;
}

// II. QUAN LY SAN BONG (4 bang)
public class LoaiSan
{
    public int LoaiSanID { get; set; }
    public string TenLoai { get; set; } = string.Empty;
    public int SoNguoi { get; set; }
    public string? MoTa { get; set; }
}

public class SanBong
{
    public int SanID { get; set; }
    public int LoaiSanID { get; set; }
    public string TenSan { get; set; } = string.Empty;
    public string DiaChi { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public string? HinhAnh { get; set; }
    public string TrangThai { get; set; } = TrangThaiSan.HoatDong;
}

public class KhungGio
{
    public int KhungGioID { get; set; }
    public string TenKhungGio { get; set; } = string.Empty;
    public TimeSpan GioBatDau { get; set; }
    public TimeSpan GioKetThuc { get; set; }

    public string TimeRange => $"{GioBatDau:hh\\:mm} - {GioKetThuc:hh\\:mm}";
}

public class BangGia
{
    public int BangGiaID { get; set; }
    public int LoaiSanID { get; set; }
    public int KhungGioID { get; set; }
    public byte ThuTrongTuan { get; set; } // 2 = Thu Hai .. 8 = Chu Nhat
    public decimal DonGiaGio { get; set; }
    public DateTime TuNgay { get; set; }
    public DateTime? DenNgay { get; set; }
}

// III. KHUYEN MAI (1 bang)
public class KhuyenMai
{
    public int KhuyenMaiID { get; set; }
    public string MaKhuyenMai { get; set; } = string.Empty;
    public string TenKhuyenMai { get; set; } = string.Empty;
    public string LoaiGiam { get; set; } = LoaiGiamGia.PhanTram;
    public decimal GiaTriGiam { get; set; }
    public DateTime TuNgay { get; set; }
    public DateTime DenNgay { get; set; }
    public bool TrangThai { get; set; } = true;
}

// IV. QUAN LY DAT SAN (3 bang)
public class DatSanDinhKy
{
    public int DinhKyID { get; set; }
    public int KhachHangID { get; set; }
    public int SanID { get; set; }
    public string TanSuat { get; set; } = TanSuatDinhKy.HangTuan;
    public DateTime TuNgay { get; set; }
    public DateTime DenNgay { get; set; }
    public TimeSpan GioBatDau { get; set; }
    public TimeSpan GioKetThuc { get; set; }
    public string TrangThai { get; set; } = TrangThaiDinhKy.HoatDong;
}

public class DatSan
{
    public int DatSanID { get; set; }
    public int KhachHangID { get; set; }
    public int NguoiTaoID { get; set; }
    public int? DinhKyID { get; set; }
    public int? KhuyenMaiID { get; set; }
    public int? NguoiXacNhanID { get; set; }
    public DateTime NgayDat { get; set; } = DateTime.Now;
    public decimal TienGiam { get; set; }
    public string TrangThai { get; set; } = TrangThaiDatSan.ChoXacNhan;
    public string? GhiChu { get; set; }
}

public class ChiTietDatSan
{
    public int ChiTietDatSanID { get; set; }
    public int DatSanID { get; set; }
    public int SanID { get; set; }
    public DateTime BatDau { get; set; }
    public DateTime KetThuc { get; set; }
    public decimal DonGiaGio { get; set; }
    public decimal ThanhTien => Math.Round((decimal)(KetThuc - BatDau).TotalMinutes * DonGiaGio / 60m, 2);
    public string TrangThai { get; set; } = TrangThaiDatSan.ChoXacNhan;
}

// V. HOA DON VA THANH TOAN (2 bang)
public class HoaDon
{
    public int HoaDonID { get; set; }
    public int DatSanID { get; set; }
    public int NhanVienID { get; set; }
    public DateTime NgayLap { get; set; } = DateTime.Now;
    public decimal TienSan { get; set; }
    public decimal TienDichVu { get; set; }
    public decimal TienGiam { get; set; }
    public decimal TongTien => Math.Max(0, TienSan + TienDichVu - TienGiam);
    public string TrangThai { get; set; } = TrangThaiHoaDon.ChuaThanhToan;
}

public class ThanhToan
{
    public int ThanhToanID { get; set; }
    public int DatSanID { get; set; }
    public int? NguoiXacNhanID { get; set; }
    public int? GiaoDichGocID { get; set; }
    public string LoaiGiaoDich { get; set; } = Models.LoaiGiaoDich.DatCoc;
    public decimal SoTien { get; set; }
    public string PhuongThuc { get; set; } = PhuongThucThanhToan.ChuyenKhoan;
    public string? MaGiaoDich { get; set; }
    public DateTime ThoiGian { get; set; } = DateTime.Now;
    public string TrangThai { get; set; } = TrangThaiGiaoDich.ThanhCong;
}

// VI. DICH VU VA KHO HANG (3 bang)
public class DichVu
{
    public int DichVuID { get; set; }
    public string TenDichVu { get; set; } = string.Empty;
    public string LoaiDichVu { get; set; } = Models.LoaiDichVu.HangHoa;
    public string DonViTinh { get; set; } = string.Empty;
    public decimal DonGia { get; set; }
    public bool TrangThai { get; set; } = true;
}

public class ChiTietDichVu
{
    public int ChiTietDichVuID { get; set; }
    public int DatSanID { get; set; }
    public int DichVuID { get; set; }
    public int SoLuong { get; set; }
    public decimal DonGia { get; set; }
    public decimal ThanhTien => SoLuong * DonGia;
    public string TrangThai { get; set; } = TrangThaiChiTietDichVu.DaDat;
}

public class NhapXuatKho
{
    public int NhapXuatID { get; set; }
    public int DichVuID { get; set; }
    public int NguoiLapID { get; set; }
    public int? ChiTietDichVuID { get; set; }
    public string LoaiPhieu { get; set; } = LoaiPhieuKho.Nhap;
    public int SoLuong { get; set; }
    public decimal? DonGiaNhap { get; set; }
    public DateTime NgayLap { get; set; } = DateTime.Now;
    public string? GhiChu { get; set; }
}

// VII. QUAN LY NHAN VIEN (2 bang)
public class CaLam
{
    public int CaLamID { get; set; }
    public string TenCa { get; set; } = string.Empty;
    public TimeSpan GioBatDau { get; set; }
    public TimeSpan GioKetThuc { get; set; }

    public string TimeRange => $"{GioBatDau:hh\\:mm} - {GioKetThuc:hh\\:mm}";
}

public class PhanCa
{
    public int PhanCaID { get; set; }
    public int NhanVienID { get; set; }
    public int CaLamID { get; set; }
    public DateTime NgayLam { get; set; }
    public string TrangThai { get; set; } = TrangThaiPhanCa.DaPhanCa;
}

// VIII. CHAM SOC KHACH HANG (2 bang)
public class DanhGia
{
    public int DanhGiaID { get; set; }
    public int ChiTietDatSanID { get; set; }
    public byte SoSao { get; set; }
    public string? BinhLuan { get; set; }
    public DateTime NgayDanhGia { get; set; } = DateTime.Now;
    public string? PhanHoi { get; set; }
    public bool TrangThai { get; set; } = true;
}

public class ThongBao
{
    public int ThongBaoID { get; set; }
    public int NguoiDungID { get; set; }
    public int? DatSanID { get; set; }
    public string TieuDe { get; set; } = string.Empty;
    public string NoiDung { get; set; } = string.Empty;
    public DateTime NgayGui { get; set; } = DateTime.Now;
    public bool DaDoc { get; set; }
}

// IX. QUAN LY VAN HANH (2 bang)
public class BaoTri
{
    public int BaoTriID { get; set; }
    public int SanID { get; set; }
    public int NguoiLapID { get; set; }
    public DateTime BatDau { get; set; }
    public DateTime KetThuc { get; set; }
    public string LyDo { get; set; } = string.Empty;
    public string TrangThai { get; set; } = TrangThaiBaoTri.DuKien;
}

public class ThuChi
{
    public int ThuChiID { get; set; }
    public int NguoiLapID { get; set; }
    public string LoaiPhieu { get; set; } = LoaiPhieuThuChi.Chi;
    public string NoiDung { get; set; } = string.Empty;
    public decimal SoTien { get; set; }
    public DateTime NgayLap { get; set; } = DateTime.Now;
}

// X. QUAN TRI HE THONG (2 bang)
public class NhatKy
{
    public long NhatKyID { get; set; }
    public int? NguoiDungID { get; set; }
    public string HanhDong { get; set; } = string.Empty;
    public string? DoiTuong { get; set; }
    public string? ChiTiet { get; set; }
    public DateTime ThoiGian { get; set; } = DateTime.Now;
}

public class CauHinh
{
    public int CauHinhID { get; set; }
    public string MaCauHinh { get; set; } = string.Empty;
    public int? NguoiCapNhatID { get; set; }
    public string GiaTri { get; set; } = string.Empty;
    public DateTime NgayCapNhat { get; set; } = DateTime.Now;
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

public class DatabaseSnapshotPayload
{
    public List<VaiTro> VaiTros { get; set; } = new();
    public List<Quyen> Quyens { get; set; } = new();
    public List<VaiTroQuyen> VaiTroQuyens { get; set; } = new();
    public List<NguoiDung> NguoiDungs { get; set; } = new();
    public List<LoaiSan> LoaiSans { get; set; } = new();
    public List<SanBong> SanBongs { get; set; } = new();
    public List<KhungGio> KhungGios { get; set; } = new();
    public List<BangGia> BangGias { get; set; } = new();
    public List<KhuyenMai> KhuyenMais { get; set; } = new();
    public List<DatSanDinhKy> DatSanDinhKys { get; set; } = new();
    public List<DatSan> DatSans { get; set; } = new();
    public List<ChiTietDatSan> ChiTietDatSans { get; set; } = new();
    public List<HoaDon> HoaDons { get; set; } = new();
    public List<ThanhToan> ThanhToans { get; set; } = new();
    public List<DichVu> DichVus { get; set; } = new();
    public List<ChiTietDichVu> ChiTietDichVus { get; set; } = new();
    public List<NhapXuatKho> NhapXuatKhos { get; set; } = new();
    public List<CaLam> CaLams { get; set; } = new();
    public List<PhanCa> PhanCas { get; set; } = new();
    public List<DanhGia> DanhGias { get; set; } = new();
    public List<ThongBao> ThongBaos { get; set; } = new();
    public List<BaoTri> BaoTris { get; set; } = new();
    public List<ThuChi> ThuChis { get; set; } = new();
    public List<NhatKy> NhatKys { get; set; } = new();
    public List<CauHinh> CauHinhs { get; set; } = new();
}
