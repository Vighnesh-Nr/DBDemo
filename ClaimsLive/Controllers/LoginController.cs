
//using Concrete;
//using Interfaces;
//using Microsoft.Owin.Security.Cookies;
//using Models;
//using Oracle.ManagedDataAccess.Client;
//using System;
//using System.Configuration;
//using System.Data;
//using System.Linq;
//using System.Reflection;
//using System.Security.Claims;
//using System.Web;
//using System.Web.Mvc;
//using System.Web.Security;
//using System.Web.UI;

//namespace ClaimsLive.Controllers
//{
//    public class LoginController : Controller
//    {
//        private ILogin _ILogin = new LoginConcrete();




//        public ActionResult Index()
//        {
//            //if (User?.Identity != null && User.Identity.IsAuthenticated)
//            //{
//            //    return RedirectToAction("PostLogin");
//            //}

//            //var properties = new AuthenticationProperties
//            //{


//            //    RedirectUri = Url.Action("PostLogin", "Login")
//            //};

//            //HttpContext.GetOwinContext().Authentication.Challenge(properties, "Saml2");


//            //return new HttpUnauthorizedResult();

//            return View();

//            //TempData["Icon"] = "😊";
//            //TempData["Title"] = "Welcome to DBUpdate Portal";
//            //TempData["ErrorMessage"] = "Please proceed to access the DBUpdate Portal.";

//            //return RedirectToAction("ErrorMissingClaims", "Login");

//        }




//        private void ClearUserSession()
//        {
//            // Forms Authentication
//            FormsAuthentication.SignOut();


//            // Clear Session Variables
//            Session["UserId"] = null;
//            Session["EmployeeCode"] = null;
//            Session["user"] = null;
//            Session["Role"] = null;
//            Session["LoginID"] = null;
//            Session["email"] = null;
//            Session["upn"] = null;
//            Session["PRIMARY_IP"] = null;
//            Session["ReportingManager"] = null;
//            Session["IPAddressId"] = null;
//            Session["DatabaseName"] = null;
//            Session["SID"] = null;
//            Session["Username"] = null;
//            Session["Rolename"] = null;
//            Session["Name"] = null;
//            Session["TicketRaisedBy"] = null;
//            Session["ExecutedBy"] = null;
//            Session["DBManual"] = null;

//            Session["TransactionManager"] = null;

//            Session["QueryLogs"] = null;
//            Session["ExecutedRole"] = null;
//            Session["ExecutedSessionId"] = null;
//            Session["Name"] = null;
//            Session["UserId"] = null;
//            Session["Role"] = null;
//            Session["DBSessionId"] = null;

          

//            Session["DatabaseLanguage"] = null;
//            Session["DatabaseLanguageName"] = null;
//            Session["SID"] = null;

//            Session["Role"] = null;
    
//            Session["Name"] = null;
//            Session["QueryLogs"] = null;
//            Session["TransactionManager"] = null;
//            FormsAuthentication.SignOut();

          
//            // Clear Complete Session
//            Session.Clear();
//            Session.RemoveAll();
//            Session.Abandon();
//        }
        


//        public ActionResult SuccessPage(string status, string message)
//        {
//            ViewBag.Status = string.IsNullOrWhiteSpace(status) ? "Error" : status;
//            ViewBag.Title = ViewBag.Status;
//            ViewBag.Message = string.IsNullOrWhiteSpace(message)
//                ? "An unexpected error occurred."
//                : message;

//            ViewBag.Icon = ViewBag.Status.Equals("Success", StringComparison.OrdinalIgnoreCase)
//                ? "✅"
//                : "❌";

//            ClearUserSession();

//            return View();
//        }





//        public ActionResult PostLogin()
//        {
//            //TempData["ErrorMessage"] = "WelCome to DBUpdate Portal";
//            //return RedirectToAction("ErrorMissingClaims", "Login");

//            var result1 = HttpContext.GetOwinContext().Authentication.AuthenticateAsync("Saml2").Result;

//            var identity2 = result1?.Identity;
//            var IsAuthenticated = User?.Identity?.IsAuthenticated ?? false;
//            var name = User?.Identity?.Name ?? "anonymous";


//            var user = HttpContext.User;

//            if (IsAuthenticated == true)
//            {


//                var identity = (ClaimsIdentity)user.Identity;

//                var email = identity.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress")?.Value;
//                var upn = identity.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/upn")?.Value;

//                string EmployeeCode = null;
//                if (!string.IsNullOrWhiteSpace(upn) && upn.Contains("@"))
//                {
//                    EmployeeCode = upn.Split('@')[0];
//                }
//                else
//                {
//                    TempData["ErrorMessage"] = "UPN claim is missing or invalid.";
//                    return RedirectToAction("ErrorMissingClaims");
//                }



//                try
//                {
//                    Oracle_LoginModel loginModel = new Oracle_LoginModel
//                    {
//                        UserName = EmployeeCode

//                    };

//                    Oracle_LoginModel rep = _ILogin.ValidateUserOracle(loginModel);

//                    if (rep == null)
//                    {
//                        TempData["ErrorMessage"] = "Unable to validate user.";
//                        return RedirectToAction("Index");
//                    }

//                    // Stored Procedure Message
//                    if (!string.Equals(rep.ErrorMessage, "SUCCESS", StringComparison.OrdinalIgnoreCase))
//                    {
//                        TempData["ErrorMessage"] = rep.ErrorMessage;
//                        return RedirectToAction("Index");
//                    }

