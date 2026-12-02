using SanBongMVC.Models;

namespace SanBongMVC.Services;

public class UserContextService
{
    private const string SessionUserIdKey = "CurrentUserId";
    private const string SessionRoleKey = "CurrentRole";

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly MockDataService _data;

    public UserContextService(IHttpContextAccessor httpContextAccessor, MockDataService data)
    {
        _httpContextAccessor = httpContextAccessor;
        _data = data;
    }

    public UserRole CurrentRole
    {
        get
        {
            var session = _httpContextAccessor.HttpContext?.Session;
            if (session == null) return UserRole.Guest;
            var roleInt = session.GetInt32(SessionRoleKey);
            if (roleInt.HasValue && Enum.IsDefined(typeof(UserRole), roleInt.Value))
                return (UserRole)roleInt.Value;
            return UserRole.Guest;
        }
    }

    public UserAccount? CurrentUser
    {
        get
        {
            var session = _httpContextAccessor.HttpContext?.Session;
            if (session == null) return null;
            var userId = session.GetInt32(SessionUserIdKey);
            if (userId.HasValue)
            {
                var acc = _data.Accounts.FirstOrDefault(a => a.Id == userId.Value);
                if (acc != null && !acc.IsLocked) return acc;
            }
            if (CurrentRole != UserRole.Guest)
            {
                return _data.Accounts.FirstOrDefault(a => a.Role == CurrentRole && !a.IsLocked);
            }
            return null;
        }
    }

    public string DisplayName => CurrentUser?.FullName ?? "Khách vãng lai";

    public void SignIn(UserAccount account)
    {
        var session = _httpContextAccessor.HttpContext?.Session;
        if (session == null) return;
        session.SetInt32(SessionUserIdKey, account.Id);
        session.SetInt32(SessionRoleKey, (int)account.Role);
        account.LastLoginAt = DateTime.Now;
    }

    public void SwitchToRole(UserRole role)
    {
        var session = _httpContextAccessor.HttpContext?.Session;
        if (session == null) return;
        if (role == UserRole.Guest)
        {
            SignOut();
            return;
        }
        var demoAcc = _data.Accounts.FirstOrDefault(a => a.Role == role && !a.IsLocked)
                      ?? _data.Accounts.FirstOrDefault(a => a.Role == role);
        session.SetInt32(SessionRoleKey, (int)role);
        if (demoAcc != null)
            session.SetInt32(SessionUserIdKey, demoAcc.Id);
        else
            session.Remove(SessionUserIdKey);
    }

    public void SignOut()
    {
        var session = _httpContextAccessor.HttpContext?.Session;
        if (session == null) return;
        session.Remove(SessionUserIdKey);
        session.SetInt32(SessionRoleKey, (int)UserRole.Guest);
    }
}
