using Concrete;
using Interfaces;
using Models;
using Newtonsoft.Json;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Entity;
using System.Dynamic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Mvc;



namespace ClaimsLive.Controllers
{
    [RoleAuthorize("Admin")]
    public class DatabaseController : Controller
    {
        // GET: Employee

        private IDatabase _Idatabase = new DatabaseConcrete();








        [RoleAuthorize("Admin")]
        public ActionResult Index()
        {

            if (Session["EmployeeCode"] == null)
            {
                return RedirectToAction("LoggedOut", new { status = "SESSION_EXPIRED" });
            }

            return View();
        }



        [HttpGet]
        public ActionResult DBDatabase()
        {
            if (Session["EmployeeCode"] == null)
            {
                return RedirectToAction("LoggedOut", new { status = "SESSION_EXPIRED" });
            }


            return View();
        }

        [HttpGet]
        public JsonResult BindDBDatabaseOracle()
        {
            try
            {

                // Check if the session has expired
                if (Session["Employeecode"] == null)
                {
                    // Return a JSON response indicating session has expired
                    return Json(new { statuss = "SessionExpired" }, JsonRequestBehavior.AllowGet);
                }
                DataTable res = _Idatabase.BindDBDatabaseGridOracle();
                TempData["Grid"] = res;

                List<string[]> _ListColumn = new List<string[]>();

                foreach (DataColumn col in res.Columns)
                {
                    _ListColumn.Add(new string[]
                    {
                col.ColumnName,
                col.DataType.Name
                    });
                }

                var list = JsonConvert.SerializeObject(_ListColumn,
                    Formatting.None,
                    new JsonSerializerSettings()
                    {
                        ReferenceLoopHandling = ReferenceLoopHandling.Ignore
                    });

                var jsonResult = Json(list, JsonRequestBehavior.AllowGet);
                jsonResult.MaxJsonLength = int.MaxValue;

                return jsonResult;
            }
            catch (Exception)
            {
                throw;
            }
        }


