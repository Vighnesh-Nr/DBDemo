using ClaimsLive.Controllers;
using Concrete;
using Interfaces;
using Models;
using MongoDB.Driver;
using MySql.Data.MySqlClient;
using Newtonsoft.Json;
using Npgsql;
using NPOI.SS.UserModel;
using OfficeOpenXml;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Common;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Mvc;

public class DataImportController : Controller
{

    private IDataImport _Idatabase = new DatabaseImportConcrete();

    [RoleAuthorize("Admin")]
    public ActionResult Index()
    {
        if (Session["EmployeeCode"] == null)
        {
            return RedirectToAction("LoggedOut", new { status = "SESSION_EXPIRED" });
        }

        return View();
    }

    private List<SelectListItem> GetDatabaseList()
    {
        List<SelectListItem> dbList = new List<SelectListItem>();

        string conString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

        using (OracleConnection con = new OracleConnection(conString))
        {
            con.Open();

            OracleCommand cmd = new OracleCommand(
                "SELECT DBID, DBLANGUAGE FROM DatabaseLanguages WHERE STATUS = 1 ORDER BY DBID",
                con);

            OracleDataReader dr = cmd.ExecuteReader();

            while (dr.Read())
            {
                dbList.Add(new SelectListItem
                {
                    Value = dr["DBID"].ToString(),
                    Text = dr["DBLANGUAGE"].ToString()
                });
            }
        }

        return dbList;
    }

    [HttpGet]
    public JsonResult GetDatabases()
    {
        var list = GetDatabaseList()
            .Select(x => new
            {
                Id = x.Value,
                DatabaseName = x.Text
            })
            .ToList();

        return Json(list, JsonRequestBehavior.AllowGet);
    }


