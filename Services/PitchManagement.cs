using System.Globalization;
using System.Text.Json;
using SanBongMVC.Models;

namespace SanBongMVC.Services;

public partial class QuanLySanBongService
{
    private const string PitchRatesPrefix = "OPS_SAN_GIA_";
    private const string PromotionPitchesPrefix = "OPS_KM_SAN_";
    private static string PitchRatesKey(int pitchId) => PitchRatesPrefix + pitchId.ToString(CultureInfo.InvariantCulture);
    private static string PromotionPitchesKey(int promotionId) => PromotionPitchesPrefix + promotionId.ToString(CultureInfo.InvariantCulture);

    public static bool IsOperationalSetting(string key) =>
        key.Trim().StartsWith(PitchRatesPrefix, StringComparison.OrdinalIgnoreCase)
        || key.Trim().StartsWith(PromotionPitchesPrefix, StringComparison.OrdinalIgnoreCase);
    private CauHinh? FindSetting(string key) =>
        CauHinhs.FirstOrDefault(c => c.MaCauHinh.Equals(key, StringComparison.OrdinalIgnoreCase));

    private void SaveSetting(string key, string value, int actorId)
    {
        var setting = FindSetting(key);
        if (setting is null)
        {
            InsertRow(CauHinhs, new CauHinh
            {
                MaCauHinh = key, GiaTri = value, NguoiCapNhatID = actorId, NgayCapNhat = DateTime.Now
            });
            return;
        }

        setting.GiaTri = value;
        setting.NguoiCapNhatID = actorId;
        setting.NgayCapNhat = DateTime.Now;
    }

    private void DeleteSetting(string key)
    {
        var setting = FindSetting(key);
        if (setting is not null)
            DeleteRow(CauHinhs, setting);
    }

    public List<PitchRateRule> GetPitchRates(int pitchId)
    {
        var setting = FindSetting(PitchRatesKey(pitchId));
        return setting is null ? new() : JsonSerializer.Deserialize<List<PitchRateRule>>(setting.GiaTri) ?? new();
    }

    public (bool Success, string Message) SavePitchRate(int pitchId, PitchRateRule rule, int actorId)
    {
        if (!SanBongs.Any(p => p.SanID == pitchId))
            return (false, "Không tìm thấy sân bóng.");
        if (rule.Start is not TimeOnly start || rule.End is not TimeOnly end || start >= end
            || start.Ticks % TimeSpan.TicksPerMinute != 0 || end.Ticks % TimeSpan.TicksPerMinute != 0)
            return (false, "Chọn giờ bắt đầu và giờ kết thúc theo phút trong cùng một ngày.");
        if (rule.EffectiveFrom is not DateOnly from || rule.EffectiveThrough < from || rule.Weekday is < 2 or > 8)
            return (false, "Kiểm tra thứ trong tuần và ngày hiệu lực.");
        if (rule.HourlyPrice is not decimal price || price < 0 || price > 999_999_999_999m || decimal.Round(price, 2) != price)
            return (false, "Đơn giá phải từ 0 đến 999.999.999.999 đồng và có tối đa hai chữ số thập phân.");

        var rules = GetPitchRates(pitchId);
        if (rule.Id != Guid.Empty && rules.All(r => r.Id != rule.Id))
            return (false, "Không tìm thấy khung giờ cần sửa.");
        if (rules.Any(existing => existing.Id != rule.Id && PricingRulesOverlap(existing, rule)))
            return (false, "Khoảng giờ này trùng với giá riêng đã có cho sân trong thời gian hiệu lực.");

        rules.RemoveAll(r => r.Id == rule.Id);
        rules.Add(rule.Id == Guid.Empty ? rule with { Id = Guid.NewGuid() } : rule);
        SaveSetting(PitchRatesKey(pitchId), JsonSerializer.Serialize(rules), actorId);
        WriteAuditLog(actorId, "Lưu giá riêng theo sân", "CauHinh", $"SanID={pitchId}, {rule.TimeRange}");
        return (true, "Đã lưu khung giờ và giá riêng cho sân.");
    }

    public (bool Success, string Message) DeletePitchRate(int pitchId, Guid ruleId, int actorId)
    {
        var rules = GetPitchRates(pitchId);
        if (rules.RemoveAll(r => r.Id == ruleId) == 0)
            return (false, "Không tìm thấy khung giờ cần xóa.");

        if (rules.Count == 0)
            DeleteSetting(PitchRatesKey(pitchId));
        else
            SaveSetting(PitchRatesKey(pitchId), JsonSerializer.Serialize(rules), actorId);
        WriteAuditLog(actorId, "Xóa giá riêng theo sân", "CauHinh", $"SanID={pitchId}, Khung={ruleId}");
        return (true, "Đã xóa giá riêng của khung giờ.");
    }

