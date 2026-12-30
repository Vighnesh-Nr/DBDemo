using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace ClaimsLive
{
    public class RouteConfig
    {
        public static void RegisterRoutes(RouteCollection routes)
        {



            routes.IgnoreRoute("{resource}.axd/{*pathInfo}");

            routes.IgnoreRoute(".well-known/{*pathInfo}");


            routes.MapMvcAttributeRoutes();



            // 👇 ADD THIS
            routes.IgnoreRoute("{*favicon}", new { favicon = @"(.*/)?favicon.ico(/.*)?" });



            routes.MapRoute(
               name: "Default",
               url: "{controller}/{action}/{id}",
               defaults: new { controller = "Login", action = "Index", id = UrlParameter.Optional }
           );

            //routes.MapRoute(
            //    name: "Saml2",
            //         url: "{controller}/{action}/{id}",
            //    defaults: new { controller = "Login", action = "PostLogin", id = UrlParameter.Optional }
            //);


        }
    }
}
