/* SQL Server - Quan ly san bong da
   Chay tren SSMS voi quyen tao database. Script khoi tao, chay mot lan.
   Khong xoa database hay bang da co. Neu da co bang, hay dung database moi
   hoac migration phu hop thay vi chay lai script nay.
*/
USE master;
GO
IF DB_ID(N'QuanLySanBong') IS NULL
    CREATE DATABASE QuanLySanBong;
GO
USE QuanLySanBong;
GO
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
GO
BEGIN TRY
    BEGIN TRANSACTION;

-- I. TAI KHOAN VA PHAN QUYEN (4 bang)
CREATE TABLE dbo.VaiTro (
    VaiTroID INT IDENTITY(1,1) PRIMARY KEY,
    TenVaiTro VARCHAR(30) NOT NULL UNIQUE,
    MoTa NVARCHAR(255) NULL
);

CREATE TABLE dbo.Quyen (
    QuyenID INT IDENTITY(1,1) PRIMARY KEY,
    MaQuyen VARCHAR(80) NOT NULL UNIQUE,
    TenQuyen NVARCHAR(150) NOT NULL
);

CREATE TABLE dbo.VaiTro_Quyen (
    VaiTroID INT NOT NULL REFERENCES dbo.VaiTro(VaiTroID),
    QuyenID INT NOT NULL REFERENCES dbo.Quyen(QuyenID),
    CONSTRAINT PK_VaiTro_Quyen PRIMARY KEY (VaiTroID, QuyenID)
);

CREATE TABLE dbo.NguoiDung (
    NguoiDungID INT IDENTITY(1,1) PRIMARY KEY,
    VaiTroID INT NOT NULL REFERENCES dbo.VaiTro(VaiTroID),
    HoTen NVARCHAR(100) NOT NULL,
    Email NVARCHAR(254) NOT NULL UNIQUE,
    SoDienThoai VARCHAR(20) NULL,
    MatKhauHash NVARCHAR(255) NOT NULL,
    TrangThai BIT NOT NULL DEFAULT 1,
    NgayTao DATETIME2(0) NOT NULL DEFAULT SYSDATETIME()
);

-- II. QUAN LY SAN BONG (4 bang)
CREATE TABLE dbo.LoaiSan (
    LoaiSanID INT IDENTITY(1,1) PRIMARY KEY,
    TenLoai NVARCHAR(100) NOT NULL UNIQUE,
    SoNguoi INT NOT NULL CHECK (SoNguoi > 0),
    MoTa NVARCHAR(500) NULL
);

CREATE TABLE dbo.SanBong (
    SanID INT IDENTITY(1,1) PRIMARY KEY,
    LoaiSanID INT NOT NULL REFERENCES dbo.LoaiSan(LoaiSanID),
    TenSan NVARCHAR(100) NOT NULL,
    DiaChi NVARCHAR(255) NOT NULL,
    MoTa NVARCHAR(1000) NULL,
    HinhAnh NVARCHAR(1000) NULL,
    TrangThai VARCHAR(20) NOT NULL DEFAULT 'HoatDong'
        CHECK (TrangThai IN ('HoatDong','BaoTri','NgungHoatDong'))
);

CREATE TABLE dbo.KhungGio (
    KhungGioID INT IDENTITY(1,1) PRIMARY KEY,
    TenKhungGio NVARCHAR(100) NOT NULL,
    GioBatDau TIME(0) NOT NULL,
    GioKetThuc TIME(0) NOT NULL,
    CHECK (GioKetThuc > GioBatDau),
    UNIQUE (GioBatDau, GioKetThuc)
);

CREATE TABLE dbo.BangGia (
    BangGiaID INT IDENTITY(1,1) PRIMARY KEY,
    LoaiSanID INT NOT NULL REFERENCES dbo.LoaiSan(LoaiSanID),
    KhungGioID INT NOT NULL REFERENCES dbo.KhungGio(KhungGioID),
    -- 2 = Thu Hai, ..., 7 = Thu Bay, 8 = Chu Nhat
    ThuTrongTuan TINYINT NOT NULL CHECK (ThuTrongTuan BETWEEN 2 AND 8),
    DonGiaGio DECIMAL(18,2) NOT NULL CHECK (DonGiaGio >= 0),
    TuNgay DATE NOT NULL,
    DenNgay DATE NULL,
    CHECK (DenNgay IS NULL OR DenNgay >= TuNgay),
    UNIQUE (LoaiSanID, KhungGioID, ThuTrongTuan, TuNgay)
);

-- III. KHUYEN MAI (tao truoc DatSan vi co khoa ngoai)
CREATE TABLE dbo.KhuyenMai (
    KhuyenMaiID INT IDENTITY(1,1) PRIMARY KEY,
    MaKhuyenMai VARCHAR(50) NOT NULL UNIQUE,
    TenKhuyenMai NVARCHAR(150) NOT NULL,
    LoaiGiam VARCHAR(20) NOT NULL CHECK (LoaiGiam IN ('PhanTram','SoTien')),
    GiaTriGiam DECIMAL(18,2) NOT NULL CHECK (GiaTriGiam > 0),
    TuNgay DATETIME2(0) NOT NULL,
    DenNgay DATETIME2(0) NOT NULL,
    TrangThai BIT NOT NULL DEFAULT 1,
    CHECK (DenNgay > TuNgay),
    CHECK (LoaiGiam <> 'PhanTram' OR GiaTriGiam <= 100)
);

-- IV. QUAN LY DAT SAN (3 bang)
CREATE TABLE dbo.DatSanDinhKy (
    DinhKyID INT IDENTITY(1,1) PRIMARY KEY,
    KhachHangID INT NOT NULL REFERENCES dbo.NguoiDung(NguoiDungID),
    SanID INT NOT NULL REFERENCES dbo.SanBong(SanID),
    TanSuat VARCHAR(20) NOT NULL CHECK (TanSuat IN ('HangNgay','HangTuan')),
    TuNgay DATE NOT NULL,
    DenNgay DATE NOT NULL,
    GioBatDau TIME(0) NOT NULL,
    GioKetThuc TIME(0) NOT NULL,
    TrangThai VARCHAR(20) NOT NULL DEFAULT 'HoatDong'
        CHECK (TrangThai IN ('HoatDong','TamDung','KetThuc','DaHuy')),
    CHECK (DenNgay >= TuNgay),
    CHECK (GioKetThuc > GioBatDau)
    -- HangTuan: lap vao thu cua TuNgay.
);