//                    if (rep.Status != "1")
//                    {
//                        TempData["ErrorMessage"] = "Employee user is inactive.";
//                        return RedirectToAction("ErrorMissingClaims", "Login");
//                    }
//                    // Role Validation
//                    if (string.IsNullOrWhiteSpace(rep.Role))
//                    {
//                        TempData["ErrorMessage"] = "User role not found.";
//                        return RedirectToAction("Index");
//                    }

//                    // ================= SESSION =================
//                    // Set Username
//                    rep.UserName = EmployeeCode;

//                    // Session Store
//                    SetSession(rep);

//                    SaveUserAudit(rep.EmployeeCode, rep.Role, rep.DatabaseLanguage, "Login", "Login", "Login Successful", "SUCCESS");

//                    // ================= ROLE BASED REDIRECT =================

                 


//                    if (rep.Role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
//                    {
                      
//                        return RedirectToAction("Administration", "DBConfiguration");
//                    }

//                    if (rep.Role.Equals("User", StringComparison.OrdinalIgnoreCase))
//                    {
//                        Session["DBManual"] = "DBManual";
                      
//                        return RedirectToAction("Query_History", "DBConfiguration");
//                    }

//                    TempData["ErrorMessage"] = "User role not recognized.";
//                    return RedirectToAction("Index");
//                }
//                catch (Exception ex)
//                {
//                    string controllerName = ControllerContext.RouteData.Values["controller"]?.ToString();
//                    string methodName = MethodBase.GetCurrentMethod().Name;

//                    Logger.LogErrorForModel(controllerName, methodName, ex);

//                    TempData["ErrorMessage"] = "An error occurred during login.";
//                    return RedirectToAction("Index");
//                }



              


//            }

//            TempData["ErrorMessage"] = "An error occurred during login.";
//            return RedirectToAction("ErrorMissingClaims");


//        }




//        public ActionResult Logout(string status = "LOGGED_OUT")
//        {
//            try
//            {
//                SaveUserAudit(
//                    Session["EmployeeCode"]?.ToString(),
//                    Session["Role"]?.ToString(),
//                    Session["DatabaseLanguage"]?.ToString(),
//                    "Login",
//                    "Logout",
//                    status,
//                    status.Equals("LOGGED_OUT", StringComparison.OrdinalIgnoreCase)
//                        ? "SUCCESS"
//                        : "FAILED"
//                  );
//            }
//            catch
//            {
//                // Ignore audit errors
//            }
//            Session["EmployeeCode"] = null;
          
//            Session["IPAddressId"] = null;
//            Session["DatabaseName"] = null;
//            Session["DatabaseLanguage"] = null;
//            Session["DatabaseLanguageName"] = null;
//            Session["SID"] = null;
           
//            Session["Role"] = null;
//            Session["DBManual"] = null;
//            Session["Name"] = null;
//            Session["QueryLogs"] = null;
//            Session["TransactionManager"] = null;
//            FormsAuthentication.SignOut();

//            Session["TicketRaisedBy"] = null; 
//            Session["ExecutedBy"] = null;
//            Session["ExecutedRole"] = null;
//            Session["ExecutedSessionId"] = null;
//            Session["DBSessionId"] = null;

//            Session["user"] = null;
//            Session["UserId"] = null;
//            Session["Username"] = null;
//            Session["Role"] = null;
//            Session["Rolename"] = null;
//            Session["Name"] = null;
//            Session["EmployeeCode"] = null;
//            Session["LoginID"] = null;

//            FormsAuthentication.SignOut();

//            Session.Clear();
//            Session.RemoveAll();
//            Session.Abandon();
//            Request.GetOwinContext().Authentication.SignOut("Application");
//            Request.GetOwinContext().Authentication.SignOut(CookieAuthenticationDefaults.AuthenticationType);


//            return RedirectToAction("LoggedOut", new { status = "LOGGED_OUT" });
//        }


//        public ActionResult AdLogout(string status = "LOGGED_OUT")
//        {
//            try
//            {
//                SaveUserAudit(
//                    Session["EmployeeCode"]?.ToString(),
//                    Session["Role"]?.ToString(),
//                    Session["DatabaseLanguage"]?.ToString(),
//                    "Login",
//                    "ADLogout",
//                    status,
//                    status.Equals("ADLOGGED_OUT", StringComparison.OrdinalIgnoreCase)
//                        ? "SUCCESS"
//                        : "FAILED"
//                  );
//            }
//            catch
//            {
//                // Ignore audit errors
//            }
//            Session["EmployeeCode"] = null;
          
//            Session["IPAddressId"] = null;
//            Session["DatabaseName"] = null;
//            Session["DatabaseLanguage"] = null;
//            Session["DatabaseLanguageName"] = null;
//            Session["SID"] = null;
           
//            Session["Role"] = null;
//            Session["DBManual"] = null;
//            Session["Name"] = null;
//            Session["QueryLogs"] = null;
//            Session["TransactionManager"] = null;
//            FormsAuthentication.SignOut();

//            Session["TicketRaisedBy"] = null; 
//            Session["ExecutedBy"] = null;
//            Session["ExecutedRole"] = null;
//            Session["ExecutedSessionId"] = null;
//            Session["DBSessionId"] = null;

