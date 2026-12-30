 using Concrete;
using Interfaces;
using Models;
using Newtonsoft.Json;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Reflection;
using System.Web;
using System.Web.Mvc;

namespace ClaimsLive.Controllers
{
    [RoleAuthorize("Manager")]
    public class DBManagerController : Controller
    {

        private IDBManager _IDBConfig = new DBManagerConcrete();


        public ActionResult RequestSend()
        {
            // You can use the parameter 'i' if needed

            // Redirect to the Home action of DBConfigurationController
            return RedirectToAction("Index", "Home");
        }

        public ActionResult DownTime()
        {
            return View();
        }
        [RoleAuthorize("Manager")]
        public ActionResult IndexOracle()
        {

            Session["PRIMARY_IP"] = null;
            Session["ReportingManager"] = null;
            Session["IPAddressId"] = null;
            Session["DatabaseName"] = null;
            Session["SID"] = null;



            var result = BindOracle();
            ViewData["GridData"] = result;
            return View();


        }

        [RoleAuthorize("Manager")]
        public ActionResult SwitchToManager()
        {
            Session.Remove("Role");        // purana role (2) hatao
            Session.Remove("Rolename");

            Session["Role"] = null;
            Session["Rolename"] = null;

            Session["Role"] = "Manager";
            Session["Rolename"] = "Manager";

            return RedirectToAction("IndexOracle", "DBManager");
        }


        [RoleAuthorize("Manager")]
        public ActionResult SwitchToUser()
        {
            Session.Remove("Role");        // purana role (2) hatao
            Session.Remove("Rolename");

            Session["Role"] = null;
            Session["Rolename"] = null;

            Session["Role"] = "User";
            Session["Rolename"] = "User";

            if (DownTimeHelper.IsDownTime())
            {
                TempData["DownTime"] = "System is under maintenance!";
                return RedirectToAction("DownTime", "Home"); // 👈 yahan redirect karo
            }
            return RedirectToAction("Index", "Home");
        }