        [HttpPost]
        public JsonResult BindDBDatabaseGridOracle()
        {
            try
            {
                string search = Request.Form["search[value]"];
                int draw = Convert.ToInt32(Request.Form["draw"]);
                int startRec = Convert.ToInt32(Request.Form["start"]);
                int pageSize = Convert.ToInt32(Request.Form["length"]);
                string order = Request.Form["order[0][column]"];
                string orderDir = Request.Form["order[0][dir]"];

                TempData.Keep();

                DataTable res = _Idatabase.BindDBDatabaseGridOracle();
                int totalRecords = res.Rows.Count;

                DataTable dt = res.Copy();

                if (!string.IsNullOrWhiteSpace(search))
                {
                    dt = SearchInAllColums(res, search, StringComparison.OrdinalIgnoreCase);
                }

                string sortColumn = dt.Columns[Convert.ToInt32(order) / 2].ColumnName + " " + orderDir;
                dt.DefaultView.Sort = sortColumn;
                dt = dt.DefaultView.ToTable();

                int recFilter = dt.Rows.Count;
                TempData["Grid"] = dt;

                List<Field> fieldList =  new List<Field>();

                foreach (DataColumn col in dt.Columns)
                {
                    fieldList.Add(new Field(col.ColumnName, col.DataType));
                }

                List<dynamic> listData = new List<dynamic>();

                foreach (DataRow dr in dt.Rows)
                {
                    dynamic row = new ExpandoObject();

                    foreach (Field field in fieldList)
                    {
                        ((IDictionary<string, object>)row)[field.FieldName] =
                            dr[field.FieldName] == DBNull.Value
                            ? ""
                            : dr[field.FieldName].ToString();
                    }

                    listData.Add(row);
                }

                if (pageSize != -1)
                {
                    listData = listData.Skip(startRec).Take(pageSize).ToList();
                }

                var list = JsonConvert.SerializeObject(
                    listData,
                    Formatting.None,
                    new JsonSerializerSettings()
                    {
                        ReferenceLoopHandling = ReferenceLoopHandling.Ignore
                    });

                var jsonResult = Json(new
                {
                    draw = draw,
                    recordsTotal = totalRecords,
                    recordsFiltered = recFilter,
                    data = list
                }, JsonRequestBehavior.AllowGet);

                jsonResult.MaxJsonLength = int.MaxValue;

                return jsonResult;
            }
            catch (Exception)
            {
                throw;
            }
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult SaveOrUpdateDatabase(DatabaseLanguage model)
        {
            try
            {
                // ================= SESSION VALIDATION =================
                if (Session["Employeecode"] == null)
                {
                    return Json(new
                    {
                        status = "SESSION_EXPIRED",
                        message = "Your session has expired. Please login again."
                    });
                }

                // ================= MODEL VALIDATION =================
                if (model == null)
                {
                    return Json(new
                    {
                        status = "VALIDATION_ERROR",
                        message = "Invalid request."
                    });
                }

                // ================= DATABASE LANGUAGE =================
                if (string.IsNullOrWhiteSpace(model.DBLANGUAGE))
                {
                    return Json(new
                    {
                        status = "VALIDATION_ERROR",
                        message = "Database Language is required."
                    });
                }

                model.DBLANGUAGE = model.DBLANGUAGE.Trim();

                if (model.DBLANGUAGE.Length > 100)
                {
                    return Json(new
                    {
                        status = "VALIDATION_ERROR",
                        message = "Database Language cannot exceed 100 characters."
                    });
                }

                // SQL Injection Validation
                if (Regex.IsMatch(model.DBLANGUAGE,
                    @"(\b(SELECT|INSERT|UPDATE|DELETE|DROP|ALTER|CREATE|TRUNCATE|EXEC|EXECUTE|UNION|SCRIPT)\b|--|;|/\*|\*/)",
                    RegexOptions.IgnoreCase))
                {
                    return Json(new
                    {
                        status = "VALIDATION_ERROR",
                        message = "Invalid Database Language."
                    });
                }
                if (Regex.IsMatch(model.Status,
                    @"(\b(SELECT|INSERT|UPDATE|DELETE|DROP|ALTER|CREATE|TRUNCATE|EXEC|EXECUTE|UNION|SCRIPT)\b|--|;|/\*|\*/)",
                    RegexOptions.IgnoreCase))
                {
                    return Json(new
                    {
                        status = "VALIDATION_ERROR",
                        message = "Invalid Database Language."
                    });
                }

                // HTML Injection
                if (Regex.IsMatch(model.DBLANGUAGE, "<.*?>"))
                {
                    return Json(new
                    {
                        status = "VALIDATION_ERROR",
                        message = "HTML tags are not allowed."
                    });
                }

                // Special Character Validation
                if (!Regex.IsMatch(model.DBLANGUAGE, @"^[A-Za-z0-9\s\.\+\#\-]+$"))
                {
                    return Json(new
                    {
                        status = "VALIDATION_ERROR",
                        message = "Database Language contains invalid characters."
                    });
                }

                // ================= STATUS =================
                if (string.IsNullOrWhiteSpace(model.Status))
                {
                    return Json(new
                    {
                        status = "VALIDATION_ERROR",
                        message = "Please select Status."
                    });
                }

                model.Status = model.Status.Trim();

                if (model.Status != "1" && model.Status != "0")
                {
                    return Json(new
                    {
                        status = "VALIDATION_ERROR",
                        message = "Invalid Status."
                    });
                }

                // ================= ACTION TYPE =================
                if (string.IsNullOrWhiteSpace(model.ActionType))
                {
                    return Json(new
                    {
                        status = "VALIDATION_ERROR",
                        message = "Action Type is required."
                    });
                }

                model.ActionType = model.ActionType.Trim().ToUpper();

                if (model.ActionType != "INSERT" &&
                    model.ActionType != "UPDATE")
                {
                    return Json(new
                    {
                        status = "VALIDATION_ERROR",
                        message = "Invalid Action Type."
                    });
                }

                // ================= DBID =================
                int dbId = 0;

                if (model.ActionType == "UPDATE")
                {
                    if (!int.TryParse(model.DBID, out dbId) || dbId <= 0)
                    {
                        return Json(new
                        {
                            status = "VALIDATION_ERROR",
                            message = "Invalid Database ID."
                        });
                    }
                }

                // ================= SAVE =================
                string user = Session["Employeecode"].ToString();

                string result = _Idatabase.SaveDBDatabase(
                                    dbId,
                                    model.DBLANGUAGE,
                                    model.Status,
                                    user,
                                    model.ActionType);

                bool success =
                    result.Equals("Database language has been created successfully.", StringComparison.OrdinalIgnoreCase) ||
                    result.Equals("Database language has been updated successfully.", StringComparison.OrdinalIgnoreCase);

                // ================= AUDIT =================
                if (success)
                {
                    try
                    {
                        string role = Session["Role"] != null
                                        ? Session["Role"].ToString()
                                        : string.Empty;

                        SaveUserAudit(
                            user,                                       // Employee Code
                            role,                                               // Role
                            dbId.ToString(),                                    // Database Language ID
                            "Database Language Master",                         // Module Name
                            model.ActionType,                                   // INSERT / UPDATE
                         $"{model.ActionType} Database Language : {model.DBLANGUAGE}, Database Language ID : {dbId}",
                            result                                              // Status

                        );
                    }
                    catch (Exception ex)
                    {
                        // Audit failure should not stop the main operation

                        Logger.LogErrorForModel(
                     nameof(DatabaseController),
                     "SaveOrUpdateDatabase_SaveUserAudit",
                     ex);


                       
                    }
                }
                return Json(new
                {
                    status = success ? "SUCCESS" : "ERROR",
                    message = result
                });
            }
            catch (Exception ex)
            {
                Logger.LogErrorForModel(
                    GetType().Name,
                    nameof(SaveOrUpdateDatabase),
                    ex);

                return Json(new
                {
                    status = "ERROR",
                    message = "An unexpected error occurred while processing your request."
                });
            }
        }








        //-------------------------------------ChnagePassword----------------------------------------


       
        [RoleAuthorize("NONACTION")]
        public ActionResult ChangePassword()
        {

            if (Session["EmployeeCode"] == null)
            {
                return RedirectToAction("LoggedOut", new { status = "SESSION_EXPIRED" });
            }
            var dbLanguages = _Idatabase.GetDatabaseLanguages();

            ViewBag.DatabaseLanguageList = dbLanguages.Select((x, index) => new SelectListItem
            {
                Value = x.DBID,
                Text = x.DBLANGUAGE,
                Selected = index == 0
            }).ToList();


            return View();
        }

        private void SetList(IEnumerable<Oracle_IPAddress> Oracle_IPAddress)
        {
            ViewBag.List = new SelectList(Oracle_IPAddress, "IPADDRESSID", "IPADDRESSNO");
        }


        public DataTable SearchInAllColums(DataTable table, string keyword, StringComparison comparison)
        {
            if (keyword.Equals(""))
            {
                return table;
            }
            DataRow[] filteredRows = table.Rows
                   .Cast<DataRow>()
                   .Where(r => r.ItemArray.Any(
                   c => c.ToString().IndexOf(keyword, comparison) >= 0))
                   .ToArray();

            if (filteredRows.Length == 0)
            {
                DataTable dtTemp = table.Clone();
                dtTemp.Clear();
                return dtTemp;
            }
            else
            {
                return filteredRows.CopyToDataTable();
            }
        }


        [HttpGet]
        [RoleAuthorize("NONACTION")]
        public JsonResult Bind()
        {
            try
            {



                DataTable res = _Idatabase.BindGrid();
                TempData["Grid"] = res;

                List<string[]> _ListColumn = new List<string[]>();

                foreach (DataColumn col in res.Columns)
                {
                    _ListColumn.Add(new string[]
                    {
                        col.ColumnName.ToString(),
                        col.DataType.Name.ToString()
                    });
                }

                var list = JsonConvert.SerializeObject(_ListColumn,
                   Formatting.None,
                   new JsonSerializerSettings()
                   {
                       ReferenceLoopHandling = ReferenceLoopHandling.Ignore
                   });

                var jsonResult = Json(list, JsonRequestBehavior.AllowGet);
                jsonResult.MaxJsonLength = int.MaxValue;
                return jsonResult;

            }
            catch (Exception ex)
            {
                throw ex;
            }
        }


        [HttpPost]
        [RoleAuthorize("NONACTION")]
        public JsonResult BindGrid()
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            try
            {

                string search = Request.Form["search[value]"];
                int draw = Convert.ToInt32(Request.Form["draw"]);
                int startRec = Convert.ToInt32(Request.Form["start"]);
                int pageSize = Convert.ToInt32(Request.Form["length"]);
                string order = Request.Form["order[0][column]"];
                string orderDir = Request.Form["order[0][dir]"];

                TempData.Keep();

                DataTable res = _Idatabase.BindGrid();
                int totalRecords = res.Rows.Count;

                DataTable dt = new DataTable();
                dt = res;

                if (!search.Equals(""))
                {
                    dt = SearchInAllColums(res, search, StringComparison.OrdinalIgnoreCase);
                }

                string sortColumn = dt.Columns[Convert.ToInt32(order) / 2].ColumnName + " " + orderDir;
                dt.DefaultView.Sort = sortColumn;
                dt = dt.DefaultView.ToTable();

                int recFilter = dt.Rows.Count;
                TempData["Grid"] = dt;

                List<Field> _FieldListColumn = new List<Field>();
                foreach (DataColumn col in dt.Columns)
                {
                    _FieldListColumn.Add(new Field(col.ColumnName.ToString(), col.DataType));
                }
                ;

                dynamic _ListData = new List<dynamic>();
                foreach (DataRow dr in dt.Rows)
                {
                    dynamic row = new ExpandoObject();
                    foreach (var li in _FieldListColumn)
                    {
                        ((IDictionary<String, object>)row)[li.FieldName] = dr[li.FieldName].ToString();
                    }
                    _ListData.Add(row);
                }

                var list = JsonConvert.SerializeObject(((List<dynamic>)_ListData).Skip(startRec).Take(pageSize),
                    Formatting.None,
                    new JsonSerializerSettings()
                    {
                        ReferenceLoopHandling = ReferenceLoopHandling.Ignore
                    });

                var jsonResult = this.Json(new
                {
                    draw = Convert.ToInt32(draw),
                    recordsTotal = totalRecords,
                    recordsFiltered = recFilter,
                    data = list
                }, JsonRequestBehavior.AllowGet);

                jsonResult.MaxJsonLength = Int32.MaxValue;
                return jsonResult;
            }
            catch (Exception ex)
            {
                // Log the error
                Logger.LogErrorForModel(controllerName, methodName, ex);

                // Rethrow or handle as needed (throwing the exception again for now)
                throw ex;
            }
        }


