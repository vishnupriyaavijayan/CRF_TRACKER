using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace CRF_TRACKER.Attributes
{
    public class RoleAuthorize : AuthorizeAttribute
    {
        private readonly string[] _allowedRoles;

        public RoleAuthorize(params string[] roles)
        {
            _allowedRoles = roles;
        }

        protected override bool AuthorizeCore(HttpContextBase httpContext)
        {
            // ---- SAFETY CHECK ----
            if (httpContext == null)
                return false;

            // ---- GET ROUTE DATA ----
            var routeData = httpContext.Request.RequestContext.RouteData;
            var actionName = routeData.Values["action"]?.ToString();
            var controllerName = routeData.Values["controller"]?.ToString();

            // ---- CHECK FOR SkipRoleAuthorize ----
            var controllerType = Type.GetType(
                $"CRF_TRACKER.Controllers.{controllerName}Controller"
            );

            if (controllerType != null && !string.IsNullOrEmpty(actionName))
            {
                // Get ALL methods with this action name (handles overloaded actions safely)
                var methods = controllerType.GetMethods()
                    .Where(m => m.Name.Equals(actionName, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                foreach (var m in methods)
                {
                    if (m.GetCustomAttributes(typeof(SkipRoleAuthorizeAttribute), true).Any())
                    {
                        return true; // ✅ SKIP ROLE CHECK
                    }
                }
            }

            // ---- NORMAL ROLE CHECK ----
            string userRole = httpContext.Session["role"] as string;

            if (string.IsNullOrEmpty(userRole))
                return false;

            return _allowedRoles.Contains(userRole, StringComparer.OrdinalIgnoreCase);
        }

        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            if (filterContext.HttpContext.Session["role"] == null)
            {
                filterContext.Result = new RedirectResult("~/Login/Login");
            }
            else
            {
                filterContext.Result = new RedirectResult("~/Home/AccessDenied");
            }
        }
    }
}
