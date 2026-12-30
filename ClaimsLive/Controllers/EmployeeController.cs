using ClaimsLive;
using ClaimsLive.Controllers;
using Concrete;
using gudusoft.gsqlparser;
using gudusoft.gsqlparser.stmt;
using Interfaces;
using Models;
using Newtonsoft.Json;
using NPOI.SS.UserModel;
using NPOI.XSSF.Streaming;
using NPOI.XSSF.UserModel;  // For .xlsx files
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Entity.Core.Common.CommandTrees.ExpressionBuilder;
using System.Dynamic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Mvc;

public class EmployeeController : Controller
{



    private IEmployee _IEmployee = new EmployeeConcrete();

    [RoleAuthorize("Admin")]
    public ActionResult Index()
    {
        if (Session["EmployeeCode"] == null)
        {
            return RedirectToAction("LoggedOut", new { status = "SESSION_EXPIRED" });
        }

        var dbLanguages = _IEmployee.GetDatabaseLanguages();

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
    public JsonResult Bind()
    {
        try
        {

            // Check if the session has expired
            if (Session["Employeecode"] == null)
            {
                // Return a JSON response indicating session has expired
                return Json(new { statuss = "SessionExpired" }, JsonRequestBehavior.AllowGet);
            }

            DataTable res = _IEmployee.BindGrid();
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

            DataTable res = _IEmployee.BindGrid();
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
    public JsonResult SaveEmployee(string employeeId, string employeeCode,
        string employeeName, string emailId, string role,
        string dbLanguageId, string status, string actionType)
    {
        try
        {
            // ===========================
            // Session Validation
            // ===========================
            string loginEmployeeCode = Convert.ToString(Session["EmployeeCode"]);

            if (string.IsNullOrWhiteSpace(loginEmployeeCode))
            {
                return Json(new
                {
                    status = "SESSION_EXPIRED",
                    message = "Session expired. Please login again."
                });
            }

            // ===========================
            // Required Validation
            // ===========================

            if (string.IsNullOrWhiteSpace(employeeCode))
            {
                return Json(new
                {
                    status = "VALIDATION_ERROR",
                    message = "Employee Code is required."
                });
            }

            if (string.IsNullOrWhiteSpace(employeeName))
            {
                return Json(new
                {
                    status = "VALIDATION_ERROR",
                    message = "Employee Name is required."
                });
            }

            if (string.IsNullOrWhiteSpace(emailId))
            {
                return Json(new
                {
                    status = "VALIDATION_ERROR",
                    message = "Email ID is required."
                });
            }

            if (string.IsNullOrWhiteSpace(role))
            {
                return Json(new
                {
                    status = "VALIDATION_ERROR",
                    message = "Please select Role."
                });
            }

            if (role.Equals("User", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(dbLanguageId))
            {
                return Json(new
                {
                    status = "VALIDATION_ERROR",
                    message = "Please select Database Language."
                });
            }

            if (role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
            {
                dbLanguageId = "NA";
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
            // Length Validation
            // ===========================

            if (employeeCode.Length > 20)
            {
                return Json(new
                {
                    status = "VALIDATION_ERROR",
                    message = "Employee Code cannot exceed 20 characters."
                });
            }

            if (employeeName.Length > 150)
            {
                return Json(new
                {
                    status = "VALIDATION_ERROR",
                    message = "Employee Name cannot exceed 200 characters."
                });
            }

            if (emailId.Length > 150)
            {
                return Json(new
                {
                    status = "VALIDATION_ERROR",
                    message = "Email ID cannot exceed 200 characters."
                });
            }

            // ===========================
            // Format Validation
            // ===========================

            if (!Regex.IsMatch(employeeCode, @"^[A-Za-z0-9]+$"))
            {
                return Json(new
                {
                    status = "VALIDATION_ERROR",
                    message = "Employee Code can contain only letters and numbers."
                });
            }

            if (!Regex.IsMatch(employeeName, @"^[A-Za-z ]+$"))
            {
                return Json(new
                {
                    status = "VALIDATION_ERROR",
                    message = "Employee Name can contain only letters and spaces."
                });
            }

            if (!Regex.IsMatch(emailId,
                @"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$"))
            {
                return Json(new
                {
                    status = "VALIDATION_ERROR",
                    message = "Please enter a valid Email ID."
                });
            }

            if (role != "Admin" && role != "User")
            {
                return Json(new
                {
                    status = "VALIDATION_ERROR",
                    message = "Invalid Role."
                });
            }

            if (status != "1" && status != "0")
            {
                return Json(new
                {
                    status = "VALIDATION_ERROR",
                    message = "Invalid Status."
                });
            }

            // ===========================
            // XSS Validation
            // ===========================

            string pattern = @"<[^>]+>|javascript:|vbscript:|data:text/html|onerror\s*=|onload\s*=|onclick\s*=|alert\s*\(|confirm\s*\(|prompt\s*\(|eval\s*\(|document\.cookie|document\.write|window\.location|window\.open|innerHTML|outerHTML";

            string[] inputs =
            {
            employeeCode,
            employeeName,
            emailId,
            role
        };

            foreach (string value in inputs)
            {
                if (Regex.IsMatch(value, pattern, RegexOptions.IgnoreCase))
                {
                    return Json(new
                    {
                        status = "ERROR",
                        message = "Invalid input detected."
                    });
                }

                if (ContainsMaliciousInput(value))
                {
                    return Json(new
                    {
                        status = "ERROR",
                        message = "Potentially dangerous input detected."
                    });
                }

                if (!IsSafeInput(value))
                {
                    return Json(new
                    {
                        status = "ERROR",
                        message = "Malicious input blocked."
                    });
                }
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
            // Save Employee
            // ===========================
            employeeId = employeeId?.Trim();
            employeeCode = employeeCode?.Trim();
            employeeName = employeeName?.Trim();
            emailId = emailId?.Trim();
            role = role?.Trim();
            dbLanguageId = dbLanguageId?.Trim();
            status = status?.Trim();
            loginEmployeeCode = loginEmployeeCode?.Trim();
            actionType = actionType?.Trim();


            string result = _IEmployee.SaveEmployee(
                employeeId,
                employeeCode,
                employeeName,
                emailId,
                role,
                dbLanguageId,
                status,
                loginEmployeeCode,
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
                    string loginRole = Session["Role"] != null
                        ? Session["Role"].ToString()
                        : string.Empty;




                    SaveUserAudit(
                        loginEmployeeCode,
                        loginRole,
                        dbLanguageId,
                        "Employee Master",
                        actionType,
                        $"{(actionType == "INSERT" ? "Added" : "Updated")} Employee - " +
                        $"Employee Code: {employeeCode}, " +
                        $"Employee Name: {employeeName}, " +
                        $"Email ID: {emailId}, " +
                        $"Role: {role}, " +
                        $"Database Language ID: {(role.Equals("Admin", StringComparison.OrdinalIgnoreCase) ? "NA" : dbLanguageId)}, " +
                        $"Status: {(status == "1" ? "Active" : "Inactive")}",
                          result

                    );




                }
                catch (Exception ex)
                {
                    // Audit failure should not affect employee save
               

                    Logger.LogErrorForModel(
                          nameof(DatabaseController),
                          "employee save_SaveUserAudit",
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


    [HttpGet]
    public JsonResult GetEmployee(int id)
    {
        try
        {
            string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

            using (OracleConnection conn = new OracleConnection(connectionString))
            {
                conn.Open();

                string query = @"
                SELECT
                    EM.EMPLOYEEID,
                    EM.EMPLOYEECODE,
                    EM.EMPLOYEENAME,
                    EM.EMAILID,
                    EM.ROLE,
                    EM.DB_LANGUAGE_ID,
                    DB.DBLANGUAGE AS DATABASE_LANGUAGE,
                    EM.STATUS
                FROM EMPLOYEE_MASTER EM
                LEFT JOIN DatabaseLanguages DB
                    ON TO_CHAR(DB.DBID) = EM.DB_LANGUAGE_ID
                WHERE EM.EMPLOYEEID = :P_EMPLOYEEID";

                using (OracleCommand cmd = new OracleCommand(query, conn))
                {
                    cmd.Parameters.Add("P_EMPLOYEEID", OracleDbType.Int32).Value = id;

                    using (OracleDataReader dr = cmd.ExecuteReader())
                    {
                        if (dr.Read())
                        {
                            return Json(new
                            {
                                status = "SUCCESS",
                                employeeId = Convert.ToInt32(dr["EMPLOYEEID"]),
                                employeeCode = Convert.ToString(dr["EMPLOYEECODE"]),
                                employeeName = Convert.ToString(dr["EMPLOYEENAME"]),
                                emailId = Convert.ToString(dr["EMAILID"]),
                                role = Convert.ToString(dr["ROLE"]),
                                dbLanguageId = Convert.ToString(dr["DB_LANGUAGE_ID"]),
                                databaseLanguage = Convert.ToString(dr["DATABASE_LANGUAGE"]),
                                statusValue = Convert.ToString(dr["STATUS"])
                            }, JsonRequestBehavior.AllowGet);
                        }
                    }
                }
            }

            return Json(new
            {
                status = "ERROR",
                message = "Employee not found."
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

                nameof(EmployeeController),

                nameof(SaveUserAudit),

                ex);

        }

    }










}