        private bool ContainsMaliciousInput(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return false;

            string decodedInput = HttpUtility.UrlDecode(input);
            decodedInput = decodedInput.ToLower();

            //    string[] blockedPatterns =
            //    {
            //"<script", "</script>",  "<img",    "<iframe",   "javascript:",  "onerror=",   "onload=",  "onclick=", "alert(",    "document.cookie",    "eval("
            //     };


            string[] blockedPatterns =
    {
   "<script",    "</script>",   "<img", "<iframe",  "javascript:", "onerror=", "onload=", "onclick=", "alert(",  "document.cookie", "eval(", "http://", "https://",  "www."
   };

            foreach (var pattern in blockedPatterns)
            {
                if (decodedInput.Contains(pattern))
                    return true;
            }

            return false;
        }


        private bool IsSafeInput(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return true;

            string decoded = HttpUtility.UrlDecode(input);

            string pattern = @"(<[^>]+>|javascript:|on\w+\s*=|alert\s*\(|eval\s*\()";

            return !Regex.IsMatch(decoded, pattern, RegexOptions.IgnoreCase);
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        [RoleAuthorize("NONACTION")]
        public JsonResult SavePassword(string ID, string dbLanguageId, string password, string status, string actionType)
        {
            try
            {
                // ===========================
                // Session Validation
                // ===========================
                string employeeCode = Convert.ToString(Session["EmployeeCode"]);

                if (string.IsNullOrWhiteSpace(employeeCode))
                {
                    return Json(new
                    {
                        status = "SESSION_EXPIRED",
                        message = "Session expired. Please login again."
                    });
                }

                // ===========================
                // Input Validation
                // ===========================
                if (string.IsNullOrWhiteSpace(dbLanguageId))
                {
                    return Json(new
                    {
                        status = "VALIDATION_ERROR",
                        message = "Please select Database Language."
                    });
                }

                if (string.IsNullOrWhiteSpace(password))
                {
                    return Json(new
                    {
                        status = "VALIDATION_ERROR",
                        message = "Password is required."
                    });
                }

                if (string.IsNullOrWhiteSpace(status))
                {
                    return Json(new
                    {
                        status = "VALIDATION_ERROR",
                        message = "Please select Status."
                    });
                }

                // ===========================
                // XSS Validation
                // ===========================
                string pattern = @"<[^>]+>|javascript:|vbscript:|data:text/html|onerror\s*=|onload\s*=|onclick\s*=|onmouseover\s*=|onmouseout\s*=|onmouseenter\s*=|onmouseleave\s*=|onfocus\s*=|onblur\s*=|onchange\s*=|onsubmit\s*=|onreset\s*=|onkeydown\s*=|onkeypress\s*=|onkeyup\s*=|onmousedown\s*=|onmouseup\s*=|onmousemove\s*=|onwheel\s*=|ondblclick\s*=|oncontextmenu\s*=|alert\s*\(|confirm\s*\(|prompt\s*\(|eval\s*\(|document\.cookie|document\.write|window\.location|window\.open|innerHTML|outerHTML";

                if (Regex.IsMatch(password, pattern, RegexOptions.IgnoreCase))
                {
                    return Json(new
                    {
                        status = "ERROR",
                        message = "Invalid input detected."
                    });
                }

                if (ContainsMaliciousInput(password))
                {
                    return Json(new
                    {
                        status = "ERROR",
                        message = "Potentially dangerous input detected."
                    });
                }

                if (!IsSafeInput(password))
                {
                    return Json(new
                    {
                        status = "ERROR",
                        message = "Malicious input blocked."
                    });
                }

                // ===========================
                // Password Policy
                // ===========================
                //if (password.Length < 8 || password.Length > 15)
                //{
                //    return Json(new
                //    {
                //        status = "VALIDATION_ERROR",
                //        message = "Password must be between 8 and 15 characters."
                //    });
                //}

                //if (!Regex.IsMatch(password,
                //    @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*#?&])[A-Za-z\d@$!%*#?&]{8,15}$"))
                //{
                //    return Json(new
                //    {
                //        status = "VALIDATION_ERROR",
                //        message = "Password must contain at least one uppercase letter, one lowercase letter, one number and one special character."
                //    });
                //}

                // ===========================
                // Scheduler Validation
                // ===========================
                string srStatus = _Idatabase.CheckSRStatus();

                if (srStatus == "SR")
                {
                    return Json(new
                    {
                        status = "BLOCKED",
                        message = "Admin cannot change password while Query SR is running."
                    });
                }

                if (actionType != "INSERT" && actionType != "UPDATE")
                {
                    return Json(new
                    {
                        status = "VALIDATION_ERROR",
                        message = "Invalid Action Type."
                    });
                }
                // ===========================
                // Encrypt Password
                // ===========================
                string encryptedPassword = SecurityHelper.Encrypt(password);



                // ===========================
                // Save Password
                // ===========================

                dbLanguageId = dbLanguageId?.Trim();
                ID = ID?.Trim();
                encryptedPassword = encryptedPassword?.Trim();
                status = status?.Trim();
                employeeCode = employeeCode?.Trim();
                actionType = actionType?.Trim();

                string result = _Idatabase.SavePassword(
                    ID,
                       dbLanguageId,
                       encryptedPassword,
                       status,
                       employeeCode,
                       actionType);

                string[] response = result.Split('|');


                // ===========================
                // Save Audit
                // ===========================
                if (response.Length > 0 &&
                    response[0].Equals("SUCCESS", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        string role = Session["Role"] != null
                            ? Session["Role"].ToString()
                            : string.Empty;



                        SaveUserAudit(
                            employeeCode,
                            role,
                            dbLanguageId,
                            "Database Password Master",
                            actionType,
                            $"{(actionType == "INSERT" ? "Added" : "Updated")} Database Password - " +
                            $"Database Language ID: {dbLanguageId}, " +
                            $"Status: {(status == "1" ? "Active" : "Inactive")}",
                            result

                        );






                    }
                    catch (Exception ex)
                    {
                        // Audit failure should not affect password save
                        Logger.LogErrorForModel(
                            nameof(DatabaseController),
                            "SavePassword_SaveUserAudit",
                          ex);

                    }
                }

                return Json(new
                {
                    status = response[0],
                    message = response.Length > 1 ? response[1] : ""
                });



            }
            catch (Exception ex)
            {
                return Json(new
                {
                    status = "ERROR",
                    message = ex.Message
                });
            }
        }





        public string Status_Update()
        {
            try
            {
                string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

                using (OracleConnection conn = new OracleConnection(connectionString))
                {
                    conn.Open();

                    // 🔴 CHECK RECORD EXISTS
                    using (OracleCommand checkCmd = new OracleCommand("SELECT COUNT(*) FROM DB_PASSWORD", conn))
                    {
                        int count = Convert.ToInt32(checkCmd.ExecuteScalar());

                        if (count == 0)
                        {
                            return "FIRST_INSERT";
                        }
                    }

                    // 🔥 TRANSACTION START
                    using (OracleTransaction trans = conn.BeginTransaction())
                    {
                        try
                        {
                            using (OracleCommand cmd = new OracleCommand("UPDATE DB_PASSWORD SET STATUS = '0' WHERE ROWNUM = 1", conn))
                            {
                                cmd.Transaction = trans;
                                cmd.CommandType = CommandType.Text;

                                int rowsAffected = cmd.ExecuteNonQuery();

                                if (rowsAffected > 0)
                                {
                                    trans.Commit(); // ✅ COMMIT
                                    return "UPDATED";
                                }
                                else
                                {
                                    trans.Rollback(); // ❌ ROLLBACK
                                    return "NO_RECORD_FOUND";
                                }
                            }
                        }
                        catch (Exception)
                        {
                            trans.Rollback(); // ❌ ERROR → ROLLBACK
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return "ERROR: " + ex.Message;
            }
        }


        [HttpGet]
        [RoleAuthorize("NONACTION")]
        public JsonResult GetPassword(int id)
        {
            try
            {
                string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

                using (OracleConnection conn = new OracleConnection(connectionString))
                {
                    conn.Open();

                    string query = @"
                SELECT ID,
                       DB_LANGUAGE_ID,
                       DB_PASSWORD_VALUE,
                       STATUS
                FROM DB_PASSWORD
                WHERE ID = :P_ID";

                    using (OracleCommand cmd = new OracleCommand(query, conn))
                    {
                        cmd.Parameters.Add("P_ID", OracleDbType.Int32).Value = id;

                        using (OracleDataReader dr = cmd.ExecuteReader())
                        {
                            if (dr.Read())
                            {
                                string encryptedPassword = Convert.ToString(dr["DB_PASSWORD_VALUE"]);
                                string decryptedPassword = SecurityHelper.SafeDecrypt(encryptedPassword);

                                return Json(new
                                {
                                    status = "SUCCESS",
                                    id = Convert.ToInt32(dr["ID"]),
                                    dbLanguageId = Convert.ToString(dr["DB_LANGUAGE_ID"]),
                                    password = decryptedPassword,
                                    passwordStatus = Convert.ToString(dr["STATUS"])
                                }, JsonRequestBehavior.AllowGet);
                            }
                        }
                    }
                }

                return Json(new
                {
                    status = "ERROR",
                    message = "Record not found."
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    status = "ERROR",
                    message = ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }


        [RoleAuthorize("NONACTION")]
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

                    nameof(DatabaseController),

                    nameof(SaveUserAudit),

                    ex);

            }

        }



    }
}