CREATE TABLE dbo.DatSan (
    DatSanID INT IDENTITY(1,1) PRIMARY KEY,
    KhachHangID INT NOT NULL REFERENCES dbo.NguoiDung(NguoiDungID),
    NguoiTaoID INT NOT NULL REFERENCES dbo.NguoiDung(NguoiDungID),
    DinhKyID INT NULL REFERENCES dbo.DatSanDinhKy(DinhKyID),
    KhuyenMaiID INT NULL REFERENCES dbo.KhuyenMai(KhuyenMaiID),
    NguoiXacNhanID INT NULL REFERENCES dbo.NguoiDung(NguoiDungID),
    NgayDat DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
    TienGiam DECIMAL(18,2) NOT NULL DEFAULT 0 CHECK (TienGiam >= 0),
    TrangThai VARCHAR(20) NOT NULL DEFAULT 'ChoXacNhan'
        CHECK (TrangThai IN ('ChoXacNhan','DaXacNhan','DangSuDung','HoanThanh','DaHuy','TuChoi')),
    GhiChu NVARCHAR(500) NULL
);

CREATE TABLE dbo.ChiTietDatSan (
    ChiTietDatSanID INT IDENTITY(1,1) PRIMARY KEY,
    DatSanID INT NOT NULL REFERENCES dbo.DatSan(DatSanID),
    SanID INT NOT NULL REFERENCES dbo.SanBong(SanID),
    BatDau DATETIME2(0) NOT NULL,
    KetThuc DATETIME2(0) NOT NULL,
    DonGiaGio DECIMAL(18,2) NOT NULL CHECK (DonGiaGio >= 0),
    -- Tinh tien theo phut; gio dat san can theo do chinh xac phut.
    ThanhTien AS CONVERT(DECIMAL(18,2), DATEDIFF_BIG(MINUTE, BatDau, KetThuc) * DonGiaGio / 60.0) PERSISTED,
    TrangThai VARCHAR(20) NOT NULL DEFAULT 'ChoXacNhan'
        CHECK (TrangThai IN ('ChoXacNhan','DaXacNhan','DangSuDung','HoanThanh','DaHuy','TuChoi')),
    CHECK (KetThuc > BatDau),
    CHECK (DATEPART(SECOND, BatDau) = 0 AND DATEPART(SECOND, KetThuc) = 0),
    UNIQUE (DatSanID, SanID, BatDau, KetThuc)
);

-- V. HOA DON VA THANH TOAN (2 bang)
CREATE TABLE dbo.HoaDon (
    HoaDonID INT IDENTITY(1,1) PRIMARY KEY,
    DatSanID INT NOT NULL UNIQUE REFERENCES dbo.DatSan(DatSanID),
    NhanVienID INT NOT NULL REFERENCES dbo.NguoiDung(NguoiDungID),
    NgayLap DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
    TienSan DECIMAL(18,2) NOT NULL CHECK (TienSan >= 0),
    TienDichVu DECIMAL(18,2) NOT NULL DEFAULT 0 CHECK (TienDichVu >= 0),
    TienGiam DECIMAL(18,2) NOT NULL DEFAULT 0 CHECK (TienGiam >= 0),
    TongTien AS CONVERT(DECIMAL(18,2), TienSan + TienDichVu - TienGiam) PERSISTED,
    TrangThai VARCHAR(20) NOT NULL DEFAULT 'ChuaThanhToan'
        CHECK (TrangThai IN ('ChuaThanhToan','ThanhToanMotPhan','DaThanhToan','DaHuy')),
    CHECK (TienGiam <= TienSan + TienDichVu)
);

CREATE TABLE dbo.ThanhToan (
    ThanhToanID INT IDENTITY(1,1) PRIMARY KEY,
    DatSanID INT NOT NULL REFERENCES dbo.DatSan(DatSanID),
    NguoiXacNhanID INT NULL REFERENCES dbo.NguoiDung(NguoiDungID),
    GiaoDichGocID INT NULL REFERENCES dbo.ThanhToan(ThanhToanID),
    LoaiGiaoDich VARCHAR(20) NOT NULL CHECK (LoaiGiaoDich IN ('DatCoc','ThanhToan','HoanTien')),
    SoTien DECIMAL(18,2) NOT NULL CHECK (SoTien > 0),
    PhuongThuc VARCHAR(20) NOT NULL CHECK (PhuongThuc IN ('TienMat','ChuyenKhoan','The','ViDienTu')),
    MaGiaoDich NVARCHAR(150) NULL,
    ThoiGian DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
    TrangThai VARCHAR(20) NOT NULL DEFAULT 'ChoXuLy'
        CHECK (TrangThai IN ('ChoXuLy','ThanhCong','ThatBai','DaHuy')),
    CHECK ((LoaiGiaoDich = 'HoanTien' AND GiaoDichGocID IS NOT NULL)
        OR (LoaiGiaoDich <> 'HoanTien' AND GiaoDichGocID IS NULL)),
    CHECK (GiaoDichGocID IS NULL OR GiaoDichGocID <> ThanhToanID)
);

-- VI. DICH VU VA KHO HANG (3 bang)
CREATE TABLE dbo.DichVu (
    DichVuID INT IDENTITY(1,1) PRIMARY KEY,
    TenDichVu NVARCHAR(150) NOT NULL,
    LoaiDichVu VARCHAR(20) NOT NULL CHECK (LoaiDichVu IN ('HangHoa','ChoThue','DichVuKhac')),
    DonViTinh NVARCHAR(30) NOT NULL,
    DonGia DECIMAL(18,2) NOT NULL CHECK (DonGia >= 0),
    TrangThai BIT NOT NULL DEFAULT 1
);