//            Session["user"] = null;
//            Session["UserId"] = null;
//            Session["Username"] = null;
//            Session["Role"] = null;
//            Session["Rolename"] = null;
//            Session["Name"] = null;
//            Session["EmployeeCode"] = null;
//            Session["LoginID"] = null;

//            FormsAuthentication.SignOut();

//            Session.Clear();
//            Session.RemoveAll();
//            Session.Abandon();
//            Request.GetOwinContext().Authentication.SignOut("Application");
//            Request.GetOwinContext().Authentication.SignOut(CookieAuthenticationDefaults.AuthenticationType);


//            return RedirectToAction("LoggOut", "Login");
//        }









//        public ActionResult LoggOut()
//        {

//            var saml2Logouturl = "https://sts2.axisbank.com/adfs/ls/?wa=wsignout1.0&wtrealm=https://dbupdate.axisb.com/Login/LoggedOut";

//            return Redirect(saml2Logouturl);

//        }


//        public ActionResult LoggedOut(string status)
//        {
//            // Save Audit before clearing session
//            try
//            {
//                if (Session["EmployeeCode"] != null)
//                {
//                    SaveUserAudit(
//                 Session["EmployeeCode"]?.ToString(),
//                 Session["Role"]?.ToString(),
//                 Session["DatabaseLanguage"]?.ToString(),
//                 "Login",
//                 "Logout",
//                 status ?? "LOGGED_OUT",   // SESSION_EXPIRED, TIMEOUT, LOGGED_OUT...
//                 "SUCCESS");

//                }
//            }
//            catch
//            {
//                // Ignore audit errors
//            }

//            // Clear Session
//            Session.Clear();
//            Session.Abandon();

//            switch ((status ?? "").ToUpper())
//            {
//                case "SESSION_EXPIRED":
//                    ViewBag.Icon = "⏳";
//                    ViewBag.Title = "Session Expired";
//                    ViewBag.Message = "Your session has expired due to inactivity. Please log in again to continue.";
//                    break;

//                case "ACCESS_DENIED":
//                    ViewBag.Icon = "⛔";
//                    ViewBag.Title = "Access Denied";
//                    ViewBag.Message = "You are not authorized to access this page.";
//                    break;

//                case "LOCKED":
//                    ViewBag.Icon = "🔒";
//                    ViewBag.Title = "Session Locked";
//                    ViewBag.Message = "Your session has been locked for security reasons.";
//                    break;

//                case "SECURITY":
//                    ViewBag.Icon = "🛡️";
//                    ViewBag.Title = "Security Alert";
//                    ViewBag.Message = "For your security, please sign in again.";
//                    break;

//                case "LOGIN_REQUIRED":
//                    ViewBag.Icon = "🔑";
//                    ViewBag.Title = "Login Required";
//                    ViewBag.Message = "Please log in to continue.";
//                    break;

//                case "TIMEOUT":
//                    ViewBag.Icon = "⌛";
//                    ViewBag.Title = "Request Timeout";
//                    ViewBag.Message = "The request has timed out.";
//                    break;

//                case "LOGGED_OUT":
//                    ViewBag.Icon = "👋";
//                    ViewBag.Title = "Logged Out";
//                    ViewBag.Message = "You have been successfully logged out. Thank you for using our service.";
//                    break;

//                case "USER_SESSION":
//                    ViewBag.Icon = "👤";
//                    ViewBag.Title = "User Session";
//                    ViewBag.Message = "Please start a new session.";
//                    break;

//                default:
//                    ViewBag.Icon = "⚠️";
//                    ViewBag.Title = "Warning";
//                    ViewBag.Message = "Something went wrong.";
//                    break;
//            }

//            return View();
//        }



//        public ActionResult ErrorMissingClaims()
//        {
//            // Get Error Message
//           string errorMessage = TempData.Peek("ErrorMessage")?.ToString() ?? "Unable to process your request.";


//            var msg = TempData["ErrorMessage"]; 
//            // Audit
//            try
//            {
//                if (Session["EmployeeCode"] != null)
//                {
//                    SaveUserAudit(
//                        Session["EmployeeCode"]?.ToString(),
//                        Session["Role"]?.ToString(),
//                        Session["DatabaseLanguage"]?.ToString(),
//                        "ErrorMissingClaims",
//                        "Error",
//                        errorMessage,
//                        "FAILED");
//                }
//            }
//            catch
//            {
//                // Ignore Audit Errors
//            }
//            ClearUserSession();


//            // Show Message
//            //ViewBag.Icon = "⚠️";
//            //ViewBag.Title = "Request Failed";


//            ViewBag.Icon = TempData["Icon"]?.ToString() ?? "⚠️";
//            ViewBag.Title = TempData["Title"]?.ToString() ?? "Request Failed";

//            ViewBag.Message = errorMessage;

//            // Sign Out
//            FormsAuthentication.SignOut();

//            Request.GetOwinContext().Authentication.SignOut("Application");
//            Request.GetOwinContext().Authentication.SignOut(CookieAuthenticationDefaults.AuthenticationType);

//            // Clear Session
//            Session.Clear();
//            Session.RemoveAll();
//            Session.Abandon();

//            // Disable Browser Cache
//            Response.Cache.SetCacheability(HttpCacheability.NoCache);
//            Response.Cache.SetNoStore();
//            Response.Cache.SetExpires(DateTime.UtcNow.AddMinutes(-1));
//            Response.Cache.SetRevalidation(HttpCacheRevalidation.AllCaches);

//            return View();
//        }
      
