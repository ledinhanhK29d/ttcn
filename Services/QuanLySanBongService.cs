using System.Security.Cryptography;
using System.Text.Json;
using SanBongMVC.Models;

namespace SanBongMVC.Services;

public partial class QuanLySanBongService(SqlWorkflowStore store)
{
    private readonly object _lock = new();

    // All 25 SQL tables
    public List<VaiTro> VaiTros => _data.VaiTros;
    public List<Quyen> Quyens => _data.Quyens;
    public List<VaiTroQuyen> VaiTroQuyens => _data.VaiTroQuyens;
    public List<NguoiDung> NguoiDungs => _data.NguoiDungs;
    public List<LoaiSan> LoaiSans => _data.LoaiSans;
    public List<SanBong> SanBongs => _data.SanBongs;
    public List<KhungGio> KhungGios => _data.KhungGios;
    public List<BangGia> BangGias => _data.BangGias;
    public List<KhuyenMai> KhuyenMais => _data.KhuyenMais;
    public List<DatSanDinhKy> DatSanDinhKys => _data.DatSanDinhKys;
    public List<DatSan> DatSans => _data.DatSans;
    public List<ChiTietDatSan> ChiTietDatSans => _data.ChiTietDatSans;
    public List<HoaDon> HoaDons => _data.HoaDons;
    public List<ThanhToan> ThanhToans => _data.ThanhToans;
    public List<DichVu> DichVus => _data.DichVus;
    public List<ChiTietDichVu> ChiTietDichVus => _data.ChiTietDichVus;
    public List<NhapXuatKho> NhapXuatKhos => _data.NhapXuatKhos;
    public List<CaLam> CaLams => _data.CaLams;
    public List<PhanCa> PhanCas => _data.PhanCas;
    public List<DanhGia> DanhGias => _data.DanhGias;
    public List<ThongBao> ThongBaos => _data.ThongBaos;
    public List<BaoTri> BaoTris => _data.BaoTris;
    public List<ThuChi> ThuChis => _data.ThuChis;
    public List<NhatKy> NhatKys => _data.NhatKys;
    public List<CauHinh> CauHinhs => _data.CauHinhs;

    private readonly DatabaseSnapshotPayload _data = new();
    private static readonly object BackupLock = new();
    private static readonly List<BackupRecord> SavedBackups = new();
    private static int _nextBackupId;
    private BackupRecord? _pendingBackup;

    public List<BackupRecord> Backups
    {
        get { lock (BackupLock) return SavedBackups.ToList(); }
    }

    public Task LoadAsync(bool writing, CancellationToken ct) => store.LoadAsync(_data, writing, ct);

    private void InsertRow<T>(List<T> rows, T row) where T : class
    {
        store.Insert(row);
        rows.Add(row);
    }

    private void DeleteRow<T>(List<T> rows, T row) where T : class
    {
        store.Delete(row);
        rows.Remove(row);
    }

    public void PublishBackup()
    {
        if (_pendingBackup is not { } backup) return;
        lock (BackupLock) SavedBackups.Insert(0, backup);
        _pendingBackup = null;
    }

    // Rule #6: Secure PBKDF2 password hashing
    public static string HashPassword(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 10000, HashAlgorithmName.SHA256, 32);
        return $"PBKDF2${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public static bool VerifyPassword(string password, string storedHash)
    {
        if (!storedHash.StartsWith("PBKDF2$", StringComparison.Ordinal))
            return false;
        var parts = storedHash.Split('$');
        if (parts.Length != 3) return false;
        byte[] salt, expected;
        try
        {
            salt = Convert.FromBase64String(parts[1]);
            expected = Convert.FromBase64String(parts[2]);
        }
        catch (FormatException) { return false; }
        if (salt.Length != 16 || expected.Length != 32) return false;
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, 10000, HashAlgorithmName.SHA256, 32);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    public string GetConfig(string key, string fallback = "")
        => CauHinhs.FirstOrDefault(c => c.MaCauHinh.Equals(key, StringComparison.OrdinalIgnoreCase))?.GiaTri ?? fallback;

    public UserRole ResolveRole(int vaiTroId)
    {
        var ten = VaiTros.FirstOrDefault(v => v.VaiTroID == vaiTroId)?.TenVaiTro;
        return Enum.TryParse<UserRole>(ten, true, out var r) && Enum.IsDefined(r) ? r : UserRole.Guest;
    }

    public int ResolveVaiTroId(UserRole role)
        => VaiTros.FirstOrDefault(v => v.TenVaiTro.Equals(role.ToString(), StringComparison.OrdinalIgnoreCase))?.VaiTroID ?? throw new InvalidOperationException($"Vai trò {role} chưa được cấu hình.");

    public List<string> GetPermissionsForRole(int vaiTroId)
    {
        var qIds = VaiTroQuyens.Where(vq => vq.VaiTroID == vaiTroId).Select(vq => vq.QuyenID).ToHashSet();
        return Quyens.Where(q => qIds.Contains(q.QuyenID)).Select(q => q.MaQuyen).ToList();
    }

    private void WriteAuditLog(int? userId, string hanhDong, string doiTuong, string chiTiet)
    {
        InsertRow(NhatKys, new NhatKy
        {
            NguoiDungID = userId,
            HanhDong = hanhDong,
            DoiTuong = doiTuong,
            ChiTiet = chiTiet,
            ThoiGian = DateTime.Now
        });
    }

    private void PushNotification(int userId, int? datSanId, string title, string content)
    {
        InsertRow(ThongBaos, new ThongBao
        {
            NguoiDungID = userId,
            DatSanID = datSanId,
            TieuDe = title,
            NoiDung = content,
            NgayGui = DateTime.Now,
            DaDoc = false
        });
    }

    // --- PRICING & OVERLAP ENGINE (Rules #1, #8) ---
    private (bool Available, string Reason) CheckSlotAvailabilityInternal(int sanId, DateTime batDau, DateTime ketThuc, int? ignoreDatSanId = null)
    {
        var san = SanBongs.FirstOrDefault(s => s.SanID == sanId);
        if (san == null) return (false, "Không tìm thấy sân bóng.");
        if (san.TrangThai == TrangThaiSan.NgungHoatDong) return (false, $"{san.TenSan} đã ngưng hoạt động.");
        if (san.TrangThai == TrangThaiSan.BaoTri)
        {
            var bt = BaoTris.FirstOrDefault(b => b.SanID == sanId && b.TrangThai is TrangThaiBaoTri.DuKien or TrangThaiBaoTri.DangBaoTri
                                                 && b.BatDau < ketThuc && b.KetThuc > batDau);
            if (bt != null)
                return (false, $"{san.TenSan} đang có lịch bảo trì ({bt.LyDo}) từ {bt.BatDau:dd/MM HH:mm} đến {bt.KetThuc:dd/MM HH:mm}.");
        }

        var maintOverlap = BaoTris.FirstOrDefault(b => b.SanID == sanId
            && b.TrangThai is TrangThaiBaoTri.DuKien or TrangThaiBaoTri.DangBaoTri
            && b.BatDau < ketThuc && b.KetThuc > batDau);
        if (maintOverlap != null)
            return (false, $"{san.TenSan} trùng lịch bảo trì: {maintOverlap.LyDo}.");

        var bookingOverlap = ChiTietDatSans.FirstOrDefault(c => c.SanID == sanId
            && (!ignoreDatSanId.HasValue || c.DatSanID != ignoreDatSanId.Value)
            && c.TrangThai != TrangThaiDatSan.DaHuy && c.TrangThai != TrangThaiDatSan.TuChoi
            && c.BatDau < ketThuc && c.KetThuc > batDau);

        if (bookingOverlap != null)
            return (false, $"{san.TenSan} đã có người đặt từ {bookingOverlap.BatDau:HH:mm} đến {bookingOverlap.KetThuc:HH:mm} ngày {bookingOverlap.BatDau:dd/MM}.");

        return (true, string.Empty);
    }