CREATE TABLE dbo.ChiTietDichVu (
    ChiTietDichVuID INT IDENTITY(1,1) PRIMARY KEY,
    DatSanID INT NOT NULL REFERENCES dbo.DatSan(DatSanID),
    DichVuID INT NOT NULL REFERENCES dbo.DichVu(DichVuID),
    SoLuong INT NOT NULL CHECK (SoLuong > 0),
    DonGia DECIMAL(18,2) NOT NULL CHECK (DonGia >= 0),
    ThanhTien AS CONVERT(DECIMAL(18,2), SoLuong * DonGia) PERSISTED,
    TrangThai VARCHAR(20) NOT NULL DEFAULT 'DaDat'
        CHECK (TrangThai IN ('DaDat','DaCungCap','DaHuy'))
);

CREATE TABLE dbo.NhapXuatKho (
    NhapXuatID INT IDENTITY(1,1) PRIMARY KEY,
    DichVuID INT NOT NULL REFERENCES dbo.DichVu(DichVuID),
    NguoiLapID INT NOT NULL REFERENCES dbo.NguoiDung(NguoiDungID),
    ChiTietDichVuID INT NULL REFERENCES dbo.ChiTietDichVu(ChiTietDichVuID),
    LoaiPhieu VARCHAR(10) NOT NULL CHECK (LoaiPhieu IN ('Nhap','Xuat')),
    SoLuong INT NOT NULL CHECK (SoLuong > 0),
    DonGiaNhap DECIMAL(18,2) NULL CHECK (DonGiaNhap >= 0),
    NgayLap DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
    GhiChu NVARCHAR(500) NULL
);

-- VII. QUAN LY NHAN VIEN (2 bang)
CREATE TABLE dbo.CaLam (
    CaLamID INT IDENTITY(1,1) PRIMARY KEY,
    TenCa NVARCHAR(100) NOT NULL UNIQUE,
    GioBatDau TIME(0) NOT NULL,
    GioKetThuc TIME(0) NOT NULL,
    CHECK (GioKetThuc <> GioBatDau)
    -- GioKetThuc < GioBatDau: ca qua dem.
);

CREATE TABLE dbo.PhanCa (
    PhanCaID INT IDENTITY(1,1) PRIMARY KEY,
    NhanVienID INT NOT NULL REFERENCES dbo.NguoiDung(NguoiDungID),
    CaLamID INT NOT NULL REFERENCES dbo.CaLam(CaLamID),
    NgayLam DATE NOT NULL,
    TrangThai VARCHAR(20) NOT NULL DEFAULT 'DaPhanCa'
        CHECK (TrangThai IN ('DaPhanCa','DaLam','Vang','DaHuy')),
    UNIQUE (NhanVienID, CaLamID, NgayLam)
);

-- VIII. CHAM SOC KHACH HANG (2 bang con lai; KhuyenMai da tao)
CREATE TABLE dbo.DanhGia (
    DanhGiaID INT IDENTITY(1,1) PRIMARY KEY,
    ChiTietDatSanID INT NOT NULL UNIQUE REFERENCES dbo.ChiTietDatSan(ChiTietDatSanID),
    SoSao TINYINT NOT NULL CHECK (SoSao BETWEEN 1 AND 5),
    BinhLuan NVARCHAR(2000) NULL,
    NgayDanhGia DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
    PhanHoi NVARCHAR(2000) NULL,
    TrangThai BIT NOT NULL DEFAULT 1
);

CREATE TABLE dbo.ThongBao (
    ThongBaoID INT IDENTITY(1,1) PRIMARY KEY,
    NguoiDungID INT NOT NULL REFERENCES dbo.NguoiDung(NguoiDungID),
    DatSanID INT NULL REFERENCES dbo.DatSan(DatSanID),
    TieuDe NVARCHAR(200) NOT NULL,
    NoiDung NVARCHAR(2000) NOT NULL,
    NgayGui DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
    DaDoc BIT NOT NULL DEFAULT 0
);

-- IX. QUAN LY VAN HANH (2 bang)
CREATE TABLE dbo.BaoTri (
    BaoTriID INT IDENTITY(1,1) PRIMARY KEY,
    SanID INT NOT NULL REFERENCES dbo.SanBong(SanID),
    NguoiLapID INT NOT NULL REFERENCES dbo.NguoiDung(NguoiDungID),
    BatDau DATETIME2(0) NOT NULL,
    KetThuc DATETIME2(0) NOT NULL,
    LyDo NVARCHAR(1000) NOT NULL,
    TrangThai VARCHAR(20) NOT NULL DEFAULT 'DuKien'
        CHECK (TrangThai IN ('DuKien','DangBaoTri','HoanThanh','DaHuy')),
    CHECK (KetThuc > BatDau)
);

CREATE TABLE dbo.ThuChi (
    ThuChiID INT IDENTITY(1,1) PRIMARY KEY,
    NguoiLapID INT NOT NULL REFERENCES dbo.NguoiDung(NguoiDungID),
    LoaiPhieu VARCHAR(10) NOT NULL CHECK (LoaiPhieu IN ('Thu','Chi')),
    NoiDung NVARCHAR(1000) NOT NULL,
    SoTien DECIMAL(18,2) NOT NULL CHECK (SoTien > 0),
    NgayLap DATETIME2(0) NOT NULL DEFAULT SYSDATETIME()
    -- Chi ghi cac khoan thu/chi khac, khong lap lai giao dich dat san.
);

-- X. QUAN TRI HE THONG (2 bang)
CREATE TABLE dbo.NhatKy (
    NhatKyID BIGINT IDENTITY(1,1) PRIMARY KEY,
    NguoiDungID INT NULL REFERENCES dbo.NguoiDung(NguoiDungID),
    HanhDong NVARCHAR(150) NOT NULL,
    DoiTuong NVARCHAR(150) NULL,
    ChiTiet NVARCHAR(MAX) NULL,
    ThoiGian DATETIME2(0) NOT NULL DEFAULT SYSDATETIME()
);

CREATE TABLE dbo.CauHinh (
    CauHinhID INT IDENTITY(1,1) PRIMARY KEY,
    MaCauHinh VARCHAR(100) NOT NULL UNIQUE,
    NguoiCapNhatID INT NULL REFERENCES dbo.NguoiDung(NguoiDungID),
    GiaTri NVARCHAR(MAX) NOT NULL,
    NgayCapNhat DATETIME2(0) NOT NULL DEFAULT SYSDATETIME()
);