//        public ActionResult ExistingTicket()
//        {
//            // Get Error Message
//           string errorMessage = TempData.Peek("ErrorMessage")?.ToString() ?? "Unable to process your request.";


        

//            // Show Message
//            ViewBag.Icon = "⚠️";
//            ViewBag.Title = "Request Failed";
//            ViewBag.Message = errorMessage;

     
//            return View();
//        }



       

//        [HttpPost]
//        public ActionResult Login(Oracle_LoginModel model)
//        {
//            //TempData["ErrorMessage"] = "WelCome to DBUpdate Portal";
//            //return RedirectToAction("ErrorMissingClaims", "Login");

//            string username = model.UserName?.Trim();
//            string password = model.Password?.Trim();

//            // Validation
//            if (string.IsNullOrWhiteSpace(username))
//            {
//                TempData["ErrorMessage"] = "Username cannot be empty.";
//                return RedirectToAction("Index");
//            }

//            try
//            {
//                Oracle_LoginModel loginModel = new Oracle_LoginModel
//                {
//                    UserName = username,
//                    Password = password
//                };

//                Oracle_LoginModel rep = _ILogin.ValidateUserOracle(loginModel);

//                if (rep == null)
//                {
//                    TempData["ErrorMessage"] = "Unable to validate user.";
//                    return RedirectToAction("Index");
//                }

//                // Stored Procedure Message
//                if (!string.Equals(rep.ErrorMessage, "SUCCESS", StringComparison.OrdinalIgnoreCase))
//                {
//                    TempData["ErrorMessage"] = rep.ErrorMessage;
//                    return RedirectToAction("Index");
//                }

//                // Role Validation
//                if (string.IsNullOrWhiteSpace(rep.Role))
//                {
//                    TempData["ErrorMessage"] = "User role not found.";
//                    return RedirectToAction("Index");
//                }

//                // ================= SESSION =================
//                // Set Username
//                rep.UserName = username;

//                // Session Store
//                SetSession(rep);

//                SaveUserAudit(rep.EmployeeCode, rep.Role, rep.DatabaseLanguage, "Login", "Login", "Login Successful", "SUCCESS");

//                // ================= ROLE BASED REDIRECT =================

//                if (rep.Role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
//                {
//                    TempData["PopupStatus"] = "LOGIN_SUCCESS";
//                    TempData["PopupMessage"] = "Welcome " + rep.EmployeeName;

//                    return RedirectToAction("Administration", "DBConfiguration");
//                }

//                if (rep.Role.Equals("User", StringComparison.OrdinalIgnoreCase))
//                {
//                    Session["DBManual"] = "DBManual";
//                    TempData["DownTimeWarning"] = DownTimeHelper.Is30MinBeforeDownTime();
//                    return RedirectToAction("Query_History", "DBConfiguration");
//                }

//                TempData["ErrorMessage"] = "User role not recognized.";
//                return RedirectToAction("Index");
//            }
//            catch (Exception ex)
//            {
//                string controllerName = ControllerContext.RouteData.Values["controller"]?.ToString();
//                string methodName = MethodBase.GetCurrentMethod().Name;

//                Logger.LogErrorForModel(controllerName, methodName, ex);

//                TempData["ErrorMessage"] = "An error occurred during login.";
//                return RedirectToAction("Index");
//            }



//        }


//        private void SetSession(Oracle_LoginModel user)
//        {
//            Session["Name"] = user.EmployeeName;
//            Session["EmployeeCode"] = user.EmployeeCode;
//            Session["DatabaseLanguage"] = user.DatabaseLanguage;
//            Session["Role"] = user.Role;
           
//        }






//        private void SaveUserAudit(string employeeCode, string role, string dbLanguageId, string moduleName, string actionName, string description, string status)
//        {
//            try
//            {
//                string conString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

//                using (OracleConnection conn = new OracleConnection(conString))
//                {
//                    conn.Open();

//                    using (OracleCommand cmd = new OracleCommand("SP_SAVE_USER_ADMIN_AUDIT", conn))
//                    {
//                        cmd.CommandType = CommandType.StoredProcedure;

//                        cmd.Parameters.Add("P_EMPLOYEE_CODE", OracleDbType.Varchar2).Value = employeeCode;
//                        cmd.Parameters.Add("P_ROLE", OracleDbType.Varchar2).Value = role;
//                        cmd.Parameters.Add("P_DB_LANGUAGE_ID", OracleDbType.Varchar2).Value = dbLanguageId;
//                        cmd.Parameters.Add("P_MODULE_NAME", OracleDbType.Varchar2).Value = moduleName;
//                        cmd.Parameters.Add("P_ACTION_NAME", OracleDbType.Varchar2).Value = actionName;
//                        cmd.Parameters.Add("P_DESCRIPTION", OracleDbType.Varchar2).Value = description;
//                        cmd.Parameters.Add("P_STATUS", OracleDbType.Varchar2).Value = status;

//                        cmd.ExecuteNonQuery();
//                    }
//                }
//            }
//            catch (Exception ex)
//            {
//                Logger.LogErrorForModel(
//                    nameof(LoginController),
//                    nameof(SaveUserAudit),
//                    ex);
//            }
//        }



//        //public ActionResult LoggOut()
//        //{
//        //    // Get Error Message
//        //    string errorMessage = TempData.Peek("ErrorMessage")?.ToString() ?? "Unable to process your request.";


