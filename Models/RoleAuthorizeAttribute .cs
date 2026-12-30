using System;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

public class RoleAuthorizeAttribute : ActionFilterAttribute
{
    private readonly string[] _roles;

    public RoleAuthorizeAttribute(params string[] roles)
    {
        _roles = roles;
    }

    public override void OnActionExecuting(ActionExecutingContext filterContext)
    {
        var session = filterContext.HttpContext.Session;




        var employeeCode = Convert.ToString(session["ExecutedBy"]);   
        var employeeCode1 = Convert.ToString(session["EmployeeCode"]);   
        var employeeCode11 = Convert.ToString(session["ExecutedRole"]);   
        var employeeCode2 = Convert.ToString(session["ExecutedSessionId"]);   
        var employeeCode12 = Convert.ToString(session["Name"]);   
        var employeeCode123 = Convert.ToString(session["Role"]);   
            
      
        // 🔥 SKIP PUBLIC CONTROLLERS
        // 🔴 SESSION CHECK
        if (session["EmployeeCode"] == null)
        {
            HandleResult(filterContext, "SESSION_EXPIRED", "Session expired. Please login again.");
            return;
        }

        // 🔴 ROLE CHECK
        string userRole = session["Role"]?.ToString()?.Trim().ToUpper();
        var allowedRoles = Array.ConvertAll(_roles, r => r.ToUpper());

        if (_roles.Length > 0 && (string.IsNullOrEmpty(userRole) || Array.IndexOf(allowedRoles, userRole) < 0))
        {
            HandleResult(filterContext, "ACCESS_DENIED", "You are not authorized to access this page.");
            return;
        }

        base.OnActionExecuting(filterContext);
    }



    private void HandleResult(ActionExecutingContext filterContext, string status, string message)
    {
        filterContext.HttpContext.Session.Clear();
        filterContext.HttpContext.Session.Abandon();

        // AJAX Request
        if (filterContext.HttpContext.Request.IsAjaxRequest())
        {
            filterContext.Result = new JsonResult
            {
                Data = new
                {
                    success = false,
                    sessionExpired = true,
                    status = status,
                    message = message
                },
                JsonRequestBehavior = JsonRequestBehavior.AllowGet
            };

            return;
        }

        // Normal Request
        filterContext.Result = new RedirectToRouteResult(
            new RouteValueDictionary
            {
            { "controller", "Login" },
            { "action", "LoggedOut" },
            { "status", status }
            });
    }

}