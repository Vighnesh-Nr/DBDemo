using Concrete;
using Interfaces;
using Models;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Web.Mvc;

namespace ClaimsLive.Controllers
{
    public class HomeController : Controller
    {
        private ILogin _ILogin = new LoginConcrete();
        private IHome _IHome = new HomeConcrete();
        private string OracleConnStr => ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;


            [HttpGet]
            [RoleAuthorize("User")]
        public ActionResult Index()
        {
            ViewBag.IsDownTime = DownTimeHelper.IsDownTime();

            if (Session["EmployeeCode"] == null)
            {
                return RedirectToAction("LoggedOut", new { status = "SESSION_EXPIRED" });
            }

            ViewBag.DatabaseNameList = null;
            ViewBag.SIDList = null;
            Session["IPAddress"] = null;
            Session["DatabaseName"] = null;
            Session["SID"] = null;

            if (DownTimeHelper.IsDownTime())
            {
                TempData["DownTime"] = "System is under maintenance!";
                return RedirectToAction("DownTime");
            }




            if (Session["DatabaseLanguage"] == null || string.IsNullOrWhiteSpace(Session["DatabaseLanguage"].ToString()))
            {
                TempData["ErrorMessage"] = "No Database Language assigned.";
                return RedirectToAction("Logout", "Login");
            }

            string databaseLanguageId = Session["DatabaseLanguage"].ToString();


            var dbLanguages = _IHome.GetDatabaseLanguages();

            var selectedLanguage = dbLanguages
                .FirstOrDefault(x => x.DBID == databaseLanguageId);

            Session["DatabaseLanguageName"] = selectedLanguage.DBLANGUAGE;



            ViewBag.DatabaseLanguageList = dbLanguages.Select(x => new SelectListItem
            {
                Value = x.DBID,
                Text = x.DBLANGUAGE,
                Selected = x.DBID == databaseLanguageId
            }).ToList();



            return View();
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
         [RoleAuthorize("User")]
        public ActionResult Index(string IPaddress, string DatabaseLanguageId)
        {
            ViewBag.DatabaseNameList = null;

            if (Session["EmployeeCode"] == null)
                return RedirectToAction("Logout", "Login");

            if (Session["DatabaseLanguage"] == null ||
          string.IsNullOrWhiteSpace(Session["DatabaseLanguage"].ToString()))
            {
                TempData["ErrorMessage"] = "Session expired or no database language assigned.";
                return RedirectToAction("Logout", "Login");
            }

            var dbLanguages = _IHome.GetDatabaseLanguages();

            ViewBag.DatabaseLanguageList = dbLanguages.Select(x => new SelectListItem
            {
                Value = x.DBID,
                Text = x.DBLANGUAGE,
                Selected = (x.DBID == DatabaseLanguageId)
            }).ToList();

            IPaddress = (IPaddress ?? "").Trim();
            DatabaseLanguageId = (DatabaseLanguageId ?? "").Trim();

            if (string.IsNullOrWhiteSpace(IPaddress))
            {
                ViewBag.ErrorMessage = "Please select IP Address.";
                return View();
            }

            if (string.IsNullOrWhiteSpace(DatabaseLanguageId))
            {
                ViewBag.IPAddress = IPaddress;
                ViewBag.ErrorMessage = "Please select Database Language.";
                return View();
            }
            // Validate selected Database Language
            if (!dbLanguages.Any(x => x.DBID == DatabaseLanguageId))
            {
                ViewBag.IPAddress = IPaddress;
                ViewBag.ErrorMessage = "Invalid Database Language.";
                return View();
            }



            var ip = _IHome.GetIPAddress(IPaddress, DatabaseLanguageId);

            if (ip == null)
            {
                ViewBag.ErrorMessage = "Invalid IP Address.";
                return View();
            }

            List<string> errorMessages;

            var dbList = _IHome.GetListOfDatabaseNames(
                IPaddress,
                DatabaseLanguageId,
                out errorMessages);
            ViewBag.IPAddress = IPaddress;

            if (dbList == null || !dbList.Any())
            {
                ViewBag.ErrorMessage = errorMessages != null && errorMessages.Any()
                    ? string.Join(", ", errorMessages)
                    : "No databases found.";

                return View();
            }

            ViewBag.DatabaseNameList = new SelectList(dbList);

            return View();
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
            [RoleAuthorize("User")]

        public ActionResult GetListOfDatabaseNames(string IPAddress, string DatabaseLanguageId)
        {
            try
            {


                ViewBag.DatabaseNameList = null;

                ViewBag.SIDList = null;
                // Session Validation
                if (Session["EmployeeCode"] == null)
                    return RedirectToAction("Logout", "Login");

                var dbLanguages = _IHome.GetDatabaseLanguages();

                ViewBag.DatabaseLanguageList = dbLanguages.Select(x => new SelectListItem
                {
                    Value = x.DBID,
                    Text = x.DBLANGUAGE,
                    Selected = (x.DBID == DatabaseLanguageId)
                }).ToList();

                // Trim Inputs
                IPAddress = (IPAddress ?? string.Empty).Trim();
                DatabaseLanguageId = (DatabaseLanguageId ?? string.Empty).Trim();

                // Required Validation
                if (string.IsNullOrWhiteSpace(IPAddress))
                {
                    ViewBag.IPAddress = IPAddress;
                    ViewBag.ErrorMessage = "Please select IP Address.";
                    return View("Index");
                }

                if (string.IsNullOrWhiteSpace(DatabaseLanguageId))
                {
                    ViewBag.IPAddress = IPAddress;
                    ViewBag.ErrorMessage = "Please select Database Language.";
                    return View("Index");
                }

                // Validate selected Database Language
                if (!dbLanguages.Any(x => x.DBID == DatabaseLanguageId))
                {
                    ViewBag.IPAddress = IPAddress;
                    ViewBag.ErrorMessage = "Invalid Database Language.";
                    return View();
                }

                // HTML / Script Validation
                if (ContainsMaliciousInput(IPAddress) ||
                    ContainsMaliciousInput(DatabaseLanguageId))
                {
                    ViewBag.IPAddress = IPAddress;
                    ViewBag.ErrorMessage = "Invalid request detected.";
                    return View("Index");
                }

                // Get Database List
                List<string> errorMessages;

                var result = _IHome.GetListOfDatabaseNames(
                    IPAddress,
                    DatabaseLanguageId,
                    out errorMessages);

                if (result != null && result.Any())
                {
                    ViewBag.DatabaseNameList = new SelectList(result);
                }
                else
                {
                    ViewBag.IPAddress = IPAddress;
                    ViewBag.DatabaseNameList = new SelectList(Enumerable.Empty<string>());

                    ViewBag.ErrorMessage = (errorMessages != null && errorMessages.Any())
                        ? string.Join("<br/>", errorMessages)
                        : "No database found.";
                }
                ViewBag.IPAddress = IPAddress;
                return View("Index");
            }
            catch (Exception)
            {
                ViewBag.ErrorMessage = "An unexpected error occurred.";

                ViewBag.DatabaseLanguageList = new List<SelectListItem>();
                ViewBag.DatabaseNameList = new SelectList(Enumerable.Empty<string>());

                return View("Index");
            }
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
            [RoleAuthorize("User")]

        public JsonResult GetDatabaseDetails(string IPAddress, string DatabaseName, string DatabaseLanguageId)
        {
            string controllerName = GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            try
            {
                // Session Validation
                if (Session["EmployeeCode"] == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Session expired. Please login again.",
                        showSID = false,
                        showButtons = false,
                        sidList = new List<string>()
                    });
                }

                if (Session["DatabaseLanguage"] == null ||
       string.IsNullOrWhiteSpace(Session["DatabaseLanguage"].ToString()))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Session expired or no database language assigned.",
                        showSID = false,
                        showButtons = false,
                        sidList = new List<string>()
                    });
                }