-- CHI MUC HO TRO TRUY VAN
CREATE INDEX IX_NguoiDung_VaiTro ON dbo.NguoiDung(VaiTroID);
CREATE INDEX IX_SanBong_LoaiSan ON dbo.SanBong(LoaiSanID);
CREATE INDEX IX_DatSan_KhachHang ON dbo.DatSan(KhachHangID, NgayDat);
CREATE INDEX IX_ChiTietDatSan_San_ThoiGian ON dbo.ChiTietDatSan(SanID, BatDau, KetThuc) INCLUDE (TrangThai, DatSanID);
CREATE INDEX IX_ThanhToan_DatSan ON dbo.ThanhToan(DatSanID, TrangThai);
CREATE UNIQUE INDEX UX_ThanhToan_MaGiaoDich ON dbo.ThanhToan(PhuongThuc, MaGiaoDich) WHERE MaGiaoDich IS NOT NULL;
CREATE INDEX IX_ChiTietDichVu_DatSan ON dbo.ChiTietDichVu(DatSanID);
CREATE INDEX IX_BaoTri_San_ThoiGian ON dbo.BaoTri(SanID, BatDau, KetThuc) INCLUDE (TrangThai);
CREATE INDEX IX_ThongBao_NguoiDung ON dbo.ThongBao(NguoiDungID, DaDoc, NgayGui);
CREATE INDEX IX_NhapXuatKho_DichVu ON dbo.NhapXuatKho(DichVuID, NgayLap);

-- DU LIEU KHOI TAO: 4 vai tro, khach vang lai khong can tai khoan.
INSERT INTO dbo.VaiTro (TenVaiTro, MoTa) VALUES
('Customer', N'Khách hàng'),
('Staff', N'Nhân viên'),
('Manager', N'Quản lý'),
('Admin', N'Quản trị viên');

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

-- KIEM TRA CAC BANG VA KHOA NGOAI SAU KHI KHOI TAO
SELECT COUNT(*) AS SoLuongBang FROM sys.tables WHERE schema_id = SCHEMA_ID(N'dbo');
SELECT name AS TenBang FROM sys.tables WHERE schema_id = SCHEMA_ID(N'dbo') ORDER BY name;
SELECT * FROM dbo.VaiTro ORDER BY VaiTroID;
GO

/* CAC NGHIEP VU CAN THUC HIEN THEM BANG TRANSACTION/STORED PROCEDURE HOAC BACKEND:
   1. Kiem tra trung lich theo khoang [BatDau, KetThuc) va lich bao tri;
      khoa theo SanID trong transaction de tranh hai nguoi dat cung luc.
   2. Kiem tra vai tro cua KhachHangID, NhanVienID va NguoiXacNhanID;
      phan quyen tren backend, khong tin vao vai tro do client gui len.
   3. Dong bo trang thai DatSan/ChiTietDatSan, kiem tra chuyen trang thai.
   4. Tinh tien hoa don tu chi tiet da xac nhan, kiem tra khuyen mai,
      thanh toan/hoan tien khong vuot so tien hop le va cung don dat san.
   5. Khong cho ton kho am, kiem tra danh gia chi sau khi hoan thanh,
      kiem tra bang gia khong chong lan thoi gian hieu luc.
   6. MatKhauHash phai duoc tao bang ham bam mat khau an toan o backend;
      khong luu mat khau thuan van ban.
   7. Tao du lieu Quyen, VaiTro_Quyen theo chuc nang thuc te cua website.
   8. Gia theo khung gio: neu dat qua nhieu muc gia, tach chi tiet theo tung muc.
*/
/* Dữ liệu mẫu cho 25 bảng của QuanLySanBong.
   Chạy sau script tạo bảng. Chỉ dành cho database thử nghiệm chưa có dữ liệu
   nghiệp vụ (ngoại trừ 4 vai trò mặc định). Không xóa hoặc ghi đè dữ liệu.
   Mốc thời gian minh họa: 04/12/2026; tiền tệ: VND.
   MatKhauHash là giá trị giữ chỗ, không dùng để đăng nhập.
*/
USE QuanLySanBong;
GO
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
GO
BEGIN TRY
    BEGIN TRANSACTION;

    -- Kiểm tra dữ liệu trước khi thêm; tránh trùng dữ liệu mẫu hoặc dữ liệu thật.
    IF EXISTS (SELECT 1 FROM dbo.NguoiDung) OR EXISTS (SELECT 1 FROM dbo.Quyen)
       OR EXISTS (SELECT 1 FROM dbo.VaiTro_Quyen) OR EXISTS (SELECT 1 FROM dbo.LoaiSan)
       OR EXISTS (SELECT 1 FROM dbo.SanBong) OR EXISTS (SELECT 1 FROM dbo.KhungGio)
       OR EXISTS (SELECT 1 FROM dbo.BangGia) OR EXISTS (SELECT 1 FROM dbo.KhuyenMai)
       OR EXISTS (SELECT 1 FROM dbo.DatSanDinhKy) OR EXISTS (SELECT 1 FROM dbo.DatSan)
       OR EXISTS (SELECT 1 FROM dbo.ChiTietDatSan) OR EXISTS (SELECT 1 FROM dbo.HoaDon)
       OR EXISTS (SELECT 1 FROM dbo.ThanhToan) OR EXISTS (SELECT 1 FROM dbo.DichVu)
       OR EXISTS (SELECT 1 FROM dbo.ChiTietDichVu) OR EXISTS (SELECT 1 FROM dbo.NhapXuatKho)
       OR EXISTS (SELECT 1 FROM dbo.CaLam) OR EXISTS (SELECT 1 FROM dbo.PhanCa)
       OR EXISTS (SELECT 1 FROM dbo.DanhGia) OR EXISTS (SELECT 1 FROM dbo.ThongBao)
       OR EXISTS (SELECT 1 FROM dbo.BaoTri) OR EXISTS (SELECT 1 FROM dbo.ThuChi)
       OR EXISTS (SELECT 1 FROM dbo.NhatKy) OR EXISTS (SELECT 1 FROM dbo.CauHinh)
        THROW 50001, N'Database đã có dữ liệu. Hãy dùng database thử nghiệm trống để tránh trùng lặp.', 1;