    private bool ContainsMaliciousInput(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return false;

        string decodedInput = HttpUtility.UrlDecode(input);
        decodedInput = decodedInput.ToLower();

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



    [RoleAuthorize("Admin")]
    [HttpGet]
    public JsonResult BindGrid()
    {

        if (Session["EmployeeCode"] == null)
        {
            return Json(new { status = "SessionExpired", message = "Session expired." }, JsonRequestBehavior.AllowGet);
        }

        string controllerName = this.GetType().Name;
        string methodName = MethodBase.GetCurrentMethod().Name;
        try
        {

            string search = Request.Form["search[value]"];
            int draw = Convert.ToInt32(Request.Form["draw"]);
            int startRec = Convert.ToInt32(Request.Form["start"]);
            int pageSize = Convert.ToInt32(Request.Form["length"]);
            string orderColumn = Request.Form["order[0][column]"];
            string orderDir = Request.Form["order[0][dir]"];



            string sortColumn = Request.Form[$"columns[{orderColumn}][data]"];
            int totalRecords;
            int filteredRecords;
            // Optimized call to fetch paged data from Oracle
            DataTable res = _Idatabase.BindGridOracle(
                search,
                sortColumn,
                orderDir,
                startRec,
                pageSize,
                out totalRecords,
                out filteredRecords
            );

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
        catch (Exception ex)
        {
            // Log the error
            Logger.LogErrorForModel(controllerName, methodName, ex);
            // Consider logging the exception
            // Example: Logger.LogError(ex.ToString());
            throw; // Re-throw the exception after logging
        }
    }

    [RoleAuthorize("Admin")]

    [HttpPost]
    public JsonResult BindGridOracle()
    {
        try
        {
            string search = Request.Form["search[value]"];
            int draw = Convert.ToInt32(Request.Form["draw"]);
            int startRec = Convert.ToInt32(Request.Form["start"]);
            int pageSize = Convert.ToInt32(Request.Form["length"]);
            string orderColumn = Request.Form["order[0][column]"];
            string orderDir = Request.Form["order[0][dir]"];



            string sortColumn = Request.Form[$"columns[{orderColumn}][data]"];
            int totalRecords;
            int filteredRecords;
            // Optimized call to fetch paged data from Oracle
            DataTable dt = _Idatabase.BindGridOracle(
                search,
                sortColumn,
                orderDir,
                startRec,
                pageSize,
                out totalRecords,
                out filteredRecords
            );

            // Serialize as list of dictionaries for dynamic column binding

            var listData = new List<Dictionary<string, object>>();
            foreach (DataRow row in dt.Rows)
            {
                var dict = new Dictionary<string, object>();
                foreach (DataColumn col in dt.Columns)
                {
                    dict[col.ColumnName] = row[col];
                }
                listData.Add(dict);
            }

            return Json(new
            {
                draw,
                recordsTotal = totalRecords,
                recordsFiltered = filteredRecords,
                data = listData
            }, JsonRequestBehavior.AllowGet);
        }
        catch (Exception ex)
        {
            //Logger.LogError("DBConfiguration", "BindGridOracle", ex);
            throw;
        }
    }

    [RoleAuthorize("Admin")]
    [HttpPost]
    public JsonResult saveDataMaster(MasterDatabase dbConnection)
    {
        try
        {
            if (string.IsNullOrEmpty(dbConnection.IpAddressId) || string.IsNullOrEmpty(dbConnection.DatabaseName) || string.IsNullOrEmpty(dbConnection.DBLanguage) || string.IsNullOrEmpty(dbConnection.Port) || string.IsNullOrEmpty(dbConnection.Status) || string.IsNullOrEmpty(dbConnection.DatabaseUsername) || string.IsNullOrEmpty(dbConnection.DatabasePassword))
            {
                return Json(new { status = "Failure", message = "IP Address, Database-Name, Port , Username, Password all Field are required." }, JsonRequestBehavior.AllowGet);
            }


            if (ContainsMaliciousInput(dbConnection.IpAddressId) ||
                ContainsMaliciousInput(dbConnection.DatabaseName) || ContainsMaliciousInput(dbConnection.DBLanguage) ||
                ContainsMaliciousInput(dbConnection.SID) ||
                ContainsMaliciousInput(dbConnection.Port) || ContainsMaliciousInput(dbConnection.Status) ||
                ContainsMaliciousInput(dbConnection.DatabaseUsername) || ContainsMaliciousInput(dbConnection.DatabasePassword))

            {
                return Json(new { status = "Failure", message = "Malicious input detected." });
            }

            // ===========================
            //if (dbConnection.DatabasePassword.Length < 8 || dbConnection.DatabasePassword.Length > 15)
            //{
            //    return Json(new
            //    {
            //        status = "VALIDATION_ERROR",
            //        message = "Password must be between 8 and 15 characters."
            //    });
            //}

            //if (!Regex.IsMatch(dbConnection.DatabasePassword,
            //    @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*#?&])[A-Za-z\d@$!%*#?&]{8,15}$"))
            //{
            //    return Json(new
            //    {
            //        status = "VALIDATION_ERROR",
            //        message = "Password must contain at least one uppercase letter, one lowercase letter, one number and one special character."
            //    });
            //}


            string encryptedPassword = SecurityHelper.Encrypt(dbConnection.DatabasePassword);


            var MasterDatabase = new MasterDatabase
            {
                IpAddressId = dbConnection.IpAddressId.Trim(),
                DBLanguage = dbConnection.DBLanguage,
                DatabaseName = dbConnection.DatabaseName.Trim(),
                SID = dbConnection.SID != null ? dbConnection.SID.Trim() : null,
                Port = dbConnection.Port,
                Status = dbConnection.Status,
                DatabaseUsername = dbConnection.DatabaseUsername.Trim(),
                //DatabasePassword = dbConnection.DatabasePassword.Trim(),
                DatabasePassword = encryptedPassword,
                CreatedBy = Convert.ToString(Session["EmployeeCode"]),
                CreatedDate = DateTime.Now,
            };

            int result1 = 0;
            result1 = _Idatabase.SaveData(MasterDatabase);
            if (result1 == 1)
            {
                // ===========================
                // Save Audit
                // ===========================
                try
                {
                    string employeeCode = Convert.ToString(Session["EmployeeCode"]);
                    string role = Convert.ToString(Session["Role"]);

                    SaveUserAudit(
                        employeeCode,
                        role,
                        MasterDatabase.DBLanguage,
                        "Database Master",
                        "INSERT",
                        $"Added Database - IP Address: {MasterDatabase.IpAddressId}, " +
                        $"Database Language: {MasterDatabase.DBLanguage}, " +
                        $"Database Name: {MasterDatabase.DatabaseName}, " +
                        $"SID: {(string.IsNullOrWhiteSpace(MasterDatabase.SID) ? "NA" : MasterDatabase.SID)}, " +
                        $"Port: {MasterDatabase.Port}, " +
                        $"Status: {(MasterDatabase.Status == "1" ? "Active" : "Inactive")}",
                        result1.ToString()

                    );
                }
                catch (Exception ex)
                {
                    // Audit failure should not affect main operation

                    Logger.LogErrorForModel(
                           nameof(DatabaseController),
                           "_Idatabase_SaveUserAudit",
                         ex);


                }

                return Json(new
                {
                    status = "Success",
                    message = "Database added successfully."
                }, JsonRequestBehavior.AllowGet);
            }
            if (result1 == 5)
            {
                return Json(new { status = "Failure", message = "Database already exists" }, JsonRequestBehavior.AllowGet);
            }
            else if (result1 == 1)
            {
                return Json(new { status = "Success", message = " Database added successfully." }, JsonRequestBehavior.AllowGet);
            }
            else if (result1 == 0)
            {
                return Json(new { status = "Failure", message = "Failed to add Database." }, JsonRequestBehavior.AllowGet);
            }
            else
            {
                return Json(new { status = "Failure", message = "Failed to add Databasee." }, JsonRequestBehavior.AllowGet);
            }
        }
        catch (Exception ex)
        {
            return Json(new { status = "Error", message = ex.Message }, JsonRequestBehavior.AllowGet);
        }
    }

    [RoleAuthorize("Admin")]
    [HttpPost]
    public JsonResult UpdateDataMaster(MasterDatabase dbConnection)
    {
        try
        {

            if (string.IsNullOrEmpty(dbConnection.IpAddressId) || string.IsNullOrEmpty(dbConnection.DatabaseName) || string.IsNullOrEmpty(dbConnection.DBLanguage) || string.IsNullOrEmpty(dbConnection.Port) || string.IsNullOrEmpty(dbConnection.Status) || string.IsNullOrEmpty(dbConnection.DatabaseUsername) || string.IsNullOrEmpty(dbConnection.DatabasePassword))
            {
                return Json(new { status = "Failure", message = "IP Address, Database-Name, Port , Username , password all Field are required." }, JsonRequestBehavior.AllowGet);
            }


            if (ContainsMaliciousInput(dbConnection.IpAddressId) ||
             ContainsMaliciousInput(dbConnection.DatabaseName) || ContainsMaliciousInput(dbConnection.DBLanguage) ||
             ContainsMaliciousInput(dbConnection.SID) ||
             ContainsMaliciousInput(dbConnection.Port) || ContainsMaliciousInput(dbConnection.Status) ||
             ContainsMaliciousInput(dbConnection.DatabaseUsername) || ContainsMaliciousInput(dbConnection.DatabasePassword))
            {
                return Json(new { status = "Failure", message = "Malicious input detected." });
            }




         


            var MasterDatabase = new MasterDatabase
            {
                IpAddressId = dbConnection.IpAddressId,
                DBLanguage = dbConnection.DBLanguage,
                DatabaseName = dbConnection.DatabaseName?.Trim(),
                SID = dbConnection.SID != null ? dbConnection.SID.Trim() : null,
                Port = dbConnection.Port,
                Status = dbConnection.Status,
                DatabaseUsername = dbConnection.DatabaseUsername.Trim(),
                DatabasePassword = dbConnection.DatabasePassword.Trim(),
                UpdatedBy = Convert.ToString(Session["EmployeeCode"]),
                UpdatedDate = DateTime.Now,
                MasterId = dbConnection.MasterId,
            };


            int result1 = 0;
            result1 = _Idatabase.UpdateData(MasterDatabase);

            if (result1 == 1)
            {
                // ===========================
                // Save Audit
                // ===========================
                try
                {
                    string employeeCode = Convert.ToString(Session["EmployeeCode"]);
                    string role = Convert.ToString(Session["Role"]);



                    SaveUserAudit(
                       employeeCode,
                       role,
                       MasterDatabase.DBLanguage,
                       "Database Master",
                       "UPDATE",
                       $"Updated Database - IP Address: {MasterDatabase.IpAddressId}, " +
                       $"Database Language: {MasterDatabase.DBLanguage}, " +
                       $"Database Name: {MasterDatabase.DatabaseName}, " +
                       $"SID: {(string.IsNullOrWhiteSpace(MasterDatabase.SID) ? "NA" : MasterDatabase.SID)}, " +
                       $"Port: {MasterDatabase.Port}, " +
                       $"Status: {(MasterDatabase.Status == "1" ? "Active" : "Inactive")}",
                       "SUCCESS"
                   );




                }
                catch (Exception ex)
                {
                    // Audit failure should not affect update



                    Logger.LogErrorForModel(
                           nameof(DatabaseController),
                           "_Idatabase_Update_SaveUserAudit",
                         ex);


                }

                return Json(new
                {
                    status = "Success",
                    message = "Updated successfully."
                }, JsonRequestBehavior.AllowGet);
            }

            if (result1 == 5)
            {
                return Json(new { status = "Failure", message = "Database  already exists" }, JsonRequestBehavior.AllowGet);
            }
            else if (result1 == 1)
            {
                return Json(new { status = "Success", message = " Updated successfully." }, JsonRequestBehavior.AllowGet);
            }
            else if (result1 == 0)
            {
                return Json(new { status = "Failure", message = "Failed to Update  Database." }, JsonRequestBehavior.AllowGet);
            }
            else
            {
                return Json(new { status = "Failure", message = "Failed to Update Databasee." }, JsonRequestBehavior.AllowGet);
            }
        }
        catch (Exception ex)
        {
            // Log the exception and return error message
            return Json(new { status = "Error", message = ex.Message }, JsonRequestBehavior.AllowGet);
        }
    }



    //[RoleAuthorize("Admin")]
    //[HttpPost]
    //public ActionResult BulkUploadExcel(HttpPostedFileBase file, int DatabaseId, string dbLanguage)
    //{

    //    string tempFilePath = string.Empty;
    //    try
    //    {
    //        if (file == null || file.ContentLength == 0)
    //        {
    //            return Json(new
    //            {

    //                success = false,
    //                message = "Please select a file."

    //            });
    //        }

    //        string extension = Path.GetExtension(file.FileName)?.ToLower();

    //        if (extension != ".xlsx" && extension != ".xls")
    //        {
    //            return Json(new
    //            {
    //                success = false,
    //                message = "Only Excel files (.xlsx and .xls) are allowed."
    //            });
    //        }

    //        string[] allowedContentTypes =
    //        {

    //                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", // .xlsx

    //                "application/vnd.ms-excel" // .xls

    //            };

    //        if (!allowedContentTypes.Contains(file.ContentType))
    //        {
    //            return Json(new
    //            {
    //                success = false,
    //                message = "Invalid file type. Please upload a valid Excel file."
    //            });
    //        }


    //        string uploadFolder = Server.MapPath("~/BulkUpload/");

    //        if (!Directory.Exists(uploadFolder))
    //        {
    //            Directory.CreateDirectory(uploadFolder);
    //        }

    //        string originalFileName = Path.GetFileNameWithoutExtension(file.FileName);
    //        extension = Path.GetExtension(file.FileName);

    //        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");

    //        string fileName = $"{originalFileName}_{timestamp}{extension}";

    //        tempFilePath = Path.Combine(uploadFolder, fileName);

    //        file.SaveAs(tempFilePath);

    //        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

    //        using (var package = new ExcelPackage(new FileInfo(tempFilePath)))
    //        {
    //            var worksheet = package.Workbook.Worksheets[0];

    //            if (worksheet.Dimension == null)
    //            {
    //                System.IO.File.Delete(tempFilePath);

    //                return Json(new
    //                {
    //                    success = false,
    //                    message = "Excel sheet is empty."
    //                });
    //            }
    //            string[] expectedHeaders;

    //            switch (dbLanguage.ToUpper())
    //            {
    //                case "ORACLE":
    //                    expectedHeaders = new[]
    //                    {
    //                            "IPAddress",
    //                            "PortNo",
    //                            "DatabaseName",
    //                            "SID",
    //                            "AppCode",
    //                            "App_Name",
    //                            "DBUsername",
    //                            "DBPassword"

    //                        };
    //                    break;


    //                case "MICROSOFT SQL SERVER":
    //                case "POSTGRESQL":
    //                case "MYSQL":
    //                case "MONGODB":

    //                    expectedHeaders = new[]
    //                    {
    //                            "IPAddress",
    //                            "PortNo",
    //                            "DatabaseName",
    //                            "AppCode",
    //                            "App_Name",
    //                            "DBUsername",
    //                            "DBPassword"
    //                        };
    //                    break;

    //                default:
    //                    return Json(new
    //                    {
    //                        success = false,
    //                        message = "Invalid database selected."
    //                    });
    //            }

    //            List<string> headerErrors = new List<string>();

    //            for (int col = 1; col <= expectedHeaders.Length; col++)
    //            {
    //                string actualHeader = worksheet.Cells[1, col].Text.Trim();
    //                if (!actualHeader.Equals(expectedHeaders[col - 1], StringComparison.OrdinalIgnoreCase))
    //                {
    //                    headerErrors.Add(
    //                        $"Column {col}: Expected '{expectedHeaders[col - 1]}', Found '{actualHeader}'");
    //                }
    //            }

    //            if (headerErrors.Any())
    //            {
    //                System.IO.File.Delete(tempFilePath);

    //                return Json(new
    //                {
    //                    success = false,
    //                    message = "Invalid Excel headers.Enter in this IPAddress\tPortNO\tDatabaseName\tSID\tAPPcode\tAPP_Name\tDBUsername\tDBPassword",
    //                    errors = headerErrors
    //                });
    //            }


    //            int rowCount = worksheet.Dimension.Rows;

    //            string conString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;
    //            using (OracleConnection con = new OracleConnection(conString))
    //            {

    //                con.Open();

    //                using (OracleTransaction transaction = con.BeginTransaction())
    //                {
    //                    try

    //                    {
    //                        using (OracleCommand deleteCmd = new OracleCommand())
    //                        {

    //                            deleteCmd.Connection = con;
    //                            deleteCmd.Transaction = transaction;
    //                            deleteCmd.CommandText = "DELETE FROM MASTERDATABASE WHERE DBLANGUAGE = :DBLANGUAGE";
    //                            deleteCmd.Parameters.Add(":DBLANGUAGE", OracleDbType.Varchar2).Value = DatabaseId;
    //                            deleteCmd.ExecuteNonQuery();
    //                        }


    //                        string ipAddress = "";
    //                        string portNo = "";
    //                        string databaseName = "";
    //                        string sid = "";
    //                        string appCode = "";
    //                        string appName = "";
    //                        string DBUsername = "";
    //                        string DBPassword = "";



    //                        for (int row = 2; row <= rowCount; row++)

    //                        {
    //                            //if (dbLanguage = "Oracle")
    //                            if (dbLanguage.Equals("Oracle", StringComparison.OrdinalIgnoreCase))
    //                            {
    //                                ipAddress = worksheet.Cells[row, 1].Text.Trim();
    //                                portNo = worksheet.Cells[row, 2].Text.Trim();
    //                                databaseName = worksheet.Cells[row, 3].Text.Trim();
    //                                sid = worksheet.Cells[row, 4].Text.Trim();
    //                                appCode = worksheet.Cells[row, 5].Text.Trim();
    //                                appName = worksheet.Cells[row, 6].Text.Trim();
    //                                DBUsername = worksheet.Cells[row, 7].Text.Trim();
    //                                DBPassword = worksheet.Cells[row, 8].Text.Trim();


    //                                Dictionary<string, string> fields = new Dictionary<string, string>
    //                                    {
    //                                        { "IP Address", ipAddress },
    //                                        { "Port No", portNo },
    //                                        { "Database Name", databaseName },
    //                                        { "SID", sid },
    //                                        { "App Code", appCode },
    //                                        { "App Name", appName },
    //                                        { "DBUsername", DBUsername },
    //                                        { "DBPassword", DBPassword }
    //                                    };


    //                                foreach (var field in fields)
    //                                {
    //                                    if (ContainsMaliciousInput(field.Value))
    //                                        throw new Exception($"Row {row}: {field.Key} contains malicious content.");
    //                                }

    //                                bool isEntireRowBlank =

    //                                    string.IsNullOrWhiteSpace(ipAddress) &&
    //                                    string.IsNullOrWhiteSpace(portNo) &&
    //                                    string.IsNullOrWhiteSpace(databaseName) &&
    //                                    string.IsNullOrWhiteSpace(sid) &&
    //                                    string.IsNullOrWhiteSpace(appCode) &&
    //                                    string.IsNullOrWhiteSpace(appName) &&
    //                                      string.IsNullOrWhiteSpace(DBUsername) &&
    //                                    string.IsNullOrWhiteSpace(DBPassword);


    //                                if (isEntireRowBlank)
    //                                {
    //                                    continue;
    //                                }

    //                                if (string.IsNullOrWhiteSpace(ipAddress))

    //                                    throw new Exception("Row " + row + ": IP Address is blank.");

    //                                if (string.IsNullOrWhiteSpace(portNo))

    //                                    throw new Exception("Row " + row + ": Port No is blank.");

    //                                if (string.IsNullOrWhiteSpace(databaseName))

    //                                    throw new Exception("Row " + row + ": Database Name is blank.");

    //                                //if (string.IsNullOrWhiteSpace(sid))

    //                                //    throw new Exception("Row " + row + ": SID is blank.");


    //                                if (dbLanguage.Equals("Oracle", StringComparison.OrdinalIgnoreCase))
    //                                {
    //                                    if (string.IsNullOrWhiteSpace(sid))
    //                                        throw new Exception("Row " + row + ": SID is blank.");
    //                                }

    //                                if (string.IsNullOrWhiteSpace(appCode))

    //                                    throw new Exception("Row " + row + ": App Code is blank.");

    //                                if (string.IsNullOrWhiteSpace(appName))

    //                                    throw new Exception("Row " + row + ": App Name is blank.");

    //                                if (string.IsNullOrWhiteSpace(DBUsername))

    //                                    throw new Exception("Row " + row + ": DBUsername is blank.");


    //                                if (string.IsNullOrWhiteSpace(DBPassword))

    //                                    throw new Exception("Row " + row + ": DBPassword is blank.");



    //                                if (DBPassword.Length < 8 || DBPassword.Length > 15)
    //                                {
    //                                    return Json(new
    //                                    {
    //                                        status = "VALIDATION_ERROR",
    //                                        message = "Password must be between 8 and 15 characters."
    //                                    });
    //                                }

    //                                if (!Regex.IsMatch(DBPassword, @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*#?&])[A-Za-z\d@$!%*#?&]{8,15}$"))
    //                                {
    //                                    return Json(new
    //                                    {
    //                                        status = "VALIDATION_ERROR",
    //                                        message = "Password must contain at least one uppercase letter, one lowercase letter, one number and one special character."
    //                                    });
    //                                }

    //                            }

    //                            else if (
    //                                        dbLanguage.Equals("MICROSOFT SQL SERVER", StringComparison.OrdinalIgnoreCase) ||
    //                                        dbLanguage.Equals("PostgreSQL", StringComparison.OrdinalIgnoreCase) ||
    //                                        dbLanguage.Equals("MySQL", StringComparison.OrdinalIgnoreCase) ||
    //                                        dbLanguage.Equals("MongoDB", StringComparison.OrdinalIgnoreCase)
    //                                    )
    //                            {


    //                                ipAddress = worksheet.Cells[row, 1].Text.Trim();
    //                                portNo = worksheet.Cells[row, 2].Text.Trim();
    //                                databaseName = worksheet.Cells[row, 3].Text.Trim();

    //                                sid = "";
    //                                appCode = worksheet.Cells[row, 4].Text.Trim();
    //                                appName = worksheet.Cells[row, 5].Text.Trim();
    //                                DBUsername = worksheet.Cells[row, 6].Text.Trim();
    //                                DBPassword = worksheet.Cells[row, 7].Text.Trim();



    //                                Dictionary<string, string> fields = new Dictionary<string, string>
    //                                    {
    //                                        { "IP Address", ipAddress },
    //                                        { "Port No", portNo },
    //                                        { "Database Name", databaseName },
    //                                        { "SID", sid },
    //                                        { "App Code", appCode },
    //                                        { "App Name", appName },
    //                                        { "DBUsername", DBUsername },
    //                                        { "DBPassword", DBPassword }
    //                                    };


    //                                foreach (var field in fields)
    //                                {
    //                                    if (ContainsMaliciousInput(field.Value))
    //                                        throw new Exception($"Row {row}: {field.Key} contains malicious content.");
    //                                }

    //                                bool isEntireRowBlank =

    //                                    string.IsNullOrWhiteSpace(ipAddress) &&
    //                                    string.IsNullOrWhiteSpace(portNo) &&
    //                                    string.IsNullOrWhiteSpace(databaseName) &&
    //                                    string.IsNullOrWhiteSpace(sid) &&
    //                                    string.IsNullOrWhiteSpace(appCode) &&
    //                                    string.IsNullOrWhiteSpace(appName) &&
    //                                    string.IsNullOrWhiteSpace(DBUsername) &&
    //                                    string.IsNullOrWhiteSpace(DBPassword);


    //                                if (isEntireRowBlank)
    //                                {
    //                                    continue;
    //                                }

    //                                if (string.IsNullOrWhiteSpace(ipAddress))

    //                                    throw new Exception("Row " + row + ": IP Address is blank.");

    //                                if (string.IsNullOrWhiteSpace(portNo))

    //                                    throw new Exception("Row " + row + ": Port No is blank.");

    //                                if (string.IsNullOrWhiteSpace(databaseName))

    //                                    throw new Exception("Row " + row + ": Database Name is blank.");

    //                                if (dbLanguage.Equals("Oracle", StringComparison.OrdinalIgnoreCase))
    //                                {
    //                                    if (string.IsNullOrWhiteSpace(sid))
    //                                        throw new Exception("Row " + row + ": SID is blank.");
    //                                }

    //                                if (string.IsNullOrWhiteSpace(appCode))

    //                                    throw new Exception("Row " + row + ": App Code is blank.");

    //                                if (string.IsNullOrWhiteSpace(appName))

    //                                    throw new Exception("Row " + row + ": App Name is blank.");

    //                                if (string.IsNullOrWhiteSpace(DBUsername))

    //                                    throw new Exception("Row " + row + ": DBUsername is blank.");


    //                                if (string.IsNullOrWhiteSpace(DBPassword))

    //                                    throw new Exception("Row " + row + ": DBPassword is blank.");

    //                                if (DBPassword.Length < 8 || DBPassword.Length > 15)
    //                                {
    //                                    return Json(new
    //                                    {
    //                                        status = "VALIDATION_ERROR",
    //                                        message = "Password must be between 8 and 15 characters."
    //                                    });
    //                                }

    //                                if (!Regex.IsMatch(DBPassword, @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*#?&])[A-Za-z\d@$!%*#?&]{8,15}$"))
    //                                {
    //                                    return Json(new
    //                                    {
    //                                        status = "VALIDATION_ERROR",
    //                                        message = "Password must contain at least one uppercase letter, one lowercase letter, one number and one special character."
    //                                    });
    //                                }

    //                            }
    //                            // 3) INSERT INTO DATABASE
    //                            string AdminUsername = Session["EmployeeCode"]?.ToString();
    //                            string encryptedDBPassword = SecurityHelper.Encrypt(DBPassword);

    //                            using (OracleCommand cmd = new OracleCommand("USP_INSERT_BULK_UPLOAD", con))

    //                            {

    //                                cmd.CommandType = CommandType.StoredProcedure;

    //                                cmd.Transaction = transaction;

    //                                cmd.Parameters.Add("P_IPADDRESS", OracleDbType.Varchar2).Value = ipAddress;
    //                                cmd.Parameters.Add("P_PORTNO", OracleDbType.Varchar2).Value = portNo;
    //                                cmd.Parameters.Add("P_DATABASENAME", OracleDbType.Varchar2).Value = databaseName;
    //                                cmd.Parameters.Add("P_SID", OracleDbType.Varchar2).Value = string.IsNullOrWhiteSpace(sid) ? (object)DBNull.Value : sid;
    //                                // cmd.Parameters.Add("P_SID", OracleDbType.Varchar2).Value = sid;
    //                                cmd.Parameters.Add("P_APPCODE", OracleDbType.Varchar2).Value = appCode;
    //                                cmd.Parameters.Add("P_APPNAME", OracleDbType.Varchar2).Value = appName;
    //                                cmd.Parameters.Add("P_CREATEDBY", OracleDbType.Varchar2).Value = AdminUsername;
    //                                cmd.Parameters.Add("P_FILENAME", OracleDbType.Varchar2).Value = fileName;
    //                                cmd.Parameters.Add("P_DBLanguage", OracleDbType.Varchar2).Value = DatabaseId;
    //                                cmd.Parameters.Add("P_DBUsername", OracleDbType.Varchar2).Value = DBUsername;
    //                                cmd.Parameters.Add("P_DBPASSWORD", OracleDbType.Varchar2).Value = encryptedDBPassword;
    //                                cmd.ExecuteNonQuery();

    //                            }
    //                        }

    //                        transaction.Commit();




    //                        // ===========================
    //                        // Save Audit
    //                        // ===========================
    //                        try
    //                        {
    //                            string employeeCode = Convert.ToString(Session["EmployeeCode"]);
    //                            string role = Convert.ToString(Session["Role"]);

    //                            SaveUserAudit(
    //                                employeeCode,
    //                                role,
    //                                DatabaseId.ToString(),
    //                                "Bulk Upload",
    //                                "INSERT",
    //                                $"Bulk Uploaded - File Name: {fileName}, " +
    //                                $"Database Language: {dbLanguage}, " +
    //                                $"Database Language ID: {DatabaseId}, " +
    //                                $"Total Records: {rowCount - 1}",
    //                                "SUCCESS"

    //                            );
    //                        }
    //                        catch (Exception ex)
    //                        {
    //                            // Audit failure should not affect bulk upload



    //                            Logger.LogErrorForModel(
    //                               nameof(DatabaseController),
    //                               "_Idatabase_bulk upload_SaveUserAudit",
    //                             ex);
    //                        }

    //                        return Json(new

    //                        {
    //                            success = true,
    //                            message = "Bulk upload successful",
    //                            filePath = tempFilePath

    //                        });

    //                    }

    //                    catch (Exception ex)
    //                    {

    //                        transaction.Rollback();
    //                        if (System.IO.File.Exists(tempFilePath))
    //                        {
    //                            System.IO.File.Delete(tempFilePath);
    //                        }

    //                        return Json(new
    //                        {
    //                            success = false,
    //                            message = "Upload failed. Old data restored and new upload rolled back. Error: " + ex.Message
    //                        });

    //                    }

    //                }

    //            }

    //        }

    //    }

    //    catch (Exception ex)
    //    {

    //        if (!string.IsNullOrEmpty(tempFilePath) && System.IO.File.Exists(tempFilePath))
    //        {
    //            System.IO.File.Delete(tempFilePath);
    //        }
    //        return Json(new
    //        {
    //            success = false,
    //            message = ex.Message
    //        });

    //    }

    //}



    //public JsonResult CheckConnection(int masterId)
    //{
    //    try
    //    {
    //        MasterDatabase db = _Idatabase.CheckConnectionData(masterId);

    //        if (db == null)
    //        {
    //            return Json(new
    //            {
    //                status = "Failure",
    //                message = "Database configuration not found."
    //            });
    //        }

    //        string encryptedPassword;

    //        string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

    //        using (OracleConnection con = new OracleConnection(connectionString))
    //        {
    //            con.Open();

    //            using (OracleCommand passCmd = new OracleCommand(
    //            @"SELECT DB_PASSWORD_VALUE
    //                      FROM DB_PASSWORD
    //                      WHERE DB_LANGUAGE_ID=:DB_LANGUAGE_ID
    //                      AND STATUS='1'", con))
    //            {
    //                passCmd.Parameters.Add("DB_LANGUAGE_ID", OracleDbType.Varchar2).Value = db.DBLanguage;
    //                object obj = passCmd.ExecuteScalar();


    //                encryptedPassword = obj.ToString();
    //            }
    //        }

    //        string password = SecurityHelper.SafeDecrypt(encryptedPassword);

    //        string username = ConfigurationManager.AppSettings["DBUsername"];


    //        if (db.DBLanguage == "1")
    //        {
    //            using (OracleConnection con = new OracleConnection($"Data Source=(DESCRIPTION=(ADDRESS_LIST=(ADDRESS=(PROTOCOL=TCP)(HOST={db.IpAddressId})(PORT={db.Port})))(CONNECT_DATA=(SERVICE_NAME={db.SID})));User Id={username};Password={password};"))
    //            {
    //                con.Open();
    //                if (con.State == ConnectionState.Open)
    //                {
    //                    return Json(new
    //                    {
    //                        status = "Success",
    //                        message = "Connection successful."
    //                    });
    //                }
    //            }
    //        }
    //        else if (db.DBLanguage == "2")
    //        {
    //            //MSSQL


    //        }
    //        else if (db.DBLanguage == "3")
    //        {
    //            //PostgreSQL

    //        }
    //        else if (db.DBLanguage == "4")
    //        {
    //            //MySQL
    //        }
    //        else if (db.DBLanguage == "5")
    //        {
    //            //MongoDB
    //        }
    //        else
    //        {
    //            return Json(new
    //            {
    //                status = "Failure",
    //                message = "Unsupported database type."
    //            });
    //        }



    //        return Json(new
    //        {
    //            status = "Success",
    //            message = "Fetched configuration successfully."
    //        });
    //    }
    //    catch (Exception ex)
    //    {
    //        return Json(new
    //        {
    //            status = "Failure",
    //            message = ex.Message
    //        });
    //    }
    //}











    [RoleAuthorize("Admin")]
    [HttpPost]
    public ActionResult BulkUploadExcel(HttpPostedFileBase file, int DatabaseId, string dbLanguage)
    {
        string employeeCode = Convert.ToString(Session["EmployeeCode"]);


        string tempFilePath = string.Empty;
        try
        {
            if (file == null || file.ContentLength == 0)
            {
                return Json(new
                {

                    success = false,
                    message = "Please select a file."

                });
            }

            string extension = Path.GetExtension(file.FileName)?.ToLower();

            if (extension != ".xlsx" && extension != ".xls")
            {
                return Json(new
                {
                    success = false,
                    message = "Only Excel files (.xlsx and .xls) are allowed."
                });
            }

            string[] allowedContentTypes =
            {

                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", // .xlsx

                    "application/vnd.ms-excel" // .xls

                };

            if (!allowedContentTypes.Contains(file.ContentType))
            {
                return Json(new
                {
                    success = false,
                    message = "Invalid file type. Please upload a valid Excel file."
                });
            }

            string tempUploadFolder = Server.MapPath("~/BulkUpload/TempBulkUpload/");
            string successUploadFolder = Server.MapPath("~/BulkUpload/SucessBulkUpload/");

            if (!Directory.Exists(tempUploadFolder))
            {
                Directory.CreateDirectory(tempUploadFolder);
            }

            if (!Directory.Exists(successUploadFolder))
            {
                Directory.CreateDirectory(successUploadFolder);
            }

            string originalFileName = Path.GetFileNameWithoutExtension(file.FileName);
            extension = Path.GetExtension(file.FileName);

            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");

            string fileName = $"{originalFileName}_{timestamp}{extension}";

            tempFilePath = Path.Combine(tempUploadFolder, fileName);

            file.SaveAs(tempFilePath);

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            using (var package = new ExcelPackage(new FileInfo(tempFilePath)))
            {
                var worksheet = package.Workbook.Worksheets[0];

                if (worksheet.Dimension == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Excel sheet is empty."
                    });
                }
                string[] expectedHeaders;

                switch (dbLanguage.ToUpper())
                {
                    case "ORACLE":
                        expectedHeaders = new[]
                        {
                                "IPAddress",
                                "PortNo",
                                "DatabaseName",
                                "SID",
                                "AppCode",
                                "App_Name",
                                "DBUsername",
                                "DBPassword"

                            };
                        break;


                    case "MICROSOFT SQL SERVER":
                    case "POSTGRESQL":
                    case "MYSQL":
                    case "MONGODB":

                        expectedHeaders = new[]
                        {
                                "IPAddress",
                                "PortNo",
                                "DatabaseName",
                                "AppCode",
                                "App_Name",
                                "DBUsername",
                                "DBPassword"
                            };
                        break;

                    default:
                        return Json(new
                        {
                            success = false,
                            message = "Invalid database selected."
                        });
                }

                List<string> headerErrors = new List<string>();

                for (int col = 1; col <= expectedHeaders.Length; col++)
                {
                    string actualHeader = worksheet.Cells[1, col].Text.Trim();
                    if (!actualHeader.Equals(expectedHeaders[col - 1], StringComparison.OrdinalIgnoreCase))
                    {
                        headerErrors.Add(
                            $"Column {col}: Expected '{expectedHeaders[col - 1]}', Found '{actualHeader}'");
                    }
                }

                if (headerErrors.Any())
                {


                    //return Json(new
                    //{
                    //    success = false,
                    //    message = "Invalid Excel headers.Enter in this IPAddress\tPortNO\tDatabaseName\tSID\tAPPcode\tAPP_Name\tDBUsername\tDBPassword",
                    //    errors = headerErrors
                    //});



                    string errorMessage = "Invalid Excel headers:\n" + string.Join("\n", headerErrors);

                    return Json(new
                    {
                        success = false,
                        message = errorMessage,
                        errors = headerErrors
                    });



                }


                int rowCount = worksheet.Dimension.Rows;

                string conString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;
                using (OracleConnection con = new OracleConnection(conString))
                {

                    con.Open();

                    using (OracleTransaction transaction = con.BeginTransaction())
                    {
                        try

                        {
                            using (OracleCommand deleteCmd = new OracleCommand())
                            {

                                deleteCmd.Connection = con;
                                deleteCmd.Transaction = transaction;
                                deleteCmd.CommandText = "DELETE FROM MASTERDATABASE WHERE DBLANGUAGE = :DBLANGUAGE";
                                deleteCmd.Parameters.Add(":DBLANGUAGE", OracleDbType.Varchar2).Value = DatabaseId;
                                deleteCmd.ExecuteNonQuery();
                            }


                            string ipAddress = "";
                            string portNo = "";
                            string databaseName = "";
                            string sid = "";
                            string appCode = "";
                            string appName = "";
                            string DBUsername = "";
                            string DBPassword = "";



                            for (int row = 2; row <= rowCount; row++)

                            {

                                if (dbLanguage.Equals("Oracle", StringComparison.OrdinalIgnoreCase))
                                {
                                    ipAddress = worksheet.Cells[row, 1].Text.Trim();
                                    portNo = worksheet.Cells[row, 2].Text.Trim();
                                    databaseName = worksheet.Cells[row, 3].Text.Trim();
                                    sid = worksheet.Cells[row, 4].Text.Trim();
                                    appCode = worksheet.Cells[row, 5].Text.Trim();
                                    appName = worksheet.Cells[row, 6].Text.Trim();
                                    DBUsername = worksheet.Cells[row, 7].Text.Trim();
                                    DBPassword = worksheet.Cells[row, 8].Text.Trim();


                                    Dictionary<string, string> fields = new Dictionary<string, string>
                                        {
                                            { "IP Address", ipAddress },
                                            { "Port No", portNo },
                                            { "Database Name", databaseName },
                                            { "SID", sid },
                                            { "App Code", appCode },
                                            { "App Name", appName },
                                            { "DBUsername", DBUsername },
                                            { "DBPassword", DBPassword }
                                        };


                                    foreach (var field in fields)
                                    {
                                        if (ContainsMaliciousInput(field.Value))
                                            throw new Exception($"Row {row}: {field.Key} contains malicious content.");
                                    }

                                    bool isEntireRowBlank =

                                        string.IsNullOrWhiteSpace(ipAddress) &&
                                        string.IsNullOrWhiteSpace(portNo) &&
                                        string.IsNullOrWhiteSpace(databaseName) &&
                                        string.IsNullOrWhiteSpace(sid) &&
                                        string.IsNullOrWhiteSpace(appCode) &&
                                        string.IsNullOrWhiteSpace(appName) &&
                                          string.IsNullOrWhiteSpace(DBUsername) &&
                                        string.IsNullOrWhiteSpace(DBPassword);


                                    if (isEntireRowBlank)
                                    {
                                        continue;
                                    }

                                    if (string.IsNullOrWhiteSpace(ipAddress))

                                        throw new Exception("Row " + row + ": IP Address is blank.");

                                    if (string.IsNullOrWhiteSpace(portNo))

                                        throw new Exception("Row " + row + ": Port No is blank.");

                                    if (string.IsNullOrWhiteSpace(databaseName))

                                        throw new Exception("Row " + row + ": Database Name is blank.");

                                    //if (string.IsNullOrWhiteSpace(sid))

                                    //    throw new Exception("Row " + row + ": SID is blank.");


                                    if (dbLanguage.Equals("Oracle", StringComparison.OrdinalIgnoreCase))
                                    {
                                        if (string.IsNullOrWhiteSpace(sid))
                                            throw new Exception("Row " + row + ": SID is blank.");
                                    }

                                    if (string.IsNullOrWhiteSpace(appCode))

                                        throw new Exception("Row " + row + ": App Code is blank.");

                                    if (string.IsNullOrWhiteSpace(appName))

                                        throw new Exception("Row " + row + ": App Name is blank.");

                                    if (string.IsNullOrWhiteSpace(DBUsername))

                                        throw new Exception("Row " + row + ": DBUsername is blank.");


                                    if (string.IsNullOrWhiteSpace(DBPassword))

                                        throw new Exception("Row " + row + ": DBPassword is blank.");



                                    if (DBPassword.Length < 8 || DBPassword.Length > 15)
                                    {
                                        return Json(new
                                        {
                                            status = "VALIDATION_ERROR",
                                            message = "Password must be between 8 and 15 characters."
                                        });
                                    }

                                    if (!Regex.IsMatch(DBPassword, @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*#?&])[A-Za-z\d@$!%*#?&]{8,15}$"))
                                    {
                                        return Json(new
                                        {
                                            status = "VALIDATION_ERROR",
                                            message = "Password must contain at least one uppercase letter, one lowercase letter, one number and one special character."
                                        });
                                    }

                                }

                                else if (
                                            dbLanguage.Equals("MICROSOFT SQL SERVER", StringComparison.OrdinalIgnoreCase) ||
                                            dbLanguage.Equals("PostgreSQL", StringComparison.OrdinalIgnoreCase) ||
                                            dbLanguage.Equals("MySQL", StringComparison.OrdinalIgnoreCase) ||
                                            dbLanguage.Equals("MongoDB", StringComparison.OrdinalIgnoreCase)
                                        )
                                {


                                    ipAddress = worksheet.Cells[row, 1].Text.Trim();
                                    portNo = worksheet.Cells[row, 2].Text.Trim();
                                    databaseName = worksheet.Cells[row, 3].Text.Trim();

                                    sid = "";
                                    appCode = worksheet.Cells[row, 4].Text.Trim();
                                    appName = worksheet.Cells[row, 5].Text.Trim();
                                    DBUsername = worksheet.Cells[row, 6].Text.Trim();
                                    DBPassword = worksheet.Cells[row, 7].Text.Trim();



                                    Dictionary<string, string> fields = new Dictionary<string, string>
                                        {
                                            { "IP Address", ipAddress },
                                            { "Port No", portNo },
                                            { "Database Name", databaseName },
                                            { "SID", sid },
                                            { "App Code", appCode },
                                            { "App Name", appName },
                                            { "DBUsername", DBUsername },
                                            { "DBPassword", DBPassword }
                                        };


                                    foreach (var field in fields)
                                    {
                                        if (ContainsMaliciousInput(field.Value))
                                            throw new Exception($"Row {row}: {field.Key} contains malicious content.");
                                    }

                                    bool isEntireRowBlank =

                                        string.IsNullOrWhiteSpace(ipAddress) &&
                                        string.IsNullOrWhiteSpace(portNo) &&
                                        string.IsNullOrWhiteSpace(databaseName) &&
                                        string.IsNullOrWhiteSpace(sid) &&
                                        string.IsNullOrWhiteSpace(appCode) &&
                                        string.IsNullOrWhiteSpace(appName) &&
                                        string.IsNullOrWhiteSpace(DBUsername) &&
                                        string.IsNullOrWhiteSpace(DBPassword);


                                    if (isEntireRowBlank)
                                    {
                                        continue;
                                    }

                                    if (string.IsNullOrWhiteSpace(ipAddress))

                                        throw new Exception("Row " + row + ": IP Address is blank.");

                                    if (string.IsNullOrWhiteSpace(portNo))

                                        throw new Exception("Row " + row + ": Port No is blank.");

                                    if (string.IsNullOrWhiteSpace(databaseName))

                                        throw new Exception("Row " + row + ": Database Name is blank.");

                                    if (dbLanguage.Equals("Oracle", StringComparison.OrdinalIgnoreCase))
                                    {
                                        if (string.IsNullOrWhiteSpace(sid))
                                            throw new Exception("Row " + row + ": SID is blank.");
                                    }

                                    if (string.IsNullOrWhiteSpace(appCode))

                                        throw new Exception("Row " + row + ": App Code is blank.");

                                    if (string.IsNullOrWhiteSpace(appName))

                                        throw new Exception("Row " + row + ": App Name is blank.");

                                    if (string.IsNullOrWhiteSpace(DBUsername))

                                        throw new Exception("Row " + row + ": DBUsername is blank.");


                                    if (string.IsNullOrWhiteSpace(DBPassword))

                                        throw new Exception("Row " + row + ": DBPassword is blank.");

                                    if (DBPassword.Length < 8 || DBPassword.Length > 15)
                                    {
                                        return Json(new
                                        {
                                            status = "VALIDATION_ERROR",
                                            message = "Password must be between 8 and 15 characters."
                                        });
                                    }

                                    if (!Regex.IsMatch(DBPassword, @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*#?&])[A-Za-z\d@$!%*#?&]{8,15}$"))
                                    {
                                        return Json(new
                                        {
                                            status = "VALIDATION_ERROR",
                                            message = "Password must contain at least one uppercase letter, one lowercase letter, one number and one special character."
                                        });
                                    }

                                }

                                string encryptedDBPassword = SecurityHelper.Encrypt(DBPassword);

                                using (OracleCommand cmd = new OracleCommand("USP_INSERT_BULK_UPLOAD", con))

                                {

                                    cmd.CommandType = CommandType.StoredProcedure;

                                    cmd.Transaction = transaction;

                                    cmd.Parameters.Add("P_IPADDRESS", OracleDbType.Varchar2).Value = ipAddress;
                                    cmd.Parameters.Add("P_PORTNO", OracleDbType.Varchar2).Value = portNo;
                                    cmd.Parameters.Add("P_DATABASENAME", OracleDbType.Varchar2).Value = databaseName;
                                    cmd.Parameters.Add("P_SID", OracleDbType.Varchar2).Value = string.IsNullOrWhiteSpace(sid) ? (object)DBNull.Value : sid;
                                    // cmd.Parameters.Add("P_SID", OracleDbType.Varchar2).Value = sid;
                                    cmd.Parameters.Add("P_APPCODE", OracleDbType.Varchar2).Value = appCode;
                                    cmd.Parameters.Add("P_APPNAME", OracleDbType.Varchar2).Value = appName;
                                    cmd.Parameters.Add("P_CREATEDBY", OracleDbType.Varchar2).Value = employeeCode;
                                    cmd.Parameters.Add("P_FILENAME", OracleDbType.Varchar2).Value = fileName;
                                    cmd.Parameters.Add("P_DBLanguage", OracleDbType.Varchar2).Value = DatabaseId;
                                    cmd.Parameters.Add("P_DBUsername", OracleDbType.Varchar2).Value = DBUsername;
                                    cmd.Parameters.Add("P_DBPASSWORD", OracleDbType.Varchar2).Value = encryptedDBPassword;
                                    cmd.ExecuteNonQuery();

                                }
                            }

                            transaction.Commit();


                            string successFilePath = Path.Combine(successUploadFolder, fileName);

                            System.IO.File.Move(tempFilePath, successFilePath);



                            int result1 = 0;
                            result1 = _Idatabase.SaveBulkFileHistory(fileName, successFilePath, employeeCode, DatabaseId, dbLanguage);



                            // ===========================
                            // Save Audit
                            // ===========================
                            try
                            {
                                string role = Convert.ToString(Session["Role"]);

                                SaveUserAudit(
                                    employeeCode,
                                    role,
                                    DatabaseId.ToString(),
                                    "Bulk Upload",
                                    "INSERT",
                                    $"Bulk Uploaded - File Name: {fileName}, " +
                                    $"Database Language: {dbLanguage}, " +
                                    $"Database Language ID: {DatabaseId}, " +
                                    $"Total Records: {rowCount - 1}",
                                    "SUCCESS"

                                );
                            }
                            catch (Exception ex)
                            {
                                // Audit failure should not affect bulk upload



                                Logger.LogErrorForModel(
                                   nameof(DatabaseController),
                                   "_Idatabase_bulk upload_SaveUserAudit",
                                 ex);
                            }

                            return Json(new

                            {
                                success = true,
                                message = "Bulk upload successful",
                                filePath = tempFilePath

                            });

                        }

                        catch (Exception ex)
                        {

                            transaction.Rollback();

                            return Json(new
                            {
                                success = false,
                                message = "Upload failed. Old data restored and new upload rolled back. Error: " + ex.Message
                            });

                        }

                    }

                }

            }

        }

        catch (Exception ex)
        {


            return Json(new
            {
                success = false,
                message = ex.Message
            });

        }

    }









    public JsonResult CheckConnection(int masterId)
    {
        try
        {
            MasterDatabase db = _Idatabase.CheckConnectionData(masterId);

            if (db == null)
            {
                return Json(new
                {
                    status = "Failure",
                    message = "Database configuration not found."
                });
            }



            string password = SecurityHelper.SafeDecrypt(db.DatabasePassword);

           // string username = ConfigurationManager.AppSettings["DBUsername"];

            //---------------------------------------------------
            // Oracle
            //---------------------------------------------------

            if (db.DBLanguage == "1")
            {
                string oracleConn =
                    //$"Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST={db.IpAddressId})(PORT={db.Port}))(CONNECT_DATA=(SID={db.SID})));User Id={db.DatabaseUsername};Password={password};";
                $"Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST={db.IpAddressId})(PORT={db.Port}))(CONNECT_DATA=(SERVICE_NAME={db.SID})));User Id={db.DatabaseUsername};Password={password};";

                using (OracleConnection con = new OracleConnection(oracleConn))
                {
                    con.Open();
                }

                return Json(new
                {
                    status = "Success",
                    message = "Oracle connection successful."
                });
            }

            //---------------------------------------------------
            // SQL Server
            //---------------------------------------------------

            else if (db.DBLanguage == "2")
            {
                string sqlConn =
                    $"Server={db.IpAddressId},{db.Port};Database={db.DatabaseName};User Id={db.DatabaseUsername};Password={password};TrustServerCertificate=True;";

                using (SqlConnection con = new SqlConnection(sqlConn))
                {
                    con.Open();
                }

                return Json(new
                {
                    status = "Success",
                    message = "SQL Server connection successful."
                });
            }

            //---------------------------------------------------
            // PostgreSQL
            //---------------------------------------------------

            else if (db.DBLanguage == "3")
            {
                string pgConn =
                    $"Host={db.IpAddressId};Port={db.Port};Database={db.DatabaseName};Username={db.DatabaseUsername};Password={password};";

                using (NpgsqlConnection con = new NpgsqlConnection(pgConn))
                {
                    con.Open();
                }

                return Json(new
                {
                    status = "Success",
                    message = "PostgreSQL connection successful."
                });
            }

            //---------------------------------------------------
            // MySQL
            //---------------------------------------------------

            else if (db.DBLanguage == "4")
            {
                string myConn =
                    $"Server={db.IpAddressId};Port={db.Port};Database={db.DatabaseName};Uid={db.DatabaseUsername};Pwd={password};";

                using (MySqlConnection con = new MySqlConnection(myConn))
                {
                    con.Open();
                }

                return Json(new
                {
                    status = "Success",
                    message = "MySQL connection successful."
                });
            }

            //---------------------------------------------------
            // MongoDB
            //---------------------------------------------------

            else if (db.DBLanguage == "5")
            {
                string mongoConn =
                    $"mongodb://{db.DatabaseUsername}:{password}@{db.IpAddressId}:{db.Port}";

                var client = new MongoClient(mongoConn);

                client.ListDatabaseNames();

                return Json(new
                {
                    status = "Success",
                    message = "MongoDB connection successful."
                });
            }

            //---------------------------------------------------

            return Json(new
            {
                status = "Failure",
                message = "Unsupported database type."
            });
        }
        catch (OracleException ex)
        {
            string actualError = GetActualExceptionMessage(ex);

            return Json(new
            {
                status = "Failure",
                message = actualError
            });
        }
        catch (SqlException ex)
        {
            string actualError = GetActualExceptionMessage(ex);

            return Json(new
            {
                status = "Failure",
                message = actualError
            });
        }
        catch (NpgsqlException ex)
        {
            string actualError = GetActualExceptionMessage(ex);

            return Json(new
            {
                status = "Failure",
                message = actualError
            });
        }
        catch (MySqlException ex)
        {
            string actualError = GetActualExceptionMessage(ex);

            return Json(new
            {
                status = "Failure",
                message = actualError
            });
        }
        catch (MongoException ex)
        {
            string actualError = GetActualExceptionMessage(ex);

            return Json(new
            {
                status = "Failure",
                message = actualError
            });
        }
        catch (Exception ex)
        {
            string actualError = GetActualExceptionMessage(ex);

            return Json(new
            {
                status = "Failure",
                message = actualError
            });
        }

    }




    private string GetActualExceptionMessage(Exception ex)
    {
        var messages = new List<string>();

        Exception current = ex;

        while (current != null)
        {
            if (!string.IsNullOrWhiteSpace(current.Message))
            {
                messages.Add(current.Message);
            }

            current = current.InnerException;
        }

        return string.Join(" --> ", messages);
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

                nameof(DataImportController),

                nameof(SaveUserAudit),

                ex);

        }

    }





    public class BulkFileHistoryModel
    {
        public int FileId { get; set; }

        public string FileName { get; set; }

        public string CreatedBy { get; set; }

        public string CreatedDate { get; set; }

        public string DbLanguage { get; set; }

        public int DatabaseId { get; set; }
    }


    [HttpGet]
    public JsonResult GetBulkFileHistory(string search = null, string dbLanguage = null)
    {


        List<BulkFileHistoryModel> files = new List<BulkFileHistoryModel>();

        List<string> databaseLanguages = new List<string>();

        string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

        using (OracleConnection con = new OracleConnection(connectionString))
        {
            try
            {
                con.Open();

                using (OracleCommand cmd = new OracleCommand("GET_BULK_FILE_HISTORY", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.BindByName = true;


                    OracleParameter searchParam = new OracleParameter("P_SEARCH", OracleDbType.Varchar2);

                    searchParam.Direction = ParameterDirection.Input;

                    searchParam.Value = string.IsNullOrWhiteSpace(search) ? (object)DBNull.Value : search.Trim();

                    cmd.Parameters.Add(searchParam);


                    OracleParameter dbLanguageParam = new OracleParameter("P_DBLANGUAGE", OracleDbType.Varchar2);

                    dbLanguageParam.Direction = ParameterDirection.Input;

                    dbLanguageParam.Value = string.IsNullOrWhiteSpace(dbLanguage) ? (object)DBNull.Value : dbLanguage.Trim();

                    cmd.Parameters.Add(dbLanguageParam);


                    OracleParameter fileDataParam = new OracleParameter("P_FILE_DATA", OracleDbType.RefCursor);

                    fileDataParam.Direction = ParameterDirection.Output;

                    cmd.Parameters.Add(fileDataParam);


                    OracleParameter languageParam = new OracleParameter("P_DB_LANGUAGES", OracleDbType.RefCursor);

                    languageParam.Direction = ParameterDirection.Output;

                    cmd.Parameters.Add(languageParam);


                    using (OracleDataReader reader =
                           cmd.ExecuteReader())
                    {

                        while (reader.Read())
                        {
                            files.Add(
                                new BulkFileHistoryModel
                                {
                                    FileId = Convert.ToInt32(reader["FILE_ID"]),

                                    FileName = reader["FILE_NAME"].ToString(),

                                    CreatedBy = reader["CREATED_BY"] == DBNull.Value ? "" : reader["CREATED_BY"].ToString(),

                                    CreatedDate =
                                        reader["CREATED_DATE"] == DBNull.Value ? "" : Convert.ToDateTime(reader["CREATED_DATE"])
                                            .ToString("dd-MM-yyyy HH:mm:ss"),

                                    DbLanguage =
                                        reader["DBLANGUAGE"] == DBNull.Value ? "" : reader["DBLANGUAGE"].ToString(),

                                    DatabaseId =
                                        reader["DATABASE_ID"] == DBNull.Value ? 0 : Convert.ToInt32(reader["DATABASE_ID"])
                                }
                            );
                        }

                        if (reader.NextResult())
                        {
                            while (reader.Read())
                            {
                                if (reader["DBLANGUAGE"] != DBNull.Value)
                                {
                                    databaseLanguages.Add(reader["DBLANGUAGE"].ToString()
                                    );
                                }
                            }
                        }
                    }
                }


                return Json(
                    new
                    {
                        success = true,
                        data = files,
                        databaseLanguages = databaseLanguages
                    },
                    JsonRequestBehavior.AllowGet
                );
            }
            catch (Exception ex)
            {
                Logger.LogErrorForModel(
                    nameof(DatabaseController),
                    "GetBulkFileHistory",
                    ex
                );

                return Json(
                    new
                    {
                        success = false,
                        message =
                            "Unable to load uploaded Excel files."
                    },
                    JsonRequestBehavior.AllowGet
                );
            }
        }
    }


    [HttpGet]
    public ActionResult DownloadBulkFile(int fileId)
    {
        string fileName = null;
        string filePath = null;

        string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

        try
        {
            using (OracleConnection con = new OracleConnection(connectionString))
            {
                con.Open();

                string query = @"
                SELECT
                    FILE_NAME,
                    FILE_PATH
                FROM BULKFILEHISTORY
                WHERE FILE_ID = :FILE_ID";

                using (OracleCommand cmd = new OracleCommand(query, con))
                {
                    cmd.Parameters.Add("FILE_ID", OracleDbType.Int32).Value = fileId;

                    using (OracleDataReader reader = cmd.ExecuteReader())
                    {
                        if (!reader.Read())
                        {
                            return Json(
                                new
                                {
                                    success = false,
                                    message = "File record not found."
                                },
                                JsonRequestBehavior.AllowGet
                            );
                        }

                        fileName = reader["FILE_NAME"] == DBNull.Value ? "" : reader["FILE_NAME"].ToString();

                        filePath = reader["FILE_PATH"] == DBNull.Value ? "" : reader["FILE_PATH"].ToString();
                    }
                }
            }


            if (string.IsNullOrWhiteSpace(filePath))
            {
                return Json(
                    new
                    {
                        success = false,
                        message = "The uploaded file no longer exists."
                    },
                    JsonRequestBehavior.AllowGet
                );
            }


            if (!System.IO.File.Exists(filePath))
            {
                return Json(
                    new
                    {
                        success = false,
                        message = "The uploaded file no longer exists."
                    },
                    JsonRequestBehavior.AllowGet
                );
            }

            string contentType = MimeMapping.GetMimeMapping(fileName);

            return File(
                filePath,
                contentType,
                fileName
            );
        }
        catch (Exception ex)
        {
            Logger.LogErrorForModel(
                nameof(DataImportController),
                "DownloadBulkFile",
                ex
            );

            return Json(
                new
                {
                    success = false,
                    message = "Unable to download the file."
                },
                JsonRequestBehavior.AllowGet
            );
        }
    }



}