                var dbLanguages = _IHome.GetDatabaseLanguages();
                // User Permission
                if (!dbLanguages.Any(x => x.DBID == DatabaseLanguageId))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Invalid Database Language.",
                        showSID = false,
                        showButtons = false,
                        sidList = new List<string>()
                    });
                }


                // Trim Inputs
                IPAddress = (IPAddress ?? string.Empty).Trim();
                DatabaseName = (DatabaseName ?? string.Empty).Trim();
                DatabaseLanguageId = (DatabaseLanguageId ?? string.Empty).Trim();

                // Required Validation
                if (string.IsNullOrWhiteSpace(IPAddress))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Please select IP Address.",
                        showSID = false,
                        showButtons = false,
                        sidList = new List<string>()
                    });
                }

                if (string.IsNullOrWhiteSpace(DatabaseName))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Please select Database Name.",
                        showSID = false,
                        showButtons = false,
                        sidList = new List<string>()
                    });
                }

                if (string.IsNullOrWhiteSpace(DatabaseLanguageId))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Please select Database Language.",
                        showSID = false,
                        showButtons = false,
                        sidList = new List<string>()
                    });
                }



                // HTML / Script Validation
                if (ContainsMaliciousInput(IPAddress) ||
                    ContainsMaliciousInput(DatabaseName) ||
                    ContainsMaliciousInput(DatabaseLanguageId))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Invalid request detected.",
                        showSID = false,
                        showButtons = false,
                        sidList = new List<string>()
                    });
                }

                List<string> errorMessages = new List<string>();
                List<string> sidList = new List<string>();

                if (DatabaseLanguageId == "1")
                {
                    sidList = _IHome.GetListOfSID(
                        IPAddress,
                        DatabaseName,
                        out errorMessages);

                    ViewBag.SIDList = sidList;
                }
                else
                {
                    ViewBag.SIDList = null;
                }

                bool isOracle = dbLanguages.Any(x =>
                    x.DBID.ToString() == DatabaseLanguageId &&
                    x.DBLANGUAGE.Equals("Oracle", StringComparison.OrdinalIgnoreCase));

                return Json(new
                {
                    success = true,
                    showSID = isOracle,
                    showButtons = true,
                    sidList = sidList,
                    errorMessages = errorMessages
                });


            }
            catch (Exception ex)
            {
                Logger.LogErrorForModel(controllerName, methodName, ex);

                return Json(new
                {
                    success = false,
                    message = "Unable to load database details.",
                    showSID = false,
                    showButtons = false,
                    sidList = new List<string>()
                });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
            [RoleAuthorize("User")]

        public JsonResult TestConnection(string ipAddressId, string dbName, string sid, string dbLanguage)
        {
            try
            {
                // Session Validation
                if (Session["EmployeeCode"] == null)
                {
                    return Json(new
                    {
                        status = "Error",
                        message = "Session expired. Please login again."
                    });
                }

                // User Database Language Permission
                var dbLanguages = _IHome.GetDatabaseLanguages();

                ViewBag.DatabaseLanguageList = dbLanguages.Select(x => new SelectListItem
                {
                    Value = x.DBID,
                    Text = x.DBLANGUAGE,
                    Selected = (x.DBID == dbLanguage)
                }).ToList();

                // Trim Input
                ipAddressId = (ipAddressId ?? string.Empty).Trim();
                dbName = (dbName ?? string.Empty).Trim();
                sid = (sid ?? string.Empty).Trim();
                dbLanguage = (dbLanguage ?? string.Empty).Trim();

                // Required Validation
                if (string.IsNullOrWhiteSpace(ipAddressId))
                    return Json(new { status = "Error", message = "Please select IP Address." });

                if (string.IsNullOrWhiteSpace(dbName))
                    return Json(new { status = "Error", message = "Please select Database Name." });

                if (string.IsNullOrWhiteSpace(dbLanguage))
                    return Json(new { status = "Error", message = "Please select Database Language." });

                // Validate selected Database Language
                if (!dbLanguages.Any(x => x.DBID == dbLanguage))
                {
                    return Json(new
                    {
                        status = "Error",
                        message = "Invalid Database Language."
                    });
                }

                // Oracle SID Validation
                bool isOracle = dbLanguages.Any(x =>
                    x.DBID == dbLanguage &&
                    x.DBLANGUAGE.Equals("Oracle", StringComparison.OrdinalIgnoreCase));

                if (isOracle && string.IsNullOrWhiteSpace(sid))
                {
                    return Json(new
                    {
                        status = "Error",
                        message = "Please select SID."
                    });
                }

                // Security Validation
                if (ContainsMaliciousInput(ipAddressId) ||
                    ContainsMaliciousInput(dbName) ||
                    ContainsMaliciousInput(sid) ||
                    ContainsMaliciousInput(dbLanguage))
                {
                    return Json(new
                    {
                        status = "Error",
                        message = "Invalid request detected."
                    });
                }

                // Test Connection
                string result = _IHome.CheckConnection(ipAddressId, dbName, sid, dbLanguage);

                if (string.IsNullOrWhiteSpace(result))
                {
                    return Json(new
                    {
                        status = "Error",
                        message = "Connection test failed."
                    });
                }

                string status = "Error";
                string message = "Unknown error occurred.";

                int separatorIndex = result.IndexOf('|');

                if (separatorIndex >= 0)
                {
                    status = result.Substring(0, separatorIndex).Trim();
                    message = result.Substring(separatorIndex + 1).Trim();
                }
                else
                {
                    message = result.Trim();
                }

                return Json(new
                {
                    status = status,
                    message = message
                });

            }
            catch (Exception ex)
            {
                Logger.LogErrorForModel(nameof(HomeController), nameof(TestConnection), ex);

                return Json(new
                {
                    status = "Error",
                    message = ex.GetBaseException().Message
                });
            }
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
            [RoleAuthorize("User")]

        public JsonResult CreateConnection(string ipAddressId, string dbName, string sid, string dbLanguage)
        {
            try
            {
                // Session Validation
                if (Session["EmployeeCode"] == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Session expired. Please login again."
                    });
                }

                // User Database Language Permission
                var dbLanguages = _IHome.GetDatabaseLanguages();

                ViewBag.DatabaseLanguageList = dbLanguages.Select(x => new SelectListItem
                {
                    Value = x.DBID,
                    Text = x.DBLANGUAGE,
                    Selected = (x.DBID == dbLanguage)
                }).ToList();

                // Trim Inputs
                ipAddressId = (ipAddressId ?? string.Empty).Trim();
                dbName = (dbName ?? string.Empty).Trim();
                sid = (sid ?? string.Empty).Trim();
                dbLanguage = (dbLanguage ?? string.Empty).Trim();

                // Required Validation
                if (string.IsNullOrWhiteSpace(ipAddressId))
                    return Json(new { success = false, message = "Please select IP Address." });

                if (string.IsNullOrWhiteSpace(dbName))
                    return Json(new { success = false, message = "Please select Database Name." });

                if (string.IsNullOrWhiteSpace(dbLanguage))
                    return Json(new { success = false, message = "Please select Database Language." });

                // Validate selected Database Language
                if (!dbLanguages.Any(x => x.DBID == dbLanguage))
                {
                    return Json(new
                    {
                        status = "Error",
                        message = "Invalid Database Language."
                    });
                }
                // Oracle SID Validation
                bool isOracle = dbLanguages.Any(x =>
    x.DBID == dbLanguage &&
    x.DBLANGUAGE.Equals("Oracle", StringComparison.OrdinalIgnoreCase));

                if (isOracle && string.IsNullOrWhiteSpace(sid))
                {
                    return Json(new
                    {
                        status = "Error",
                        message = "Please select SID."
                    });
                }

                // Security Validation
                if (ContainsMaliciousInput(ipAddressId) ||
                    ContainsMaliciousInput(dbName) ||
                    ContainsMaliciousInput(sid) ||
                    ContainsMaliciousInput(dbLanguage))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Invalid request detected."
                    });
                }

                // Clear Previous Session
                Session["QueryLogs"] = null;
                Session["TransactionManager"] = null;

                // Test Connection
                string result = _IHome.CheckConnection(ipAddressId, dbName, sid, dbLanguage);

                if (string.IsNullOrWhiteSpace(result))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Connection test failed."
                    });
                }

                string[] parts = result.Split(new[] { '|' }, 2);

                string status = parts[0].Trim();
                string message = parts.Length > 1 ? parts[1].Trim() : "Unknown error.";

                if (!status.Equals("Success", StringComparison.OrdinalIgnoreCase))
                {
                    return Json(new
                    {
                        success = false,
                        message = message
                    });
                }

                // Store Session Values
                Session["IPAddressId"] = ipAddressId;
                Session["DatabaseName"] = dbName;
                Session["SID"] = sid;
                Session["DatabaseLanguage"] = dbLanguage;

                // Verify Session
                if (Session["IPAddressId"] == null ||
                    Session["DatabaseName"] == null ||
                    Session["SID"] == null ||
                    Session["DatabaseLanguage"] == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Unable to create session. Please try again."
                    });
                }

                return Json(new
                {
                    success = true,
                    message = "Connection successful.",
                    redirectUrl = Url.Action("Listoracle", "DBConfiguration")
                });
            }
            catch (Exception ex)
            {
                Logger.LogErrorForModel(nameof(HomeController), nameof(CreateConnection), ex);

                return Json(new
                {
                    success = false,
                    message = ex.GetBaseException().Message
                });
            }
        }


        private static readonly Regex InvalidInputRegex = new Regex(
            @"<[^>]+>|<script|</script>|javascript:|vbscript:|onload=|onerror=|onclick=|onmouseover=",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private bool ContainsMaliciousInput(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return false;

            return InvalidInputRegex.IsMatch(input.Trim());
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        [RoleAuthorize("User")]
        public JsonResult ClearDatabaseList()
        {


            ViewBag.DatabaseNameList = null;

            ViewBag.SIDList = null;
            ViewData.Clear();


            Session["IPAddressId"] = null;
            Session["DatabaseName"] = null;
            Session["SID"] = null;
            Session["QueryLogs"] = null;
            Session["TransactionManager"] = null;

            return Json(new
            {
                success = true,
                redirectUrl = Url.Action("Index", "Home")
            });
        }





        public class Select2Item
        {
            public string id { get; set; }
            public string text { get; set; }
        }


        [HttpGet]
            [RoleAuthorize("User")]

        public JsonResult GetServerDataSuggestions(string term, string dbLanguage)
        {
            var response = new List<Select2Item>();

            string searchTerm = (term ?? string.Empty).Trim();
            dbLanguage = (dbLanguage ?? string.Empty).Trim();

            using (var conn = new OracleConnection(OracleConnStr))
            {
                conn.Open();

                const string fetchSql = @"
            SELECT DISTINCT IP
            FROM MASTERDATABASE
            WHERE LOWER(TRIM(DBLANGUAGE)) = LOWER(TRIM(:dbLanguage))
              AND (
                    LOWER(TRIM(IP)) LIKE '%' || LOWER(TRIM(:term)) || '%'
                 OR LOWER(TRIM(APP_CODE)) LIKE '%' || LOWER(TRIM(:term)) || '%'
                 OR LOWER(TRIM(APP_NAME)) LIKE '%' || LOWER(TRIM(:term)) || '%'
              )
            ORDER BY IP";

                using (var cmd = new OracleCommand(fetchSql, conn))
                {
                    cmd.Parameters.Add("dbLanguage", OracleDbType.Varchar2).Value = dbLanguage;
                    cmd.Parameters.Add("term", OracleDbType.Varchar2).Value = searchTerm;

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            response.Add(new Select2Item
                            {
                                id = reader["IP"].ToString(),
                                text = reader["IP"].ToString()
                            });
                        }
                    }
                }
            }

            return Json(new { items = response }, JsonRequestBehavior.AllowGet);
        }

        public ActionResult DownTime()
        {
            return View();
        }


    }
}