-- 01. VaiTro: bổ sung nếu thiếu, không tạo trùng 4 vai trò đã có.
INSERT INTO dbo.VaiTro (TenVaiTro, MoTa)
SELECT v.TenVaiTro, v.MoTa
FROM (VALUES ('Customer',N'Khách hàng'),('Staff',N'Nhân viên'),
             ('Manager',N'Quản lý'),('Admin',N'Quản trị viên')) v(TenVaiTro,MoTa)
WHERE NOT EXISTS (SELECT 1 FROM dbo.VaiTro r WHERE r.TenVaiTro=v.TenVaiTro);

-- 02. Quyen
INSERT INTO dbo.Quyen (MaQuyen, TenQuyen) VALUES
('XEM_SAN',N'Xem sân và lịch trống'),('DAT_SAN',N'Đặt sân cá nhân'),
('XEM_DON_CA_NHAN',N'Xem đơn đặt sân cá nhân'),('THANH_TOAN_CA_NHAN',N'Thanh toán đơn cá nhân'),
('DANH_GIA',N'Đánh giá sân'),('QL_DAT_SAN',N'Quản lý đơn đặt sân'),
('QL_HOA_DON',N'Quản lý hóa đơn'),('QL_THANH_TOAN',N'Xác nhận thanh toán'),
('QL_DICH_VU',N'Quản lý dịch vụ'),('QL_SAN',N'Quản lý sân và giá'),
('QL_NHAN_VIEN',N'Quản lý nhân viên và ca làm'),('QL_KHUYEN_MAI',N'Quản lý khuyến mãi'),
('QL_KHO',N'Quản lý kho'),('QL_BAO_TRI',N'Quản lý bảo trì'),
('QL_THU_CHI',N'Quản lý thu chi'),('BAO_CAO',N'Xem báo cáo'),
('QL_TAI_KHOAN',N'Quản lý tài khoản'),('QL_PHAN_QUYEN',N'Quản lý phân quyền'),
('QL_CAU_HINH',N'Quản lý cấu hình'),('XEM_NHAT_KY',N'Xem nhật ký');

-- 03. VaiTro_Quyen: phân quyền minh họa.
INSERT INTO dbo.VaiTro_Quyen (VaiTroID, QuyenID)
SELECT r.VaiTroID,q.QuyenID FROM dbo.VaiTro r CROSS JOIN dbo.Quyen q
WHERE (r.TenVaiTro='Customer' AND q.MaQuyen IN ('XEM_SAN','DAT_SAN','XEM_DON_CA_NHAN','THANH_TOAN_CA_NHAN','DANH_GIA'))
   OR (r.TenVaiTro='Staff' AND q.MaQuyen IN ('XEM_SAN','QL_DAT_SAN','QL_HOA_DON','QL_THANH_TOAN','QL_DICH_VU'))
   OR (r.TenVaiTro='Manager' AND q.MaQuyen IN ('XEM_SAN','QL_DAT_SAN','QL_HOA_DON','QL_THANH_TOAN','QL_DICH_VU','QL_SAN','QL_NHAN_VIEN','QL_KHUYEN_MAI','QL_KHO','QL_BAO_TRI','QL_THU_CHI','BAO_CAO'))
   OR (r.TenVaiTro='Admin' AND q.MaQuyen IN ('QL_TAI_KHOAN','QL_PHAN_QUYEN','QL_CAU_HINH','XEM_NHAT_KY'));

-- 04. NguoiDung: 1 admin, 1 quản lý, 2 nhân viên, 4 khách hàng.
INSERT INTO dbo.NguoiDung (VaiTroID,HoTen,Email,SoDienThoai,MatKhauHash,TrangThai,NgayTao)
SELECT r.VaiTroID,v.HoTen,v.Email,NULL,N'DEMO_NOT_A_PASSWORD_HASH',1,'2026-11-01T08:00:00'
FROM (VALUES
('Admin',N'Quản trị Demo','admin@sanbong.example'),
('Manager',N'Quản lý Demo','manager@sanbong.example'),
('Staff',N'Nguyễn Minh Anh','staff01@sanbong.example'),
('Staff',N'Trần Hoàng Nam','staff02@sanbong.example'),
('Customer',N'Lê Văn Minh','customer01@sanbong.example'),
('Customer',N'Phạm Đức Huy','customer02@sanbong.example'),
('Customer',N'Nguyễn Quốc An','customer03@sanbong.example'),
('Customer',N'Hoàng Gia Bảo','customer04@sanbong.example')) v(TenVaiTro,HoTen,Email)
JOIN dbo.VaiTro r ON r.TenVaiTro=v.TenVaiTro;
DECLARE @Admin INT=(SELECT NguoiDungID FROM dbo.NguoiDung WHERE Email='admin@sanbong.example'),
        @QL INT=(SELECT NguoiDungID FROM dbo.NguoiDung WHERE Email='manager@sanbong.example'),
        @NV1 INT=(SELECT NguoiDungID FROM dbo.NguoiDung WHERE Email='staff01@sanbong.example'),
        @NV2 INT=(SELECT NguoiDungID FROM dbo.NguoiDung WHERE Email='staff02@sanbong.example'),
        @KH1 INT=(SELECT NguoiDungID FROM dbo.NguoiDung WHERE Email='customer01@sanbong.example'),
        @KH2 INT=(SELECT NguoiDungID FROM dbo.NguoiDung WHERE Email='customer02@sanbong.example'),
        @KH3 INT=(SELECT NguoiDungID FROM dbo.NguoiDung WHERE Email='customer03@sanbong.example'),
        @KH4 INT=(SELECT NguoiDungID FROM dbo.NguoiDung WHERE Email='customer04@sanbong.example');

-- 05. LoaiSan
INSERT INTO dbo.LoaiSan (TenLoai,SoNguoi,MoTa) VALUES
(N'Sân 5 người',5,N'Sân mini'),(N'Sân 7 người',7,N'Sân cỏ nhân tạo'),(N'Sân 11 người',11,N'Sân kích thước lớn');
DECLARE @L5 INT=(SELECT LoaiSanID FROM dbo.LoaiSan WHERE SoNguoi=5),
        @L7 INT=(SELECT LoaiSanID FROM dbo.LoaiSan WHERE SoNguoi=7),
        @L11 INT=(SELECT LoaiSanID FROM dbo.LoaiSan WHERE SoNguoi=11);

