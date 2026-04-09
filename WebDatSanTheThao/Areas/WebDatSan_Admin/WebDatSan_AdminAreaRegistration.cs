using System.Web.Mvc;

namespace WebDatSanTheThao.Areas.WebDatSan_Admin
{
    public class WebDatSan_AdminAreaRegistration : AreaRegistration 
    {
        public override string AreaName 
        {
            get 
            {
                return "WebDatSan_Admin";
            }
        }

        public override void RegisterArea(AreaRegistrationContext context) 
        {
            context.MapRoute(
                "WebDatSan_Admin_default",
                "WebDatSan_Admin/{controller}/{action}/{id}",
                new { action = "Index", id = UrlParameter.Optional },
                new[] { "WebDatSanTheThao.Areas.WebDatSan_Admin.Controllers" }
            );
        }
    }
}