    // --- READ / QUERY HELPERS ---
    public List<SanCardItem> GetSanCards(string? keyword = null, int? loaiSanId = null, string? trangThai = null, decimal? maxPrice = null)
    {
        lock (_lock)
        {
            var query = SanBongs.AsEnumerable();
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var kw = keyword.Trim().ToLowerInvariant();
                query = query.Where(s => s.TenSan.ToLowerInvariant().Contains(kw)
                    || s.DiaChi.ToLowerInvariant().Contains(kw)
                    || (s.MoTa?.ToLowerInvariant().Contains(kw) ?? false));
            }
            if (loaiSanId.HasValue) query = query.Where(s => s.LoaiSanID == loaiSanId.Value);
            if (!string.IsNullOrWhiteSpace(trangThai)) query = query.Where(s => s.TrangThai == trangThai);

            var cards = query.Select(s =>
            {
                var loai = LoaiSans.FirstOrDefault(l => l.LoaiSanID == s.LoaiSanID);
                var prices = BangGias.Where(b => b.LoaiSanID == s.LoaiSanID).Select(b => b.DonGiaGio)
                    .Concat(GetPitchRates(s.SanID).Where(rate => rate.HourlyPrice.HasValue).Select(rate => rate.HourlyPrice!.Value)).ToList();
                var ctIds = ChiTietDatSans.Where(c => c.SanID == s.SanID).Select(c => c.ChiTietDatSanID).ToHashSet();
                var reviews = DanhGias.Where(r => r.TrangThai && ctIds.Contains(r.ChiTietDatSanID)).ToList();

                return new SanCardItem
                {
                    San = s,
                    TenLoai = loai?.TenLoai ?? "",
                    SoNguoi = loai?.SoNguoi ?? 5,
                    DiemTrungBinh = reviews.Any() ? Math.Round(reviews.Average(r => (double)r.SoSao), 1) : 5.0,
                    SoDanhGia = reviews.Count,
                    GiaThapNhat = prices.Any() ? prices.Min() : 0,
                    GiaCaoNhat = prices.Any() ? prices.Max() : 0
                };
            });

            if (maxPrice.HasValue) cards = cards.Where(c => c.GiaThapNhat <= maxPrice.Value);
            return cards.OrderBy(c => c.San.SanID).ToList();
        }
    }

    public SanDetailsViewModel? GetSanDetails(int sanId)
    {
        lock (_lock)
        {
            var san = SanBongs.FirstOrDefault(s => s.SanID == sanId);
            if (san == null) return null;
            var loai = LoaiSans.FirstOrDefault(l => l.LoaiSanID == san.LoaiSanID) ?? new LoaiSan();
            var ctList = ChiTietDatSans.Where(c => c.SanID == sanId).ToList();
            var ctMap = ctList.ToDictionary(c => c.ChiTietDatSanID);

            var reviews = DanhGias
                .Where(r => r.TrangThai && ctMap.ContainsKey(r.ChiTietDatSanID))
                .OrderByDescending(r => r.NgayDanhGia)
                .Select(r =>
                {
                    var ct = ctMap[r.ChiTietDatSanID];
                    var ds = DatSans.FirstOrDefault(d => d.DatSanID == ct.DatSanID);
                    var kh = NguoiDungs.FirstOrDefault(u => u.NguoiDungID == ds?.KhachHangID);
                    return new SanReviewDisplay
                    {
                        DanhGia = r,
                        TenKhachHang = kh?.HoTen ?? "Khách hàng",
                        NgaySuDung = ct.BatDau
                    };
                }).ToList();

            return new SanDetailsViewModel
            {
                San = san,
                LoaiSan = loai,
                KhungGios = KhungGios.OrderBy(k => k.GioBatDau).ToList(),
                BangGias = BangGias.Where(b => b.LoaiSanID == san.LoaiSanID).ToList(),
                PitchRates = GetPitchRates(sanId).OrderBy(r => r.Start).ThenBy(r => r.Weekday).ToList(),
                DanhGias = reviews,
                DiemTrungBinh = reviews.Any() ? Math.Round(reviews.Average(r => (double)r.DanhGia.SoSao), 1) : 5.0,
                DichVus = DichVus.Where(d => d.TrangThai).ToList(),
                BaoTriSapToi = BaoTris.Where(b => b.SanID == sanId && b.TrangThai is TrangThaiBaoTri.DuKien or TrangThaiBaoTri.DangBaoTri).ToList()
            };
        }
    }

    public PricingScheduleViewModel GetPricingAndSchedule(DateTime date, int? loaiSanId = null)
    {
        lock (_lock)
        {
            var sans = SanBongs.Where(s => !loaiSanId.HasValue || s.LoaiSanID == loaiSanId.Value).OrderBy(s => s.SanID).ToList();
            var day = DateOnly.FromDateTime(date);
            var times = Enumerable.Range(6, 17).Select(hour => TimeSpan.FromHours(hour))
                .Concat(KhungGios.SelectMany(k => new[] { k.GioBatDau, k.GioKetThuc }))
                .Concat(sans.SelectMany(s => GetPitchRates(s.SanID))
                    .Where(r => RateAppliesOn(r, day))
                    .SelectMany(r => new[] { r.Start!.Value.ToTimeSpan(), r.End!.Value.ToTimeSpan() }))
                .Distinct().Order().ToArray();
            var cells = new List<HourlySlotCell>();

            foreach (var san in sans)
            {
                for (var i = 0; i < times.Length - 1; i++)
                {
                    var start = date.Date.Add(times[i]);
                    var end = date.Date.Add(times[i + 1]);
                    var segments = PriceBooking(san, start, end);

                    var bt = BaoTris.FirstOrDefault(b => b.SanID == san.SanID
                        && b.TrangThai is TrangThaiBaoTri.DuKien or TrangThaiBaoTri.DangBaoTri
                        && b.BatDau < end && b.KetThuc > start);

                    var booked = ChiTietDatSans.FirstOrDefault(c => c.SanID == san.SanID
                        && c.TrangThai != TrangThaiDatSan.DaHuy && c.TrangThai != TrangThaiDatSan.TuChoi
                        && c.BatDau < end && c.KetThuc > start);

                    cells.Add(new HourlySlotCell
                    {
                        SanID = san.SanID,
                        Start = times[i],
                        DonGiaGio = segments.Count == 0 ? null : segments[0].DonGiaGio,
                        IsMaintenance = san.TrangThai == TrangThaiSan.NgungHoatDong || bt != null,
                        IsBooked = booked != null,
                        StatusLabel = booked != null ? SqlLabelExtensions.DatSanStatusLabel(booked.TrangThai) : (bt != null ? "Bảo trì" : null),
                        DatSanID = booked?.DatSanID
                    });
                }
            }

            return new PricingScheduleViewModel
            {
                SelectedDate = date.Date,
                FilterLoaiSanID = loaiSanId,
                ThuTrongTuan = date.DayOfWeek.ToSqlThuTrongTuan(),
                LoaiSans = LoaiSans.ToList(),
                Sans = sans,
                KhungGios = KhungGios.OrderBy(k => k.GioBatDau).ToList(),
                BangGias = BangGias.ToList(),
                Times = times,
                Cells = cells
            };
        }
    }

    public List<BookingSummaryItem> GetBookingSummaries(int? khachHangId = null)
    {
        lock (_lock)
        {
            var query = DatSans.AsEnumerable();
            if (khachHangId.HasValue) query = query.Where(d => d.KhachHangID == khachHangId.Value);

            return query.OrderByDescending(d => d.NgayDat).Select(d => BuildSummaryInternal(d)).ToList();
        }
    }

    public BookingSummaryItem? GetBookingSummary(int datSanId)
    {
        lock (_lock)
        {
            var ds = DatSans.FirstOrDefault(d => d.DatSanID == datSanId);
            return ds == null ? null : BuildSummaryInternal(ds);
        }
    }

    private BookingSummaryItem BuildSummaryInternal(DatSan d)
    {
        var kh = NguoiDungs.FirstOrDefault(u => u.NguoiDungID == d.KhachHangID);
        var tao = NguoiDungs.FirstOrDefault(u => u.NguoiDungID == d.NguoiTaoID);
        var xacNhan = d.NguoiXacNhanID.HasValue ? NguoiDungs.FirstOrDefault(u => u.NguoiDungID == d.NguoiXacNhanID.Value) : null;
        var km = d.KhuyenMaiID.HasValue ? KhuyenMais.FirstOrDefault(k => k.KhuyenMaiID == d.KhuyenMaiID.Value) : null;

        var chiTiets = ChiTietDatSans.Where(c => c.DatSanID == d.DatSanID).Select(c =>
        {
            var san = SanBongs.FirstOrDefault(s => s.SanID == c.SanID) ?? new SanBong();
            var dg = DanhGias.FirstOrDefault(r => r.ChiTietDatSanID == c.ChiTietDatSanID);
            return (c, san, dg);
        }).ToList();

        var dichVus = ChiTietDichVus.Where(dv => dv.DatSanID == d.DatSanID).Select(dv =>
        {
            var svc = DichVus.FirstOrDefault(x => x.DichVuID == dv.DichVuID) ?? new DichVu();
            return (dv, svc);
        }).ToList();

        return new BookingSummaryItem
        {
            DatSan = d,
            TenKhachHang = kh?.HoTen ?? "Khách hàng",
            EmailKhachHang = kh?.Email ?? "",
            SoDienThoai = kh?.SoDienThoai,
            TenNguoiTao = tao?.HoTen,
            TenNguoiXacNhan = xacNhan?.HoTen,
            MaKhuyenMai = km?.MaKhuyenMai,
            ChiTiets = chiTiets,
            DichVus = dichVus,
            ThanhToans = ThanhToans.Where(t => t.DatSanID == d.DatSanID).OrderByDescending(t => t.ThoiGian).ToList(),
            HoaDon = HoaDons.FirstOrDefault(h => h.DatSanID == d.DatSanID)
        };
    }

    // --- INVENTORY HELPER (Rule #5: Non-negative stock) ---
    public int GetCurrentStock(int dichVuId)
    {
        int nhap = NhapXuatKhos.Where(x => x.DichVuID == dichVuId && x.LoaiPhieu == LoaiPhieuKho.Nhap).Sum(x => x.SoLuong);
        int xuat = NhapXuatKhos.Where(x => x.DichVuID == dichVuId && x.LoaiPhieu == LoaiPhieuKho.Xuat).Sum(x => x.SoLuong);
        return nhap - xuat;
    }

    public ManagerInventoryViewModel GetInventoryViewModel()
    {
        lock (_lock)
        {
            var items = DichVus.Select(d => new DichVuStockItem
            {
                DichVu = d,
                TongNhap = NhapXuatKhos.Where(x => x.DichVuID == d.DichVuID && x.LoaiPhieu == LoaiPhieuKho.Nhap).Sum(x => x.SoLuong),
                TongXuat = NhapXuatKhos.Where(x => x.DichVuID == d.DichVuID && x.LoaiPhieu == LoaiPhieuKho.Xuat).Sum(x => x.SoLuong)
            }).ToList();

            var logs = NhapXuatKhos.OrderByDescending(x => x.NgayLap).Select(p =>
            {
                var dv = DichVus.FirstOrDefault(d => d.DichVuID == p.DichVuID) ?? new DichVu();
                var user = NguoiDungs.FirstOrDefault(u => u.NguoiDungID == p.NguoiLapID) ?? new NguoiDung();
                return (p, dv, user);
            }).ToList();

            return new ManagerInventoryViewModel { StockItems = items, Logs = logs };
        }
    }

    // --- BOOKING & RECURRING MUTATIONS ---
    public (bool Success, string Message, DatSan? DatSan) CreateDatSan(
        int khachHangId, int nguoiTaoId, int sanId, DateTime ngayDat, TimeSpan gioBatDau, TimeSpan gioKetThuc,
        List<int>? dichVuIds, string? maKhuyenMai, string? ghiChu,
        bool datCocNgay, decimal soTienCoc, string phuongThucCoc,
        bool isStaffCreated, bool checkInNgay = false, int? dinhKyId = null)
    {
        lock (_lock)
        {
            if (datCocNgay && soTienCoc > 0 && !PhuongThucThanhToan.All.Contains(phuongThucCoc))
                return (false, "Phương thức đặt cọc không hợp lệ.", null);
            if (!IsBookingTimeRange(gioBatDau, gioKetThuc))
                return (false, "Chọn giờ bắt đầu và giờ kết thúc theo phút trong cùng một ngày.", null);

            var batDau = ngayDat.Date.Add(gioBatDau);
            var ketThuc = ngayDat.Date.Add(gioKetThuc);

            var avail = CheckSlotAvailabilityInternal(sanId, batDau, ketThuc);
            if (!avail.Available) return (false, avail.Reason, null);

            var san = SanBongs.First(s => s.SanID == sanId);
            var segments = PriceBooking(san, batDau, ketThuc);
            if (!segments.Any())
                return (false, "Không tìm thấy bảng giá hợp lệ cho khung giờ đã chọn.", null);

            var tempDetails = segments.Select(seg => new ChiTietDatSan
            {
                SanID = sanId,
                BatDau = seg.Start,
                KetThuc = seg.End,
                DonGiaGio = seg.DonGiaGio
            }).ToList();

            decimal tienSan = tempDetails.Sum(c => c.ThanhTien);

            // Services
            var newDichVus = new List<ChiTietDichVu>();
            if (dichVuIds != null)
            {
                foreach (var dvId in dichVuIds.Distinct())
                {
                    var dv = DichVus.FirstOrDefault(x => x.DichVuID == dvId && x.TrangThai);
                    if (dv == null) continue;
                    if (dv.LoaiDichVu == LoaiDichVu.HangHoa && GetCurrentStock(dv.DichVuID) < 1)
                        return (false, $"Dịch vụ '{dv.TenDichVu}' đã hết hàng trong kho.", null);

                    newDichVus.Add(new ChiTietDichVu
                    {
                        DichVuID = dv.DichVuID,
                        SoLuong = 1,
                        DonGia = dv.DonGia,
                        TrangThai = TrangThaiChiTietDichVu.DaDat
                    });
                }
            }
            decimal tienDichVu = newDichVus.Sum(x => x.ThanhTien);

            // Promo
            int? kmId = null;
            decimal tienGiam = 0;
            if (!string.IsNullOrWhiteSpace(maKhuyenMai))
            {
                var km = GetActivePromotions(DateTime.Now).FirstOrDefault(k =>
                    k.MaKhuyenMai.Equals(maKhuyenMai.Trim(), StringComparison.OrdinalIgnoreCase));
                if (km == null) return (false, $"Mã khuyến mãi '{maKhuyenMai}' không hợp lệ hoặc ngoài thời gian áp dụng.", null);
                if (GetPromotionPitches(km.KhuyenMaiID) is int[] pitchIds && !pitchIds.Contains(sanId))
                    return (false, $"Mã khuyến mãi '{maKhuyenMai}' không áp dụng cho {san.TenSan}.", null);
                kmId = km.KhuyenMaiID;
                tienGiam = km.LoaiGiam == LoaiGiamGia.PhanTram
                    ? Math.Round(tienSan * km.GiaTriGiam / 100m, 0)
                    : Math.Min(tienSan + tienDichVu, km.GiaTriGiam);
            }

            string status = checkInNgay
                ? TrangThaiDatSan.DangSuDung
                : (isStaffCreated ? TrangThaiDatSan.DaXacNhan : TrangThaiDatSan.ChoXacNhan);
            var datSan = new DatSan
            {
                KhachHangID = khachHangId,
                NguoiTaoID = nguoiTaoId,
                DinhKyID = dinhKyId,
                KhuyenMaiID = kmId,
                NguoiXacNhanID = isStaffCreated ? nguoiTaoId : null,
                NgayDat = DateTime.Now,
                TienGiam = tienGiam,
                TrangThai = status,
                GhiChu = ghiChu
            };
            InsertRow(DatSans, datSan);
            foreach (var seg in tempDetails)
            {
                seg.DatSanID = datSan.DatSanID;
                seg.TrangThai = status;
                InsertRow(ChiTietDatSans, seg);
            }
            foreach (var dvItem in newDichVus)
            {
                dvItem.DatSanID = datSan.DatSanID;
                InsertRow(ChiTietDichVus, dvItem);
            }

            decimal tongCong = Math.Max(0, tienSan + tienDichVu - tienGiam);
            if (datCocNgay && soTienCoc > 0 && tongCong > 0)
            {
                decimal coc = Math.Min(tongCong, soTienCoc);
                InsertRow(ThanhToans, new ThanhToan
                {
                    DatSanID = datSan.DatSanID,
                    NguoiXacNhanID = isStaffCreated ? nguoiTaoId : null,
                    LoaiGiaoDich = LoaiGiaoDich.DatCoc,
                    SoTien = coc,
                    PhuongThuc = phuongThucCoc,
                    MaGiaoDich = $"TT-{Guid.NewGuid():N}",
                    ThoiGian = DateTime.Now,
                    TrangThai = isStaffCreated ? TrangThaiGiaoDich.ThanhCong : TrangThaiGiaoDich.ChoXuLy
                });
            }

            PushNotification(khachHangId, datSan.DatSanID,
                status == TrangThaiDatSan.ChoXacNhan ? "Đã tiếp nhận yêu cầu đặt sân" : "Đặt sân thành công",
                $"{san.TenSan} ngày {batDau:dd/MM/yyyy} ({batDau:HH:mm} - {ketThuc:HH:mm}).");
            WriteAuditLog(nguoiTaoId, "Tạo đơn đặt sân", "DatSan", $"Đơn #{datSan.DatSanID} - {san.TenSan}");

            return (true, $"Tạo đơn đặt sân #{datSan.DatSanID} thành công!", datSan);
        }
    }

    public (bool Success, string Message) CreateRecurringBooking(int khachHangId, RecurringBookingViewModel model)
    {
        lock (_lock)
        {
            if (model.DenNgay < model.TuNgay) return (false, "Đến ngày phải lớn hơn hoặc bằng Từ ngày.");
            if (!TimeSpan.TryParse(model.GioBatDau, out var startT) || !TimeSpan.TryParse(model.GioKetThuc, out var endT) || endT <= startT)
                return (false, "Khung giờ định kỳ không hợp lệ.");
            var dk = new DatSanDinhKy
            {
                KhachHangID = khachHangId,
                SanID = model.SanID,
                TanSuat = model.TanSuat,
                TuNgay = model.TuNgay.Date,
                DenNgay = model.DenNgay.Date,
                GioBatDau = startT,
                GioKetThuc = endT,
                TrangThai = TrangThaiDinhKy.HoatDong
            };
            InsertRow(DatSanDinhKys, dk);

            // Generate first occurrence if available
            var san = SanBongs.FirstOrDefault(s => s.SanID == model.SanID);
            PushNotification(khachHangId, null, "Đặt sân định kỳ", $"Đã tạo lịch {model.TanSuat} cho {san?.TenSan} từ {model.TuNgay:dd/MM} đến {model.DenNgay:dd/MM}.");
            WriteAuditLog(khachHangId, "Tạo lịch định kỳ", "DatSanDinhKy", $"DinhKyID={dk.DinhKyID}");
            return (true, $"Đã tạo lịch đặt sân định kỳ #{dk.DinhKyID}.");
        }
    }

    public (bool Success, string Message) UpdateRecurringStatus(int dinhKyId, int khachHangId, string newStatus)
    {
        lock (_lock)
        {
            var dk = DatSanDinhKys.FirstOrDefault(x => x.DinhKyID == dinhKyId && x.KhachHangID == khachHangId);
            if (dk == null) return (false, "Không tìm thấy lịch định kỳ.");
            dk.TrangThai = newStatus;
            return (true, $"Đã cập nhật trạng thái lịch định kỳ #{dinhKyId}.");
        }
    }

    public (bool Success, string Message) RescheduleBooking(int datSanId, int khachHangId, DateTime newDate, TimeSpan newStart, TimeSpan newEnd)
    {
        lock (_lock)
        {
            if (!IsBookingTimeRange(newStart, newEnd))
                return (false, "Chọn giờ bắt đầu và giờ kết thúc theo phút trong cùng một ngày.");
            var ds = DatSans.FirstOrDefault(d => d.DatSanID == datSanId && d.KhachHangID == khachHangId);
            if (ds == null) return (false, "Không tìm thấy đơn đặt sân.");
            if (ds.TrangThai is not (TrangThaiDatSan.ChoXacNhan or TrangThaiDatSan.DaXacNhan))
                return (false, "Chỉ được đổi lịch đơn đang Chờ xác nhận hoặc Đã xác nhận.");

            var firstCt = ChiTietDatSans.FirstOrDefault(c => c.DatSanID == datSanId);
            if (firstCt == null) return (false, "Đơn không có chi tiết sân.");

            var startDt = newDate.Date.Add(newStart);
            var endDt = newDate.Date.Add(newEnd);
            var avail = CheckSlotAvailabilityInternal(firstCt.SanID, startDt, endDt, datSanId);
            if (!avail.Available) return (false, avail.Reason);

            var san = SanBongs.First(s => s.SanID == firstCt.SanID);
            var segments = PriceBooking(san, startDt, endDt);

            if (segments.Count == 0)
                return (false, "Không có bảng giá cho khung giờ mới.");
            foreach (var oldSlot in ChiTietDatSans.Where(c => c.DatSanID == datSanId).ToList())
                DeleteRow(ChiTietDatSans, oldSlot);
            foreach (var seg in segments)
            {
                InsertRow(ChiTietDatSans, new ChiTietDatSan
                {
                    DatSanID = datSanId,
                    SanID = san.SanID,
                    BatDau = seg.Start,
                    KetThuc = seg.End,
                    DonGiaGio = seg.DonGiaGio,
                    TrangThai = ds.TrangThai
                });
            }

            WriteAuditLog(khachHangId, "Đổi lịch đặt sân", "DatSan", $"Đơn #{datSanId} -> {startDt:dd/MM HH:mm}-{endDt:HH:mm}");
            return (true, $"Đã đổi lịch đơn #{datSanId} sang {newDate:dd/MM/yyyy} ({newStart:hh\\:mm} - {newEnd:hh\\:mm}).");
        }
    }

    public (bool Success, string Message) CancelBooking(int datSanId, int actorUserId, bool isCustomerSelf)
    {
        lock (_lock)
        {
            var ds = DatSans.FirstOrDefault(d => d.DatSanID == datSanId && (!isCustomerSelf || d.KhachHangID == actorUserId));
            if (ds == null) return (false, "Không tìm thấy đơn đặt sân.");
            if (ds.TrangThai is TrangThaiDatSan.HoanThanh or TrangThaiDatSan.DaHuy)
                return (false, "Đơn không thể hủy ở trạng thái hiện tại.");

            ds.TrangThai = isCustomerSelf ? TrangThaiDatSan.DaHuy : TrangThaiDatSan.TuChoi;
            if (!isCustomerSelf) ds.NguoiXacNhanID = actorUserId;
            foreach (var ct in ChiTietDatSans.Where(c => c.DatSanID == datSanId))
                ct.TrangThai = ds.TrangThai;

            PushNotification(ds.KhachHangID, ds.DatSanID,
                isCustomerSelf ? "Đã hủy đơn đặt sân" : "Đơn đặt sân bị từ chối",
                $"Đơn #{ds.DatSanID} đã chuyển sang trạng thái {(isCustomerSelf ? "Đã hủy" : "Từ chối")}.");
            WriteAuditLog(actorUserId, isCustomerSelf ? "Hủy đơn" : "Từ chối đơn", "DatSan", $"DatSanID={datSanId}");
            return (true, $"Đã cập nhật đơn #{datSanId}.");
        }
    }

    public (bool Success, string Message) AddServiceToBooking(int datSanId, int dichVuId, int soLuong, int actorUserId, bool markProvidedAndExportStock)
    {
        lock (_lock)
        {
            if (soLuong <= 0) return (false, "Số lượng phải lớn hơn 0.");
            var ds = DatSans.FirstOrDefault(d => d.DatSanID == datSanId);
            var dv = DichVus.FirstOrDefault(x => x.DichVuID == dichVuId && x.TrangThai);
            if (ds == null || dv == null) return (false, "Không tìm thấy đơn hoặc dịch vụ.");
            if (ds.TrangThai is TrangThaiDatSan.DaHuy or TrangThaiDatSan.TuChoi)
                return (false, "Đơn đã hủy/từ chối không thể thêm dịch vụ.");

            if (dv.LoaiDichVu == LoaiDichVu.HangHoa && GetCurrentStock(dv.DichVuID) < soLuong)
                return (false, $"Tồn kho '{dv.TenDichVu}' chỉ còn {GetCurrentStock(dv.DichVuID)} {dv.DonViTinh}.");
            var item = new ChiTietDichVu
            {
                DatSanID = datSanId,
                DichVuID = dichVuId,
                SoLuong = soLuong,
                DonGia = dv.DonGia,
                TrangThai = markProvidedAndExportStock ? TrangThaiChiTietDichVu.DaCungCap : TrangThaiChiTietDichVu.DaDat
            };
            InsertRow(ChiTietDichVus, item);

            if (markProvidedAndExportStock && dv.LoaiDichVu == LoaiDichVu.HangHoa)
            {
                InsertRow(NhapXuatKhos, new NhapXuatKho
                {
                    DichVuID = dichVuId,
                    NguoiLapID = actorUserId,
                    ChiTietDichVuID = item.ChiTietDichVuID,
                    LoaiPhieu = LoaiPhieuKho.Xuat,
                    SoLuong = soLuong,
                    NgayLap = DateTime.Now,
                    GhiChu = $"Xuất theo đơn #{datSanId}"
                });
            }

            return (true, $"Đã thêm {soLuong} {dv.DonViTinh} {dv.TenDichVu} vào đơn #{datSanId}.");
        }
    }

    public (bool Success, string Message) ProvideServiceItem(int chiTietDichVuId, int staffId)
    {
        lock (_lock)
        {
            var item = ChiTietDichVus.FirstOrDefault(c => c.ChiTietDichVuID == chiTietDichVuId);
            if (item == null) return (false, "Không tìm thấy dịch vụ.");
            if (item.TrangThai != TrangThaiChiTietDichVu.DaDat) return (false, "Dịch vụ đã được xử lý trước đó.");

            var dv = DichVus.FirstOrDefault(x => x.DichVuID == item.DichVuID);
            if (dv != null && dv.LoaiDichVu == LoaiDichVu.HangHoa)
            {
                if (GetCurrentStock(dv.DichVuID) < item.SoLuong)
                    return (false, $"Kho '{dv.TenDichVu}' không đủ tồn kho (còn {GetCurrentStock(dv.DichVuID)}).");
                InsertRow(NhapXuatKhos, new NhapXuatKho
                {
                    DichVuID = dv.DichVuID,
                    NguoiLapID = staffId,
                    ChiTietDichVuID = item.ChiTietDichVuID,
                    LoaiPhieu = LoaiPhieuKho.Xuat,
                    SoLuong = item.SoLuong,
                    NgayLap = DateTime.Now,
                    GhiChu = $"Cung cấp cho đơn #{item.DatSanID}"
                });
            }

            item.TrangThai = TrangThaiChiTietDichVu.DaCungCap;
            return (true, $"Đã cung cấp dịch vụ cho đơn #{item.DatSanID}.");
        }
    }

    // --- PAYMENTS & INVOICES (Rule #4) ---
    public (bool Success, string Message) RequestPayment(int bookingId, int customerId, string type, decimal amount, string method)
    {
        var summary = GetBookingSummary(bookingId);
        if (summary is null || summary.DatSan.KhachHangID != customerId)
            return (false, "Không tìm thấy đơn của bạn.");
        if (summary.DatSan.TrangThai is TrangThaiDatSan.DaHuy or TrangThaiDatSan.TuChoi
            || summary.HoaDon?.TrangThai == TrangThaiHoaDon.DaHuy)
            return (false, "Đơn đã hủy hoặc bị từ chối.");
        var remaining = (summary.HoaDon?.TongTien ?? summary.TongCong) - summary.DaThuRong;
        if (amount <= 0 || amount > remaining || amount != decimal.Round(amount, 2)
            || !PhuongThucThanhToan.All.Contains(method) || type is not (LoaiGiaoDich.DatCoc or LoaiGiaoDich.ThanhToan))
            return (false, "Số tiền hoặc phương thức không hợp lệ.");
        if (summary.ThanhToans.Any(payment => payment.TrangThai == TrangThaiGiaoDich.ChoXuLy))
            return (false, "Đơn đã có một giao dịch chờ xác nhận.");

        InsertRow(ThanhToans, new ThanhToan
        {
            DatSanID = bookingId, LoaiGiaoDich = type, SoTien = amount, PhuongThuc = method,
            MaGiaoDich = $"PAY-{Guid.NewGuid():N}", TrangThai = TrangThaiGiaoDich.ChoXuLy
        });
        WriteAuditLog(customerId, "Gửi yêu cầu thanh toán", "ThanhToan", $"Đơn #{bookingId}");
        return (true, "Đã lưu yêu cầu thanh toán. Nhân viên sẽ xác nhận sau khi đối chiếu khoản thu.");
    }

    public (bool Success, string Message) ResolveCustomerPayment(int paymentId, int staffId, bool accepted)
    {
        var payment = ThanhToans.FirstOrDefault(row => row.ThanhToanID == paymentId && row.TrangThai == TrangThaiGiaoDich.ChoXuLy
            && row.LoaiGiaoDich is LoaiGiaoDich.DatCoc or LoaiGiaoDich.ThanhToan);
        if (payment is null) return (false, "Giao dịch không còn chờ xác nhận.");
        var summary = GetBookingSummary(payment.DatSanID);
        if (summary is null) return (false, "Không tìm thấy đơn đặt sân.");
        var total = summary.HoaDon?.TongTien ?? summary.TongCong;
        var netAfter = summary.DaThuRong + payment.SoTien;
        if (accepted && (summary.DatSan.TrangThai is TrangThaiDatSan.DaHuy or TrangThaiDatSan.TuChoi
            || summary.HoaDon?.TrangThai == TrangThaiHoaDon.DaHuy || netAfter > total))
            return (false, "Khoản thu không còn phù hợp với trạng thái hoặc số dư của đơn.");

        payment.NguoiXacNhanID = staffId;
        payment.TrangThai = accepted ? TrangThaiGiaoDich.ThanhCong : TrangThaiGiaoDich.ThatBai;
        if (accepted && summary.HoaDon is { } invoice)
            invoice.TrangThai = netAfter >= total ? TrangThaiHoaDon.DaThanhToan : TrangThaiHoaDon.ThanhToanMotPhan;

        var message = accepted ? "Đã xác nhận khoản thu." : "Đã từ chối yêu cầu thanh toán.";
        PushNotification(summary.DatSan.KhachHangID, payment.DatSanID, message, $"Giao dịch #{payment.ThanhToanID} · {payment.SoTien:N0} đ");
        WriteAuditLog(staffId, message, "ThanhToan", $"ThanhToanID={payment.ThanhToanID}");
        return (true, message);
    }

    // --- STAFF & MANAGER STATUS UPDATES ---
    public (bool Success, string Message) UpdateDatSanStatus(int datSanId, string newStatus, int staffId)
    {
        lock (_lock)
        {
            var ds = DatSans.FirstOrDefault(d => d.DatSanID == datSanId);
            if (ds == null) return (false, "Không tìm thấy đơn đặt sân.");

            ds.TrangThai = newStatus;
            if (newStatus == TrangThaiDatSan.DaXacNhan) ds.NguoiXacNhanID = staffId;

            foreach (var ct in ChiTietDatSans.Where(c => c.DatSanID == datSanId))
                ct.TrangThai = newStatus;

            if (newStatus == TrangThaiDatSan.DaXacNhan)
                PushNotification(ds.KhachHangID, ds.DatSanID, "Xác nhận đặt sân", $"Đơn đặt sân #{ds.DatSanID} đã được xác nhận.");

            WriteAuditLog(staffId, "Cập nhật trạng thái đơn", "DatSan", $"Đơn #{datSanId} -> {newStatus}");
            return (true, $"Đã chuyển đơn #{datSanId} sang trạng thái: {SqlLabelExtensions.DatSanStatusLabel(newStatus)}.");
        }
    }

    public (bool Success, string Message) UpdateSanStatus(int sanId, string newStatus, int actorId)
    {
        lock (_lock)
        {
            var san = SanBongs.FirstOrDefault(s => s.SanID == sanId);
            if (san == null) return (false, "Không tìm thấy sân.");
            san.TrangThai = newStatus;
            WriteAuditLog(actorId, "Cập nhật trạng thái sân", "SanBong", $"{san.TenSan} -> {newStatus}");
            return (true, $"Đã chuyển {san.TenSan} sang trạng thái: {SqlLabelExtensions.SanStatusLabel(newStatus)}.");
        }
    }

    // --- REVIEWS (Rule #5: Only completed ChiTietDatSan) ---
    public (bool Success, string Message) AddReview(int chiTietDatSanId, int khachHangId, byte soSao, string? binhLuan)
    {
        lock (_lock)
        {
            var ct = ChiTietDatSans.FirstOrDefault(c => c.ChiTietDatSanID == chiTietDatSanId);
            if (ct == null) return (false, "Không tìm thấy lượt sử dụng sân.");
            var ds = DatSans.FirstOrDefault(d => d.DatSanID == ct.DatSanID && d.KhachHangID == khachHangId);
            if (ds == null) return (false, "Bạn không có quyền đánh giá lượt này.");
            if (ct.TrangThai != TrangThaiDatSan.HoanThanh) return (false, "Chỉ được đánh giá sau khi hoàn thành trận đấu.");
            if (DanhGias.Any(r => r.ChiTietDatSanID == chiTietDatSanId)) return (false, "Lượt này đã được đánh giá.");
            InsertRow(DanhGias, new DanhGia
            {
                ChiTietDatSanID = chiTietDatSanId,
                SoSao = (byte)Math.Clamp((int)soSao, 1, 5),
                BinhLuan = binhLuan,
                NgayDanhGia = DateTime.Now,
                TrangThai = true
            });
            return (true, "Cảm ơn bạn đã gửi đánh giá!");
        }
    }

    public void ReplyReview(int danhGiaId, string phanHoi, int actorId)
    {
        lock (_lock)
        {
            var dg = DanhGias.FirstOrDefault(r => r.DanhGiaID == danhGiaId);
            if (dg != null)
            {
                dg.PhanHoi = phanHoi;
                WriteAuditLog(actorId, "Phản hồi đánh giá", "DanhGia", $"DanhGiaID={danhGiaId}");
            }
        }
    }

    // --- AUTH & ACCOUNT MANAGEMENT ---
    public (bool Success, string Message, NguoiDung? User) Authenticate(string email, string password)
    {
        lock (_lock)
        {
            var user = NguoiDungs.FirstOrDefault(u => u.Email.Equals(email.Trim(), StringComparison.OrdinalIgnoreCase));
            if (user == null || !VerifyPassword(password, user.MatKhauHash))
                return (false, "Email hoặc mật khẩu không chính xác.", null);
            if (!user.TrangThai)
                return (false, "Tài khoản đang bị khóa. Vui lòng liên hệ Quản trị viên.", null);
            return (true, "Đăng nhập thành công.", user);
        }
    }

    public (bool Success, string Message, NguoiDung? User) RegisterCustomer(RegisterViewModel model)
    {
        lock (_lock)
        {
            var email = model.Email.Trim();
            if (NguoiDungs.Any(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase)))
                return (false, "Email này đã được đăng ký.", null);
            var user = new NguoiDung
            {
                VaiTroID = ResolveVaiTroId(UserRole.Customer),
                HoTen = model.HoTen.Trim(),
                Email = email,
                SoDienThoai = model.SoDienThoai?.Trim(),
                MatKhauHash = HashPassword(model.Password),
                TrangThai = true,
                NgayTao = DateTime.Now
            };
            InsertRow(NguoiDungs, user);
            WriteAuditLog(user.NguoiDungID, "Đăng ký tài khoản", "NguoiDung", user.Email);
            return (true, $"Đăng ký thành công! Chào mừng {user.HoTen}.", user);
        }
    }

    public (bool Success, string Message) SaveNguoiDung(NguoiDung model, string? plainPassword, int actorId)
    {
        lock (_lock)
        {
            if (model.NguoiDungID == 0)
            {
                if (NguoiDungs.Any(u => u.Email.Equals(model.Email.Trim(), StringComparison.OrdinalIgnoreCase)))
                    return (false, "Email đã tồn tại trong hệ thống.");
                model.Email = model.Email.Trim();
                if (string.IsNullOrWhiteSpace(plainPassword)) return (false, "Vui lòng đặt mật khẩu cho tài khoản mới.");
                model.MatKhauHash = HashPassword(plainPassword);
                model.NgayTao = DateTime.Now;
                InsertRow(NguoiDungs, model);
                WriteAuditLog(actorId, "Tạo tài khoản", "NguoiDung", model.Email);
                return (true, $"Đã tạo tài khoản {model.Email}.");
            }

            var existing = NguoiDungs.FirstOrDefault(u => u.NguoiDungID == model.NguoiDungID);
            if (existing == null) return (false, "Không tìm thấy người dùng.");
            existing.HoTen = model.HoTen.Trim();
            existing.SoDienThoai = model.SoDienThoai?.Trim();
            if (model.VaiTroID > 0) existing.VaiTroID = model.VaiTroID;
            if (!string.IsNullOrWhiteSpace(plainPassword))
                existing.MatKhauHash = HashPassword(plainPassword);
            WriteAuditLog(actorId, "Cập nhật tài khoản", "NguoiDung", existing.Email);
            return (true, $"Đã cập nhật thông tin {existing.HoTen}.");
        }
    }

    public (bool Success, string Message) ToggleNguoiDungLock(int userId, int actorId)
    {
        lock (_lock)
        {
            var user = NguoiDungs.FirstOrDefault(u => u.NguoiDungID == userId);
            if (user == null) return (false, "Không tìm thấy tài khoản.");
            if (user.TrangThai && ResolveRole(user.VaiTroID) == UserRole.Admin
                && !NguoiDungs.Any(other => other.NguoiDungID != userId && other.TrangThai && ResolveRole(other.VaiTroID) == UserRole.Admin))
                return (false, "Cần giữ ít nhất một quản trị viên đang hoạt động.");
            user.TrangThai = !user.TrangThai;
            WriteAuditLog(actorId, user.TrangThai ? "Mở khóa tài khoản" : "Khóa tài khoản", "NguoiDung", user.Email);
            return (true, user.TrangThai ? $"Đã mở khóa {user.Email}." : $"Đã khóa {user.Email}.");
        }
    }

    // --- MANAGER CRUD (San, LoaiSan, KhungGio, BangGia, DichVu, NhapXuatKho, KhuyenMai, BaoTri, CaLam, PhanCa, ThuChi) ---
    public void SaveSanBong(SanBong model, int actorId)
    {
        lock (_lock)
        {
            if (model.SanID == 0)
            {
                InsertRow(SanBongs, model);
                WriteAuditLog(actorId, "Thêm sân bóng", "SanBong", model.TenSan);
            }
            else
            {
                var ex = SanBongs.FirstOrDefault(s => s.SanID == model.SanID);
                if (ex != null)
                {
                    ex.LoaiSanID = model.LoaiSanID;
                    ex.TenSan = model.TenSan;
                    ex.DiaChi = model.DiaChi;
                    ex.MoTa = model.MoTa;
                    ex.HinhAnh = model.HinhAnh;
                    ex.TrangThai = model.TrangThai;
                    WriteAuditLog(actorId, "Cập nhật sân", "SanBong", model.TenSan);
                }
            }
        }
    }

    public (bool Success, string Message) DeleteSanBong(int sanId, int actorId)
    {
        lock (_lock)
        {
            var san = SanBongs.FirstOrDefault(s => s.SanID == sanId);
            if (san == null) return (false, "Không tìm thấy sân bóng.");

            bool hasBooking = ChiTietDatSans.Any(c => c.SanID == sanId);
            bool hasRecurring = DatSanDinhKys.Any(d => d.SanID == sanId);
            bool hasMaintenance = BaoTris.Any(b => b.SanID == sanId);
            if (hasBooking || hasRecurring || hasMaintenance)
            {
                return (false, $"Không thể xóa {san.TenSan} vì đã có dữ liệu đặt sân / bảo trì liên quan (ràng buộc khóa ngoại). Hãy chuyển sang trạng thái 'Ngưng hoạt động'.");
            }

            RemovePitchFromSettings(sanId, actorId);
            DeleteRow(SanBongs, san);
            WriteAuditLog(actorId, "Xóa sân bóng", "SanBong", $"SanID={sanId} ({san.TenSan})");
            return (true, $"Đã xóa sân {san.TenSan}.");
        }
    }

    public void SaveDichVu(DichVu model)
    {
        lock (_lock)
        {
            if (model.DichVuID == 0)
            {
                InsertRow(DichVus, model);
            }
            else
            {
                var ex = DichVus.FirstOrDefault(d => d.DichVuID == model.DichVuID);
                if (ex != null) { ex.TenDichVu = model.TenDichVu; ex.LoaiDichVu = model.LoaiDichVu; ex.DonViTinh = model.DonViTinh; ex.DonGia = model.DonGia; ex.TrangThai = model.TrangThai; }
            }
        }
    }

    public (bool Success, string Message) CreateInventoryEntry(int dichVuId, int nguoiLapId, string loaiPhieu, int soLuong, decimal? donGiaNhap, string? ghiChu)
    {
        lock (_lock)
        {
            if (soLuong <= 0) return (false, "Số lượng phải lớn hơn 0.");
            if (loaiPhieu == LoaiPhieuKho.Xuat && GetCurrentStock(dichVuId) < soLuong)
                return (false, $"Không đủ tồn kho để xuất (hiện còn {GetCurrentStock(dichVuId)}).");
            InsertRow(NhapXuatKhos, new NhapXuatKho
            {
                DichVuID = dichVuId,
                NguoiLapID = nguoiLapId,
                LoaiPhieu = loaiPhieu,
                SoLuong = soLuong,
                DonGiaNhap = loaiPhieu == LoaiPhieuKho.Nhap ? donGiaNhap : null,
                NgayLap = DateTime.Now,
                GhiChu = ghiChu
            });
            WriteAuditLog(nguoiLapId, $"Phiếu {loaiPhieu} kho", "NhapXuatKho", $"DichVuID={dichVuId}, SL={soLuong}");
            return (true, $"Đã lập phiếu {loaiPhieu} kho ({soLuong}).");
        }
    }

    public (bool Success, string Message) DeleteService(int id, int actorId)
    {
        var service = DichVus.Find(d => d.DichVuID == id);
        if (service is null)
            return (false, "Không tìm thấy dịch vụ.");
        if (ChiTietDichVus.Any(d => d.DichVuID == id) || NhapXuatKhos.Any(entry => entry.DichVuID == id))
        {
            service.TrangThai = false;
            WriteAuditLog(actorId, "Ngừng dịch vụ", "DichVu", $"DichVuID={id}");
            return (true, $"Đã ngừng dịch vụ {service.TenDichVu} và giữ lịch sử đơn, kho liên quan.");
        }

        DeleteRow(DichVus, service);
        WriteAuditLog(actorId, "Xóa dịch vụ", "DichVu", $"DichVuID={id}");
        return (true, $"Đã xóa dịch vụ {service.TenDichVu}.");
    }

    public (bool Success, string Message) CreateBaoTri(BaoTri model, int actorId)
    {
        if (!SanBongs.Any(s => s.SanID == model.SanID))
            return (false, "Không tìm thấy sân bóng.");
        if (model.BatDau == default || model.KetThuc <= model.BatDau
            || string.IsNullOrWhiteSpace(model.LyDo)
            || model.TrangThai is not (TrangThaiBaoTri.DuKien or TrangThaiBaoTri.DangBaoTri))
            return (false, "Kiểm tra thời gian, lý do và trạng thái bảo trì.");

        model.NguoiLapID = actorId;
        InsertRow(BaoTris, model);
        if (model.TrangThai == TrangThaiBaoTri.DangBaoTri)
            RefreshPitchMaintenanceStatus(model.SanID);
        WriteAuditLog(actorId, "Tạo lịch bảo trì", "BaoTri", $"SanID={model.SanID}: {model.LyDo}");
        return (true, "Đã lập lịch bảo trì sân.");
    }

    public (bool Success, string Message) UpdateBaoTriStatus(int baoTriId, string status, int actorId)
    {
        var maintenance = BaoTris.Find(b => b.BaoTriID == baoTriId);
        if (maintenance is null || !TrangThaiBaoTri.All.Contains(status))
            return (false, "Lịch hoặc trạng thái bảo trì không hợp lệ.");

        var wasActive = maintenance.TrangThai == TrangThaiBaoTri.DangBaoTri;
        maintenance.TrangThai = status;
        if (wasActive || status == TrangThaiBaoTri.DangBaoTri)
            RefreshPitchMaintenanceStatus(maintenance.SanID);
        WriteAuditLog(actorId, "Cập nhật bảo trì", "BaoTri", $"BaoTriID={baoTriId} -> {status}");
        return (true, $"Đã cập nhật bảo trì sang {SqlLabelExtensions.BaoTriStatusLabel(status)}.");
    }

    private void RefreshPitchMaintenanceStatus(int pitchId)
    {
        var pitch = SanBongs.First(s => s.SanID == pitchId);
        if (pitch.TrangThai == TrangThaiSan.NgungHoatDong)
            return;
        pitch.TrangThai = BaoTris.Any(b => b.SanID == pitchId && b.TrangThai == TrangThaiBaoTri.DangBaoTri)
            ? TrangThaiSan.BaoTri : TrangThaiSan.HoatDong;
    }

    public (bool Success, string Message) AssignPhanCa(int nhanVienId, int caLamId, DateTime ngayLam)
    {
        var error = ValidateShiftAssignment(nhanVienId, caLamId, ngayLam);
        if (error is not null) return (false, error);

        var canceled = FindCanceledAssignment(nhanVienId, caLamId, ngayLam);
        if (canceled is not null)
            canceled.TrangThai = TrangThaiPhanCa.DaPhanCa;
        else
            InsertRow(PhanCas, new PhanCa
            {
                NhanVienID = nhanVienId,
                CaLamID = caLamId,
                NgayLam = ngayLam.Date,
                TrangThai = TrangThaiPhanCa.DaPhanCa
            });

        return (true, "Đã lưu phân ca làm việc.");
    }

    public (bool Success, string Message) ReplaceShiftStaff(int phanCaId, int replacementId)
    {
        var assignment = PhanCas.Find(p => p.PhanCaID == phanCaId && p.TrangThai != TrangThaiPhanCa.DaHuy);
        if (assignment is null)
            return (false, "Không tìm thấy nhân viên trong ca đã phân.");
        if (assignment.NhanVienID == replacementId)
            return (false, "Hãy chọn nhân viên thay thế khác.");

        var error = ValidateShiftAssignment(replacementId, assignment.CaLamID, assignment.NgayLam);
        if (error is not null) return (false, error);

        var canceled = FindCanceledAssignment(replacementId, assignment.CaLamID, assignment.NgayLam);
        if (canceled is not null)
            DeleteRow(PhanCas, canceled);
        assignment.NhanVienID = replacementId;
        assignment.TrangThai = TrangThaiPhanCa.DaPhanCa;
        return (true, "Đã thay nhân viên và lưu lịch phân ca.");
    }

    public (bool Success, string Message) RemoveShiftStaff(int phanCaId)
    {
        var assignment = PhanCas.Find(p => p.PhanCaID == phanCaId);
        if (assignment is null)
            return (false, "Không tìm thấy nhân viên trong ca đã phân.");

        DeleteRow(PhanCas, assignment);
        return (true, "Đã xóa nhân viên khỏi ca làm.");
    }

    private PhanCa? FindCanceledAssignment(int staffId, int shiftId, DateTime date) =>
        PhanCas.Find(p => p.NhanVienID == staffId && p.CaLamID == shiftId && p.NgayLam.Date == date.Date
            && p.TrangThai == TrangThaiPhanCa.DaHuy);

    private string? ValidateShiftAssignment(int staffId, int shiftId, DateTime date)
    {
        var roleId = ResolveVaiTroId(UserRole.Staff);
        if (!NguoiDungs.Any(u => u.NguoiDungID == staffId && u.VaiTroID == roleId && u.TrangThai))
            return "Không tìm thấy nhân viên đang hoạt động.";

        var shift = CaLams.Find(c => c.CaLamID == shiftId);
        if (shift is null || date == default || date.Date == DateTime.MaxValue.Date)
            return "Chọn ca và ngày làm hợp lệ.";

        var (start, end) = ShiftInterval(shift, date);
        foreach (var assigned in PhanCas.Where(p => p.NhanVienID == staffId && p.TrangThai != TrangThaiPhanCa.DaHuy
                     && Math.Abs((p.NgayLam.Date - date.Date).Days) <= 1))
        {
            var (otherStart, otherEnd) = ShiftInterval(CaLams.First(c => c.CaLamID == assigned.CaLamID), assigned.NgayLam);
            if (start < otherEnd && otherStart < end)
                return "Nhân viên đã có ca làm trùng giờ.";
        }
        return null;
    }

    private static (DateTime Start, DateTime End) ShiftInterval(CaLam shift, DateTime date)
    {
        var start = date.Date.Add(shift.GioBatDau);
        var end = date.Date.Add(shift.GioKetThuc);
        return (start, end > start ? end : end.AddDays(1));
    }
    public void AddThuChi(int nguoiLapId, string loaiPhieu, string noiDung, decimal soTien, DateTime ngayLap)
    {
        lock (_lock)
        {
            InsertRow(ThuChis, new ThuChi
            {
                NguoiLapID = nguoiLapId,
                LoaiPhieu = loaiPhieu,
                NoiDung = noiDung,
                SoTien = soTien,
                NgayLap = ngayLap
            });
            WriteAuditLog(nguoiLapId, $"Lập phiếu {loaiPhieu}", "ThuChi", $"{noiDung}: {soTien:N0} đ");
        }
    }

    public ManagerRevenueViewModel BuildRevenueReport(DateTime fromDate, DateTime toDate)
    {
        lock (_lock)
        {
            var invoices = HoaDons.Where(h => h.TrangThai != TrangThaiHoaDon.DaHuy && h.NgayLap.Date >= fromDate.Date && h.NgayLap.Date <= toDate.Date).ToList();
            var payments = ThanhToans.Where(t => t.TrangThai == TrangThaiGiaoDich.ThanhCong && t.ThoiGian.Date >= fromDate.Date && t.ThoiGian.Date <= toDate.Date).ToList();
            var thuChis = ThuChis.Where(tc => tc.NgayLap.Date >= fromDate.Date && tc.NgayLap.Date <= toDate.Date).ToList();
            var bookings = DatSans.Where(d => d.NgayDat.Date >= fromDate.Date && d.NgayDat.Date <= toDate.Date).ToList();

            var dailyChart = new List<RevenueByDayItem>();
            for (var d = fromDate.Date; d <= toDate.Date; d = d.AddDays(1))
            {
                var dInv = invoices.Where(h => h.NgayLap.Date == d).ToList();
                var dTc = thuChis.Where(t => t.NgayLap.Date == d).ToList();
                dailyChart.Add(new RevenueByDayItem
                {
                    Label = d.ToString("dd/MM"),
                    DoanhThuSan = dInv.Sum(x => Math.Max(0, x.TienSan - x.TienGiam)),
                    DoanhThuDichVu = dInv.Sum(x => x.TienDichVu),
                    ThuKhac = dTc.Where(x => x.LoaiPhieu == LoaiPhieuThuChi.Thu).Sum(x => x.SoTien),
                    ChiKhac = dTc.Where(x => x.LoaiPhieu == LoaiPhieuThuChi.Chi).Sum(x => x.SoTien)
                });
            }

            var pitchBreakdown = SanBongs.Select(s =>
            {
                var loai = LoaiSans.FirstOrDefault(l => l.LoaiSanID == s.LoaiSanID);
                var cts = ChiTietDatSans.Where(c => c.SanID == s.SanID
                    && c.TrangThai != TrangThaiDatSan.DaHuy && c.TrangThai != TrangThaiDatSan.TuChoi
                    && c.BatDau.Date >= fromDate.Date && c.BatDau.Date <= toDate.Date).ToList();
                return new RevenueByPitchItem
                {
                    TenSan = s.TenSan,
                    TenLoai = loai?.TenLoai ?? "",
                    SoLuot = cts.Count,
                    DoanhThu = cts.Sum(c => c.ThanhTien)
                };
            }).OrderByDescending(x => x.DoanhThu).ToList();

            return new ManagerRevenueViewModel
            {
                FromDate = fromDate.Date,
                ToDate = toDate.Date,
                TongDoanhThuHoaDon = invoices.Sum(h => h.TongTien),
                TienSan = invoices.Sum(h => h.TienSan),
                TienDichVu = invoices.Sum(h => h.TienDichVu),
                TienGiam = invoices.Sum(h => h.TienGiam),
                DaThuRongThanhToan = payments.Sum(t => t.LoaiGiaoDich == LoaiGiaoDich.HoanTien ? -t.SoTien : t.SoTien),
                TongThuKhac = thuChis.Where(t => t.LoaiPhieu == LoaiPhieuThuChi.Thu).Sum(t => t.SoTien),
                TongChiKhac = thuChis.Where(t => t.LoaiPhieu == LoaiPhieuThuChi.Chi).Sum(t => t.SoTien),
                TongDon = bookings.Count,
                DonHoanThanh = bookings.Count(b => b.TrangThai == TrangThaiDatSan.HoanThanh),
                DonHuy = bookings.Count(b => b.TrangThai is TrangThaiDatSan.DaHuy or TrangThaiDatSan.TuChoi),
                DailyChart = dailyChart,
                PitchBreakdown = pitchBreakdown
            };
        }
    }

    // --- ADMIN OPERATIONS ---
    public void SaveVaiTro(int vaiTroId, string moTa, int actorId)
    {
        lock (_lock)
        {
            var vt = VaiTros.FirstOrDefault(v => v.VaiTroID == vaiTroId);
            if (vt != null)
            {
                vt.MoTa = moTa;
                WriteAuditLog(actorId, "Cập nhật vai trò", "VaiTro", vt.TenVaiTro);
            }
        }
    }

    public void SaveVaiTroPermissions(int vaiTroId, List<int> quyenIds, int actorId)
    {
        lock (_lock)
        {
            var desired = quyenIds.ToHashSet();
            var existing = VaiTroQuyens.Where(vq => vq.VaiTroID == vaiTroId).ToList();
            foreach (var permission in existing.Where(vq => !desired.Contains(vq.QuyenID)))
                DeleteRow(VaiTroQuyens, permission);
            foreach (var qId in desired.Except(existing.Select(vq => vq.QuyenID)))
                InsertRow(VaiTroQuyens, new VaiTroQuyen { VaiTroID = vaiTroId, QuyenID = qId });
            WriteAuditLog(actorId, "Cập nhật phân quyền", "VaiTro_Quyen", $"VaiTroID={vaiTroId}, SoQuyen={quyenIds.Count}");
        }
    }

    public void SaveCauHinh(string maCauHinh, string giaTri, int actorId)
    {
        lock (_lock)
        {
            SaveSetting(maCauHinh.Trim().ToUpperInvariant(), giaTri, actorId);
            WriteAuditLog(actorId, "Cập nhật cấu hình", "CauHinh", $"{maCauHinh}={giaTri}");
        }
    }

    private string SerializeSnapshotInternal()
    {
        var resolver = new System.Text.Json.Serialization.Metadata.DefaultJsonTypeInfoResolver();
        resolver.Modifiers.Add(type =>
        {
            if (type.Type != typeof(NguoiDung)) return;
            var password = type.Properties.FirstOrDefault(property => property.Name == nameof(NguoiDung.MatKhauHash));
            if (password is not null) type.Properties.Remove(password);
        });
        return JsonSerializer.Serialize(_data, new JsonSerializerOptions { WriteIndented = true, TypeInfoResolver = resolver });
    }

    public BackupRecord CreateBackup(string createdBy, string note, int actorId)
    {
        lock (_lock)
        {
            var json = SerializeSnapshotInternal();
            int nextId = Interlocked.Increment(ref _nextBackupId);
            var rec = new BackupRecord
            {
                Id = nextId,
                FileName = $"QuanLySanBong_{DateTime.Now:yyyyMMdd_HHmmss}.json",
                CreatedAt = DateTime.Now,
                CreatedBy = createdBy,
                Note = string.IsNullOrWhiteSpace(note) ? "Sao lưu thủ công" : note,
                SizeLabel = $"{Math.Max(1.0, json.Length / 1024.0):F1} KB",
                JsonSnapshot = json
            };
            _pendingBackup = rec;
            WriteAuditLog(actorId, "Sao lưu dữ liệu", "HeThong", rec.FileName);
            return rec;
        }
    }

}