-- 06. SanBong
INSERT INTO dbo.SanBong (LoaiSanID,TenSan,DiaChi,MoTa,HinhAnh,TrangThai) VALUES
(@L5,N'Sân A1',N'Cơ sở Demo, Nghệ An',N'Cỏ nhân tạo, có đèn',NULL,'HoatDong'),
(@L5,N'Sân A2',N'Cơ sở Demo, Nghệ An',N'Cỏ nhân tạo',NULL,'HoatDong'),
(@L7,N'Sân B1',N'Cơ sở Demo, Nghệ An',N'Có khu nghỉ',NULL,'HoatDong'),
(@L7,N'Sân B2',N'Cơ sở Demo, Nghệ An',N'Có đèn chiếu sáng',NULL,'BaoTri'),
(@L11,N'Sân C1',N'Cơ sở Demo, Nghệ An',N'Sân lớn',NULL,'HoatDong');
DECLARE @A1 INT=(SELECT SanID FROM dbo.SanBong WHERE TenSan=N'Sân A1'),
        @A2 INT=(SELECT SanID FROM dbo.SanBong WHERE TenSan=N'Sân A2'),
        @B1 INT=(SELECT SanID FROM dbo.SanBong WHERE TenSan=N'Sân B1'),
        @B2 INT=(SELECT SanID FROM dbo.SanBong WHERE TenSan=N'Sân B2'),
        @C1 INT=(SELECT SanID FROM dbo.SanBong WHERE TenSan=N'Sân C1');

-- 07. KhungGio
INSERT INTO dbo.KhungGio (TenKhungGio,GioBatDau,GioKetThuc) VALUES
(N'Buổi sáng','06:00','12:00'),(N'Buổi chiều','12:00','17:00'),(N'Buổi tối','17:00','22:00');

-- 08. BangGia: 3 loại sân x 3 khung giờ x 7 ngày = 63 giá.
INSERT INTO dbo.BangGia (LoaiSanID,KhungGioID,ThuTrongTuan,DonGiaGio,TuNgay,DenNgay)
SELECT l.LoaiSanID,k.KhungGioID,d.Thu,
    CASE l.SoNguoi WHEN 5 THEN CASE k.TenKhungGio WHEN N'Buổi sáng' THEN 150000 WHEN N'Buổi chiều' THEN 200000 ELSE 300000 END
                   WHEN 7 THEN CASE k.TenKhungGio WHEN N'Buổi sáng' THEN 250000 WHEN N'Buổi chiều' THEN 350000 ELSE 500000 END
                   ELSE CASE k.TenKhungGio WHEN N'Buổi sáng' THEN 400000 WHEN N'Buổi chiều' THEN 600000 ELSE 800000 END END
    + CASE WHEN d.Thu IN (7,8) THEN 50000 ELSE 0 END,
    '2026-11-01',NULL
FROM dbo.LoaiSan l CROSS JOIN dbo.KhungGio k
CROSS JOIN (VALUES (2),(3),(4),(5),(6),(7),(8)) d(Thu);

-- 19. KhuyenMai (tạo dữ liệu trước DatSan vì có FK)
INSERT INTO dbo.KhuyenMai (MaKhuyenMai,TenKhuyenMai,LoaiGiam,GiaTriGiam,TuNgay,DenNgay,TrangThai) VALUES
('SAN10',N'Giảm 10% tiền sân','PhanTram',10,'2026-11-01T00:00:00','2026-12-31T23:59:59',1),
('GIAM50K',N'Giảm 50.000 đồng','SoTien',50000,'2026-12-01T00:00:00','2026-12-31T23:59:59',1);
DECLARE @KM INT=(SELECT KhuyenMaiID FROM dbo.KhuyenMai WHERE MaKhuyenMai='SAN10');

-- 11. DatSanDinhKy
INSERT INTO dbo.DatSanDinhKy (KhachHangID,SanID,TanSuat,TuNgay,DenNgay,GioBatDau,GioKetThuc,TrangThai)
VALUES (@KH2,@B1,'HangTuan','2026-12-07','2026-12-28','19:00','20:00','HoatDong');
DECLARE @DK INT=CONVERT(INT,SCOPE_IDENTITY());

-- 09. DatSan: lưu ID tự sinh, không giả định ID bắt đầu từ 1.
INSERT INTO dbo.DatSan (KhachHangID,NguoiTaoID,DinhKyID,KhuyenMaiID,NguoiXacNhanID,NgayDat,TienGiam,TrangThai,GhiChu)
VALUES (@KH1,@KH1,NULL,@KM,@NV1,'2026-11-29T10:00:00',30000,'HoanThanh',N'Đơn mẫu 01');
DECLARE @D1 INT=CONVERT(INT,SCOPE_IDENTITY());
INSERT INTO dbo.DatSan (KhachHangID,NguoiTaoID,NguoiXacNhanID,NgayDat,TrangThai,GhiChu)
VALUES (@KH2,@NV2,@NV2,'2026-12-01T09:00:00','HoanThanh',N'Đơn mẫu 02 - đặt trực tiếp');
DECLARE @D2 INT=CONVERT(INT,SCOPE_IDENTITY());
INSERT INTO dbo.DatSan (KhachHangID,NguoiTaoID,NguoiXacNhanID,NgayDat,TrangThai,GhiChu)
VALUES (@KH3,@KH3,@NV1,'2026-12-03T10:00:00','DaXacNhan',N'Đơn mẫu 03');
DECLARE @D3 INT=CONVERT(INT,SCOPE_IDENTITY());
INSERT INTO dbo.DatSan (KhachHangID,NguoiTaoID,NgayDat,TrangThai,GhiChu)
VALUES (@KH4,@KH4,'2026-12-03T14:00:00','ChoXacNhan',N'Đơn mẫu 04');
DECLARE @D4 INT=CONVERT(INT,SCOPE_IDENTITY());
INSERT INTO dbo.DatSan (KhachHangID,NguoiTaoID,NguoiXacNhanID,NgayDat,TrangThai,GhiChu)
VALUES (@KH1,@KH1,@NV1,'2026-12-01T10:00:00','DaHuy',N'Đơn mẫu 05 - đã hoàn cọc');
DECLARE @D5 INT=CONVERT(INT,SCOPE_IDENTITY());
INSERT INTO dbo.DatSan (KhachHangID,NguoiTaoID,DinhKyID,NguoiXacNhanID,NgayDat,TrangThai,GhiChu)
VALUES (@KH2,@KH2,@DK,@NV2,'2026-12-03T16:00:00','DaXacNhan',N'Đơn mẫu 06 - kỳ đầu');
DECLARE @D6 INT=CONVERT(INT,SCOPE_IDENTITY());

