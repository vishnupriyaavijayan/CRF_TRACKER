using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace CRF_TRACKER.Filters
{
    public class SessionAuthorizeAttribute : AuthorizeAttribute
    {
        // Use like: [SessionAuthorize(Roles = "CEO,CTO")]
        public new string Roles { get; set; }

        protected override bool AuthorizeCore(HttpContextBase httpContext)
        {
            // 1️⃣ Must be logged in
            if (httpContext.Session["user_id"] == null)
                return false;

            // 2️⃣ No role restriction → logged in is enough
            if (string.IsNullOrEmpty(Roles))
                return true;

            // 3️⃣ Get role from session
            string userRole = httpContext.Session["role"]?.ToString();

            if (string.IsNullOrEmpty(userRole))
                return false;

            // 4️⃣ Case-insensitive role match
            var allowedRoles = Roles
                .Split(',')
                .Select(r => r.Trim().ToLower());

            return allowedRoles.Contains(userRole.ToLower());
        }

        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            if (filterContext.HttpContext.Session["user_id"] == null)
            {
                // 🔐 Not logged in
                filterContext.Result = new RedirectResult("~/Login/Login");
            }
            else
            {
                // 🚫 Logged in but wrong role
                filterContext.Result = new RedirectResult("~/Error/AccessDenied");
            }
        }
    }
}