    private static bool PricingRulesOverlap(PitchRateRule first, PitchRateRule second)
    {
        if (first.Start >= second.End || second.Start >= first.End
            || (first.Weekday.HasValue && second.Weekday.HasValue && first.Weekday != second.Weekday))
            return false;

        var from = first.EffectiveFrom > second.EffectiveFrom ? first.EffectiveFrom!.Value : second.EffectiveFrom!.Value;
        var firstEnd = first.EffectiveThrough ?? DateOnly.MaxValue;
        var secondEnd = second.EffectiveThrough ?? DateOnly.MaxValue;
        var through = firstEnd < secondEnd ? firstEnd : secondEnd;
        if (from > through)
            return false;

        var weekday = first.Weekday ?? second.Weekday;
        return !weekday.HasValue || (weekday.Value - from.DayOfWeek.ToSqlThuTrongTuan() + 7) % 7 <= through.DayNumber - from.DayNumber;
    }

    private static bool RateAppliesOn(PitchRateRule rule, DateOnly date) =>
        rule.EffectiveFrom <= date && (rule.EffectiveThrough is null || rule.EffectiveThrough >= date)
        && (rule.Weekday is null || rule.Weekday == date.DayOfWeek.ToSqlThuTrongTuan());

    private static bool IsBookingTimeRange(TimeSpan start, TimeSpan end) =>
        start >= TimeSpan.Zero && end < TimeSpan.FromDays(1) && start < end
        && start.Ticks % TimeSpan.TicksPerMinute == 0 && end.Ticks % TimeSpan.TicksPerMinute == 0;

    private List<(DateTime Start, DateTime End, decimal DonGiaGio)> PriceBooking(SanBong pitch, DateTime start, DateTime end)
    {
        var segments = new List<(DateTime Start, DateTime End, decimal DonGiaGio)>();
        var day = DateOnly.FromDateTime(start);
        var weekday = day.DayOfWeek.ToSqlThuTrongTuan();
        var rules = GetPitchRates(pitch.SanID).Where(r => RateAppliesOn(r, day)).ToList();
        var defaults = BangGias.Where(p => p.LoaiSanID == pitch.LoaiSanID && p.ThuTrongTuan == weekday
                && p.TuNgay.Date <= start.Date && (p.DenNgay is null || p.DenNgay.Value.Date >= start.Date))
            .GroupBy(p => p.KhungGioID)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(p => p.TuNgay).ThenByDescending(p => p.BangGiaID).First().DonGiaGio);
        var defaultSlots = KhungGios.Where(k => defaults.ContainsKey(k.KhungGioID)).OrderBy(k => k.GioBatDau).ToList();

        var boundaries = rules.SelectMany(r => new[] { r.Start!.Value.ToTimeSpan(), r.End!.Value.ToTimeSpan() })
            .Concat(defaultSlots.SelectMany(slot => new[] { slot.GioBatDau, slot.GioKetThuc }))
            .Where(time => time > start.TimeOfDay && time < end.TimeOfDay)
            .Distinct().Order().Select(time => start.Date.Add(time)).Append(end);

