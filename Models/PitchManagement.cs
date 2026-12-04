using System.Text.Json.Serialization;

namespace SanBongMVC.Models;

public sealed record PitchRateRule
{
    public Guid Id { get; init; }
    public TimeOnly? Start { get; init; }
    public TimeOnly? End { get; init; }
    public byte? Weekday { get; init; }
    public DateOnly? EffectiveFrom { get; init; }
    public DateOnly? EffectiveThrough { get; init; }
    public decimal? HourlyPrice { get; init; }

    [JsonIgnore]
    public string TimeRange => $"{Start:HH:mm} – {End:HH:mm}";
    [JsonIgnore]
    public string WeekdayLabel => Weekday is byte day ? SqlLabelExtensions.ThuTrongTuanLabel(day) : "Mọi ngày";
    [JsonIgnore]
    public string EffectivePeriod => $"{EffectiveFrom:dd/MM/yyyy} – {(EffectiveThrough is DateOnly date ? date.ToString("dd/MM/yyyy") : "Không giới hạn")}";
}

public sealed class ManagerPitchPricesViewModel
{
    public List<SanBong> Pitches { get; init; } = new();
    public SanBong? SelectedPitch { get; init; }
    public byte? Weekday { get; init; }
    public List<PitchRateRule> Rules { get; init; } = new();
    public PitchRateRule? EditingRule { get; init; }
    public List<(BangGia Price, KhungGio Slot)> DefaultRates { get; init; } = new();
}

public sealed class ManagerPromotionsViewModel
{
    public List<SanBong> Pitches { get; init; } = new();
    public List<KhuyenMai> Promotions { get; init; } = new();
    public Dictionary<int, int[]?> PitchScopes { get; init; } = new();
    public KhuyenMai? EditingPromotion { get; init; }
}