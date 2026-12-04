using System.Net;
using SanBongMVC.Models;

namespace SanBongMVC.Services;

public class UserContextService(
    IHttpContextAccessor httpContextAccessor, QuanLySanBongService db, IWebHostEnvironment environment)
{
    private const string SessionUserIdKey = "CurrentNguoiDungID";
    private ISession? Session => httpContextAccessor.HttpContext?.Session;
    public int? CurrentSessionId => Session?.GetInt32(SessionUserIdKey);

    public NguoiDung? CurrentUser =>
        db.NguoiDungs.FirstOrDefault(user => user.NguoiDungID == CurrentSessionId && user.TrangThai);

    public UserRole CurrentRole => CurrentUser is { } user ? db.ResolveRole(user.VaiTroID) : UserRole.Guest;
    public string DisplayName => CurrentUser?.HoTen ?? "Khách vãng lai";

    public bool CanSwitchSampleRoles => environment.IsDevelopment() &&
        httpContextAccessor.HttpContext?.Connection.RemoteIpAddress is { } address && IPAddress.IsLoopback(address);

    public IEnumerable<NguoiDung> SampleAccounts => CanSwitchSampleRoles
        ? db.NguoiDungs.Where(user => user.TrangThai
            && user.Email.EndsWith("@sanbong.example", StringComparison.OrdinalIgnoreCase)
            && user.MatKhauHash.Length == 24 && user.MatKhauHash.Contains("HASH", StringComparison.OrdinalIgnoreCase))
        : [];

    public int UnreadNotificationCount => CurrentUser is { } user
        ? db.ThongBaos.Count(notification => notification.NguoiDungID == user.NguoiDungID && !notification.DaDoc) : 0;

    public bool HasPermission(string maQuyen) => CurrentUser is { } user
        ? db.GetPermissionsForRole(user.VaiTroID).Contains(maQuyen) : maQuyen == "XEM_SAN";

    public void SignIn(NguoiDung user) => Session?.SetInt32(SessionUserIdKey, user.NguoiDungID);

    public bool SwitchToRole(UserRole role)
    {
        if (!CanSwitchSampleRoles || !Enum.IsDefined(role)) return false;
        if (role == UserRole.Guest)
        {
            SignOut();
            return true;
        }
        var user = SampleAccounts.FirstOrDefault(u => db.ResolveRole(u.VaiTroID) == role);
        if (user is null) return false;
        SignIn(user);
        return true;
    }

    public void SignOut() => Session?.Remove(SessionUserIdKey);

    public void RestoreSession(int? userId)
    {
        if (userId.HasValue) Session?.SetInt32(SessionUserIdKey, userId.Value);
        else SignOut();
    }
}
