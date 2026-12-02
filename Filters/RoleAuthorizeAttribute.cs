using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SanBongMVC.Models;
using SanBongMVC.Services;

namespace SanBongMVC.Filters;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class RoleAuthorizeAttribute : ActionFilterAttribute
{
    private readonly UserRole[] _allowedRoles;

    public RoleAuthorizeAttribute(params UserRole[] allowedRoles)
    {
        _allowedRoles = allowedRoles;
    }

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var userContext = context.HttpContext.RequestServices.GetRequiredService<UserContextService>();
        if (!_allowedRoles.Contains(userContext.CurrentRole))
        {
            context.Result = new RedirectToActionResult("AccessDenied", "Account", new
            {
                required = string.Join(", ", _allowedRoles.Select(r => r.ToVietnamese()))
            });
            return;
        }
        base.OnActionExecuting(context);
    }
}