//        //    var msg = TempData["ErrorMessage"];
//        //    // Audit
//        //    try
//        //    {
//        //        if (Session["EmployeeCode"] != null)
//        //        {
//        //            SaveUserAudit(
//        //                Session["EmployeeCode"]?.ToString(),
//        //                Session["Role"]?.ToString(),
//        //                Session["DatabaseLanguage"]?.ToString(),
//        //                "ErrorMissingClaims",
//        //                "Error",
//        //                errorMessage,
//        //                "FAILED");
//        //        }
//        //    }
//        //    catch
//        //    {
//        //        // Ignore Audit Errors
//        //    }


//        //    // Show Message
//        //    ViewBag.Icon = "⚠️";
//        //    ViewBag.Title = "Request Failed";
//        //    ViewBag.Message = errorMessage;


//        //    return View();
//        //}




//    }
//}

using Concrete;
using Interfaces;
using Microsoft.Owin.Security.Cookies;
using Models;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Reflection;
using System.Security.Claims;
using System.Web;
using System.Web.Mvc;
using System.Web.Security;
using System.Web.UI;

namespace ClaimsLive.Controllers
{
    public class LoginController : Controller
    {
        private ILogin _ILogin = new LoginConcrete();


        public ActionResult Index()
        {
            //if (User?.Identity != null && User.Identity.IsAuthenticated)
            //{
            //    return RedirectToAction("PostLogin");
            //}

            //var properties = new AuthenticationProperties
            //{


            //    RedirectUri = Url.Action("PostLogin", "Login")
            //};

            //HttpContext.GetOwinContext().Authentication.Challenge(properties, "Saml2");


            //return new HttpUnauthorizedResult();

            return View();

            //TempData["Icon"] = "😊";
            //TempData["Title"] = "Welcome to DBUpdate Portal";
            //TempData["ErrorMessage"] = "Please proceed to access the DBUpdate Portal.";

            //return RedirectToAction("ErrorMissingClaims", "Login");

        }

        private void ClearUserSession()
        {
            // Forms Authentication
            FormsAuthentication.SignOut();


            // Clear Session Variables
            Session["UserId"] = null;
            Session["EmployeeCode"] = null;
            Session["user"] = null;
            Session["Role"] = null;
            Session["LoginID"] = null;
            Session["email"] = null;
            Session["upn"] = null;
            Session["PRIMARY_IP"] = null;
            Session["ReportingManager"] = null;
            Session["IPAddressId"] = null;
            Session["DatabaseName"] = null;
            Session["SID"] = null;
            Session["Username"] = null;
            Session["Rolename"] = null;
            Session["Name"] = null;
            Session["TicketRaisedBy"] = null;
            Session["ExecutedBy"] = null;
            Session["LoginType"] = null;

            Session["TransactionManager"] = null;

            Session["QueryLogs"] = null;
            Session["ExecutedRole"] = null;
            Session["ExecutedSessionId"] = null;
            Session["Name"] = null;
            Session["UserId"] = null;
            Session["Role"] = null;
            Session["DBSessionId"] = null;



            Session["DatabaseLanguage"] = null;
            Session["DatabaseLanguageName"] = null;
            Session["SID"] = null;

            Session["Role"] = null;

            Session["Name"] = null;
            Session["QueryLogs"] = null;
            Session["TransactionManager"] = null;
            FormsAuthentication.SignOut();


            // Clear Complete Session
            Session.Clear();
            Session.RemoveAll();
            Session.Abandon();
        }

        public ActionResult SuccessPage(string status, string message)
        {
            ViewBag.Status = string.IsNullOrWhiteSpace(status) ? "Error" : status;
            ViewBag.Title = ViewBag.Status;
            ViewBag.Message = string.IsNullOrWhiteSpace(message)
                ? "An unexpected error occurred."
                : message;

            ViewBag.Icon = ViewBag.Status.Equals("Success", StringComparison.OrdinalIgnoreCase)
                ? "✅"
                : "❌";

            ClearUserSession();

            return View();
        }

