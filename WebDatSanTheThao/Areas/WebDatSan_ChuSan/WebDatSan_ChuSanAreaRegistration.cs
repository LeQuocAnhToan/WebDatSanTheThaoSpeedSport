using System.Web.Mvc;
using WebDatSanTheThao.Models;
using static System.Web.Razor.Parser.SyntaxConstants;

namespace WebDatSanTheThao.Areas.WebDatSan_ChuSan
{
    public class WebDatSan_ChuSanAreaRegistration : AreaRegistration 
    {
        public override string AreaName 
        {
            get 
            {
                return "WebDatSan_ChuSan";
            }
        }

        public override void RegisterArea(AreaRegistrationContext context) 
        {
            context.MapRoute(
                "WebDatSan_ChuSan_default",
                "WebDatSan_ChuSan/{controller}/{action}/{id}",
                new { controller = "HomeChuSan", action = "Index", id = UrlParameter.Optional },
                // ✅ QUAN TRỌNG: Thêm dòng này để chỉ định Namespace chính xác
                new[] { "WebDatSanTheThao.Areas.WebDatSan_ChuSan.Controllers" } 
            );
        }
    }
}