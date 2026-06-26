using System.Web.Mvc;

namespace CRF_TRACKER.Attributes
{
    public class CaptureActionAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            filterContext.HttpContext.Items["__ActionDescriptor"] =
                filterContext.ActionDescriptor;
        }
    }
}