        public ActionResult PostLogin()
        {

            var result1 = HttpContext.GetOwinContext().Authentication.AuthenticateAsync("Saml2").Result;

            var identity2 = result1?.Identity;
            var IsAuthenticated = User?.Identity?.IsAuthenticated ?? false;
            var name = User?.Identity?.Name ?? "anonymous";


            var user = HttpContext.User;

            if (IsAuthenticated == true)
            {


                var identity = (ClaimsIdentity)user.Identity;

                var email = identity.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress")?.Value;
                var upn = identity.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/upn")?.Value;

                string EmployeeCode = null;
                if (!string.IsNullOrWhiteSpace(upn) && upn.Contains("@"))
                {
                    EmployeeCode = upn.Split('@')[0];
                }
                else
                {
                    TempData["ErrorMessage"] = "UPN claim is missing or invalid.";
                    return RedirectToAction("ErrorMissingClaims");
                }



                try
                {
                    Oracle_LoginModel loginModel = new Oracle_LoginModel
                    {
                        UserName = EmployeeCode

                    };

                    Oracle_LoginModel rep = _ILogin.ValidateUserOracle(loginModel);

                    if (rep == null)
                    {
                        TempData["ErrorMessage"] = "Unable to validate user.";
                        return RedirectToAction("Index");
                    }

                    // Stored Procedure Message
                    if (!string.Equals(rep.ErrorMessage, "SUCCESS", StringComparison.OrdinalIgnoreCase))
                    {
                        TempData["ErrorMessage"] = rep.ErrorMessage;
                        return RedirectToAction("Index");
                    }

                    if (rep.Status != "1")
                    {
                        TempData["ErrorMessage"] = "Employee user is inactive.";
                        return RedirectToAction("ErrorMissingClaims", "Login");
                    }
                    // Role Validation
                    if (string.IsNullOrWhiteSpace(rep.Role))
                    {
                        TempData["ErrorMessage"] = "User role not found.";
                        return RedirectToAction("Index");
                    }

                    // ================= SESSION =================
                    // Set Username
                    rep.UserName = EmployeeCode;

                    // Session Store
                    SetSession(rep);

                    SaveUserAudit(rep.EmployeeCode, rep.Role, rep.DatabaseLanguage, "Login", "Login", "Login Successful", "SUCCESS");

                 
                    // ================= ROLE BASED REDIRECT =================

                    Session["LoginType"] = "ADFS";

                    if (rep.Role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
                    {
                        return RedirectToAction("Administration", "DBConfiguration");
                    }

                    if (rep.Role.Equals("User", StringComparison.OrdinalIgnoreCase))
                    {
                        int dbLanguageId = 0;

                        int.TryParse(rep.DatabaseLanguage, out dbLanguageId);

                        // Oracle and SQL Server
                        if (dbLanguageId == 1 || dbLanguageId == 2)
                        {
                            return RedirectToAction("Query_History", "DBConfiguration");
                        }

                        // PostgreSQL, MySQL, MongoDB
                        if (dbLanguageId == 3 || dbLanguageId == 4 || dbLanguageId == 5)
                        {
                            return RedirectToAction("Index", "Home");
                        }
                    }

                    TempData["ErrorMessage"] = "User role or database language not recognized.";
                    return RedirectToAction("Index");

                }
                catch (Exception ex)
                {
                    string controllerName = ControllerContext.RouteData.Values["controller"]?.ToString();
                    string methodName = MethodBase.GetCurrentMethod().Name;

                    Logger.LogErrorForModel(controllerName, methodName, ex);

                    TempData["ErrorMessage"] = "An error occurred during login.";
                    return RedirectToAction("Index");
                }






            }

            TempData["ErrorMessage"] = "An error occurred during login.";
            return RedirectToAction("ErrorMissingClaims");


        }

        public ActionResult Logout(string status = "LOGGED_OUT")
        {
            try
            {
                SaveUserAudit(
                    Session["EmployeeCode"]?.ToString(),
                    Session["Role"]?.ToString(),
                    Session["DatabaseLanguage"]?.ToString(),
                    "Login",
                    "Logout",
                    status,
                    status.Equals("LOGGED_OUT", StringComparison.OrdinalIgnoreCase)
                        ? "SUCCESS"
                        : "FAILED"
                  );
            }
            catch
            {
                // Ignore audit errors
            }
            Session["EmployeeCode"] = null;

            Session["IPAddressId"] = null;
            Session["DatabaseName"] = null;
            Session["DatabaseLanguage"] = null;
            Session["DatabaseLanguageName"] = null;
            Session["SID"] = null;

            Session["Role"] = null;
            Session["LoginType"] = null;
            Session["Name"] = null;
            Session["QueryLogs"] = null;
            Session["TransactionManager"] = null;
            FormsAuthentication.SignOut();

            Session["TicketRaisedBy"] = null;
            Session["ExecutedBy"] = null;
            Session["ExecutedRole"] = null;
            Session["ExecutedSessionId"] = null;
            Session["DBSessionId"] = null;

            Session["user"] = null;
            Session["UserId"] = null;
            Session["Username"] = null;
            Session["Role"] = null;
            Session["Rolename"] = null;
            Session["Name"] = null;
            Session["EmployeeCode"] = null;
            Session["LoginID"] = null;

            FormsAuthentication.SignOut();

            Session.Clear();
            Session.RemoveAll();
            Session.Abandon();
            Request.GetOwinContext().Authentication.SignOut("Application");
            Request.GetOwinContext().Authentication.SignOut(CookieAuthenticationDefaults.AuthenticationType);


            return RedirectToAction("LoggedOut", new { status = "LOGGED_OUT" });
        }

        public ActionResult AdLogout(string status = "LOGGED_OUT")
        {
            try
            {
                SaveUserAudit(
                    Session["EmployeeCode"]?.ToString(),
                    Session["Role"]?.ToString(),
                    Session["DatabaseLanguage"]?.ToString(),
                    "Login",
                    "ADLogout",
                    status,
                    status.Equals("ADLOGGED_OUT", StringComparison.OrdinalIgnoreCase)
                        ? "SUCCESS"
                        : "FAILED"
                  );
            }
            catch
            {
                // Ignore audit errors
            }
            Session["EmployeeCode"] = null;

            Session["IPAddressId"] = null;
            Session["DatabaseName"] = null;
            Session["DatabaseLanguage"] = null;
            Session["DatabaseLanguageName"] = null;
            Session["SID"] = null;

            Session["Role"] = null;
            Session["LoginType"] = null;
            Session["Name"] = null;
            Session["QueryLogs"] = null;
            Session["TransactionManager"] = null;
            FormsAuthentication.SignOut();

            Session["TicketRaisedBy"] = null;
            Session["ExecutedBy"] = null;
            Session["ExecutedRole"] = null;
            Session["ExecutedSessionId"] = null;
            Session["DBSessionId"] = null;

            Session["user"] = null;
            Session["UserId"] = null;
            Session["Username"] = null;
            Session["Role"] = null;
            Session["Rolename"] = null;
            Session["Name"] = null;
            Session["EmployeeCode"] = null;
            Session["LoginID"] = null;

            FormsAuthentication.SignOut();

            Session.Clear();
            Session.RemoveAll();
            Session.Abandon();
            Request.GetOwinContext().Authentication.SignOut("Application");
            Request.GetOwinContext().Authentication.SignOut(CookieAuthenticationDefaults.AuthenticationType);


            return RedirectToAction("LoggOut", "Login");
        }

        public ActionResult LoggOut()
        {

            // var saml2Logouturl = "https://sts2.axisbank.com/adfs/ls/?wa=wsignout1.0&wtrealm=https://dbupdate.axisb.com/Login/LoggedOut";

            // return Redirect(saml2Logouturl);
            return RedirectToAction("LoggedOut", new { status = "LOGGED_OUT" });
        }

        public ActionResult LoggedOut(string status)
        {
            // Save Audit before clearing session
            try
            {
                if (Session["EmployeeCode"] != null)
                {
                    SaveUserAudit(
                 Session["EmployeeCode"]?.ToString(),
                 Session["Role"]?.ToString(),
                 Session["DatabaseLanguage"]?.ToString(),
                 "Login",
                 "Logout",
                 status ?? "LOGGED_OUT",   // SESSION_EXPIRED, TIMEOUT, LOGGED_OUT...
                 "SUCCESS");

                }
            }
            catch
            {
                // Ignore audit errors
            }

            // Clear Session
            Session.Clear();
            Session.Abandon();

            switch ((status ?? "").ToUpper())
            {
                case "SESSION_EXPIRED":
                    ViewBag.Icon = "⏳";
                    ViewBag.Title = "Session Expired";
                    ViewBag.Message = "Your session has expired due to inactivity. Please log in again to continue.";
                    break;

                case "ACCESS_DENIED":
                    ViewBag.Icon = "⛔";
                    ViewBag.Title = "Access Denied";
                    ViewBag.Message = "You are not authorized to access this page.";
                    break;

                case "LOCKED":
                    ViewBag.Icon = "🔒";
                    ViewBag.Title = "Session Locked";
                    ViewBag.Message = "Your session has been locked for security reasons.";
                    break;

                case "SECURITY":
                    ViewBag.Icon = "🛡️";
                    ViewBag.Title = "Security Alert";
                    ViewBag.Message = "For your security, please sign in again.";
                    break;

                case "LOGIN_REQUIRED":
                    ViewBag.Icon = "🔑";
                    ViewBag.Title = "Login Required";
                    ViewBag.Message = "Please log in to continue.";
                    break;

                case "TIMEOUT":
                    ViewBag.Icon = "⌛";
                    ViewBag.Title = "Request Timeout";
                    ViewBag.Message = "The request has timed out.";
                    break;

                case "LOGGED_OUT":
                    ViewBag.Icon = "👋";
                    ViewBag.Title = "Logged Out";
                    ViewBag.Message = "You have been successfully logged out. Thank you for using our service.";
                    break;

                case "USER_SESSION":
                    ViewBag.Icon = "👤";
                    ViewBag.Title = "User Session";
                    ViewBag.Message = "Please start a new session.";
                    break;

                default:
                    ViewBag.Icon = "⚠️";
                    ViewBag.Title = "Warning";
                    ViewBag.Message = "Something went wrong.";
                    break;
            }

            return View();
        }

        public ActionResult ErrorMissingClaims()
        {
            // Get Error Message
            string errorMessage = TempData.Peek("ErrorMessage")?.ToString() ?? "Unable to process your request.";


            var msg = TempData["ErrorMessage"];
            // Audit
            try
            {
                if (Session["EmployeeCode"] != null)
                {
                    SaveUserAudit(
                        Session["EmployeeCode"]?.ToString(),
                        Session["Role"]?.ToString(),
                        Session["DatabaseLanguage"]?.ToString(),
                        "ErrorMissingClaims",
                        "Error",
                        errorMessage,
                        "FAILED");
                }
            }
            catch
            {
                // Ignore Audit Errors
            }
            ClearUserSession();


            // Show Message
            //ViewBag.Icon = "⚠️";
            //ViewBag.Title = "Request Failed";


            ViewBag.Icon = TempData["Icon"]?.ToString() ?? "⚠️";
            ViewBag.Title = TempData["Title"]?.ToString() ?? "Request Failed";

            ViewBag.Message = errorMessage;

            // Sign Out
            FormsAuthentication.SignOut();

            Request.GetOwinContext().Authentication.SignOut("Application");
            Request.GetOwinContext().Authentication.SignOut(CookieAuthenticationDefaults.AuthenticationType);

            // Clear Session
            Session.Clear();
            Session.RemoveAll();
            Session.Abandon();

            // Disable Browser Cache
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            Response.Cache.SetExpires(DateTime.UtcNow.AddMinutes(-1));
            Response.Cache.SetRevalidation(HttpCacheRevalidation.AllCaches);

            return View();
        }

        public ActionResult ExistingTicket()
        {
            // Get Error Message
            string errorMessage = TempData.Peek("ErrorMessage")?.ToString() ?? "Unable to process your request.";




            // Show Message
            ViewBag.Icon = "⚠️";
            ViewBag.Title = "Request Failed";
            ViewBag.Message = errorMessage;


            return View();
        }

        [HttpPost]
        public ActionResult Login(Oracle_LoginModel model)
        {
            //TempData["ErrorMessage"] = "WelCome to DBUpdate Portal";
            //return RedirectToAction("ErrorMissingClaims", "Login");

            string username = model.UserName?.Trim();
            string password = model.Password?.Trim();

            // Validation
            if (string.IsNullOrWhiteSpace(username))
            {
                TempData["ErrorMessage"] = "Username cannot be empty.";
                return RedirectToAction("Index");
            }

            try
            {
                Oracle_LoginModel loginModel = new Oracle_LoginModel
                {
                    UserName = username,
                    Password = password
                };

                Oracle_LoginModel rep = _ILogin.ValidateUserOracle(loginModel);

                if (rep == null)
                {
                    TempData["ErrorMessage"] = "Unable to validate user.";
                    return RedirectToAction("Index");
                }

                // Stored Procedure Message
                if (!string.Equals(rep.ErrorMessage, "SUCCESS", StringComparison.OrdinalIgnoreCase))
                {
                    TempData["ErrorMessage"] = rep.ErrorMessage;
                    return RedirectToAction("Index");
                }

                // Role Validation
                if (string.IsNullOrWhiteSpace(rep.Role))
                {
                    TempData["ErrorMessage"] = "User role not found.";
                    return RedirectToAction("Index");
                }

                // ================= SESSION =================
                // Set Username
                rep.UserName = username;

                // Session Store
                SetSession(rep);

                SaveUserAudit(rep.EmployeeCode, rep.Role, rep.DatabaseLanguage, "Login", "Login", "Login Successful", "SUCCESS");

                // ================= ROLE BASED REDIRECT =================

                Session["LoginType"] = "ADFS";

                if (rep.Role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
                {
                    return RedirectToAction("Administration", "DBConfiguration");
                }

                if (rep.Role.Equals("User", StringComparison.OrdinalIgnoreCase))
                {
                    TempData["DownTimeWarning"] = DownTimeHelper.Is30MinBeforeDownTime();
                    return RedirectToAction("Query_History", "DBConfiguration");
                }

                if (rep.Role.Equals("Manager", StringComparison.OrdinalIgnoreCase))
                {
                    TempData["DownTimeWarning"] = DownTimeHelper.Is30MinBeforeDownTime();
                    return RedirectToAction("IndexOracle", "DBManager");
                }

                TempData["ErrorMessage"] = "User role not recognized.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                string controllerName = ControllerContext.RouteData.Values["controller"]?.ToString();
                string methodName = MethodBase.GetCurrentMethod().Name;

                Logger.LogErrorForModel(controllerName, methodName, ex);

                TempData["ErrorMessage"] = "An error occurred during login.";
                return RedirectToAction("Index");
            }



        }


        private void SetSession(Oracle_LoginModel user)
        {
            Session["Name"] = user.EmployeeName;
            Session["EmployeeCode"] = user.EmployeeCode;
            Session["DatabaseLanguage"] = user.DatabaseLanguage;
            Session["Role"] = user.Role;

        }
        private void SaveUserAudit(string employeeCode, string role, string dbLanguageId, string moduleName, string actionName, string description, string status)
        {
            try
            {
                string conString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

                using (OracleConnection conn = new OracleConnection(conString))
                {
                    conn.Open();

                    using (OracleCommand cmd = new OracleCommand("SP_SAVE_USER_ADMIN_AUDIT", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.Add("P_EMPLOYEE_CODE", OracleDbType.Varchar2).Value = employeeCode;
                        cmd.Parameters.Add("P_ROLE", OracleDbType.Varchar2).Value = role;
                        cmd.Parameters.Add("P_DB_LANGUAGE_ID", OracleDbType.Varchar2).Value = dbLanguageId;
                        cmd.Parameters.Add("P_MODULE_NAME", OracleDbType.Varchar2).Value = moduleName;
                        cmd.Parameters.Add("P_ACTION_NAME", OracleDbType.Varchar2).Value = actionName;
                        cmd.Parameters.Add("P_DESCRIPTION", OracleDbType.Varchar2).Value = description;
                        cmd.Parameters.Add("P_STATUS", OracleDbType.Varchar2).Value = status;

                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.LogErrorForModel(
                    nameof(LoginController),
                    nameof(SaveUserAudit),
                    ex);
            }
        }



        //public ActionResult LoggOut()
        //{
        //    // Get Error Message
        //    string errorMessage = TempData.Peek("ErrorMessage")?.ToString() ?? "Unable to process your request.";


        //    var msg = TempData["ErrorMessage"];
        //    // Audit
        //    try
        //    {
        //        if (Session["EmployeeCode"] != null)
        //        {
        //            SaveUserAudit(
        //                Session["EmployeeCode"]?.ToString(),
        //                Session["Role"]?.ToString(),
        //                Session["DatabaseLanguage"]?.ToString(),
        //                "ErrorMissingClaims",
        //                "Error",
        //                errorMessage,
        //                "FAILED");
        //        }
        //    }
        //    catch
        //    {
        //        // Ignore Audit Errors
        //    }


        //    // Show Message
        //    ViewBag.Icon = "⚠️";
        //    ViewBag.Title = "Request Failed";
        //    ViewBag.Message = errorMessage;


        //    return View();
        //}




    }
}