-- 10. ChiTietDatSan: ThanhTien được SQL Server tự tính.
INSERT INTO dbo.ChiTietDatSan (DatSanID,SanID,BatDau,KetThuc,DonGiaGio,TrangThai) VALUES
(@D1,@A1,'2026-11-30T18:00:00','2026-11-30T19:00:00',300000,'HoanThanh'),
(@D2,@B1,'2026-12-01T19:00:00','2026-12-01T20:00:00',500000,'HoanThanh'),
(@D3,@A2,'2026-12-05T18:00:00','2026-12-05T19:00:00',350000,'DaXacNhan'),
(@D4,@C1,'2026-12-06T08:00:00','2026-12-06T09:00:00',450000,'ChoXacNhan'),
(@D5,@A1,'2026-12-05T19:00:00','2026-12-05T20:00:00',350000,'DaHuy'),
(@D6,@B1,'2026-12-07T19:00:00','2026-12-07T20:00:00',500000,'DaXacNhan');

-- 14. DichVu
INSERT INTO dbo.DichVu (TenDichVu,LoaiDichVu,DonViTinh,DonGia,TrangThai) VALUES
(N'Nước suối','HangHoa',N'Chai',10000,1),
(N'Nước điện giải','HangHoa',N'Chai',20000,1),
(N'Thuê áo bib','ChoThue',N'Bộ',20000,1),
(N'Thuê bóng','ChoThue',N'Quả',30000,1),
(N'Gửi xe','DichVuKhac',N'Lượt',5000,1);
DECLARE @Nuoc INT=(SELECT DichVuID FROM dbo.DichVu WHERE TenDichVu=N'Nước suối'),
        @DienGiai INT=(SELECT DichVuID FROM dbo.DichVu WHERE TenDichVu=N'Nước điện giải'),
        @Ao INT=(SELECT DichVuID FROM dbo.DichVu WHERE TenDichVu=N'Thuê áo bib');

-- 15. ChiTietDichVu
INSERT INTO dbo.ChiTietDichVu (DatSanID,DichVuID,SoLuong,DonGia,TrangThai)
VALUES (@D1,@Nuoc,6,10000,'DaCungCap'),(@D2,@Ao,2,20000,'DaCungCap'),(@D3,@DienGiai,4,20000,'DaDat');
DECLARE @CTNuoc INT=(SELECT ChiTietDichVuID FROM dbo.ChiTietDichVu WHERE DatSanID=@D1 AND DichVuID=@Nuoc);

-- 12. HoaDon: hai đơn hoàn thành; tổng tiền là cột tự tính.
INSERT INTO dbo.HoaDon (DatSanID,NhanVienID,NgayLap,TienSan,TienDichVu,TienGiam,TrangThai) VALUES
(@D1,@NV1,'2026-11-30T19:05:00',300000,60000,30000,'DaThanhToan'),
(@D2,@NV2,'2026-12-01T20:05:00',500000,40000,0,'DaThanhToan');

-- 13. ThanhToan: gồm đặt cọc, thanh toán còn lại và hoàn tiền.
INSERT INTO dbo.ThanhToan (DatSanID,NguoiXacNhanID,LoaiGiaoDich,SoTien,PhuongThuc,MaGiaoDich,ThoiGian,TrangThai) VALUES
(@D1,@NV1,'DatCoc',100000,'ChuyenKhoan',N'DEMO-C001','2026-11-29T10:10:00','ThanhCong'),
(@D1,@NV1,'ThanhToan',230000,'TienMat',NULL,'2026-11-30T19:06:00','ThanhCong'),
(@D2,@NV2,'ThanhToan',540000,'TienMat',NULL,'2026-12-01T20:06:00','ThanhCong'),
(@D3,@NV1,'DatCoc',100000,'ChuyenKhoan',N'DEMO-C003','2026-12-03T10:05:00','ThanhCong'),
(@D6,@NV2,'DatCoc',150000,'ChuyenKhoan',N'DEMO-C006','2026-12-03T16:10:00','ThanhCong');
INSERT INTO dbo.ThanhToan (DatSanID,NguoiXacNhanID,LoaiGiaoDich,SoTien,PhuongThuc,MaGiaoDich,ThoiGian,TrangThai)
VALUES (@D5,@NV1,'DatCoc',100000,'ChuyenKhoan',N'DEMO-C005','2026-12-01T10:10:00','ThanhCong');
DECLARE @GDGoc INT=CONVERT(INT,SCOPE_IDENTITY());
INSERT INTO dbo.ThanhToan (DatSanID,NguoiXacNhanID,GiaoDichGocID,LoaiGiaoDich,SoTien,PhuongThuc,MaGiaoDich,ThoiGian,TrangThai)
VALUES (@D5,@NV1,@GDGoc,'HoanTien',100000,'ChuyenKhoan',N'DEMO-R005','2026-12-02T11:00:00','ThanhCong');

-- 16. NhapXuatKho
INSERT INTO dbo.NhapXuatKho (DichVuID,NguoiLapID,ChiTietDichVuID,LoaiPhieu,SoLuong,DonGiaNhap,NgayLap,GhiChu) VALUES
(@Nuoc,@QL,NULL,'Nhap',100,5000,'2026-11-29T08:00:00',N'Nhập nước suối'),
(@DienGiai,@QL,NULL,'Nhap',50,12000,'2026-11-29T08:10:00',N'Nhập nước điện giải'),
(@Nuoc,@NV1,@CTNuoc,'Xuat',6,NULL,'2026-11-30T19:00:00',N'Bán nước theo đơn mẫu 01');