        var cursor = start;
        foreach (var boundary in boundaries)
        {
            var time = TimeOnly.FromDateTime(cursor);
            var rate = rules.FirstOrDefault(r => time >= r.Start && time < r.End)?.HourlyPrice;
            if (!rate.HasValue)
            {
                var slot = defaultSlots.FirstOrDefault(k => cursor.TimeOfDay >= k.GioBatDau && cursor.TimeOfDay < k.GioKetThuc);
                if (slot is null)
                    return new();
                rate = defaults[slot.KhungGioID];
            }

            if (segments.Count > 0 && segments[^1].DonGiaGio == rate.Value)
                segments[^1] = (segments[^1].Start, boundary, rate.Value);
            else
                segments.Add((cursor, boundary, rate.Value));
            cursor = boundary;
        }
        return segments;
    }

    public int[]? GetPromotionPitches(int promotionId)
    {
        var setting = FindSetting(PromotionPitchesKey(promotionId));
        return setting is null ? null : JsonSerializer.Deserialize<int[]>(setting.GiaTri);
    }

    public List<KhuyenMai> GetActivePromotions(DateTime now) =>
        KhuyenMais.Where(promo => promo.TrangThai && promo.TuNgay <= now && now < promo.DenNgay).ToList();

    public (bool Success, string Message) SaveKhuyenMai(KhuyenMai model, bool allPitches, int[]? selectedPitchIds, int actorId)
    {
        model.MaKhuyenMai = model.MaKhuyenMai.Trim().ToUpperInvariant();
        model.TenKhuyenMai = model.TenKhuyenMai.Trim();
        if (model.MaKhuyenMai.Length is 0 or > 50 || model.TenKhuyenMai.Length is 0 or > 150)
            return (false, "Nhập mã và tên khuyến mãi hợp lệ.");
        if (model.LoaiGiam is not (LoaiGiamGia.PhanTram or LoaiGiamGia.SoTien)
            || model.GiaTriGiam <= 0 || model.GiaTriGiam > 999_999_999_999m
            || decimal.Round(model.GiaTriGiam, 2) != model.GiaTriGiam
            || (model.LoaiGiam == LoaiGiamGia.PhanTram && model.GiaTriGiam > 100))
            return (false, "Giá trị giảm phải hợp lệ. Phần trăm giảm tối đa là 100%.");
        if (model.TuNgay == default || model.DenNgay <= model.TuNgay
            || model.TuNgay.Ticks % TimeSpan.TicksPerSecond != 0 || model.DenNgay.Ticks % TimeSpan.TicksPerSecond != 0)
            return (false, "Chọn thời điểm kết thúc sau thời điểm bắt đầu.");
        if (KhuyenMais.Any(k => k.KhuyenMaiID != model.KhuyenMaiID
            && k.MaKhuyenMai.Equals(model.MaKhuyenMai, StringComparison.OrdinalIgnoreCase)))
            return (false, "Mã khuyến mãi đã tồn tại.");

        var ids = selectedPitchIds?.Distinct().Order().ToArray() ?? Array.Empty<int>();
        if (!allPitches && (ids.Length == 0 || ids.Any(id => !SanBongs.Any(p => p.SanID == id))))
            return (false, "Chọn ít nhất một sân bóng có trong danh sách.");

        if (model.KhuyenMaiID == 0)
        {
            InsertRow(KhuyenMais, model);
        }
        else
        {
            var existing = KhuyenMais.FirstOrDefault(k => k.KhuyenMaiID == model.KhuyenMaiID);
            if (existing is null)
                return (false, "Không tìm thấy khuyến mãi.");
            existing.MaKhuyenMai = model.MaKhuyenMai;
            existing.TenKhuyenMai = model.TenKhuyenMai;
            existing.LoaiGiam = model.LoaiGiam;
            existing.GiaTriGiam = model.GiaTriGiam;
            existing.TuNgay = model.TuNgay;
            existing.DenNgay = model.DenNgay;
            existing.TrangThai = model.TrangThai;
        }

        var key = PromotionPitchesKey(model.KhuyenMaiID);
        if (allPitches)
            DeleteSetting(key);
        else
            SaveSetting(key, JsonSerializer.Serialize(ids), actorId);
        WriteAuditLog(actorId, "Lưu khuyến mãi", "KhuyenMai", $"KhuyenMaiID={model.KhuyenMaiID}");
        return (true, $"Đã lưu khuyến mãi {model.MaKhuyenMai}.");
    }

    public (bool Success, string Message) DeletePromotion(int id, int actorId)
    {
        var promotion = KhuyenMais.Find(k => k.KhuyenMaiID == id);
        if (promotion is null)
            return (false, "Không tìm thấy khuyến mãi.");

        if (DatSans.Any(order => order.KhuyenMaiID == id))
        {
            promotion.TrangThai = false;
            WriteAuditLog(actorId, "Ngừng khuyến mãi", "KhuyenMai", $"KhuyenMaiID={id}");
            return (true, $"Đã ngừng khuyến mãi {promotion.MaKhuyenMai} và giữ lịch sử các đơn đã sử dụng.");
        }

        DeleteSetting(PromotionPitchesKey(id));
        DeleteRow(KhuyenMais, promotion);
        WriteAuditLog(actorId, "Xóa khuyến mãi", "KhuyenMai", $"KhuyenMaiID={id}");
        return (true, $"Đã xóa khuyến mãi {promotion.MaKhuyenMai}.");
    }

    private void RemovePitchFromSettings(int pitchId, int actorId)
    {
        DeleteSetting(PitchRatesKey(pitchId));
        foreach (var promotion in KhuyenMais)
        {
            var ids = GetPromotionPitches(promotion.KhuyenMaiID);
            if (ids?.Contains(pitchId) == true)
                SaveSetting(PromotionPitchesKey(promotion.KhuyenMaiID), JsonSerializer.Serialize(ids.Where(id => id != pitchId)), actorId);
        }
    }
}