
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Http;
using System.Web.Http.Cors;


namespace ClaimsLive.App_Start
{
        public static class WebApiConfig
        {
            public static void Register(HttpConfiguration config)
            {
                // ENABLE CORS

                var cors = new EnableCorsAttribute(
                    "*",
                    "*",
                    "*");

                config.EnableCors(cors);

                config.MapHttpAttributeRoutes();

                config.Routes.MapHttpRoute(
                    name: "DefaultApi",
                    routeTemplate: "api/{controller}/{action}/{id}",
                    defaults: new
                    {
                        id = RouteParameter.Optional
                    }
                );
            }
        }
    }








