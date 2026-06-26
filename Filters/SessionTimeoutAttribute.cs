using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace CRF_TRACKER.Filters
{
    public class RoleAuthorizeAttribute : AuthorizeAttribute
    {
        private readonly string[] allowedPostIds;

        public RoleAuthorizeAttribute(params string[] postIds)
        {
            allowedPostIds = postIds;
        }

        protected override bool AuthorizeCore(HttpContextBase httpContext)
        {
            if (httpContext?.Session == null)
                return false;

            // Must be logged in
            if (httpContext.Session["user_id"] == null)
                return false;

            var postId = httpContext.Session["post_id"]?.ToString();
            if (string.IsNullOrEmpty(postId))
                return false;

            return allowedPostIds.Contains(postId);
        }

        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            if (filterContext.HttpContext.Session["user_id"] == null)
            {
                filterContext.Result = new RedirectResult("~/Login/Login");
            }
            else
            {
                filterContext.Result = new ViewResult
                {
                    ViewName = "~/Views/Shared/AccessDenied.cshtml"
                };
            }
        }
    }
}