-- 17. CaLam
INSERT INTO dbo.CaLam (TenCa,GioBatDau,GioKetThuc) VALUES
(N'Ca sáng','06:00','12:00'),(N'Ca chiều','12:00','17:00'),(N'Ca tối','17:00','22:00');
DECLARE @CaSang INT=(SELECT CaLamID FROM dbo.CaLam WHERE TenCa=N'Ca sáng'),
        @CaChieu INT=(SELECT CaLamID FROM dbo.CaLam WHERE TenCa=N'Ca chiều'),
        @CaToi INT=(SELECT CaLamID FROM dbo.CaLam WHERE TenCa=N'Ca tối');

-- 18. PhanCa
INSERT INTO dbo.PhanCa (NhanVienID,CaLamID,NgayLam,TrangThai) VALUES
(@NV1,@CaToi,'2026-11-30','DaLam'),(@NV2,@CaToi,'2026-12-01','DaLam'),
(@NV1,@CaSang,'2026-12-03','DaLam'),(@NV2,@CaChieu,'2026-12-03','DaLam'),
(@NV1,@CaToi,'2026-12-05','DaPhanCa'),(@NV2,@CaToi,'2026-12-07','DaPhanCa');

-- 20. DanhGia: chỉ đánh giá lượt đã hoàn thành.
INSERT INTO dbo.DanhGia (ChiTietDatSanID,SoSao,BinhLuan,NgayDanhGia,PhanHoi,TrangThai)
SELECT ChiTietDatSanID,5,N'Sân sạch, nhân viên nhiệt tình.','2026-11-30T20:00:00',N'Cảm ơn quý khách!',1 FROM dbo.ChiTietDatSan WHERE DatSanID=@D1
UNION ALL
SELECT ChiTietDatSanID,4,N'Sân tốt, mong có thêm chỗ nghỉ.','2026-12-01T21:00:00',NULL,1 FROM dbo.ChiTietDatSan WHERE DatSanID=@D2;

-- 21. ThongBao
INSERT INTO dbo.ThongBao (NguoiDungID,DatSanID,TieuDe,NoiDung,NgayGui,DaDoc) VALUES
(@KH1,@D1,N'Đặt sân thành công',N'Sân A1 đã được xác nhận.','2026-11-29T10:15:00',1),
(@KH3,@D3,N'Xác nhận đặt sân',N'Sân A2 lúc 18:00 ngày 05/12 đã được xác nhận.','2026-12-03T10:10:00',0),
(@KH4,@D4,N'Chờ xác nhận',N'Yêu cầu đặt sân đang được xử lý.','2026-12-03T14:01:00',0),
(@KH1,@D5,N'Hoàn tiền thành công',N'Đã hoàn 100.000 đồng tiền cọc.','2026-12-02T11:05:00',1),
(@KH2,@D6,N'Đặt sân định kỳ',N'Lịch thứ Hai hằng tuần đã được tạo.','2026-12-03T16:15:00',0);

-- 22. BaoTri
INSERT INTO dbo.BaoTri (SanID,NguoiLapID,BatDau,KetThuc,LyDo,TrangThai) VALUES
(@B2,@QL,'2026-12-03T06:00:00','2026-12-05T12:00:00',N'Bảo dưỡng mặt cỏ','DangBaoTri'),
(@A1,@QL,'2026-12-08T06:00:00','2026-12-08T09:00:00',N'Kiểm tra đèn chiếu sáng','DuKien');

-- 23. ThuChi: khoản khác, không ghi lại doanh thu đơn đặt sân.
INSERT INTO dbo.ThuChi (NguoiLapID,LoaiPhieu,NoiDung,SoTien,NgayLap) VALUES
(@QL,'Chi',N'Tiền điện tháng 11',1200000,'2026-12-01T08:00:00'),
(@QL,'Chi',N'Chi phí nhập nước suối',500000,'2026-11-29T08:00:00'),
(@QL,'Chi',N'Chi phí nhập nước điện giải',600000,'2026-11-29T08:10:00'),
(@QL,'Thu',N'Thu quảng cáo tại sân',500000,'2026-12-02T09:00:00');

-- 24. NhatKy
INSERT INTO dbo.NhatKy (NguoiDungID,HanhDong,DoiTuong,ChiTiet,ThoiGian) VALUES
(@Admin,N'Khởi tạo phân quyền',N'VaiTro_Quyen',N'Dữ liệu minh họa','2026-11-01T09:00:00'),
(@QL,N'Cập nhật sân',N'SanBong',N'Đưa sân B2 vào bảo trì','2026-12-03T06:00:00'),
(@NV1,N'Xác nhận đơn',N'DatSan',N'Xác nhận đơn mẫu 03','2026-12-03T10:10:00');

-- 25. CauHinh
INSERT INTO dbo.CauHinh (MaCauHinh,NguoiCapNhatID,GiaTri,NgayCapNhat) VALUES
('TEN_WEBSITE',@Admin,N'Website sân bóng Demo','2026-11-01T09:00:00'),
('DON_VI_TIEN',@Admin,N'VND','2026-11-01T09:00:00'),
('GIO_MO_CUA',@Admin,N'06:00','2026-11-01T09:00:00'),
('GIO_DONG_CUA',@Admin,N'22:00','2026-11-01T09:00:00');

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

-- Kiểm tra đơn đặt sân và tổng tiền giao dịch thành công (đã trừ hoàn tiền).
SELECT d.DatSanID,n.HoTen,d.TrangThai, h.TongTien AS TongHoaDon,
       COALESCE(t.DaThu,0) AS DaThuRong
FROM dbo.DatSan d JOIN dbo.NguoiDung n ON n.NguoiDungID=d.KhachHangID
LEFT JOIN dbo.HoaDon h ON h.DatSanID=d.DatSanID
OUTER APPLY (SELECT SUM(CASE WHEN LoaiGiaoDich='HoanTien' THEN -SoTien ELSE SoTien END) AS DaThu
             FROM dbo.ThanhToan WHERE DatSanID=d.DatSanID AND TrangThai='ThanhCong') t
ORDER BY d.DatSanID;

-- Kiểm tra số dòng mỗi bảng (dữ liệu thử nghiệm).
SELECT t.name AS TenBang, SUM(p.rows) AS SoDong
FROM sys.tables t JOIN sys.partitions p ON p.object_id=t.object_id AND p.index_id IN (0,1)
WHERE t.schema_id=SCHEMA_ID(N'dbo')
GROUP BY t.name ORDER BY t.name;
GO
