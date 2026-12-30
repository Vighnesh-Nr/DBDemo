
using Microsoft.Extensions.Logging;
using Microsoft.Owin.Security;
using Microsoft.Owin.Security.Cookies;
using Models;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using Owin;
using Sustainsys.Saml2;
using Sustainsys.Saml2.Configuration;
using Sustainsys.Saml2.Metadata;
using Sustainsys.Saml2.Owin;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Diagnostics.SymbolStore;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Web;
using System.Web.Helpers;
using System.Web.Mvc;
using System.Web.Routing;
using ClaimsLive.App_Start;
using System.Web.Http;


namespace ClaimsLive
{
    public class MvcApplication : System.Web.HttpApplication
    {
        //protected void Application_Start()
        //{
        //    AreaRegistration.RegisterAllAreas();
        //    RouteConfig.RegisterRoutes(RouteTable.Routes);
        //  AntiForgeryConfig.UniqueClaimTypeIdentifier = ClaimTypes.NameIdentifier;
        // //   Configuration(new Owin.IAppBuilder());


        //}



        protected void Application_Start()
        {
            AreaRegistration.RegisterAllAreas();
            GlobalConfiguration.Configure(WebApiConfig.Register);

            RouteConfig.RegisterRoutes(RouteTable.Routes);
            AntiForgeryConfig.UniqueClaimTypeIdentifier = ClaimTypes.NameIdentifier;

        }



        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            filters.Add(new HandleErrorAttribute());

            // 🔥 APPLY EVERYWHERE
            filters.Add(new RoleAuthorizeAttribute("Admin", "User", "Manager"));
        }

        protected void Application_BeginRequest(Object sender, EventArgs e)
        {
          //  CSP
            string nonce = Convert.ToBase64String(Guid.NewGuid().ToByteArray());
            HttpContext.Current.Items["CSPNonce"] = nonce;

            Response.Cache.SetExpires(DateTime.UtcNow.AddMinutes(-1));
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            Response.Cache.SetRevalidation(HttpCacheRevalidation.AllCaches);
        }
        protected void Application_PreSendRequestHeaders()
        {
            Response.Headers.Remove("X-AspNet-Version");
            Response.Headers.Remove("X-AspNetMvc-Version");
            Response.Headers.Remove("X-Powered-By");
            Response.Headers.Remove("Server");

            Response.Headers["X-Frame-Options"] = "SAMEORIGIN";
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            Response.Headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=()";

            string nonce = HttpContext.Current.Items["CSPNonce"]?.ToString();

            Response.Headers["Content-Security-Policy"] =
                "default-src 'self'; " +
                $"script-src 'self' 'nonce-{nonce}'; " +
                $"style-src 'self' 'nonce-{nonce}'; " +
                "img-src 'self' data: https:; " +
                "font-src 'self' data: https:; " +
                "connect-src 'self'; " +
                "object-src 'none'; " +
                "base-uri 'self'; " +
                "frame-ancestors 'self'; " +
                "form-action 'self';";
        }


    
       
        protected void Application_Error(object sender, EventArgs e)
         {


            Exception exception = Server.GetLastError();
     


            var routeData = RouteTable.Routes.GetRouteData(new HttpContextWrapper(Context));

            string controllerName = routeData?.Values["controller"]?.ToString() ?? "Unknown";
            string actionName = routeData?.Values["action"]?.ToString() ?? "Unknown";

            Logger.LogErrorForModel(controllerName, actionName, exception);

         



            var errorService = new ErrorLoggingService();
            int exceptionId = errorService.LogError(exception.Message, exception.StackTrace, (exception as HttpException)?.GetHttpCode() ?? 0);

            // Log the exception and determine HTTP status code
            int errorCode = (exception as HttpException)?.GetHttpCode() ?? 500;
            Server.ClearError();
            Response.Clear();
            //Response.Redirect($"~/Error?exceptionId={exceptionId}"); 
            Response.Redirect($"~/Error?errorCode={errorCode}&exceptionId={exceptionId}");
            //Response.Redirect($"~/Error");
      

        }



        public class ErrorLoggingService
        {
            private string _connectionString;

            // Constructor to initialize the connection string
            public ErrorLoggingService()
            {
                _connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;
            }

            // Log error method that inserts error details into the Oracle database
            public int LogError(string errorMessage, string stackTrace, int errorCode)
            {
                int exceptionId = 0;

                using (OracleConnection connection = new OracleConnection(_connectionString))
                {
                    using (OracleCommand command = new OracleCommand("InsertErrorLog", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;

                        // Define the input parameters
                        command.Parameters.Add(new OracleParameter("p_errorMessage", OracleDbType.Varchar2)).Value = errorMessage;
                        command.Parameters.Add(new OracleParameter("p_stackTrace", OracleDbType.Varchar2)).Value = stackTrace;
                        command.Parameters.Add(new OracleParameter("p_errorCode", OracleDbType.Int32)).Value = errorCode;
                        command.Parameters.Add(new OracleParameter("p_timestamp", OracleDbType.Date)).Value = DateTime.UtcNow;

                        // Define the output parameter to get the inserted ExceptionId
                        OracleParameter exceptionIdParam = new OracleParameter("p_exceptionId", OracleDbType.Decimal)
                        {
                            Direction = ParameterDirection.Output
                        };
                        command.Parameters.Add(exceptionIdParam);

                        try
                        {
                            connection.Open();
                            command.ExecuteNonQuery();  // Execute the stored procedure

                            // Retrieve the output parameter value
                            if (exceptionIdParam.Value != DBNull.Value)
                            {
                                OracleDecimal oracleDecimal = (OracleDecimal)exceptionIdParam.Value;
                                exceptionId = oracleDecimal.ToInt32();
                            }
                        }
                        catch (Exception ex)
                        {
                            // Handle any errors that occur during logging (optional)
                            Console.WriteLine("Error while logging to DB: " + ex.Message);
                        }
                    }
                }

                return exceptionId;

                // Return the unique ExceptionId
            }
        }








    }
}
