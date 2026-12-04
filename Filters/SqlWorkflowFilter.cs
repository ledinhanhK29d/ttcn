using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Data.SqlClient;
using SanBongMVC.Controllers;
using SanBongMVC.Services;

namespace SanBongMVC.Filters;

public sealed class SqlWorkflowFilter(
    QuanLySanBongService workflows, SqlWorkflowStore store, UserContextService users, ILogger<SqlWorkflowFilter> logger)
    : IAsyncActionFilter, IOrderedFilter
{
    public int Order => -100;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var descriptor = (ControllerActionDescriptor)context.ActionDescriptor;
        var request = context.HttpContext.Request;
        var ct = context.HttpContext.RequestAborted;
        var usesSeparateTransaction = descriptor.ControllerTypeInfo.AsType() == typeof(StaffController)
            && descriptor.ActionName is nameof(StaffController.CreateOrSettleInvoice) or nameof(StaffController.RefundPayment);
        var onlyChangesSession = descriptor.ControllerTypeInfo.AsType() == typeof(AccountController)
            && descriptor.ActionName is nameof(AccountController.Login) or nameof(AccountController.Logout);
        var writing = HttpMethods.IsPost(request.Method) && !usesSeparateTransaction && !onlyChangesSession;
        var controller = (Controller)context.Controller;
        await context.HttpContext.Session.LoadAsync(ct);
        var previousUser = users.CurrentSessionId;
        ActionExecutedContext? executed = null;

        try
        {
            await workflows.LoadAsync(writing, ct);
            if (writing)
            {
                controller.TempData.Remove("Error");
                controller.TempData.Remove("Success");
            }
            executed = await next();
            if (executed.Exception is SqlException executionError)
            {
                executed.ExceptionHandled = true;
                throw executionError;
            }
            if (!writing || executed.Canceled || executed.Exception is not null ||
                controller.TempData.Peek("Error") is not null || executed.Result is StatusCodeResult { StatusCode: >= 400 })
                return;

            await store.FlushAsync(ct);
            await store.CommitAsync(ct);
            workflows.PublishBackup();
        }
        catch (SqlException exception)
        {
            logger.LogWarning("SQL operation failed on {Controller}/{Action} with error {Number}.", descriptor.ControllerName, descriptor.ActionName, exception.Number);
            if (writing) users.RestoreSession(previousUser);
            controller.TempData.Remove("Success");
            var conflict = exception.Number is 515 or 547 or 2601 or 2627 or 2628 or 8152;
            context.HttpContext.Response.StatusCode = conflict ? StatusCodes.Status409Conflict : StatusCodes.Status503ServiceUnavailable;
            var message = conflict
                ? "Thay đổi chưa được lưu. Kiểm tra dữ liệu nhập, bản ghi trùng hoặc dữ liệu liên quan."
                : "SQL Server chưa xác nhận thao tác. Kiểm tra trạng thái dữ liệu trước khi thử lại.";
            var result = controller.View("~/Views/Shared/SqlWorkflowError.cshtml", message);
            if (executed is null) context.Result = result;
            else executed.Result = result;
        }
    }
}