        [HttpPost]
        public JsonResult GetQueryDetailsOracle(int queryId)
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;
            try
            {
                // Update the connection string as per your Oracle configuration
                string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

                using (OracleConnection oracleCon = new OracleConnection(connectionString))
                {
                    oracleCon.Open(); // Open the connection

                    // Properly formatted SQL query
                    using (OracleCommand cmd = new OracleCommand("GetQueryDetailsById", oracleCon))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        // Input parameter
                        cmd.Parameters.Add("p_queryId", OracleDbType.Int32).Value = queryId;

                        // Output cursor
                        cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                        using (OracleDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                var queryDetails = new
                                {
                                    Query = reader["Query"].ToString(),
                                    Remark = reader["Remark"].ToString(),
                                    Q_ID = reader["Q_ID"].ToString(),
                                    FILEID = reader["FILEID"].ToString(),
                                    ERRORMESSAGE = reader["ERRORMESSAGE"].ToString(),
                                    query_reason = reader["query_reason"].ToString(),

                                };

                                return Json(new { success = true, query = queryDetails.Query, remark = queryDetails.Remark, errormessage = queryDetails.ERRORMESSAGE, FILEID = queryDetails.FILEID, query_reason = queryDetails.query_reason });
                            }
                            else
                            {
                                return Json(new { success = false, message = "Query details not found." });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Log the error
                Logger.LogErrorForModel(controllerName, methodName, ex);
                // Log the exception
                return Json(new { success = false, message = ex.Message });
            }
        }

        [RoleAuthorize("Manager")]
        [HttpGet]
        public JsonResult BindOracle()
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;
            try
            {
                if (Session["EmployeeCode"] == null)
                {
                    // Return a JSON response indicating session has expired
                    return Json(new { statuss = "SessionExpired" }, JsonRequestBehavior.AllowGet);
                }
                else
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
                    DataTable res = _IDBConfig.BindGridOracle(
                        Convert.ToString(Session["EmployeeCode"]),
                        search,
                        sortColumn,
                        orderDir,
                        startRec,
                        pageSize,
                        out totalRecords,
                        out filteredRecords
                    );
                    // Use the Oracle-specific method for binding grid data
                    ////   DataTable res = _IDBConfig.BindGridOracle(
                    //       Convert.ToString(Session["IPAddressId"]),
                    //       Convert.ToString(Session["DatabaseName"]),
                    //       Convert.ToString(Session["EmployeeCode"]));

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

        [RoleAuthorize("Manager")]
        [HttpPost]
        public JsonResult BindGridviewOracle()
        {
            try
            {
                string search = Request.Form["search[value]"];
                int draw = Convert.ToInt32(Request.Form["draw"]);
                int startRec = Convert.ToInt32(Request.Form["start"]);
                int pageSize = Convert.ToInt32(Request.Form["length"]);
                string orderColumn = Request.Form["order[0][column]"];
                string orderDir = Request.Form["order[0][dir]"];

                // Optional: Check for invalid session early
                if (Session["EmployeeCode"] == null)
                {
                    return Json(new { statuss = "SessionExpired" }, JsonRequestBehavior.AllowGet);
                }

                string sortColumn = Request.Form[$"columns[{orderColumn}][data]"];
                int totalRecords;
                int filteredRecords;
                // Optimized call to fetch paged data from Oracle
                DataTable dt = _IDBConfig.BindGridOracle(
                    Convert.ToString(Session["EmployeeCode"]),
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

        [HttpGet]
        [RoleAuthorize("Manager")]
        public JsonResult BindAuditOracle()
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;
            try
            {
                // Check if the session has expired
                if (Session["Employeecode"] == null)
                {
                    // Return a JSON response indicating session has expired
                    return Json(new { statuss = "SessionExpired" }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    // Fetch audit data from the database based on employee code
                    //DataTable res = _IDBConfig.BindAuditOracle(Convert.ToString(Session["IPAddressId"]), Convert.ToString(Session["DatabaseName"]), Convert.ToString(Session["EmployeeCode"]));

                    string search = Request.Form["search[value]"];
                    int draw = Convert.ToInt32(Request.Form["draw"]);
                    int startRec = Convert.ToInt32(Request.Form["start"]);
                    int pageSize = Convert.ToInt32(Request.Form["length"]);
                    string orderColumn = Request.Form["order[0][column]"];
                    string orderDir = Request.Form["order[0][dir]"];

                    // Optional: Check for invalid session early
                    if (Session["EmployeeCode"] == null)
                    {
                        return Json(new { statuss = "SessionExpired" }, JsonRequestBehavior.AllowGet);
                    }

                    string sortColumn = Request.Form[$"columns[{orderColumn}][data]"];
                    int totalRecords;
                    int filteredRecords;
                    // Optimized call to fetch paged data from Oracle
                    DataTable res = _IDBConfig.BindAuditOracle(
                        Convert.ToString(Session["EmployeeCode"]),
                        search,
                        sortColumn,
                        orderDir,
                        startRec,
                        pageSize,
                        out totalRecords,
                        out filteredRecords
                    );


                    TempData["Grid"] = res;

                    // Create a list to hold column information
                    List<string[]> _ListColumn = new List<string[]>();

                    // Loop through each column in the DataTable
                    foreach (DataColumn col in res.Columns)
                    {
                        _ListColumn.Add(new string[]
                        {
                    col.ColumnName.ToString(),
                    col.DataType.Name.ToString()
                        });
                    }

                    // Serialize the list of columns to JSON
                    var list = JsonConvert.SerializeObject(_ListColumn,
                        Formatting.None,
                        new JsonSerializerSettings()
                        {
                            ReferenceLoopHandling = ReferenceLoopHandling.Ignore
                        });

                    // Create a JSON result and set the maximum JSON length
                    var jsonResult = Json(list, JsonRequestBehavior.AllowGet);
                    jsonResult.MaxJsonLength = Int32.MaxValue;
                    return jsonResult;
                }
            }
            catch (Exception ex)
            {
                // Log the error
                Logger.LogErrorForModel(controllerName, methodName, ex);
                // Handle the exception
                throw ex;
            }
        }

        [RoleAuthorize("Manager")]
        [HttpPost]
        public JsonResult BindGridviewAuditOracle()
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;
            try
            {
                // Retrieve parameters from the request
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
                DataTable dt = _IDBConfig.BindAuditOracle(
                    Convert.ToString(Session["EmployeeCode"]),
                    search,
                    sortColumn,
                    orderDir,
                    startRec,
                    pageSize,
                    out totalRecords,
                    out filteredRecords
                );
                // Total records in the DataTable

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
                // Log the error
                Logger.LogErrorForModel(controllerName, methodName, ex);
                // Handle exceptions and optionally log the error
                throw;
            }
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

        [RoleAuthorize("Manager")]
        [HttpPost]
        public ActionResult ManagerViewOracle(string actionType, string queryId)
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;
            try
            {


                string decodedQueryId = HttpUtility.UrlDecode(queryId);
                int queryIdInt;


                TempData["QueryId"] = string.IsNullOrEmpty(decodedQueryId) ? "Invalid Query ID" : decodedQueryId;



                if (int.TryParse(decodedQueryId, out queryIdInt))
                {


                    var data = FetchDataFromDatabaseOracle(queryIdInt);
                    ViewBag.Query = data.Query;
                    ViewBag.ActionType = actionType;
                    TempData["QueryId"] = decodedQueryId;

                }
                else
                {
                    ViewBag.Status = "Invalid Query ID";
                }

                return View();
            }
            catch (Exception ex)
            {
                // Log the error
                Logger.LogErrorForModel(controllerName, methodName, ex);

                // Handle the error gracefully and return an error view or message
                ViewBag.ErrorMessage = "An error occurred while processing your request.";
                return View("Error"); // You can replace "Error" with an actual error view
            }

        }



        private Oracle_QueryAllocation FetchDataFromDatabaseOracle(int queryId)
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;
            Oracle_QueryAllocation data = null;
            string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

            using (var conn = new OracleConnection(connectionString))
            {
                try
                {
                    conn.Open();
                    Console.WriteLine("Oracle connection opened successfully.");

                    using (var cmd = new OracleCommand("SELECT * FROM QueryAllocation WHERE Q_ID = :queryId", conn))
                    {
                        cmd.Parameters.Add(new OracleParameter("queryId", OracleDbType.Int32) { Value = queryId });
                        Console.WriteLine($"Executing SQL: {cmd.CommandText} with Query ID: {queryId}");

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.HasRows)
                            {
                                Console.WriteLine("Data found for the provided Query ID.");
                                if (reader.Read())
                                {
                                    data = new Oracle_QueryAllocation
                                    {
                                        Q_ID = reader.GetInt32(reader.GetOrdinal("Q_ID")),
                                        Query = reader.IsDBNull(reader.GetOrdinal("Query")) ? null : reader.GetString(reader.GetOrdinal("Query")),
                                        Status = reader.IsDBNull(reader.GetOrdinal("Status")) ? null : reader.GetString(reader.GetOrdinal("Status")),

                                    };
                                }
                            }
                            else
                            {
                                Console.WriteLine("No data found for the provided Query ID.");
                            }
                        }
                    }
                }
                catch (OracleException ex)
                {
                    // Log the error
                    Logger.LogErrorForModel(controllerName, methodName, ex);
                    Console.WriteLine($"An error occurred: {ex.Message}");
                    // Handle or rethrow exception as necessary
                }
                finally
                {
                    conn.Close();
                    Console.WriteLine("Oracle connection closed.");
                }
            }

            return data;
        }

        [RoleAuthorize("Manager")]
        public JsonResult UpdateByQueryOracle(string Status)
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;
            TempData.Keep();
            try
            {
                if (string.IsNullOrEmpty(Status))
                {
                    return Json(new { statuss = "Error" }, JsonRequestBehavior.AllowGet);
                }
                if (TempData["QueryId"] == null || Session["Employeecode"] == null)
                {
                    return Json(new { status = "SessionExpired" }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    int queryId = Convert.ToInt32(TempData["QueryId"]);



                    string employeecode = Convert.ToString(Session["EmployeeCode"]);
                    string errorMessage;
                    bool canProceed = CheckAccessAndStatus(queryId, employeecode, out errorMessage);

                    if (!canProceed)
                    {
                        return Json(new { status = "Error", message = errorMessage }, JsonRequestBehavior.AllowGet);
                    }



                    // Call the Oracle-specific update method
                    int result = _IDBConfig.UpdateByQueryOracle(Status, Convert.ToString(Session["Employeecode"]), queryId);

                    // Call the Oracle-specific method to get the query text by query ID
                    string QueryText = _IDBConfig.GetQueryTextByIdOracle(queryId);

                    if (QueryText == null)
                    {
                        return Json(new { status = "Error", message = "Query not found" }, JsonRequestBehavior.AllowGet);
                    }

                    if (result == -1)
                    {

                        //int q_id = queryId;
                        //string Email = "Approved";
                        //string Remark = null;

                        //   SendApprovalEmail(q_id, Email, Remark);




                        return Json(new { status = "Success" }, JsonRequestBehavior.AllowGet);
                    }
                    else
                    {
                        int q_id = queryId;

                        int result1 = _IDBConfig.InsertAuditDataOracle(
                            Convert.ToString(Session["UserId"]),
                            Convert.ToInt32(Session["IPAddressId"]),
                            Convert.ToString(Session["DatabaseName"]),
                            QueryText,
                             q_id,
                            DateTime.Now,
                            "N",  // Assuming 'N' stands for some status code
                            "DT"
                        );

                        return Json(new { status = "Failure" }, JsonRequestBehavior.AllowGet);
                    }
                }
            }
            catch (Exception ex)
            {
                // Log the error
                Logger.LogErrorForModel(controllerName, methodName, ex);
                // For example: _logger.LogError(ex, "An error occurred while updating by query");
                return Json(new { status = "Error", message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        [RoleAuthorize("Manager")]
        public JsonResult RejectByQueryOracle(string Status, string Remark)
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;
            TempData.Keep();
            try
            {
                if (string.IsNullOrEmpty(Status) || string.IsNullOrEmpty(Remark))
                {
                    return Json(new { statuss = "Error" }, JsonRequestBehavior.AllowGet);
                }
                // Check if TempData["QueryId"] or Session["Employeecode"] is null
                if (TempData["QueryId"] == null || Session["Employeecode"] == null)
                {
                    return Json(new { status = "SessionExpired" }, JsonRequestBehavior.AllowGet);
                }

                int queryId = Convert.ToInt32(TempData["QueryId"]);


                string employeecode = Convert.ToString(Session["EmployeeCode"]);
                string errorMessage;
                bool canProceed = CheckAccessAndStatus(queryId, employeecode, out errorMessage);

                if (!canProceed)
                {
                    return Json(new { status = "Error", message = errorMessage }, JsonRequestBehavior.AllowGet);
                }





                // Call the Oracle-specific method to reject the query
                int result = _IDBConfig.RejectByQueryOracle(Status, Convert.ToString(Session["Employeecode"]), queryId, Remark);

                // Call the Oracle-specific method to get the query text by query ID
                string QueryText = _IDBConfig.GetQueryTextByIdOracle(queryId);

                if (QueryText == null)
                {
                    return Json(new { status = "Error", message = "Query not found" }, JsonRequestBehavior.AllowGet);
                }

                int q_id = queryId;
                string Email = "Reject";


                if (result == -1)
                {
                    // SendApprovalEmail(q_id, Email, Remark);
                    return Json(new { status = "Success" }, JsonRequestBehavior.AllowGet);

                }
                else
                {
                    int result1 = _IDBConfig.InsertAuditDataOracle(
                        Convert.ToString(Session["UserId"]),
                        Convert.ToInt32(Session["IPAddressId"]),
                        Convert.ToString(Session["DatabaseName"]),
                        QueryText,
                        q_id,
                        DateTime.Now,
                        "N",  // Assuming 'N' stands for some status code
                        "DT"
                    );

                    return Json(new { status = "Failure" }, JsonRequestBehavior.AllowGet);
                }

            }
            catch (Exception ex)
            {
                // Log the error
                Logger.LogErrorForModel(controllerName, methodName, ex);
                // For example: _logger.LogError(ex, "An error occurred while rejecting the query");
                return Json(new { status = "Error", message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        [RoleAuthorize("Manager")]
        public ActionResult DownloadFileOracle(int fileId)
        {
            if (fileId == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest, "File ID is required.");
            }



            string employeecode = Convert.ToString(Session["EmployeeCode"]);

            // bool hasPermission = CheckFileAccessPermission(fileId, employeecode);
            bool hasPermission = CheckFileAccessPermission(fileId, employeecode, "FILEID");

            if (!hasPermission)
            {
                //return Json(new { success = false, message = "Access denied. You do not have permission to download this file." }, JsonRequestBehavior.AllowGet);
                return HttpNotFound("Access denied. You do not have permission to download this file..");

            }


            string filePath = _IDBConfig.GetFilePathFromFileIdOracle(fileId);
            if (filePath == null || !System.IO.File.Exists(filePath))
            {
                return Json(new { success = false, message = "File not found." }, JsonRequestBehavior.AllowGet);
            }


            string fileName = Path.GetFileName(filePath);

            byte[] fileBytes = System.IO.File.ReadAllBytes(filePath);

            // Convert the file to Base64 to send it through JSON
            string fileContent = Convert.ToBase64String(fileBytes);

            return Json(new
            {
                success = true,
                fileName = fileName,
                fileContent = fileContent
            }, JsonRequestBehavior.AllowGet);
        }
       



         [HttpGet]
         [RoleAuthorize("Manager")]
        public ActionResult DownloadFileOracle_ForSpool(int? fileId)
        {
            if (Session["EmployeeCode"] == null)
            {
                return RedirectToAction("LoggedOut", new { status = "SESSION_EXPIRED" });
            }
            int Q_id = fileId.Value;


            string filePath = _IDBConfig.DownloadFileOracle_ForSpool(Q_id);

            if (string.IsNullOrEmpty(filePath))
                return HttpNotFound("File path not found.");

            string employeecode = Convert.ToString(Session["EmployeeCode"]);
            bool hasPermission = CheckFileAccessPermission(Q_id, employeecode, "Q_ID");

            if (!hasPermission)
                return Json(new { success = false, message = "Access denied. You do not have permission to download this file" }, JsonRequestBehavior.AllowGet);

            // ✅ CASE 1: FILE (.zip / .txt / .xlsx etc.)
            if (System.IO.File.Exists(filePath))
            {
                string fileName = Path.GetFileName(filePath);
                byte[] fileBytes = System.IO.File.ReadAllBytes(filePath);

                return File(fileBytes, "application/octet-stream", fileName);
            }

            // ✅ CASE 2: FOLDER → ZIP IT ON THE FLY
            else if (Directory.Exists(filePath))
            {
                string tempZipPath = filePath.TrimEnd('\\') + ".zip";

                // Delete if already exists
                if (System.IO.File.Exists(tempZipPath))
                    System.IO.File.Delete(tempZipPath);

                // Create zip
                ZipFile.CreateFromDirectory(filePath, tempZipPath);

                byte[] fileBytes = System.IO.File.ReadAllBytes(tempZipPath);

                return File(fileBytes, "application/zip", Path.GetFileName(tempZipPath));
            }

            // ❌ NOT FOUND
            else
            {
                return HttpNotFound("File not found.");
            }
        }



        public void SendApprovalEmail(int q_id, string Email, string Remark)
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;
            try
            {
                System.Net.ServicePointManager.SecurityProtocol =
                    SecurityProtocolType.Tls |
                    SecurityProtocolType.Tls11 |
                    SecurityProtocolType.Tls12;

                // Declaring Mail Variables
                string fromEmail = ConfigurationManager.AppSettings.Get("FromEmailID");
                string fromEmailPassword = ConfigurationManager.AppSettings.Get("EmailPassword");
                int SMTPPort = Convert.ToInt32(ConfigurationManager.AppSettings.Get("SMTPPort"));
                string Host = ConfigurationManager.AppSettings.Get("Host");

                SmtpClient smtp = new SmtpClient(Host, SMTPPort)
                {

                    Credentials = new NetworkCredential(fromEmail, fromEmailPassword),
                    EnableSsl = false,
                    DeliveryMethod = SmtpDeliveryMethod.Network

                };

                string Managername = Session["Employeecode"].ToString();

                MailMessage message = new MailMessage();
                string oracleConnectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

                using (OracleConnection oracleCon = new OracleConnection(oracleConnectionString))
                {
                    oracleCon.Open();

                    // Retrieve email, username, and IP address
                    string selectEmailQuery = @"SELECT employeecode FROM queryallocation  WHERE Q_id = :q_id";

                    string selectIpAddressQuery = @"SELECT IPADDRESS FROM queryallocation  WHERE Q_ID = :q_id";

                    string selectDatabaseQuery = "SELECT DATABASENAME FROM queryallocation WHERE Q_ID = :q_id";

                    string emailAddress = null;
                    string ipAddressNo = null;
                    string databaseName = null;
                    string username = null;

                    // Fetching employee details
                    using (OracleCommand cmd = new OracleCommand(selectEmailQuery, oracleCon))
                    {
                        cmd.Parameters.Add(new OracleParameter("Q_ID", OracleDbType.Int32)).Value = q_id;

                        emailAddress = Convert.ToString(cmd.ExecuteScalar());
                    }


                    List<string> emailList = new List<string>();
                    if (!string.IsNullOrEmpty(emailAddress))
                    { // Extract everything inside ( )


                        if (!string.IsNullOrEmpty(emailAddress))
                        {
                            emailList.Add(emailAddress + "@axisbank.com");

                        }

                    }

                    // Fetching IP address
                    using (OracleCommand cmd = new OracleCommand(selectIpAddressQuery, oracleCon))
                    {
                        cmd.Parameters.Add(new OracleParameter("Q_ID", OracleDbType.Int32)).Value = q_id;
                        ipAddressNo = Convert.ToString(cmd.ExecuteScalar());
                    }

                    // Fetching database name
                    using (OracleCommand cmd = new OracleCommand(selectDatabaseQuery, oracleCon))
                    {
                        cmd.Parameters.Add(new OracleParameter("Q_ID", OracleDbType.Int32)).Value = q_id;
                        databaseName = Convert.ToString(cmd.ExecuteScalar());
                    }

                    // Prepare email
                    message.From = new MailAddress(fromEmail);

                    if (Email == "Approved")
                    {
                        message.Subject = "Sent Query Approved";
                        message.IsBodyHtml = true;
                        message.Body = $@"Dear sender,<br/><br/>
                      At {DateTime.Now}, {Managername} has Approved query (Query ID: {q_id}) from Server IP {ipAddressNo} and Database {databaseName}.<br/><br/>
                      Please review it and take the appropriate action.<br/><br/>
                      Please enter your login credentials in the URL mentioned below.<br/><br/>
                      Application URL: <a href='https://dbupdate.axisb.com/'>[Dbupdate]</a><br/><br/>

                Regards,<br/>{Managername}";
                    }
                    else if (Email == "Reject")
                    {
                        message.Subject = "Sent Query Rejected";
                        message.IsBodyHtml = true;
                        message.Body = $@"Dear sender,<br/><br/>
                At {DateTime.Now}, {Managername} has Rejected query (Query ID: {q_id}) from Server IP {ipAddressNo} and Database {databaseName}.<br/><br/>
                Rejected reason: {Remark}.<br/><br/>
                Please review it.<br/><br/>
                Please enter your login credentials in the URL mentioned below.<br/><br/>
                Application URL: <a href='https://dbupdate.axisb.com/'>[Dbupdate]</a><br/><br/>

                Regards,<br/>{Managername}";
                    }

                    foreach (string email in emailList)
                    {
                        message.To.Add(new MailAddress(email));
                    }

                    try
                    {
                        smtp.Send(message);
                        smtp.Dispose();
                        // Log audit success
                        int resultMail = _IDBConfig.SaveEmailAuditData(Convert.ToString(Session["UserId"]), ipAddressNo, databaseName, "N/A", Email, DateTime.Now, "Manager", "Email sent successfully", null, q_id);
                    }
                    catch (Exception ex)
                    {
                        // Log the error
                        Logger.LogErrorForModel(controllerName, methodName, ex);
                        // Log audit failure
                        int resultMail = _IDBConfig.SaveEmailAuditData(Convert.ToString(Session["UserId"]), ipAddressNo, databaseName, "N/A", Email, DateTime.Now, "Manager", "Email sending failed", ex.Message, q_id);
                    }
                }
            }
            catch (Exception ex)
            {
                // Log the error
                Logger.LogErrorForModel(controllerName, methodName, ex);
                // Handle general failure
            }
        }



        private bool CheckAccessAndStatus(int queryId, string employeeCode, out string errorMessage)
        {


            // string employee = "dsadsa";
            errorMessage = null;
            try
            {
                string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;
                using (var connection = new OracleConnection(connectionString))
                {
                    connection.Open();

                    // Fix: use the parameter properly in query string and Oracle INSTR syntax
                    string permissionQuery = @"
          SELECT COUNT(*) FROM queryallocation 
          WHERE Q_id = :queryId 
            AND INSTR(UPPER(REPORTINGMANAGER), '(' || UPPER(:employeeCode) || ')') > 0";

                    using (var permissionCmd = new OracleCommand(permissionQuery, connection))
                    {
                        permissionCmd.Parameters.Add(new OracleParameter("queryId", queryId));
                        permissionCmd.Parameters.Add(new OracleParameter("employeeCode", employeeCode));

                        int count = Convert.ToInt32(permissionCmd.ExecuteScalar());

                        if (count == 0) // No access
                        {
                            errorMessage = "You do not have permission to access this query.";
                            return false;
                        }
                    }

                    string statusQuery = @"SELECT STATUS FROM QUERYALLOCATION WHERE Q_ID = :QueryId";
                    using (var statusCmd = new OracleCommand(statusQuery, connection))
                    {
                        statusCmd.Parameters.Add(new OracleParameter("QueryId", queryId));

                        object result = statusCmd.ExecuteScalar();

                        if (result == null || !string.Equals(result.ToString().Trim(), "P", StringComparison.OrdinalIgnoreCase))
                        {
                            errorMessage = "Query is already executed or not in an approvable state.";
                            return false;
                        }
                    }
                }
                return true; // Access granted and status is 'P'
            }
            catch (Exception)
            {
                errorMessage = "An unexpected error occurred.";
                return false;
            }
        }






        public bool CheckFileAccessPermission(int idValue, string employeeCode, string idColumnName = "FILEID")
        {
            try
            {
                // Validate column name to avoid SQL Injection
                if (idColumnName != "FILEID" && idColumnName != "Q_ID")
                    throw new ArgumentException("Invalid column name");

                string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

                using (var connection = new OracleConnection(connectionString))
                {
                    connection.Open();

                    // REGEXP_LIKE for case-sensitive match of (employeeCode)
                    string query = $@"
                SELECT COUNT(*) 
                FROM QUERYALLOCATION 
                WHERE {idColumnName} = :idValue 
                AND INSTR(UPPER(REPORTINGMANAGER), '(' || UPPER(:employeeCode) || ')') > 0";

                    using (var command = new OracleCommand(query, connection))
                    {
                        command.Parameters.Add(new OracleParameter("idValue", idValue));
                        //command.Parameters.Add(new OracleParameter("employeeCode", employeeCode.ToUpperInvariant())); // Force uppercase for consistency
                        command.Parameters.Add(new OracleParameter("employeeCode", employeeCode)); // Force uppercase for consistency

                        int count = Convert.ToInt32(command.ExecuteScalar());
                        return count > 0;
                    }
                }
            }
            catch
            {
                return false;
            }
        }






        [RoleAuthorize("Manager")]
        [HttpGet]
        public JsonResult GetChildQueryColumns(int qid)
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            try
            {
                if (Session["Employeecode"] == null)
                {
                    return Json(
                        new { statuss = "SessionExpired" },
                        JsonRequestBehavior.AllowGet
                    );
                }

                int totalRecords;
                int filteredRecords;
                DataTable dt = _IDBConfig.GetChildQueryHistory(
                    qid,
                    string.Empty,
                    0,
                    1,
                    out totalRecords,
                    out filteredRecords
                );

                List<string[]> columns = new List<string[]>();

                if (dt != null)
                {
                    foreach (DataColumn col in dt.Columns)
                    {
                        columns.Add(new string[]
                        {
             col.ColumnName,
             col.DataType.Name
                        });
                    }
                }

                return Json(columns, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Logger.LogErrorForModel(controllerName, methodName, ex);
                throw;
            }
        }



        [RoleAuthorize("Manager")]
        [HttpPost]
        public JsonResult GetChildQueryHistory(int qid)
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            try
            {
                if (Session["Employeecode"] == null)
                {
                    return Json(new
                    {
                        statuss = "SessionExpired"
                    });
                }

                string search = Request.Form["search[value]"];

                int draw = Convert.ToInt32(Request.Form["draw"] ?? "1");

                int startRec = Convert.ToInt32(Request.Form["start"] ?? "0");

                int pageSize = Convert.ToInt32(Request.Form["length"] ?? "10");

                int totalRecords;
                int filteredRecords;

                DataTable dt = _IDBConfig.GetChildQueryHistory(
                    qid,
                    search,
                    startRec,
                    pageSize,
                    out totalRecords,
                    out filteredRecords
                );

                var listData = new List<Dictionary<string, object>>();

                foreach (DataRow row in dt.Rows)
                {
                    var dict = new Dictionary<string, object>();

                    foreach (DataColumn col in dt.Columns)
                    {
                        dict[col.ColumnName] =
                            row[col] == DBNull.Value ? null : row[col];
                    }

                    listData.Add(dict);
                }

                return Json(new
                {
                    draw = draw,
                    recordsTotal = totalRecords,
                    recordsFiltered = filteredRecords,
                    data = listData
                });

            }
            catch (Exception ex)
            {
                Logger.LogErrorForModel(controllerName, methodName, ex);
                throw;
            }
        }


    }
}