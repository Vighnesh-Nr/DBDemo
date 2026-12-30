using Concrete;
using gudusoft.gsqlparser;
using gudusoft.gsqlparser.stmt;
using Interfaces;
using MathNet.Numerics.LinearAlgebra.Factorization;
using Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NPOI.SS.UserModel;
using NPOI.XSSF.Streaming;
using NPOI.XSSF.UserModel;  // For .xlsx files
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Entity.Core.Common.CommandTrees.ExpressionBuilder;
using System.Data.SqlClient;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Channels;
using System.Web;
using System.Web.Mvc;
using System.Web.Services.Description;


namespace ClaimsLive.Controllers
{
    public class DBConfigurationController : Controller
    {
        private IDBConfiguration _IDBConfig = new DBConfigurationConcrete();
        private IHome _IHome = new HomeConcrete();
        string Username = ConfigurationManager.AppSettings.Get("DBUsername");
        string Password = ConfigurationManager.AppSettings.Get("DBPassword");


        public class OracleTransactionManager
        {
            private OracleConnection _connection;
            private OracleTransaction _transaction;
            private string _connectionString;

            public OracleTransactionManager(string connectionString)
            {
                _connectionString = connectionString;
            }

            public void StartTransaction()
            {
                if (_connection == null)
                {
                    _connection = new OracleConnection(_connectionString);
                    _connection.Open();
                }

                if (_transaction == null)
                {
                    _transaction = _connection.BeginTransaction();
                }
            }

            public OracleConnection Connection => _connection;

            public OracleTransaction Transaction => _transaction;

            public void CommitTransaction()
            {
                if (_transaction != null)
                {
                    _transaction.Commit();
                    _transaction.Dispose();
                    _transaction = null;
                }
            }

            public void RollbackTransaction()
            {
                if (_transaction != null)
                {
                    _transaction.Rollback();
                    _transaction.Dispose();
                    _transaction = null;
                }
            }

            public void Dispose()
            {
                if (_transaction != null)
                {
                    _transaction.Dispose();
                }
                if (_connection != null)
                {
                    _connection.Close();
                    _connection.Dispose();
                    _connection = null;
                }
            }

        }



        //------------------------------------------------------------User View--------------------------------------------------------------------------------------

   
        [RoleAuthorize("User")]
        [HttpGet]
        public ActionResult Listoracle()
        {
            if (Session["EmployeeCode"] == null)
            {
                return RedirectToAction("LoggedOut", new { status = "SESSION_EXPIRED" });
            }
            Session["QueryLogs"] = null;
            Session["TransactionManager"] = null;
            return View();
        }

        //------------------------------------------------------------User Allocation --------------------------------------------------------------------------------------

        [HttpGet]
        [RoleAuthorize("User")]
        public JsonResult BindOracle()
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;
            try
            {
                if (Session["IPAddressId"] == null || Session["DatabaseName"] == null || Session["Employeecode"] == null || Session["DatabaseLanguage"] == null)
                {
                    return Json(new
                    {
                        statuss = "SessionExpired",
                        message = "Your session has expired. Please login again."
                    }, JsonRequestBehavior.AllowGet);
                }


                else
                {
                    string databaseLanguage = Convert.ToString(Session["DatabaseLanguage"]);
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
                        Convert.ToString(Session["IPAddressId"]),
                        Convert.ToString(Session["DatabaseName"]),
                        Convert.ToString(Session["EmployeeCode"]),
                        databaseLanguage,
                        search,
                        sortColumn,
                        orderDir,
                        startRec,
                        pageSize,
                        out totalRecords,
                        out filteredRecords
                    );


                    // Show SID only for DatabaseLanguage = 1
                    string dbLanguage = Convert.ToString(Session["DatabaseLanguage"]);

                    if (dbLanguage != "1" && res.Columns.Contains("SID"))
                    {
                        res.Columns.Remove("SID");
                    }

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

        [HttpPost]
        [RoleAuthorize("User")]
        public JsonResult BindGridOracle()
        {
            try
            {
                string search = Request.Form["search[value]"] ?? "";

                int draw = Convert.ToInt32(Request.Form["draw"] ?? "1");
                int startRec = Convert.ToInt32(Request.Form["start"] ?? "0");
                int pageSize = Convert.ToInt32(Request.Form["length"] ?? "10");

                string orderColumn = Request.Form["order[0][column]"] ?? "0";
                string orderDir = Request.Form["order[0][dir]"] ?? "Desc";

                // Optional: Check for invalid session early
                if (Session["IPAddressId"] == null ||
                 Session["DatabaseName"] == null ||
                 Session["EmployeeCode"] == null ||
                 Session["DatabaseLanguage"] == null)
                {
                    return Json(new { statuss = "SessionExpired" }, JsonRequestBehavior.AllowGet);
                }

                string databaseLanguage = Convert.ToString(Session["DatabaseLanguage"]);

                string sortColumn = Request.Form[$"columns[{orderColumn}][data]"];
                int totalRecords;
                int filteredRecords;
                // Optimized call to fetch paged data from Oracle
                DataTable dt = _IDBConfig.BindGridOracle(
                     Convert.ToString(Session["IPAddressId"]),
                     Convert.ToString(Session["DatabaseName"]),
                     Convert.ToString(Session["EmployeeCode"]),
                     databaseLanguage,
                     search,
                     sortColumn,
                     orderDir,
                     startRec,
                     pageSize,
                     out totalRecords,
                     out filteredRecords
                 );



                // Show SID only for DatabaseLanguage = 1
                string dbLanguage = Convert.ToString(Session["DatabaseLanguage"]);

                if (dbLanguage != "1" && dt.Columns.Contains("SID"))
                {
                    dt.Columns.Remove("SID");
                }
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



        //------------------------------------------------------------User Audit--------------------------------------------------------------------------------------

        [RoleAuthorize("User")]
        [HttpGet]
        public JsonResult BindAuditOracle()
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;
            try
            {
                if (Session["IPAddressId"] == null ||
                 Session["DatabaseName"] == null ||
                 Session["EmployeeCode"] == null ||
                 Session["DatabaseLanguage"] == null)
                {
                    return Json(new { statuss = "SessionExpired" }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    // Fetch audit data from the database based on employee code
                    //DataTable res = _IDBConfig.BindAuditOracle(Convert.ToString(Session["IPAddressId"]), Convert.ToString(Session["DatabaseName"]), Convert.ToString(Session["EmployeeCode"]));

                    string databaseLanguage = Convert.ToString(Session["DatabaseLanguage"]);
                    string search = Request.Form["search[value]"] ?? "";

                    int draw = Convert.ToInt32(Request.Form["draw"] ?? "1");
                    int startRec = Convert.ToInt32(Request.Form["start"] ?? "0");
                    int pageSize = Convert.ToInt32(Request.Form["length"] ?? "10");

                    string orderColumn = Request.Form["order[0][column]"] ?? "0";
                    string orderDir = Request.Form["order[0][dir]"] ?? "Desc";

                    // Optional: Check for invalid session early
                    if (Session["IPAddressId"] == null || Session["DatabaseName"] == null || Session["EmployeeCode"] == null)
                    {
                        return Json(new { statuss = "SessionExpired" }, JsonRequestBehavior.AllowGet);
                    }

                    string sortColumn = Request.Form[$"columns[{orderColumn}][data]"];
                    int totalRecords;
                    int filteredRecords;


                    DataTable res = _IDBConfig.BindAuditOracle(
                        Convert.ToString(Session["IPAddressId"]),
                        Convert.ToString(Session["DatabaseName"]),
                        Convert.ToString(Session["EmployeeCode"]),
                        databaseLanguage,
                        search,
                        sortColumn,
                        orderDir,
                        startRec,
                        pageSize,
                        out totalRecords,
                        out filteredRecords
                    );


                    // Show SID only for DatabaseLanguage = 1
                    string dbLanguage = Convert.ToString(Session["DatabaseLanguage"]);

                    if (dbLanguage != "1" && res.Columns.Contains("SID"))
                    {
                        res.Columns.Remove("SID");
                    }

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



        [RoleAuthorize("User")]
        [HttpPost]
        public JsonResult BindGridviewAuditOracle()
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;
            try
            {

                string search = Request.Form["search[value]"] ?? "";

                int draw = Convert.ToInt32(Request.Form["draw"] ?? "1");
                int startRec = Convert.ToInt32(Request.Form["start"] ?? "0");
                int pageSize = Convert.ToInt32(Request.Form["length"] ?? "10");

                string orderColumn = Request.Form["order[0][column]"] ?? "0";
                string orderDir = Request.Form["order[0][dir]"] ?? "Desc";


                string sortColumn = Request.Form[$"columns[{orderColumn}][data]"];
                int totalRecords;
                int filteredRecords;



                string databaseLanguage = Convert.ToString(Session["DatabaseLanguage"]);
                DataTable dt = _IDBConfig.BindAuditOracle(
                        Convert.ToString(Session["IPAddressId"]),
                        Convert.ToString(Session["DatabaseName"]),
                        Convert.ToString(Session["EmployeeCode"]),
                        databaseLanguage,
                        search,
                        sortColumn,
                        orderDir,
                        startRec,
                        pageSize,
                        out totalRecords,
                        out filteredRecords
                    );



                // Show SID only for DatabaseLanguage = 1
                string dbLanguage = Convert.ToString(Session["DatabaseLanguage"]);

                if (dbLanguage != "1" && dt.Columns.Contains("SID"))
                {
                    dt.Columns.Remove("SID");
                }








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

        //------------------------------------------------------------user view Query_History-------------------------------------------------------------------------------------

   

        [RoleAuthorize("User")]
        [HttpGet]
        public ActionResult Query_History()
        {
            //if (Session["TicketRaisedBy"] != null || Session["ExecutedBy"] != null || Session["ExecutedRole"] != null || Session["ExecutedSessionId"] != null || Session["Name"] != null)
            //{
            //    TempData["ErrorMessage"] = "Another ticket is already open. please complete or close the existing ticket before opening a new one";
            //    return RedirectToAction("LoggOut", "login");
            //}

            if (Session["EmployeeCode"] == null)
            {
                return RedirectToAction("LoggedOut", new { status = "SESSION_EXPIRED" });
            }

            ViewBag.IsDownTime = DownTimeHelper.IsDownTime();
            BindQuery_History();
            return View();
        }


        //[RoleAuthorize("User")]
        //[HttpGet]
        //public JsonResult BindQuery_History()
        //{
        //    string controllerName = this.GetType().Name;
        //    string methodName = MethodBase.GetCurrentMethod().Name;
        //    try
        //    {
        //        // Check if the session has expired
        //        if (Session["Employeecode"] == null)
        //        {
        //            // Return a JSON response indicating session has expired
        //            return Json(new { statuss = "SessionExpired" }, JsonRequestBehavior.AllowGet);
        //        }
        //        else
        //        {
        //            // Fetch audit data from the database based on employee code
        //            //DataTable res = _IDBConfig.BindAuditOracle(Convert.ToString(Session["IPAddressId"]), Convert.ToString(Session["DatabaseName"]), Convert.ToString(Session["EmployeeCode"]));

        //            string search = Request.Form["search[value]"];
        //            int draw = Convert.ToInt32(Request.Form["draw"]);
        //            int startRec = Convert.ToInt32(Request.Form["start"]);
        //            int pageSize = Convert.ToInt32(Request.Form["length"]);
        //            string orderColumn = Request.Form["order[0][column]"];
        //            string orderDir = Request.Form["order[0][dir]"];


        //            string sortColumn = Request.Form[$"columns[{orderColumn}][data]"];
        //            int totalRecords;
        //            int filteredRecords;
        //            // Optimized call to fetch paged data from Oracle
        //            DataTable res = _IDBConfig.BindQuery_History(
        //                Convert.ToString(Session["EmployeeCode"]),
        //                search,
        //                sortColumn,
        //                orderDir,
        //                startRec,
        //                pageSize,
        //                out totalRecords,
        //                out filteredRecords
        //            );

        //            // Show SID only for DatabaseLanguage = 1
        //            string dbLanguage = Convert.ToString(Session["DatabaseLanguage"]);

        //            if (dbLanguage != "1" && res.Columns.Contains("SID"))
        //            {
        //                res.Columns.Remove("SID");
        //            }

        //            TempData["Grid"] = res;

        //            // Create a list to hold column information
        //            List<string[]> _ListColumn = new List<string[]>();

        //            // Loop through each column in the DataTable
        //            foreach (DataColumn col in res.Columns)
        //            {
        //                _ListColumn.Add(new string[]
        //                {
        //            col.ColumnName.ToString(),
        //            col.DataType.Name.ToString()
        //                });
        //            }

        //            // Serialize the list of columns to JSON
        //            var list = JsonConvert.SerializeObject(_ListColumn,
        //                Formatting.None,
        //                new JsonSerializerSettings()
        //                {
        //                    ReferenceLoopHandling = ReferenceLoopHandling.Ignore
        //                });

        //            // Create a JSON result and set the maximum JSON length
        //            var jsonResult = Json(list, JsonRequestBehavior.AllowGet);
        //            jsonResult.MaxJsonLength = Int32.MaxValue;
        //            return jsonResult;
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        // Log the error
        //        Logger.LogErrorForModel(controllerName, methodName, ex);
        //        // Handle the exception
        //        throw ex;
        //    }
        //}


        [RoleAuthorize("User")]
        [HttpGet]
        public JsonResult BindQuery_History()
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


                    string sortColumn = Request.Form[$"columns[{orderColumn}][data]"];
                    int totalRecords;
                    int filteredRecords;
                    // Optimized call to fetch paged data from Oracle
                    DataTable res = _IDBConfig.BindQuery_History(
                        Convert.ToString(Session["EmployeeCode"]),
                        search,
                        sortColumn,
                        orderDir,
                        startRec,
                        pageSize,
                        out totalRecords,
                        out filteredRecords
                    );

                    // Show SID only for DatabaseLanguage = 1
                    string dbLanguage = Convert.ToString(Session["DatabaseLanguage"]);

                    if (dbLanguage != "1" && res.Columns.Contains("SID"))
                    {
                        res.Columns.Remove("SID");
                    }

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

        [RoleAuthorize("User")]
        [HttpPost]
        public JsonResult BindGridviewQuery_History()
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
                DataTable dt = _IDBConfig.BindQuery_History(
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


                // Show SID only for DatabaseLanguage = 1
                string dbLanguage = Convert.ToString(Session["DatabaseLanguage"]);

                if (dbLanguage != "1" && dt.Columns.Contains("SID"))
                {
                    dt.Columns.Remove("SID");
                }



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

        //------------------------------------------------------------ Get Child Query History-------------------------------------------------------------------------------------


        [RoleAuthorize("User")]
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



        [RoleAuthorize("User")]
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



        private string ReadHistoryText(object value)
        {
            if (value == null || value == DBNull.Value)
            {
                return string.Empty;
            }

            if (value is OracleClob)
            {
                OracleClob clob = (OracleClob)value;

                if (clob.IsNull)
                {
                    return string.Empty;
                }

                return clob.Value;
            }

            if (value is OracleString)
            {
                OracleString oracleString =
                    (OracleString)value;

                return oracleString.IsNull
                    ? string.Empty
                    : oracleString.Value;
            }

            return Convert.ToString(value);
        }

        //[RoleAuthorize("User")]
        //[HttpPost]
        //public JsonResult BindGridviewQuery_History()
        //{
        //    string controllerName = this.GetType().Name;
        //    string methodName = MethodBase.GetCurrentMethod().Name;
        //    try
        //    {
        //        // Retrieve parameters from the request
        //        string search = Request.Form["search[value]"];
        //        int draw = Convert.ToInt32(Request.Form["draw"]);
        //        int startRec = Convert.ToInt32(Request.Form["start"]);
        //        int pageSize = Convert.ToInt32(Request.Form["length"]);
        //        string orderColumn = Request.Form["order[0][column]"];
        //        string orderDir = Request.Form["order[0][dir]"];



        //        string sortColumn = Request.Form[$"columns[{orderColumn}][data]"];
        //        int totalRecords;
        //        int filteredRecords;




        //        // Optimized call to fetch paged data from Oracle
        //        DataTable dt = _IDBConfig.BindQuery_History(
        //            Convert.ToString(Session["EmployeeCode"]),
        //            search,
        //            sortColumn,
        //            orderDir,
        //            startRec,
        //            pageSize,
        //            out totalRecords,
        //            out filteredRecords
        //        );
        //        // Total records in the DataTable


        //        // Show SID only for DatabaseLanguage = 1
        //        string dbLanguage = Convert.ToString(Session["DatabaseLanguage"]);

        //        if (dbLanguage != "1" && dt.Columns.Contains("SID"))
        //        {
        //            dt.Columns.Remove("SID");
        //        }



        //        var listData = new List<Dictionary<string, object>>();
        //        foreach (DataRow row in dt.Rows)
        //        {
        //            var dict = new Dictionary<string, object>();
        //            foreach (DataColumn col in dt.Columns)
        //            {
        //                dict[col.ColumnName] = row[col];
        //            }
        //            listData.Add(dict);
        //        }

        //        return Json(new
        //        {
        //            draw,
        //            recordsTotal = totalRecords,
        //            recordsFiltered = filteredRecords,
        //            data = listData
        //        }, JsonRequestBehavior.AllowGet);
        //    }
        //    catch (Exception ex)
        //    {
        //        // Log the error
        //        Logger.LogErrorForModel(controllerName, methodName, ex);
        //        // Handle exceptions and optionally log the error
        //        throw;
        //    }
        //}

        //------------------------------------------------------------New Query Raise--------------------------------------------------------------------------------------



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


        //------------------------------------------------------------ValidateOracleQuery--------------------------------------------------------------------------------------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult ValidateOracleQuery(string queryText)
        {
            var errors = new List<string>();

            try
            {
                // Session Validation
                if (Session["Employeecode"] == null)
                {
                    return Json(new
                    {
                        status = false,
                        sessionExpired = true,
                        errors = new[] { "Session expired." }
                    });
                }

                // Required Validation
                if (string.IsNullOrWhiteSpace(queryText))
                {
                    errors.Add("Query cannot be empty.");
                    return Json(new { status = false, errors });
                }

                queryText = queryText.Trim();


                var individualQueries = SplitQueries(queryText);

                string[] disallowedCommands =
                {
            "COMMIT",
            "ROLLBACK"
        };

                foreach (string query in individualQueries)
                {
                    string trimmedStatement = query.Trim().ToUpperInvariant();

                    if (string.IsNullOrWhiteSpace(trimmedStatement))
                        continue;

                    // Block COMMIT / ROLLBACK
                    if (disallowedCommands.Contains(trimmedStatement))
                    {
                        errors.Add($"The command '{trimmedStatement}' is not allowed.");
                        return Json(new { status = false, errors });
                    }

                    // Allow only DML
                    if (!IsValidDMLQuery(trimmedStatement))
                    {
                        errors.Add("Only INSERT, UPDATE and DELETE statements are allowed.");
                        return Json(new { status = false, errors });
                    }

                    // Block standalone SELECT
                    if (IsStandaloneSelectQuery(trimmedStatement))
                    {
                        errors.Add("Standalone SELECT statements are not allowed.");
                        return Json(new { status = false, errors });
                    }
                }

                return Json(new
                {
                    status = true
                });
            }
            catch (Exception ex)
            {
                Logger.LogErrorForModel(
                    GetType().Name,
                    nameof(ValidateOracleQuery),
                    ex);

                return Json(new
                {
                    status = false,
                    errors = new[]
                    {
                "An unexpected error occurred during validation."
            }
                });
            }
        }


        private List<string> SplitQueries(string queryText)
        {
            var queries = new List<string>();
            var sb = new StringBuilder();
            bool inSingleQuote = false;

            for (int i = 0; i < queryText.Length; i++)
            {
                char c = queryText[i];

                if (c == '\'' && (i == 0 || queryText[i - 1] != '\\'))
                {
                    inSingleQuote = !inSingleQuote;
                }

                if (c == ';' && !inSingleQuote)
                {
                    if (sb.Length > 0)
                    {
                        queries.Add(sb.ToString().Trim());
                        sb.Clear();
                    }
                }
                else
                {
                    sb.Append(c);
                }
            }

            if (sb.Length > 0)
            {
                queries.Add(sb.ToString().Trim());
            }

            return queries;
        }


        private bool IsValidDMLQuery(string query)
        {
            query = Regex.Replace(query, @"--.*?$|/\*.*?\*/", "", RegexOptions.Multiline).Trim();

            string dmlPattern = @"^\s*(INSERT|UPDATE|DELETE|MERGE)\s+[\s\S]*$";

            return Regex.IsMatch(query, dmlPattern, RegexOptions.IgnoreCase);
        }


        private bool IsStandaloneSelectQuery(string queryTextUpper)
        {
            var selectOnlyPattern = @"^\s*SELECT\s+.+\s+FROM\s+.+$";


            var isStandaloneSelect = Regex.IsMatch(queryTextUpper, selectOnlyPattern);

            return isStandaloneSelect;
        }


        //------------------------------------------------------------ValidateOracleQuery- End -------------------------------------------------------------------------------------


        //------------------------------------------------------------delete rasie queyr user  -------------------------------------------------------------------------------------



        [HttpPost]
        [RoleAuthorize("User", "Admin")]
        public JsonResult deleteRowData(int queryId, string reason)
        {
            try
            {
                // ===============================
                // 🔐 Session Validation
                // ===============================
                if (queryId <= 0)
                {
                    return Json(new
                    {
                        status = "Error",
                        message = "Invalid Query ID."
                    }, JsonRequestBehavior.AllowGet);
                }

                if (Session["Employeecode"] == null)
                {
                    return Json(new
                    {
                        status = "SessionExpired",
                        message = "Session expired. Please log in again."
                    }, JsonRequestBehavior.AllowGet);
                }

                // ===============================
                // 📝 Reason Validation
                // ===============================
                if (string.IsNullOrWhiteSpace(reason))
                {
                    return Json(new
                    {
                        status = "Error",
                        message = "Deletion reason is required."
                    }, JsonRequestBehavior.AllowGet);
                }

                reason = reason.Trim();

                if (reason.Length < 5)
                {
                    return Json(new
                    {
                        status = "Error",
                        message = "Deletion reason must be at least 5 characters."
                    }, JsonRequestBehavior.AllowGet);
                }

                if (reason.Length > 500)
                {
                    return Json(new
                    {
                        status = "Error",
                        message = "Deletion reason cannot exceed 500 characters."
                    }, JsonRequestBehavior.AllowGet);
                }

                // ===============================
                // 🛡️ Malicious Input Validation
                // ===============================
                if (ContainsMaliciousInput(reason) || !IsSafeInput(reason))
                {
                    return Json(new
                    {
                        status = "Error",
                        message = "Invalid characters or malicious input detected in deletion reason."
                    }, JsonRequestBehavior.AllowGet);
                }

                // ===============================
                // 🗑️ Delete / Status Update
                // ===============================
                int result = _IDBConfig.deleteRowData(
                    "D",
                    queryId,
                    reason,
                    Convert.ToString(Session["Employeecode"])
                );

                // ===============================
                // ✅ Response
                // ===============================
                if (result == -1)
                {
                    return Json(new
                    {
                        status = "Success",
                        message = "Row deleted successfully."
                    }, JsonRequestBehavior.AllowGet);
                }

                return Json(new
                {
                    status = "Failure",
                    message = "Failed to delete the row."
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Logger.LogErrorForModel(
                    this.GetType().Name,
                    MethodBase.GetCurrentMethod().Name,
                    ex
                );

                return Json(new
                {
                    status = "Error",
                    message = ex
                }, JsonRequestBehavior.AllowGet);
            }
        }

        //------------------------------------------------------------ DownloadFile For user Spool -------------------------------------------------------------------------------------

        [HttpGet]
        [RoleAuthorize("User", "Manager")]
        public ActionResult DownloadFileOracle_ForSpool(int fileId)
        {
            if (Session["EmployeeCode"] == null)
            {
                return RedirectToAction("LoggedOut", new { status = "SESSION_EXPIRED" });
            }

            string filePath = _IDBConfig.DownloadFileOracle_ForSpool(fileId);

            if (string.IsNullOrEmpty(filePath))
                return HttpNotFound("File path not found.");

            string employeecode = Convert.ToString(Session["EmployeeCode"]);
            bool hasPermission = CheckFileAccessPermission(fileId, employeecode, "Q_ID");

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


        //------------------------------------------------------------ select Query submit-------------------------------------------------------------------------------------


        //[HttpPost]
        //[RoleAuthorize("NONACTION")]
        //public JsonResult GetDataByQueryOracle(string QueryText)
        //{
        //    string controllerName = this.GetType().Name;
        //    string methodName = MethodBase.GetCurrentMethod().Name;


        //    string spoolDirectory = ConfigurationManager.AppSettings["SpoolBasePath"];


        //    if (!Directory.Exists(spoolDirectory))
        //    {
        //        Directory.CreateDirectory(spoolDirectory);
        //    }

        //    int queryId = Convert.ToInt32(TempData["QueryId"]);

        //    if (TempData["QueryId"] == null)
        //    {
        //        return Json(new { status = "Error", message = "Invalid QueryId ." }, JsonRequestBehavior.AllowGet);
        //    }
        //    if (string.IsNullOrWhiteSpace(QueryText))
        //    {
        //        return Json(new { statuss = "Error", message = "Validate input parameters NOt found" }, JsonRequestBehavior.AllowGet);
        //    }

        //    string employeecode = Convert.ToString(Session["EmployeeCode"]);
        //    JsonResult accessResult = CheckAccessAndStatus(queryId, employeecode);

        //    // Extract the data from accessResult to inspect status
        //    dynamic accessData = accessResult.Data;
        //    if (accessData.statuss != null && accessData.statuss.ToString() == "Error")
        //    {
        //        // Return error JSON immediately, stop further execution
        //        return accessResult;
        //    }


        //    if (queryId <= 0)
        //    {
        //        return Json(new { statuss = "Error", message = "Validate input parameters NOt found" }, JsonRequestBehavior.AllowGet);
        //    }

        //    var queryData = FetchDataFromDatabaseOracle(queryId);

        //    if (queryData == null)
        //    {
        //        return Json(new { statuss = "Error", message = "Query not found" });
        //    }

        //    // Example usage
        //    string Query_Text = queryData.Query;
        //    string TICKETID = queryData.TICKETID;



        //    try
        //    {
        //        // Ensure the session data is available
        //        if (Session["IPAddressId"] == null || Session["DatabaseName"] == null)
        //        {
        //            return Json(new { status = "SessionExpired" }, JsonRequestBehavior.AllowGet);
        //        }

        //        // Retrieve the data using the Oracle-specific method
        //        DataTable res = _IDBConfig.GetDataByQueryOracle(
        //            Convert.ToString(Session["IPAddressId"]),
        //            Convert.ToString(Session["DatabaseName"]),
        //            Convert.ToString(Session["SID"]),
        //            queryId,
        //            Query_Text
        //        );

        //        string status = "E";

        //        int result2 = _IDBConfig.QueryAllocationOracle(status, queryId);

        //        LogSpoolAndSaveToDatabase(queryId, QueryText, true, TICKETID);


        //        int result1 = _IDBConfig.InsertAuditDataOracle(
        //            Convert.ToString(Session["UserId"]),
        //            Convert.ToString(Session["IPAddressId"]),
        //            Convert.ToString(Session["DatabaseName"]),
        //            queryId,
        //            QueryText,
        //            DateTime.Now,
        //            "Y",
        //            "DT"
        //        );

        //        TempData["Grid"] = res;

        //        var list = JsonConvert.SerializeObject(res, Formatting.None, new JsonSerializerSettings
        //        {
        //            ReferenceLoopHandling = ReferenceLoopHandling.Ignore
        //        });

        //        return Json(new { status = "Success", list }, JsonRequestBehavior.AllowGet);

        //        //return Json(new { status = "Success", list = res }, JsonRequestBehavior.AllowGet);

        //    }
        //    catch (Exception ex)
        //    {
        //        // Log the error
        //        Logger.LogErrorForModel(controllerName, methodName, ex);

        //        //  int queryId = 0;
        //        int resultInt = 0; // Default value for error result
        //        string status = "DT";


        //        _IDBConfig.QueryAllocationOracle("DT", queryId, ex.Message);


        //        LogSpoolAndSaveToDatabase(queryId, QueryText, false, TICKETID, ex.Message);

        //        int result1 = _IDBConfig.InsertAuditDataOracle(
        //            Convert.ToString(Session["UserId"]),
        //            Convert.ToString(Session["IPAddressId"]),
        //            Convert.ToString(Session["DatabaseName"]),
        //            queryId,
        //            ex.Message,
        //            QueryText,
        //            DateTime.Now,
        //            (resultInt == 1 ? "N" : "DT"),
        //            "DT"
        //        );


        //        return Json(new { status = "Error", message = ex.Message }, JsonRequestBehavior.AllowGet);
        //    }
        //}

        //------------------------------------------------------------ View Bind-------------------------------------------------------------------------------------



        [NonAction]
        public SelectList ToSelectList(DataTable table, string valueField, string textField)
        {
            List<SelectListItem> list = new List<SelectListItem>();

            foreach (DataRow row in table.Rows)
            {
                list.Add(new SelectListItem()
                {
                    Text = row[textField].ToString(),
                    Value = row[valueField].ToString()
                });
            }
            return new SelectList(list, "Value", "Text");
        }

        [NonAction]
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


        //------------------------------------------------------------ Final DML  submit-------------------------------------------------------------------------------------



        //[RoleAuthorize("User")]
        //[HttpGet]
        //public ActionResult IndexOracle()
        //{

        //    return View(); // ❌ no redirect
        //}


        private void LogSpoolAndSaveToDatabase(int queryId, string queryText, bool isSuccess, string TICKETID, string errorMessage = null)
        {

            string spoolDirectory = ConfigurationManager.AppSettings["SpoolBasePath"];

            if (!Directory.Exists(spoolDirectory))
            {
                Directory.CreateDirectory(spoolDirectory);
            }

            string uniqueFileName = $"Qid_{queryId}_{TICKETID}";
            string spoolFileName = $"{uniqueFileName}.txt";
            string spoolFilePath = Path.Combine(spoolDirectory, spoolFileName);

            // Log to file
            string logMessage;
            if (isSuccess)
            {
                logMessage = $"\n\nQuery Executed: {queryText}\nStatus: Success\nTimestamp: {DateTime.Now}\n";
            }
            else
            {
                logMessage = $"\n\nQuery Executed: {queryText}\nStatus: Error\nError Message: {errorMessage}\nTimestamp: {DateTime.Now}\n";
            }
            System.IO.File.AppendAllText(spoolFilePath, logMessage);


            // Save/update spool_Records table
            using (OracleConnection connection = new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
            {
                connection.Open();

                string checkSpoolRecordQuery = "SELECT COUNT(*) FROM spool_Records WHERE Q_ID = :Q_ID";
                using (OracleCommand checkCmd = new OracleCommand(checkSpoolRecordQuery, connection))
                {
                    checkCmd.Parameters.Add("Q_ID", OracleDbType.Int32).Value = queryId;
                    int recordCount = Convert.ToInt32(checkCmd.ExecuteScalar());

                    if (recordCount == 0)
                    {
                        string insertSpoolRecordQuery = "INSERT INTO spool_Records (Q_ID, SPOOL_FILEPATH, SPOOL_FILENAME) VALUES (:Q_ID, :SPOOL_FILEPATH, :SPOOL_FILENAME)";
                        using (OracleCommand insertCmd = new OracleCommand(insertSpoolRecordQuery, connection))
                        {
                            insertCmd.Parameters.Add("Q_ID", OracleDbType.Int32).Value = queryId;
                            insertCmd.Parameters.Add("SPOOL_FILEPATH", OracleDbType.Varchar2).Value = spoolFilePath;
                            insertCmd.Parameters.Add("SPOOL_FILENAME", OracleDbType.Varchar2).Value = spoolFileName;
                            insertCmd.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        // Optional: update the record if needed, e.g., update timestamp or message (depends on your schema/requirements)
                    }
                }
            }
        }

        [HttpGet]
        public ActionResult Index(string param)
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            try
            {
                if (Session["TicketRaisedBy"] != null || Session["ExecutedBy"] != null || Session["ExecutedRole"] != null || Session["ExecutedSessionId"] != null || Session["Name"] != null)
                {
                    TempData["ErrorMessage"] = "Another ticket is already open. please complete or close the existing ticket before opening a new one";
                    return RedirectToAction("ExistingTicket", "Login");
                }

                if (string.IsNullOrWhiteSpace(param))
                {
                    TempData["ErrorMessage"] = "Invalid Request";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                param = param.Replace(" ", "+");

                string decryptedText = AESHelper.Decrypt(param, "DB_UPDATE");

                string[] data = decryptedText.Split('@');

                if (data.Length < 5)
                {
                    TempData["ErrorMessage"] = "Invalid decrypted data format.";
                    return RedirectToAction("ErrorMissingClaims", "Login");

                }


                string ticketId = data[0];
                string ticketRaisedBy = data[1];
                string executedBy = data[2];
                string executedRole = data[3];
                string executedSessionId = data[4];

                // Validate Employee Code
                if (string.IsNullOrWhiteSpace(ticketId))
                {
                    TempData["ErrorMessage"] = "ticketId not found.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }
                if (string.IsNullOrWhiteSpace(ticketRaisedBy))
                {
                    TempData["ErrorMessage"] = "Employee Code not found.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }
                if (string.IsNullOrWhiteSpace(executedBy))
                {
                    TempData["ErrorMessage"] = "executedBy not found.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }
                if (string.IsNullOrWhiteSpace(executedRole))
                {
                    TempData["ErrorMessage"] = "executedRole not found.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }
                // Token Role Validation
                if (!string.Equals(executedRole, "52", StringComparison.OrdinalIgnoreCase))
                {
                    TempData["ErrorMessage"] = "Unauthorized role.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }



                var employee = _IDBConfig.GetEmployee(executedBy);

                if (employee == null)
                {
                    TempData["ErrorMessage"] = "Executed user does not exist.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                if (employee.Status != "1")
                {
                    TempData["ErrorMessage"] = "Executed user is inactive.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                if (!string.Equals(employee.Role, "User", StringComparison.OrdinalIgnoreCase))
                {
                    TempData["ErrorMessage"] = "Executed user is not authorized.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }




                var model = _IDBConfig.GetTicketDetailsByTicketId(ticketId);



                if (model == null)
                {
                    TempData["ErrorMessage"] = "Ticket not found.";
                    TempData["status"] = "error";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                // Employee code validation from ticket data
                if (!string.Equals(model.EmployeeCode, ticketRaisedBy, StringComparison.OrdinalIgnoreCase))
                {
                    TempData["ErrorMessage"] = "Employee Code mismatch.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }


                if (model.Status != "P")
                {
                    TempData["ErrorMessage"] = "Ticket is  Already Processed";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }
                if (string.IsNullOrWhiteSpace(model.TicketId))
                {
                    TempData["ErrorMessage"] = "Ticket ID is missing.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                if (string.IsNullOrWhiteSpace(model.EmployeeCode))
                {
                    TempData["ErrorMessage"] = "Employee Code is missing.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                if (string.IsNullOrWhiteSpace(model.IPAddress))
                {
                    TempData["ErrorMessage"] = "IP Address is missing.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                if (string.IsNullOrWhiteSpace(model.DatabaseName))
                {
                    TempData["ErrorMessage"] = "Database Name is missing.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                if (string.IsNullOrWhiteSpace(model.Query))
                {
                    TempData["ErrorMessage"] = "SQL Query is missing.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                if (string.IsNullOrWhiteSpace(model.CommandType))
                {
                    TempData["ErrorMessage"] = "Command Type is missing.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                if (string.IsNullOrWhiteSpace(model.QueryReason))
                {
                    TempData["ErrorMessage"] = "Query Reason is missing.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                if (string.IsNullOrWhiteSpace(model.SID))
                {
                    TempData["ErrorMessage"] = "SID is missing.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                if (string.IsNullOrWhiteSpace(model.PORT))
                {
                    TempData["ErrorMessage"] = "Port is missing.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }
                if (string.IsNullOrWhiteSpace(model.DB_LANGUAGE_ID))
                {
                    TempData["ErrorMessage"] = "Database Language is missing.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                if (model.Q_ID <= 0)
                {
                    TempData["ErrorMessage"] = "Invalid Query ID.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }
                Session["TicketRaisedBy"] = null;
                Session["ExecutedBy"] = null;
                Session["ExecutedRole"] = null;
                Session["ExecutedSessionId"] = null;
                Session["DBSessionId"] = null;
                Session["Name"] = null;
                Session["Role"] = null;
                Session["EmployeeCode"] = null;
                Session["DatabaseLanguage"] = null;
                Session["DatabaseLanguageName"] = null;
                Session["DatabaseName"] = null;


                string databaseLanguageId = model.DB_LANGUAGE_ID;

                var dbLanguages = _IDBConfig.GetDatabaseLanguages();

                var selectedLanguage = dbLanguages
                    .FirstOrDefault(x => x.DBID == databaseLanguageId);

                if (selectedLanguage == null)
                {
                    TempData["ErrorMessage"] = "Invalid Database Language.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                Session["DatabaseLanguage"] = selectedLanguage.DBID;
                Session["DatabaseLanguageName"] = selectedLanguage.DBLANGUAGE;
                model.DatabaseLanguageName = selectedLanguage.DBLANGUAGE;





                Session["EmployeeCode"] = ticketRaisedBy;
                Session["TicketRaisedBy"] = ticketRaisedBy;
                Session["ExecutedBy"] = executedBy;
                Session["ExecutedRole"] = executedRole;
                Session["ExecutedSessionId"] = executedSessionId;
                Session["Name"] = executedBy;
                Session["Role"] = "User";
                Session["DatabaseName"] = model.DatabaseName;

                string DBUPdatesessionid = Session.SessionID;
                Session["DBSessionId"] = DBUPdatesessionid;


                return View(model);
            }
            catch (Exception ex)
            {
                Logger.LogErrorForModel(controllerName, methodName, ex);

                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction("ErrorMissingClaims", "Login");
            }
        }


        //---------------------------------------THis Submit --------------------------------


        [HttpGet]
        [RoleAuthorize("User")]
        public ActionResult IndexOracle(string param)
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            try
            {
                if (Session["TicketRaisedBy"] == null || Session["ExecutedBy"] == null || Session["ExecutedRole"] == null || Session["ExecutedSessionId"] == null || Session["Name"] == null)
                {
                    TempData["ErrorMessage"] = "Session not Found, kindly Retry";
                    return Json("errormissingclaims", "login");
                }
                if (Session["EmployeeCode"] == null)
                {
                    TempData["ErrorMessage"] = "Session not Found, kindly Retry";
                    return Json("errormissingclaims", "login");
                }


                if (string.IsNullOrWhiteSpace(param))
                {
                    TempData["ErrorMessage"] = "Invalid Ticket Id";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                string ticketId = AESHelper.Decrypt(param, "DB_UPDATE");

                var model = _IDBConfig.GetTicketDetailsByTicketId(ticketId);

                if (model == null)
                {
                    TempData["ErrorMessage"] = "Ticket not found";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                if (model.Status != "P")
                {
                    TempData["ErrorMessage"] = "Ticket Already Processed";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                if (Session["DBSessionId"] == null || Session["DBSessionId"].ToString() != Session.SessionID)
                {
                    TempData["ErrorMessage"] = "InValid Sessions Found";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }
                if (string.IsNullOrWhiteSpace(model.TicketId))
                {
                    TempData["ErrorMessage"] = "Ticket ID is missing.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                if (string.IsNullOrWhiteSpace(model.EmployeeCode))
                {
                    TempData["ErrorMessage"] = "Employee Code is missing.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                if (string.IsNullOrWhiteSpace(model.IPAddress))
                {
                    TempData["ErrorMessage"] = "IP Address is missing.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                if (string.IsNullOrWhiteSpace(model.DatabaseName))
                {
                    TempData["ErrorMessage"] = "Database Name is missing.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                if (string.IsNullOrWhiteSpace(model.Query))
                {
                    TempData["ErrorMessage"] = "SQL Query is missing.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                if (string.IsNullOrWhiteSpace(model.CommandType))
                {
                    TempData["ErrorMessage"] = "Command Type is missing.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                if (string.IsNullOrWhiteSpace(model.QueryReason))
                {
                    TempData["ErrorMessage"] = "Query Reason is missing.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                if (string.IsNullOrWhiteSpace(model.SID))
                {
                    TempData["ErrorMessage"] = "SID is missing.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                if (string.IsNullOrWhiteSpace(model.PORT))
                {
                    TempData["ErrorMessage"] = "Port is missing.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }
                if (string.IsNullOrWhiteSpace(model.DB_LANGUAGE_ID))
                {
                    TempData["ErrorMessage"] = "Database Language is missing.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                if (model.Q_ID <= 0)
                {
                    TempData["ErrorMessage"] = "Invalid Query ID.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }


                ViewBag.TicketId = model.TicketId;
                ViewBag.EmployeeCode = model.EmployeeCode;
                ViewBag.IPAddress = model.IPAddress;
                ViewBag.DatabaseName = model.DatabaseName;
                ViewBag.Query1 = model.Query;
                ViewBag.Command_type = model.CommandType;
                ViewBag.Status = "Pending";
                ViewBag.QueryReason = model.QueryReason;
                ViewBag.SID = model.SID;
                ViewBag.PORT = model.PORT;
                ViewBag.queryId = model.Q_ID;
                ViewBag.DB_LANGUAGE_ID = model.DB_LANGUAGE_ID;

                return View();
            }
            catch (Exception ex)
            {
                Logger.LogErrorForModel(controllerName, methodName, ex);
                ViewBag.Error = ex.Message;
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction("ErrorMissingClaims", "Login");
            }
        }

        [HttpPost]
        [RoleAuthorize("User")]
        public JsonResult DMLUpdateQueryOracle(string queryId, string DB_LANGUAGE_ID)
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            try
            {

                // Session Validation
                if (Session["ExecutedBy"] == null || Session["EmployeeCode"] == null)
                {
                    TempData["ErrorMessage"] = "Session not found. Kindly login again.";

                    return Json(new
                    {
                        statuss = "Error",
                        message = "Session not found. Kindly login again."
                    }, JsonRequestBehavior.AllowGet);
                }

                // Query Id Validation
                if (string.IsNullOrWhiteSpace(queryId))
                {
                    return Json(new
                    {
                        statuss = "Error",
                        message = "Query ID is required."
                    }, JsonRequestBehavior.AllowGet);
                }

                int qId;
                if (!int.TryParse(queryId, out qId))
                {
                    return Json(new
                    {
                        statuss = "Error",
                        message = "Invalid Query ID."
                    }, JsonRequestBehavior.AllowGet);
                }

                // Fetch Query Data
                Oracle_QueryAllocation queryData = Fetch_Data_Database(qId);

                if (queryData == null)
                {
                    return Json(new
                    {
                        statuss = "Error",
                        message = "Query data not found."
                    }, JsonRequestBehavior.AllowGet);
                }

                // Required Field Validation
                if (queryData.Q_ID <= 0
                    || string.IsNullOrWhiteSpace(queryData.TICKETID)
                    || string.IsNullOrWhiteSpace(queryData.Query)
                    || string.IsNullOrWhiteSpace(queryData.Command_Type)
                    || string.IsNullOrWhiteSpace(queryData.EmployeeCode)
                    || string.IsNullOrWhiteSpace(queryData.ROLE)
                    || string.IsNullOrWhiteSpace(queryData.IpAddress)
                    || string.IsNullOrWhiteSpace(queryData.DatabaseName)
                    || string.IsNullOrWhiteSpace(queryData.SID)
                    || string.IsNullOrWhiteSpace(queryData.PORT)
                    || string.IsNullOrWhiteSpace(queryData.DB_LANGUAGE_ID))
                {
                    return Json(new
                    {
                        statuss = "Error",
                        message = "Q_ID, TICKETID, QUERY, COMMAND_TYPE, EMPLOYEECODE, ROLE, IPADDRESS, DATABASENAME, SID, PORT or DB_LANGUAGE_ID is missing."
                    }, JsonRequestBehavior.AllowGet);
                }

                // Database Language Validation
                if (!string.Equals(queryData.DB_LANGUAGE_ID, DB_LANGUAGE_ID, StringComparison.OrdinalIgnoreCase))
                {
                    return Json(new
                    {
                        statuss = "Error",
                        message = "Database Language mismatch."
                    }, JsonRequestBehavior.AllowGet);
                }

                // Status Validation
                if (!string.Equals(queryData.Status, "P", StringComparison.OrdinalIgnoreCase))
                {
                    return Json(new
                    {
                        statuss = "Error",
                        message = "Query already executed or not in pending state."
                    }, JsonRequestBehavior.AllowGet);
                }

                // Assign Variables
                int QueryID = queryData.Q_ID;
                string TICKETID = queryData.TICKETID;
                string Query_Text = queryData.Query;
                string Command_Type = queryData.Command_Type;
                string employeecode = queryData.EmployeeCode;
                string role = queryData.ROLE;


                // STATUS CHECK
                //if (!string.Equals(queryData.Status, "P", StringComparison.OrdinalIgnoreCase))
                //{
                //    TempData["ErrorMessage"] = "Query already executed or not in pending state";
                //    return Json(new { statuss = "Error", message = "Query already executed or not in pending state" }, JsonRequestBehavior.AllowGet);

                //}


                // Validate Query
                if (string.IsNullOrWhiteSpace(Query_Text)
                    || string.IsNullOrWhiteSpace(Command_Type))
                {
                    TempData["ErrorMessage"] = "Invalid query data";
                    return Json(new
                    {
                        statuss = "Error",
                        message = "Invalid query data"
                    }, JsonRequestBehavior.AllowGet);
                }

              


                // Access Validation
                if (!string.Equals(role, "52", StringComparison.OrdinalIgnoreCase))
                {
                    TempData["ErrorMessage"] = "You do not have permission to execute this query.";
                    return Json(new
                    {
                        statuss = "Error",
                        message = "You do not have permission to execute this query."
                    }, JsonRequestBehavior.AllowGet);
                }


                // Only DML Allowed
                if (Command_Type != "DML")
                {
                    TempData["ErrorMessage"] = "Invalid Command_Type.";

                    return Json(new
                    {
                        statuss = "Error",
                        message = "Invalid Command_Type "
                    }, JsonRequestBehavior.AllowGet);
                }


                UpdateExecutedEmployeeCode(QueryID);




                JsonResult validationResult = ValidateOracleQuery(Query_Text);

                dynamic validationData = validationResult.Data;

                if (validationData.status == false)
                {
                    string responseMessage;

                   // string solution = validationData.errors;

                    string solution = string.Join(",", validationData.errors);
                    string Closestatus = "Sent Back";
                    bool output = CloseUniDeskTicket(TICKETID, out responseMessage, solution, Closestatus);

                    TempData["ErrorMessage"] = validationData.errors;


                    _IDBConfig.InsertAudit_errorDataOracle(
                      queryData.EmployeeCode,
                      Convert.ToString(Session["ExecutedBy"]),
                      queryData.IpAddress,
                      queryData.DatabaseName,
                      QueryID,
                      solution,
                      queryData.Query,
                      DateTime.Now,
                      "Send Back",
                      "DT"
                  );






                   




                    return Json(new
                    {
                        statuss = "Error",
                        message = validationData.errors
                    }, JsonRequestBehavior.AllowGet);
                }



                JsonResult result = null;

                if (queryData.DB_LANGUAGE_ID == "1") // Oracle
                {
                    result = CommandExecute(
                        queryData.IpAddress,
                        queryData.DatabaseName,
                        queryData.SID,
                        queryData.PORT,
                        Query_Text,
                        qId,
                        Command_Type,
                        TICKETID,
                        DB_LANGUAGE_ID

                    );
                }
                //else if (queryData.DB_LANGUAGE_ID == "2") // PostgreSQL
                //{
                //    result = CommandExecutePostgreSQL(
                //        queryData.IpAddress,
                //        queryData.DatabaseName,
                //        queryData.PORT,
                //        Query_Text,
                //        qId,
                //        Command_Type,
                //        TICKETID,
                //        employeecode
                //    );
                //}
                else
                {
                    return Json(new
                    {
                        statuss = "Error",
                        message = "Unsupported database."
                    }, JsonRequestBehavior.AllowGet);
                }





                var data = result.Data;

                string responsestatus = null;
                string errorMessage = null;

              
                if (data != null)
                {
                    var type = data.GetType();
                    var responseStatusProp = type.GetProperty("responseStatus");
                    var messageProp = type.GetProperty("message");

                    if (responseStatusProp != null)
                        responsestatus = responseStatusProp.GetValue(data)?.ToString();

                    if (messageProp != null)
                        errorMessage = messageProp.GetValue(data)?.ToString();


                    if (string.Equals(responsestatus, "Error", StringComparison.OrdinalIgnoreCase)
                        && !string.IsNullOrEmpty(errorMessage)
                        && errorMessage.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0)
                    {

                        return Json(new { statuss = "Error", message = errorMessage }, JsonRequestBehavior.AllowGet);
                    }
                }


                var transactionManager =
                    Session["TransactionManager"];

                if (transactionManager == null)
                {
                    TempData["ErrorMessage"] = "Query Execution Failed";
                    return Json(new
                    {
                        statuss = "Error",
                        message = "Query Execution Failed"
                    }, JsonRequestBehavior.AllowGet);
                }

                dynamic jsonData = result.Data;

                var affectedRowsList =
                    jsonData.affectedRowsList;

                return Json(new
                {
                    statuss = "PendingConfirmation",
                    queryId = queryId,
                    transactionManager = transactionManager,
                    affectedRowsList = affectedRowsList
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {

                Session["TransactionManager"] = null;

                Session["QueryLogs"] = null;
                int qId;
                if (!int.TryParse(queryId, out qId))
                {
                    return Json(new
                    {
                        statuss = "Error",
                        message = "Invalid Query ID."
                    }, JsonRequestBehavior.AllowGet);
                }

                // Fetch Query Data
                Oracle_QueryAllocation queryData = Fetch_Data_Database(qId);

                if (queryData == null)
                {
                    return Json(new
                    {
                        statuss = "Error",
                        message = "Query data not found."
                    }, JsonRequestBehavior.AllowGet);
                }
                // Assign Variables
                int QueryID = queryData.Q_ID;
                string TICKETID = queryData.TICKETID;
                string Query_Text = queryData.Query;
                string Command_Type = queryData.Command_Type;
                string employeecode = queryData.EmployeeCode;
                string role = queryData.ROLE;
                int Ticktid;
                if (!int.TryParse(TICKETID, out Ticktid))
                {
                    return Json(new
                    {
                        statuss = "Error",
                        message = "Invalid Query ID."
                    }, JsonRequestBehavior.AllowGet);
                }

                string spoolBasePath = ConfigurationManager.AppSettings["SpoolBasePath"];

                string spoolDirectory = Path.Combine(spoolBasePath, DateTime.Now.ToString("yyyy-MM-dd"));

                string uniqueFileName = $"OAS{TICKETID}Qid_{queryId}";
                string spoolFileName = $"{uniqueFileName}.txt";
                string spoolFilePath = Path.Combine(spoolDirectory, spoolFileName);

                string errorLog = $"\nError: {ex.Message}\nTimestamp: {DateTime.Now}";
                System.IO.File.AppendAllText(spoolFilePath, errorLog);


                LogSpool(Ticktid, spoolFilePath, spoolFileName);

                string status = "DT";

                _IDBConfig.QueryAllocationOracle(status, Ticktid, ex.Message);

                _IDBConfig.InsertAudit_errorDataOracle(
                  Convert.ToString(Session["UserId"]),
                  Convert.ToString(Session["UserId"]),
                  Convert.ToString(Session["IPAddressId"]),
                  Convert.ToString(Session["DatabaseName"]),
                  qId,
                  ex.Message,
                  Query_Text,
                  DateTime.Now,
                  "DT",
                  "DT"
                 );




                Logger.LogErrorForModel(controllerName, methodName, ex);



                Logger.LogErrorForModel(
                    controllerName,
                    methodName,
                    ex);
                TempData["ErrorMessage"] = ex.Message;
                return Json(new
                {
                    statuss = "Error",
                    message = ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }


        public JsonResult CommandExecute(string IPAddressId, string DatabaseName, string SID, string port ,string QueryText, int queryId, string Command_Type, string TICKETID,string DB_LANGUAGE_ID)
        {


            if (Session["QueryLogs"] != null || Session["TransactionManager"] != null)
            {
                return Json(new { statuss = "SessionExpired", message = "Session Already Available kindly open in New Window" }, JsonRequestBehavior.AllowGet);

            }


            Session["QueryLogs"] = null;
            Session["TransactionManager"] = null;

            string tableName = null;
            string whereClause = null;
            bool hasWhereClause = false;
            string formattedQuery = "";
            OracleTransactionManager transactionManager = null;


         //   string TESTspoolDirectory = ConfigurationManager.AppSettings["TESTspoolDirectory"];


            string spoolBasePath = ConfigurationManager.AppSettings["SpoolBasePath"];

            string spoolDirectory = Path.Combine(spoolBasePath, DateTime.Now.ToString("yyyy-MM-dd"));

            if (!Directory.Exists(spoolDirectory))
            {
                Directory.CreateDirectory(spoolDirectory);
            }

            List<int> affectedRowsList = new List<int>();
            int totalAffectedRows = 0;

            string conString = GetConnectionStringOracle(IPAddressId, DatabaseName, SID,port, DB_LANGUAGE_ID);
            transactionManager = new OracleTransactionManager(conString);

            List<QueryExecutionLog> logs = new List<QueryExecutionLog>();

            try
            {
                transactionManager.StartTransaction();
                try
                {
                    var dbCon = transactionManager.Connection;

                    // ✅ Set QID (Oracle)
                    SetQid(dbCon, queryId);

                    // ✅ Get Session Info
                    var session = GetSessionInfo(dbCon);

                    if (session != null)
                        SaveSessionId(queryId, session.SessionId);
                }
                catch (Exception ex)
                {
                    Logger.LogError("SessionInitError", ex);
                }
                if (Command_Type == "DML")
                {
                    var queries = SplitQueries(QueryText);

                    foreach (var query in queries)
                    {
                        string cleanedQuery = Regex.Replace(query, @"--.*?$", "", RegexOptions.Multiline);
                        cleanedQuery = Regex.Replace(cleanedQuery, @"/\*.*?\*/", "", RegexOptions.Singleline).Trim();

                        //DataTable oldData = GetOldDataForQuery(cleanedQuery, conString, out tableName, out whereClause, out hasWhereClause);




                        DataTable oldData = GetOldDataForQuery(cleanedQuery, conString, out tableName, out whereClause, out hasWhereClause);

                        // Extract CTE block
                        string cteBlock = "";
                        string remainingQuery = cleanedQuery;

                        var cteMatch = Regex.Match(
                            cleanedQuery,
                            @"^(WITH\s+(?:.|\n)*?)\b(UPDATE|DELETE|MERGE|INSERT)\b",
                            RegexOptions.IgnoreCase
                        );

                        if (cteMatch.Success)
                        {
                            cteBlock = cteMatch.Groups[1].Value.Trim();
                            remainingQuery = cleanedQuery.Substring(cteBlock.Length).TrimStart();
                        }

                        // Fallback
                        if ((oldData == null || oldData.Rows.Count == 0) &&
                            remainingQuery.StartsWith("UPDATE", StringComparison.OrdinalIgnoreCase))
                        {
                            oldData = HandleUpdateFallback(
                                remainingQuery,
                                cteBlock,
                                conString,
                                out tableName,
                                out whereClause,
                                out hasWhereClause
                            );
                        }

                        List<string> rowIds = new List<string>();
                        if (oldData != null && oldData.Rows.Count > 0 && oldData.Columns.Contains("ROW_ID"))
                        {
                            foreach (DataRow row in oldData.Rows)
                            {
                                rowIds.Add(row["ROW_ID"].ToString());
                            }

                            oldData.Columns.Remove("ROW_ID");
                        }



                        formattedQuery = cleanedQuery;
                        int affectedRows = 0;

                        using (OracleCommand cmd = new OracleCommand(formattedQuery, transactionManager.Connection))
                        {
                            cmd.Transaction = transactionManager.Transaction;
                            affectedRows = cmd.ExecuteNonQuery();
                            affectedRowsList.Add(affectedRows);
                            totalAffectedRows += affectedRows;
                        }




                        logs.Add(new QueryExecutionLog
                        {
                            Query = formattedQuery,
                            OldData = oldData,
                            RowIds = rowIds,
                            AffectedRows = affectedRows,
                            Status = "Success",
                            Timestamp = DateTime.Now
                        });
                    }


                    Session["QueryLogs"] = logs;
                    Session["TransactionManager"] = transactionManager;


                    return Json(new
                    {
                        responseStatus = "PendingConfirmation",
                        affectedRowsList = affectedRowsList
                    }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    throw new ArgumentException("Invalid Command_Type.");
                }
            }
            catch (Exception ex)
            {
                transactionManager?.Transaction?.Rollback();
                transactionManager?.Dispose();

                if (!Directory.Exists(spoolDirectory))
                {
                    Directory.CreateDirectory(spoolDirectory);
                }

                string uniqueFileName = $"OAS{TICKETID}Qid_{queryId}";
                string spoolFileName = $"{uniqueFileName}.txt";
                string spoolFilePath = Path.Combine(spoolDirectory, spoolFileName);

                string errorLog = $"\n\nQuery: {formattedQuery}\nError: {ex.Message}\nTimestamp: {DateTime.Now}\n\n** ALL Query has been RollBacked As Error Occured while Executing Query";
                System.IO.File.AppendAllText(spoolFilePath, errorLog);


                LogSpool(queryId, spoolFilePath, spoolFileName);

                //string status = "DT";

                //_IDBConfig.QueryAllocationOracle(status, queryId, ex.Message);

              



                string employee = "NA";

                _IDBConfig.InsertAudit_errorDataOracle(
                                employee,
                                Convert.ToString(Session["ExecutedBy"]),
                                IPAddressId,
                                DatabaseName,
                                queryId,
                                ex.Message,
                                QueryText,
                                DateTime.Now,
                                "Send Back",
                                 "DT-Error"
                            );



                string responseMessage;
                string solution = "Error Occured while Executing the query All query has been Rollback ErrorMessage:" + ex.Message;
                string Closestatus = "Sent Back";
                bool result = CloseUniDeskTicket(TICKETID, out responseMessage, solution, Closestatus);




                Session["TransactionManager"] = null;

                Session["QueryLogs"] = null;

                return Json(new { responseStatus = "Error", message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        private DataTable GetDataTable(string query, string conString)
        {
            using (var conn = new OracleConnection(conString))
            {
                conn.Open();
                using (var cmd = new OracleCommand(query, conn))
                using (var adapter = new OracleDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);
                    return dt;
                }
            }
        }


        private DataTable GetOldDataForQuery(string query, string conString, out string tableName, out string whereClause, out bool hasWhereClause)
        {
            tableName = null;
            whereClause = null;
            hasWhereClause = false;
            DataTable oldData = null;

            // Step 1: Clean comments
            string cleanedQuery = Regex.Replace(query, @"--.*?$", "", RegexOptions.Multiline);
            cleanedQuery = Regex.Replace(cleanedQuery, @"/\*.*?\*/", "", RegexOptions.Singleline).Trim();

            // Step 2: Extract CTE block
            string cteBlock = "";
            string remainingQuery = cleanedQuery;
            var cteMatch = Regex.Match(cleanedQuery, @"^(WITH\s+(?:.|\n)*?)\b(UPDATE|DELETE|MERGE|INSERT)\b", RegexOptions.IgnoreCase);
            if (cteMatch.Success)
            {
                cteBlock = cteMatch.Groups[1].Value.Trim();
                remainingQuery = cleanedQuery.Substring(cteBlock.Length).TrimStart();
            }

            string upperQuery = remainingQuery.ToUpperInvariant();

            try
            {
                if (upperQuery.StartsWith("UPDATE"))
                    oldData = HandleUpdate(remainingQuery, cteBlock, conString, out tableName, out whereClause, out hasWhereClause);

                else if (upperQuery.StartsWith("DELETE"))
                    oldData = HandleDelete(remainingQuery, cteBlock, conString, out tableName, out whereClause, out hasWhereClause);

                else if (upperQuery.StartsWith("MERGE"))
                    oldData = HandleMerge(remainingQuery, cteBlock, conString, out tableName);

            }
            catch (Exception ex)
            {
                Console.WriteLine("Error parsing SQL: " + ex.Message);
            }

            return oldData;
        }

        private DataTable HandleUpdate(string query, string cteBlock, string conString, out string tableName, out string whereClause, out bool hasWhereClause)
        {
            tableName = null;
            whereClause = null;
            hasWhereClause = false;

            if (string.IsNullOrWhiteSpace(query))
                return null;

            //DebugLog("HandleUpdate Method is called ");

            TGSqlParser parser = new TGSqlParser(EDbVendor.dbvoracle);
            parser.sqltext = query;

            if (parser.parse() != 0 || parser.sqlstatements.Count == 0)
                return null;

            var stmt = parser.sqlstatements[0] as TUpdateSqlStatement;
            if (stmt == null)
                return null;

            try
            {
                //------------------------------------------------------------
                // ✅ TABLE
                //------------------------------------------------------------
                var target = stmt.TargetTable;
                if (target?.TableName == null)
                    return null;

                string schema = target.TableName.SchemaString;
                string table = target.TableName.ToString();
                string alias = target.AliasName;

                string fullTable =
                    !string.IsNullOrEmpty(schema) && !table.StartsWith(schema + ".")
                    ? $"{schema}.{table}"
                    : table;

                tableName = fullTable;


                //DebugLog("TargetTable = " + stmt.TargetTable.ToString());
                //DebugLog("TargetTable.TableName = " + stmt.TargetTable.TableName);

                //------------------------------------------------------------
                // ✅ WHERE
                //------------------------------------------------------------
                string whereText = stmt.WhereClause?.ToString()?.Trim() ?? "";

                if (whereText.StartsWith("WHERE ", StringComparison.OrdinalIgnoreCase))
                    whereText = whereText.Substring(6).Trim();

                whereClause = whereText;
                hasWhereClause = !string.IsNullOrWhiteSpace(whereText);

                // ✅ Always SELECT * with ROWID in a single query
                string innerQuery;
                if (!string.IsNullOrWhiteSpace(alias))
                {
                    innerQuery =
                        $"{(string.IsNullOrWhiteSpace(cteBlock) ? "" : cteBlock.Trim() + "\n")}" +
                        $"SELECT {alias}.*, ROWID AS ROW_ID FROM {fullTable} {alias}" +
                        $"{(hasWhereClause ? " WHERE " + whereText : "")}";
                }
                else
                {



                    innerQuery =
                        $"{(string.IsNullOrWhiteSpace(cteBlock) ? "" : cteBlock.Trim() + "\n")}" +
                        $"SELECT a.*, a.ROWID AS ROW_ID FROM {fullTable} a" +
                        $"{(hasWhereClause ? " WHERE " + whereText : "")}";

                }



                //DebugLog("This is innerQuery for HandleUpdate  " + innerQuery);



                DataTable oldData = GetDataTable(innerQuery, conString);

                if (oldData != null && oldData.Rows.Count > 0 && !oldData.Columns.Contains("ROW_ID"))
                {
                    //DebugLog("ROW_ID missing from oldData — fetching separately");

                    string rowIdQuery =
                        $"{(string.IsNullOrWhiteSpace(cteBlock) ? "" : cteBlock.Trim() + "\n")}" +
                        $"SELECT ROWID AS ROW_ID FROM {fullTable}" +
                        $"{(!string.IsNullOrWhiteSpace(alias) ? " " + alias : "")}" +
                        $"{(hasWhereClause ? " WHERE " + whereText : "")}";

                    DataTable rowIdTable = GetDataTable(rowIdQuery, conString);

                    if (rowIdTable != null && rowIdTable.Rows.Count == oldData.Rows.Count)
                    {
                        oldData.Columns.Add("ROW_ID");
                        for (int i = 0; i < oldData.Rows.Count; i++)
                            oldData.Rows[i]["ROW_ID"] = rowIdTable.Rows[i]["ROW_ID"];

                        //DebugLog("ROW_ID assigned via fallback query, count = " + oldData.Rows.Count);
                    }
                    else
                    {
                        //DebugLog("ROW_ID fallback count mismatch — oldData=" + oldData.Rows.Count //  + " rowIdTable=" + (rowIdTable?.Rows.Count ?? 0));
                    }
                }

                // ✅ If oldData itself is null — fetch ONLY ROWIDs so new data can still be fetched
                if (oldData == null || oldData.Rows.Count == 0)
                {
                    //DebugLog("oldData null — fetching ROWIDs only for new data tracking");

                    string rowIdOnlyQuery =
                        $"{(string.IsNullOrWhiteSpace(cteBlock) ? "" : cteBlock.Trim() + "\n")}" +
                        $"SELECT ROWID AS ROW_ID FROM {fullTable}" +
                        $"{(!string.IsNullOrWhiteSpace(alias) ? " " + alias : "")}" +
                        $"{(hasWhereClause ? " WHERE " + whereText : "")}";

                    DataTable rowIdOnly = GetDataTable(rowIdOnlyQuery, conString);


                    //DebugLog("ROWID if old data & old count is null = " + rowIdOnly);


                    if (rowIdOnly != null && rowIdOnly.Rows.Count > 0)
                    {
                        // ✅ Return a DataTable with ONLY ROW_ID column
                        // This ensures RowIds get saved in logs even when old data fetch fails
                        //DebugLog("ROWID-only table returned, rows = " + rowIdOnly.Rows.Count);
                        return rowIdOnly; // downstream code will extract ROW_ID and remove it
                    }

                    return null;
                }

                return oldData;

            }
            catch (Exception ex)
            {
                Logger.LogError("HandleUpdate Error", ex);
                //DebugLog("HandleUpdate Error = " + ex.ToString());

                Console.WriteLine("HandleUpdate Error: " + ex.ToString());


                return null;
            }
        }

        private DataTable HandleUpdateFallback(string query, string cteBlock, string conString, out string tableName, out string whereClause, out bool hasWhereClause)
        {
            tableName = null;
            whereClause = null;
            hasWhereClause = false;

            try
            {
                TGSqlParser parser = new TGSqlParser(EDbVendor.dbvoracle);
                parser.sqltext = query;

                //DebugLog("HandleUpdateFallback is called ");

                if (parser.parse() != 0 || parser.sqlstatements.Count == 0)
                    return null;

                var stmt = parser.sqlstatements[0] as TUpdateSqlStatement;
                if (stmt == null)
                    return null;

                var target = stmt.TargetTable;
                if (target?.TableName == null)
                    return null;

                string schema = target.TableName.SchemaString;
                string table = target.TableName.ToString();
                string alias = target.AliasName;

                string fullTable =
                    !string.IsNullOrEmpty(schema) && !table.StartsWith(schema + ".")
                    ? $"{schema}.{table}"
                    : table;

                tableName = fullTable;

                string whereText = stmt.WhereClause?.ToString()?.Trim() ?? "";

                if (whereText.StartsWith("WHERE ", StringComparison.OrdinalIgnoreCase))
                    whereText = whereText.Substring(6).Trim();

                whereClause = whereText;
                hasWhereClause = !string.IsNullOrWhiteSpace(whereText);

                string finalQuery;


                if (!string.IsNullOrWhiteSpace(alias))
                {
                    finalQuery =
                        $"{(string.IsNullOrWhiteSpace(cteBlock) ? "" : cteBlock.Trim() + "\n")}" +
                        $"SELECT {alias}.*, {alias}.ROWID AS ROW_ID FROM {fullTable} {alias}" +
                        $"{(hasWhereClause ? " WHERE " + whereText : "")}";
                }
                else
                {
                    finalQuery =
                        $"{(string.IsNullOrWhiteSpace(cteBlock) ? "" : cteBlock.Trim() + "\n")}" +
                        $"SELECT a.*, a.ROWID AS ROW_ID FROM {fullTable} a" +
                        $"{(hasWhereClause ? " WHERE " + whereText : "")}";
                }

                //DebugLog("HandleUpdateFallback finalQuery  " + finalQuery);


                return GetDataTable(finalQuery, conString);
            }
            catch (Exception ex)
            {
                Logger.LogError("HandleUpdateFallback Error", ex);
                //DebugLog("HandleUpdateFallback Error = " + ex.ToString());

                return null;
            }
        }


        private DataTable HandleUpdateNewBatch(string query, string cteBlock, string conString, List<string> rowIds)
        {
            if (rowIds == null || rowIds.Count == 0)
                return null;

            DataTable finalResult = null;
            int batchSize = 999;

            //DebugLog("Inside HandleUpdateNewBatch");

            for (int i = 0; i < rowIds.Count; i += batchSize)
            {
                var batchRowIds = rowIds.Skip(i).Take(batchSize).ToList();

                //DebugLog("Processing batch = " + ((i / batchSize) + 1));
                //DebugLog("Batch Row Count = " + batchRowIds.Count);

                DataTable batchResult = HandleUpdateNew(query, cteBlock, conString, batchRowIds);

                if (batchResult != null)
                {
                    if (finalResult == null)
                        finalResult = batchResult.Clone();

                    finalResult.Merge(batchResult);
                }
            }

            return finalResult;
        }


        private DataTable HandleUpdateNew(string query, string cteBlock, string conString, List<string> rowIds)
        {
            if (rowIds == null || rowIds.Count == 0)
                return null;

            //DebugLog("Inside HandleUpdateNew");
            //DebugLog("RowIds received = " + (rowIds?.Count ?? 0));

            TGSqlParser parser = new TGSqlParser(EDbVendor.dbvoracle);
            parser.sqltext = query;

            if (parser.parse() != 0 || parser.sqlstatements.Count == 0)
                return null;

            var stmt = parser.sqlstatements[0] as TUpdateSqlStatement;
            if (stmt == null)
                return null;

            try
            {
                var target = stmt.TargetTable;
                if (target?.TableName == null)
                    return null;

                string schema = target.TableName.SchemaString;
                string table = target.TableName.ToString();
                string alias = target.AliasName;

                string fullTable =
                    !string.IsNullOrEmpty(schema) && !table.StartsWith(schema + ".")
                    ? $"{schema}.{table}"
                    : table;





                string rowIdList = string.Join(",", rowIds.Select(x => $"'{x}'"));





                string finalQuery;
                if (!string.IsNullOrWhiteSpace(alias))
                {
                    finalQuery =
                        $"SELECT {alias}.* FROM {fullTable} {alias} " +
                        $"WHERE ROWID IN ({rowIdList})";
                }
                else
                {



                    // ✅ FIX
                    finalQuery = $"SELECT * FROM {fullTable} WHERE ROWID IN ({rowIdList})";
                }



                //DebugLog("Final Query Length = " + finalQuery);


                return GetDataTable(finalQuery, conString);
            }
            catch (Exception ex)
            {

                //DebugLog("HandleUpdateNew Error = " + ex.ToString());
                return null;
            }


        }

        private DataTable HandleMerge(string query, string cteBlock, string conString, out string tableName)
        {
            tableName = null;

            if (string.IsNullOrWhiteSpace(query))
                return null;

            TGSqlParser parser = new TGSqlParser(EDbVendor.dbvoracle)
            {
                sqltext = query
            };

            if (parser.parse() != 0 || parser.sqlstatements.Count == 0)
                return null;

            var stmt = parser.sqlstatements[0] as TMergeSqlStatement;
            if (stmt == null)
                return null;

            try
            {
                //------------------------------------------------------------
                // ✅ TARGET TABLE
                //------------------------------------------------------------
                var target = stmt.TargetTable;

                if (target?.TableName == null)
                    return null;

                string table = target.TableName.ToString();
                string alias = target.AliasName ?? "tgt";

                tableName = table;

                //------------------------------------------------------------
                // ✅ USING + SOURCE
                //------------------------------------------------------------
                string usingBlock = null;
                string srcAlias = "src";

                var usingMatch = Regex.Match(query,
                    @"USING\s*(\((?>[^()]+|\((?<Depth>)|\)(?<-Depth>))*(?(Depth)(?!))\))\s*(\w+)?",
                    RegexOptions.IgnoreCase | RegexOptions.Singleline);

                if (usingMatch.Success)
                {
                    usingBlock = usingMatch.Groups[1].Value.Trim();
                    if (usingMatch.Groups[3].Success)
                        srcAlias = usingMatch.Groups[3].Value.Trim();
                }

                //------------------------------------------------------------
                // ✅ ON CLAUSE
                //------------------------------------------------------------
                string onClause = null;

                var onMatch = Regex.Match(query,
                    @"ON\s*\((.*?)\)",
                    RegexOptions.IgnoreCase | RegexOptions.Singleline);

                if (onMatch.Success)
                    onClause = onMatch.Groups[1].Value.Trim();

                //------------------------------------------------------------
                // ✅ UPDATE COLUMNS
                //------------------------------------------------------------
                List<string> updateCols = new List<string>();

                var updateMatch = Regex.Match(query,
                    @"UPDATE\s+SET\s+(.*?)(WHEN|DELETE|INSERT|$)",
                    RegexOptions.IgnoreCase | RegexOptions.Singleline);

                if (updateMatch.Success)
                {
                    string setPart = updateMatch.Groups[1].Value;

                    var parts = setPart.Split(',');

                    foreach (var p in parts)
                    {
                        var col = p.Split('=')[0].Trim();

                        if (!string.IsNullOrWhiteSpace(col))
                        {
                            col = col.Replace("\"", "").Trim();

                            if (!updateCols.Contains(col, StringComparer.OrdinalIgnoreCase))
                                updateCols.Add(col);
                        }
                    }
                }

                //------------------------------------------------------------
                // ✅ INSERT COLUMNS
                //------------------------------------------------------------
                List<string> insertCols = new List<string>();

                var insertMatch = Regex.Match(query,
                    @"INSERT\s*\((.*?)\)",
                    RegexOptions.IgnoreCase | RegexOptions.Singleline);

                if (insertMatch.Success)
                {
                    var cols = insertMatch.Groups[1].Value.Split(',');

                    foreach (var c in cols)
                    {
                        string col = c.Trim().Replace("\"", "");

                        if (!string.IsNullOrWhiteSpace(col))
                            insertCols.Add(col);
                    }
                }

                //------------------------------------------------------------
                // ✅ DELETE DETECT
                //------------------------------------------------------------
                bool hasDelete = Regex.IsMatch(query,
                    @"DELETE\s+WHERE",
                    RegexOptions.IgnoreCase);

                //------------------------------------------------------------
                // ✅ FINAL COLUMN LIST
                //------------------------------------------------------------
                List<string> finalCols = new List<string>();

                finalCols.AddRange(updateCols);
                finalCols.AddRange(insertCols);

                finalCols = finalCols
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                string columnList =
                    finalCols.Count > 0
                    ? string.Join(", ", finalCols.Select(c => $"{alias}.{c}"))
                    : $"{alias}.*";

                //------------------------------------------------------------
                // ✅ QUERY BUILD
                //------------------------------------------------------------
                string innerQuery;

                if (!string.IsNullOrEmpty(usingBlock) && !string.IsNullOrEmpty(onClause))
                {
                    innerQuery =
                        $"{(string.IsNullOrEmpty(cteBlock) ? "" : cteBlock + "\n")}" +
                        $"SELECT {columnList} FROM {table} {alias} " +
                        $"JOIN {usingBlock} {srcAlias} ON {onClause}";
                }
                else
                {
                    innerQuery = $"SELECT {columnList} FROM {table} {alias}";
                }

                //------------------------------------------------------------
                // ✅ DELETE INFO (OPTIONAL LOG)
                //------------------------------------------------------------
                if (hasDelete)
                {
                    // you can log or flag delete operation
                    // e.g., Console.WriteLine("DELETE detected in MERGE");
                }

                //------------------------------------------------------------
                // ✅ LIMIT
                //------------------------------------------------------------
                //string finalQuery =
                //    $"SELECT * FROM ({innerQuery}) WHERE ROWNUM <= 100000";


                string finalQuery = $"{innerQuery}";


                return GetDataTable(finalQuery, conString);
            }
            catch
            {
                return null;
            }
        }

        private DataTable HandleDelete(string query, string cteBlock, string conString, out string tableName, out string whereClause, out bool hasWhereClause)
        {
            tableName = null;
            whereClause = null;
            hasWhereClause = false;

            TGSqlParser parser = new TGSqlParser(EDbVendor.dbvoracle);
            parser.sqltext = query;

            if (parser.parse() == 0 && parser.sqlstatements.Count > 0)
            {
                var stmt = parser.sqlstatements[0] as TDeleteSqlStatement;
                if (stmt != null)
                {
                    var target = stmt.TargetTable;
                    string schema = target?.TableName?.SchemaString;
                    string table = target?.TableName?.ToString();
                    string alias = target?.AliasName;

                    string fullTable = !string.IsNullOrEmpty(schema) && !table.StartsWith(schema + ".") ? $"{schema}.{table}" : table;

                    tableName = fullTable;

                    //string whereText = stmt.WhereClause?.ToString()?.Replace("WHERE", "", StringComparison.OrdinalIgnoreCase).Trim();

                    //string whereText = stmt.WhereClause?.ToString();
                    //whereText = Regex.Replace(whereText ?? "", @"\bWHERE\b", "", RegexOptions.IgnoreCase).Trim();




                    string whereText = stmt.WhereClause?.ToString()?.Trim() ?? "";
                    if (whereText.StartsWith("WHERE ", StringComparison.OrdinalIgnoreCase))
                    {
                        whereText = whereText.Substring(6).Trim(); // Remove only the initial WHERE keyword
                    }



                    whereClause = whereText;
                    hasWhereClause = !string.IsNullOrEmpty(whereText);

                    //string select = $"{(string.IsNullOrEmpty(cteBlock) ? "" : cteBlock + "\n")}" +
                    //                $"SELECT * FROM {fullTable} {(string.IsNullOrEmpty(alias) ? "" : alias)} " +
                    //                $"{(hasWhereClause ? $"WHERE {whereText}" : "")}";





                    string innerQuery = $"{(string.IsNullOrEmpty(cteBlock) ? "" : cteBlock + "\n")}" +
                    $"SELECT * FROM {fullTable} {(string.IsNullOrEmpty(alias) ? "" : alias)} " +
                    $"{(hasWhereClause ? $"WHERE {whereText}" : "")}";

                    // string select = $"SELECT * FROM ({innerQuery}) WHERE ROWNUM <= 100000";

                    string select = $"{innerQuery}";


                    return GetDataTable(select, conString);
                }
            }

            return null;
        }

   
        private void UpdateExecutedEmployeeCode(int qId)
        {
            string controllerName = "DBConfiguration";
            string methodName = nameof(UpdateExecutedEmployeeCode);

            try
            {
                string employeeCode = Session["ExecutedBy"]?.ToString();

                if (string.IsNullOrEmpty(employeeCode))
                {
                    Logger.LogErrorForModel(
                        controllerName,
                        methodName,
                        new Exception("EmployeeCode not found in session.")
                    );

                    return; // Execution stop होणार नाही
                }

                string connectionString = ConfigurationManager
                    .ConnectionStrings["OracleCnnString"]
                    .ConnectionString;

                using (OracleConnection connection = new OracleConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                UPDATE QueryAllocation
                SET EXECUTEDBY = :EmployeeCode,ACTIONTYPE='API'
                WHERE Q_ID = :Q_ID";

                    using (OracleCommand command = new OracleCommand(query, connection))
                    {
                        command.Parameters.Add(":EmployeeCode", OracleDbType.Varchar2)
                            .Value = employeeCode;

                        command.Parameters.Add(":Q_ID", OracleDbType.Int32)
                            .Value = qId;

                        command.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                // फक्त log करा
                Logger.LogErrorForModel(controllerName, methodName, ex);

                // throw करू नका
                // त्यामुळे execution continue राहील
            }
        }


        [RoleAuthorize("User")]
        [HttpPost]
        public ActionResult ConfirmTransaction(string decision, int queryId, string QueryText, string DB_LANGUAGE_ID, string ticketid)
        {
            string spoolBasePath = ConfigurationManager.AppSettings["SpoolBasePath"];

            string spoolDirectory = Path.Combine(spoolBasePath, DateTime.Now.ToString("yyyy-MM-dd"));


            if (!Directory.Exists(spoolDirectory))
            {
                Directory.CreateDirectory(spoolDirectory);
            }
            long folderSize = 0;
            string zipPath = null;
            string finalPath = "";

            if (!Directory.Exists(spoolDirectory))
                Directory.CreateDirectory(spoolDirectory);

            string queryFolder = Path.Combine(spoolDirectory, $"OAS{ticketid}_Qid_{queryId}");

            if (!Directory.Exists(queryFolder))
                Directory.CreateDirectory(queryFolder);


            bool alreadyCommitted = false;
            bool rollbackCompleted = false;

            try
            {
                var transactionManager = Session["TransactionManager"] as OracleTransactionManager;

                if (transactionManager == null)
                    return Json(new { status = "Error", message = "Transaction lost." });

                if (decision.Equals("commit", StringComparison.OrdinalIgnoreCase))
                {
                    transactionManager.CommitTransaction();
                    transactionManager.Dispose();
                    alreadyCommitted = true;


                   // Fetch query details only once
                               Oracle_QueryAllocation queryData = Fetch_Data_Database(queryId);

                    if (queryData == null)
                    {
                        return Json(new
                        {
                            status = "Error",
                            message = "Query data not found."
                        });
                    }

                    string ticketId = queryData.TICKETID;
                    string employeeCode = queryData.EmployeeCode;
                    string databaseName = queryData.DatabaseName;
                    string sid = queryData.SID;
                    string port = queryData.PORT;
                    string IPAddressId = queryData.IpAddress;

                    QueryText = queryData.Query;

                    string currentStatus = queryData.Status;
                    string commandType = queryData.Command_Type;
                    string role = queryData.ROLE;
                    string db_LANGUAGE_ID = queryData.DB_LANGUAGE_ID;

                    string conString = GetConnectionStringOracle(
                        IPAddressId,
                        databaseName,
                        sid,
                        port, db_LANGUAGE_ID);

                    //string conString = GetConnectionStringOracle(
                    //    Convert.ToString(Session["IPAddressId"]),
                    //    Convert.ToString(Session["DatabaseName"]),
                    //    Convert.ToString(Session["SID"])
                    //);

                    var logs = Session["QueryLogs"] as List<QueryExecutionLog>;

                    if (logs == null || logs.Count == 0)
                        return Json(new { status = "Error", message = "No logs found." });

                    var queries = SplitQueries(QueryText);

                    int k = 0;
                    foreach (var query in queries)
                    {
                        if (query.TrimStart().StartsWith("INSERT", StringComparison.OrdinalIgnoreCase) ||
                            query.TrimStart().StartsWith("DELETE", StringComparison.OrdinalIgnoreCase))
                        {
                            logs[k].NewData = null;
                        }
                        else
                        {
                            string cleanedQuery = Regex.Replace(query, @"--.*?$", "", RegexOptions.Multiline);
                            cleanedQuery = Regex.Replace(cleanedQuery, @"/\*.*?\*/", "", RegexOptions.Singleline).Trim();

                            string tableName, whereClause;
                            bool hasWhereClause;

                            //logs[k].NewData = GetOldDataForQuery(cleanedQuery, conString,
                            //    out tableName, out whereClause, out hasWhereClause);





                            logs[k].NewData = GetOldDataForQuery(
                                cleanedQuery,
                                conString,
                                out tableName,
                                out whereClause,
                                out hasWhereClause
                            );

                            List<string> rowIds = new List<string>();
                            if (logs[k].NewData != null && logs[k].NewData.Rows.Count > 0 && logs[k].NewData.Columns.Contains("ROW_ID"))
                            {

                                logs[k].NewData.Columns.Remove("ROW_ID");
                            }


                            // ADD THIS BLOCK
                            string cteBlock = "";
                            string remainingQuery = cleanedQuery;

                            var cteMatch = Regex.Match(
                                cleanedQuery,
                                @"^(WITH\s+(?:.|\n)*?)\b(UPDATE|DELETE|MERGE|INSERT)\b",
                                RegexOptions.IgnoreCase
                            );

                            if (cteMatch.Success)
                            {
                                cteBlock = cteMatch.Groups[1].Value.Trim();
                                remainingQuery = cleanedQuery.Substring(cteBlock.Length).TrimStart();
                            }

                            if ((logs[k].NewData == null || logs[k].NewData.Rows.Count == 0) &&
                                remainingQuery.StartsWith("UPDATE", StringComparison.OrdinalIgnoreCase))
                            {

                                //DebugLog("Fallback triggered");
                                //DebugLog("RowIds Count = " + (logs[k].RowIds?.Count ?? 0));

                                logs[k].NewData = HandleUpdateNewBatch(
                                        remainingQuery,
                                        cteBlock,
                                        conString,
                                        logs[k].RowIds
                                    );
                            }
                        }


                        k++;
                    }

                    for (int i = 0; i < logs.Count; i++)
                    {
                        var log = logs[i];

                        string query = queries[i].TrimStart().ToUpper();

                        if (query.StartsWith("INSERT"))
                            continue;

                        if (log.AffectedRows <= 1)
                            continue;



                        string tableName = ExtractTableName(query);


                        string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");

                        string baseName = $"OAS{i + 1}_{ticketid}_{tableName}_{timestamp}";

                        baseName = Regex.Replace(baseName, @"[^A-Za-z0-9_]", "");

                        baseName = baseName.ToUpper();

                        if (baseName.Length > 30)
                        {
                            baseName = baseName.Substring(0, 30);
                        }

                        string auditTableName = baseName;


                        log.AuditTableName = auditTableName;



                        string createTableQuery = $@"
                            BEGIN
                                EXECUTE IMMEDIATE '
                                    CREATE TABLE {auditTableName} (
                                        ID NUMBER GENERATED ALWAYS AS IDENTITY,
                                        OLD_VALUE CLOB,
                                        NEW_VALUE CLOB
                                    )';
                            EXCEPTION
                                WHEN OTHERS THEN
                                    IF SQLCODE != -955 THEN RAISE; END IF;
                            END;";


                        using (OracleConnection oracleConnection = new OracleConnection(conString))
                        {
                            oracleConnection.Open();

                            // Create audit table
                            using (OracleCommand cmd = new OracleCommand(createTableQuery, oracleConnection))
                            {
                                cmd.ExecuteNonQuery();
                            }

                            int maxRows = Math.Max(
                                log.OldData?.Rows.Count ?? 0,
                                log.NewData?.Rows.Count ?? 0
                            );

                            string insertQuery = $@"
                                    INSERT INTO {auditTableName} (OLD_VALUE, NEW_VALUE)
                                    VALUES (:oldVal, :newVal)";

                            OracleTransaction txn = oracleConnection.BeginTransaction();

                            using (OracleCommand insertCmd = new OracleCommand(insertQuery, oracleConnection))
                            {
                                insertCmd.Transaction = txn;
                                insertCmd.BindByName = true;

                                insertCmd.Parameters.Add("oldVal", OracleDbType.Clob);
                                insertCmd.Parameters.Add("newVal", OracleDbType.Clob);

                                int batchSize = 1000;

                                for (int r = 0; r < maxRows; r++)
                                {
                                    //string oldValue = "";
                                    //string newValue = "";

                                    string oldValue = "No Old Value Exists";
                                    string newValue = "No New Value Exists";

                                    if (log.OldData != null && r < log.OldData.Rows.Count)
                                        oldValue = ConvertRowToString(log.OldData.Rows[r]);

                                    if (log.NewData != null && r < log.NewData.Rows.Count)
                                        newValue = ConvertRowToString(log.NewData.Rows[r]);



                                    insertCmd.Parameters["oldVal"].Value = string.IsNullOrWhiteSpace(oldValue) ? "No Old Value Exists" : oldValue;

                                    insertCmd.Parameters["newVal"].Value = string.IsNullOrWhiteSpace(newValue) ? "No New Value Exists" : newValue;



                                    insertCmd.ExecuteNonQuery();

                                    if ((r + 1) % batchSize == 0)
                                    {
                                        txn.Commit();
                                        txn.Dispose();

                                        txn = oracleConnection.BeginTransaction();
                                        insertCmd.Transaction = txn;
                                    }
                                }

                                txn.Commit();
                                txn.Dispose();
                            }
                        }



                    }

                    foreach (var log in logs)
                    {
                        if (log.AffectedRows > 1)
                        {
                            log.OldData = null;
                            log.NewData = null;
                        }
                    }



                    try
                    {
                        var files = CreateExcelMultiFile(queryFolder, logs, queryId, ticketid);
                    }
                    catch (Exception ex)
                    {
                        folderSize = GetFolderSize(queryFolder);

                        zipPath = Path.Combine(spoolDirectory, $"OAS{ticketid}_Qid_{queryId}.zip");

                        if (folderSize > 20 * 1024 * 1024)
                        {
                            if (System.IO.File.Exists(zipPath))
                                System.IO.File.Delete(zipPath);

                            ZipFile.CreateFromDirectory(queryFolder, zipPath);

                            Directory.Delete(queryFolder, true);

                            finalPath = zipPath;
                        }
                        else
                        {
                            finalPath = queryFolder;
                        }

                        LogSpool(queryId, finalPath, null);

                        _IDBConfig.QueryAllocationOracle("C", queryId, ex.Message);


                                                    _IDBConfig.InsertAuditDataOracle(
                                                        employeeCode,
                                                       Convert.ToString(Session["ExecutedBy"]),
                                                       IPAddressId,
                                                      databaseName,
                                                         queryId,
                                                         QueryText,
                                                         DateTime.Now,
                                                         "C",
                                                         "E"
                                                        );

                        string responseMessagee;
                        string solutionn = "Commited has been Selected in DBUpdate Portal All query has been Commited";
                        string Closestatuss = "Resolved";
                        bool Output = CloseUniDeskTicket(ticketid, out responseMessagee, solutionn, Closestatuss);



                        Session["TransactionManager"] = null;

                        Session["QueryLogs"] = null;

                        return Json(new { status = "Error", message = "Transaction has been commitied But Error Occurred While generating Spool File" });

                    }

                    folderSize = GetFolderSize(queryFolder);

                    zipPath = Path.Combine(spoolDirectory, $"OAS{ticketid}_Qid_{queryId}.zip");

                    if (folderSize > 20 * 1024 * 1024)
                    {
                        if (System.IO.File.Exists(zipPath))
                            System.IO.File.Delete(zipPath);

                        ZipFile.CreateFromDirectory(queryFolder, zipPath);

                        Directory.Delete(queryFolder, true);

                        finalPath = zipPath;
                    }
                    else
                    {
                        finalPath = queryFolder;
                    }


                    LogSpool(queryId, finalPath, null);


                    string status = "C";

                    _IDBConfig.QueryAllocationOracle(status, queryId);


                    
                                     _IDBConfig.InsertAuditDataOracle(
                                         employeeCode,
                                        Convert.ToString(Session["ExecutedBy"]),
                                        IPAddressId,
                                       databaseName,
                                          queryId,
                                          QueryText,
                                          DateTime.Now,
                                          "C",
                                          "E"
                                         );


                    string responseMessage;
                    string solution = "Commited has been Selected in DBUpdate Portal All query has been Commited";
                    string Closestatus = "Resolved";
                    bool result = CloseUniDeskTicket(ticketid, out responseMessage, solution, Closestatus);



                    Session["TransactionManager"] = null;

                    Session["QueryLogs"] = null;

                    return Json(new { status = "Committed", message = "Transaction committed successfully." });
                }
                else if (decision.Equals("rollback", StringComparison.OrdinalIgnoreCase))
                {
                    transactionManager.RollbackTransaction();
                    transactionManager.Dispose();

                    rollbackCompleted = true;

                    if (!Directory.Exists(spoolDirectory))
                    {
                        Directory.CreateDirectory(spoolDirectory);
                    }

                    string uniqueFileName = $"OAS{ticketid}_Qid_{queryId}";
                    string spoolFileName = $"{uniqueFileName}.txt";
                    string spoolFilePath = Path.Combine(spoolDirectory, spoolFileName);

                   // Fetch complete query details
                                Oracle_QueryAllocation queryData = Fetch_Data_Database(queryId);

                    if (queryData == null)
                    {
                        return Json(new
                        {
                            statuss = "Error",
                            message = "Query data not found."
                        }, JsonRequestBehavior.AllowGet);
                    }
                    string ticketId = queryData.TICKETID;
                    string employeeCode = queryData.EmployeeCode;
                    string databaseName = queryData.DatabaseName;
                    string sid = queryData.SID;
                    string port = queryData.PORT;
                    string query = queryData.Query;
                    string IPAddressId = queryData.IpAddress;



                    //string successLog = $"\n\nQuery: {QueryText}\nTimestamp: {DateTime.Now}\n** All query Has been Rollbacked As Rollback has been Selected";
                    //System.IO.File.AppendAllText(spoolFilePath, successLog);

                    var logs = Session["QueryLogs"] as List<QueryExecutionLog>;

                    using (StreamWriter sw = new StreamWriter(spoolFilePath, true))
                    {
                        sw.WriteLine("=======================================================");
                        sw.WriteLine("TRANSACTION STATUS : ROLLBACK");
                        sw.WriteLine($"QueryId   : {queryId}");
                        sw.WriteLine($"TicketId  : {ticketid}");
                        sw.WriteLine($"Timestamp : {DateTime.Now}");
                        sw.WriteLine("=======================================================");
                        sw.WriteLine();

                        if (logs != null && logs.Count > 0)
                        {
                            int queryNo = 1;

                            foreach (var log in logs)
                            {
                                sw.WriteLine($"---------------- Query {queryNo} ----------------");
                                sw.WriteLine($"Query         : {log.Query}");
                                sw.WriteLine($"Affected Rows : {log.AffectedRows}");
                                sw.WriteLine($"Status        : Rolled Back");
                                sw.WriteLine();

                                queryNo++;
                            }
                        }
                        else
                        {
                            sw.WriteLine("No Query Logs Found.");
                        }

                        sw.WriteLine();
                        sw.WriteLine("** All Queries Have Been Rolled Back Successfully Because Rollback has been Selected.");
                        sw.WriteLine("=======================================================");
                    }

                    LogSpool(queryId, spoolFilePath, spoolFileName);

                    string status = "RB";

                    _IDBConfig.QueryAllocationOracle(status, queryId);


             

                              _IDBConfig.InsertAuditDataOracle(
                                  employeeCode,
                               Convert.ToString(Session["ExecutedBy"]),
                               IPAddressId,
                              databaseName,
                                 queryId,
                                 QueryText,
                                 DateTime.Now,
                                 "RB",
                                 "DT"
                                );






                    string responseMessage;
                    string solution = "Rollback has been Selected in DBUpdate Portal";
                    string Closestatus = "Resolved";
                    bool result = CloseUniDeskTicket(ticketid, out responseMessage, solution, Closestatus);

                    Session["TransactionManager"] = null;

                    Session["QueryLogs"] = null;

                    return Json(new { status = "RolledBack", message = "Transaction rolled back successfully." });
                }
                return Json(new { status = "Error", message = "Invalid decision." });
            }
            catch (Exception ex)
            {

                string responseMessage;

                string solution = null;
                string Closestatus = null;




                Oracle_QueryAllocation queryData = Fetch_Data_Database(queryId);

                if (queryData == null)
                {
                    return Json(new
                    {
                        statuss = "Error",
                        message = "Query data not found."
                    }, JsonRequestBehavior.AllowGet);
                }
                string ticketId = queryData.TICKETID;
                string employeeCode = queryData.EmployeeCode;
                string databaseName = queryData.DatabaseName;
                string sid = queryData.SID;
                string port = queryData.PORT;
                string query = queryData.Query;
                string IPAddressId = queryData.IpAddress;


                if (alreadyCommitted)
                {
                    if (!Directory.Exists(spoolDirectory))
                    {
                        Directory.CreateDirectory(spoolDirectory);
                    }

                    string CommituniqueFileName = $"OAS{ticketid}_Qid_{queryId}";

                    string CommitspoolFileName = $"{CommituniqueFileName}.txt";
                    string CommitspoolFilePath = Path.Combine(spoolDirectory, CommitspoolFileName);

                    string errorLog = $"\n\nError: {ex.Message}\nTimestamp: {DateTime.Now}\n\n** Transaction was committed successfully, but an error occurred during post-processing (audit/spool). Details: " + ex.Message;
                    System.IO.File.AppendAllText(CommitspoolFilePath, errorLog);


                    LogSpool(queryId, CommitspoolFilePath, CommitspoolFileName);

                    string status = "C";

                    _IDBConfig.QueryAllocationOracle(status, queryId, ex.Message);

                    solution = "Commited has been Selected in DBUpdate Portal All query has been Commited";
                    Closestatus = "Resolved";
                    bool resultCommit = CloseUniDeskTicket(ticketid, out responseMessage, solution, Closestatus);





                    //_IDBConfig.InsertAuditDataOracle(
                    //  Convert.ToString(Session["UserId"]),
                    //  Convert.ToString(Session["IPAddressId"]),
                    //  Convert.ToString(Session["DatabaseName"]),
                    //  queryId,
                    //  ex.Message,
                    //  QueryText,
                    //  DateTime.Now,
                    //  "C",
                    //  "F"
                    // );


                        //_IDBConfig.InsertAuditDataOracle(
                        // Convert.ToString(Session["ExecutedBy"]),
                        // IPAddressId,
                        // databaseName,
                        // queryId,
                        // ex.Message,
                        // QueryText,
                        // DateTime.Now,
                        // "C",
                        // "F"
                        //);

                    _IDBConfig.InsertAudit_errorDataOracle(
                        employeeCode,
                        Convert.ToString(Session["ExecutedBy"]),
                        IPAddressId,
                        databaseName,
                        queryId,
                        ex.Message,
                        QueryText,
                        DateTime.Now,
                       "C",
                        "F"
                    );






                    Session["TransactionManager"] = null;
                    Session["QueryLogs"] = null;

                    return Json(new
                    {
                        status = "Error",
                        message = "Transaction was committed successfully, but an error occurred during post-processing (Audit/spool File). Details: " + ex.Message
                    });
                }


                if (rollbackCompleted)
                {
                    if (!Directory.Exists(spoolDirectory))
                    {
                        Directory.CreateDirectory(spoolDirectory);
                    }

                    string RollbackuniqueFileName = $"OAS{ticketid}_Qid_{queryId}";
                    string RollbackspoolFileName = $"{RollbackuniqueFileName}.txt";
                    string RollbackspoolFilePath = Path.Combine(spoolDirectory, RollbackspoolFileName);

                    string errorLog = $"\n\nError: {ex.Message}\nTimestamp: {DateTime.Now}\n\n** Transaction was rolled back successfully, but an error occurred during post-processing (logging). Details: {ex.Message}";
                    System.IO.File.AppendAllText(RollbackspoolFilePath, errorLog);

                    LogSpool(queryId, RollbackspoolFilePath, RollbackspoolFileName);

                    _IDBConfig.QueryAllocationOracle("RB", queryId, ex.Message);



            
                     solution = "Rollback has been Selected in DBUpdate Portal";
                     Closestatus = "Resolved";
                    bool resultRolback = CloseUniDeskTicket(ticketid, out responseMessage, solution, Closestatus);


                    //_IDBConfig.InsertAuditDataOracle(
                    //   Convert.ToString(Session["ExecutedBy"]),
                    //   IPAddressId,
                    //   databaseName,
                    //   queryId,
                    //   ex.Message,
                    //   QueryText,
                    //   DateTime.Now,
                    //  "RB",
                    //  "DT"
                    //  );

                    _IDBConfig.InsertAudit_errorDataOracle(
                        employeeCode,
                        Convert.ToString(Session["ExecutedBy"]),
                        IPAddressId,
                        databaseName,
                        queryId,
                        ex.Message,
                        QueryText,
                        DateTime.Now,
                       "RB",
                        "DT"
                    );




                    Session["TransactionManager"] = null;
                    Session["QueryLogs"] = null;

                    return Json(new
                    {
                        status = "Error",
                        message = "Your transaction was ROLLED BACK successfully. An error occurred afterward while logging this action. Details: " + ex.Message
                    });
                }


                try
                {
                    var tm = Session["TransactionManager"] as OracleTransactionManager;
                    tm?.RollbackTransaction();
                    tm?.Dispose();
                }
                catch
                {


                }


                if (!Directory.Exists(spoolDirectory))
                {
                    Directory.CreateDirectory(spoolDirectory);
                }


                string ErroruniqueFileName = $"OAS{ticketid}_Qid_{queryId}";
                string ErrorspoolFileName = $"{ErroruniqueFileName}.txt";
                string ErrorspoolFilePath = Path.Combine(spoolDirectory, ErrorspoolFileName);


                string errorLogs = $"\n\nTimestamp: {DateTime.Now}\n\n** No changes were saved to the database. A rollback was attempted as a safety measure. Details: " + ex.Message;
                System.IO.File.AppendAllText(ErrorspoolFilePath, errorLogs);


                LogSpool(queryId, ErrorspoolFilePath, ErrorspoolFileName);

                _IDBConfig.QueryAllocationOracle("RB", queryId, ex.Message);


                 solution = "No changes were saved to the database. A rollback was attempted as a safety measure. Details: " + ex.Message;
                 Closestatus = "Resolved";
                bool resultError = CloseUniDeskTicket(ticketid, out responseMessage, solution, Closestatus);

                //_IDBConfig.InsertAuditDataOracle(
                //   Convert.ToString(Session["ExecutedBy"]),
                //   IPAddressId,
                //   databaseName,
                //   queryId,
                //   ex.Message,
                //   QueryText,
                //   DateTime.Now,
                //  "RB",
                //  "F"
                //  );

                           _IDBConfig.InsertAudit_errorDataOracle(
                               employeeCode,
                               Convert.ToString(Session["ExecutedBy"]),
                               IPAddressId,
                               databaseName,
                               queryId,
                               ex.Message,
                               QueryText,
                               DateTime.Now,
                              "RB",
                               "F"
                           );




                Session["TransactionManager"] = null;
                Session["QueryLogs"] = null;


                string attemptedAction = decision.Equals("commit", StringComparison.OrdinalIgnoreCase)
                 ? "commit"
                 : decision.Equals("rollback", StringComparison.OrdinalIgnoreCase)
                     ? "rollback"
                     : "process";


                return Json(new
                {
                    status = "Error",
                    message = $"Failed to {attemptedAction} the transaction. No changes were saved to the database. A rollback was attempted as a safety measure. Details: " + ex.Message
                });


            }





        }


        private string ConvertRowToString(DataRow row)
        {
            if (row == null)
                return null;

            List<string> values = new List<string>();

            foreach (DataColumn col in row.Table.Columns)
            {
                object val = row[col];

                values.Add(
                    $"{col.ColumnName}=" +
                    (val == null || val == DBNull.Value ? "NULL" : val.ToString())
                );
            }

            return string.Join(", ", values);
        }


        public void DebugLog(string msg)
        {
           // string path = @"I:\DBUpdate_DONotTouch\publish\dbupdate_debug.txt";
            string spoolBasePath = ConfigurationManager.AppSettings["DebugLog"];

            string spoolDirectory = Path.Combine(spoolBasePath, DateTime.Now.ToString("yyyy-MM-dd"));


            if (!Directory.Exists(spoolBasePath))
            {
                Directory.CreateDirectory(spoolBasePath);
            }
            System.IO.File.AppendAllText(spoolBasePath, DateTime.Now + ":" + msg + Environment.NewLine);
        }


        private string GetSchemaFromQuery(string query, OracleConnection conn)
        {
            var match = Regex.Match(query, @"\b(\w+)\.", RegexOptions.IgnoreCase);
            if (match.Success)
                return match.Groups[1].Value.ToUpper();

            return null;
        }

        private string ExtractTableName(string query)
        {
            var match = Regex.Match(query, @"\b(?:update|into|from)\s+(\w+)\.?(\w+)?", RegexOptions.IgnoreCase);

            if (match.Success)
            {
                if (!string.IsNullOrEmpty(match.Groups[2].Value))
                    return match.Groups[2].Value.ToUpper();

                return match.Groups[1].Value.ToUpper();
            }

            return "UNKNOWN";
        }

        public long GetFolderSize(string folderPath)
        {
            return Directory.GetFiles(folderPath, "*.*", SearchOption.AllDirectories)
                            .Sum(file => new FileInfo(file).Length);
        }

        private void LogSpool(int queryId, string spoolFilePath, string spoolFileName)
        {

            using (OracleConnection connection = new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
            {
                connection.Open();

                string checkSpoolRecordQuery = "SELECT COUNT(*) FROM spool_Records WHERE Q_ID = :Q_ID";
                using (OracleCommand checkCmd = new OracleCommand(checkSpoolRecordQuery, connection))
                {
                    checkCmd.Parameters.Add("Q_ID", OracleDbType.Int32).Value = queryId;
                    int recordCount = Convert.ToInt32(checkCmd.ExecuteScalar());

                    if (recordCount == 0)
                    {
                        string insertSpoolRecordQuery = "INSERT INTO spool_Records (Q_ID, SPOOL_FILEPATH) VALUES (:Q_ID, :SPOOL_FILEPATH)";
                        using (OracleCommand insertCmd = new OracleCommand(insertSpoolRecordQuery, connection))
                        {
                            insertCmd.Parameters.Add("Q_ID", OracleDbType.Int32).Value = queryId;
                            insertCmd.Parameters.Add("SPOOL_FILEPATH", OracleDbType.Varchar2).Value = spoolFilePath;
                            //insertCmd.Parameters.Add("SPOOL_FILENAME", OracleDbType.Varchar2).Value = spoolFileName;
                            insertCmd.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        // Optional: update the record if needed, e.g., update timestamp or message (depends on your schema/requirements)
                    }
                }
            }
        }


        public class QueryExecutionLog
        {
            public string Query { get; set; }
            public DataTable OldData { get; set; }
            public DataTable NewData { get; set; }

            public int AffectedRows { get; set; }
            public string Status { get; set; }
            public string AuditTableName { get; set; }
            public DateTime Timestamp { get; set; }
            public List<string> RowIds { get; set; }



        }

        public List<string> CreateExcelMultiFile(string folderPath, List<QueryExecutionLog> logs, int queryId, string ticketid)
        {
            List<string> filePaths = new List<string>();
            int fileIndex = 1;
            const int maxRowsPerFile = 100000;  // 1 lakh rows per file
            const int maxRowsPerQuery = 100000; // 1 lakh rows per query
            int currentRowCount = 0;

            SXSSFWorkbook workbook = CreateWorkbook();
            SXSSFSheet sheet = (SXSSFSheet)workbook.CreateSheet($"OAS{ticketid}_Qid_{queryId}");
            sheet.ProtectSheet("DB#$axis@2026");

            int rowIndex = 0;

            foreach (var log in logs)
            {
                int startColOld = 0;
                int startColNew = (log.OldData?.Columns.Count ?? 0) + 2;

                // flush before header if near limit
                if (currentRowCount + 10 >= maxRowsPerFile)
                {
                    workbook = FlushNPOI(workbook, folderPath, queryId, fileIndex, filePaths, ticketid);
                    sheet = (SXSSFSheet)workbook.CreateSheet($"OAS{ticketid}_Qid_{queryId}");
                    fileIndex++;
                    rowIndex = 0;
                    currentRowCount = 0;
                }

                // HEADER
                var r0 = sheet.CreateRow(rowIndex++); currentRowCount++;
                r0.CreateCell(0).SetCellValue("Query");
                r0.CreateCell(1).SetCellValue(log.Query ?? "");

                var r1 = sheet.CreateRow(rowIndex++); currentRowCount++;
                r1.CreateCell(0).SetCellValue("Status");
                r1.CreateCell(1).SetCellValue(log.Status ?? "");

                var r2 = sheet.CreateRow(rowIndex++); currentRowCount++;
                r2.CreateCell(0).SetCellValue("Affected Rows");
                r2.CreateCell(1).SetCellValue(log.AffectedRows);

                var r3 = sheet.CreateRow(rowIndex++); currentRowCount++;
                r3.CreateCell(0).SetCellValue("Timestamp");
                r3.CreateCell(1).SetCellValue(log.Timestamp.ToString());

                sheet.CreateRow(rowIndex++); currentRowCount++; // blank




                // OLD / NEW label row
                var labelRow = sheet.CreateRow(rowIndex++); currentRowCount++;

                if (log.AffectedRows > 1 && !string.IsNullOrEmpty(log.AuditTableName))
                {
                    labelRow.CreateCell(startColOld).SetCellValue("AUDIT TABLE NAME");

                    var tableRow = sheet.CreateRow(rowIndex++); currentRowCount++;
                    tableRow.CreateCell(startColOld).SetCellValue(log.AuditTableName);
                }
                else
                {
                    labelRow.CreateCell(startColOld).SetCellValue("OLD DATA");
                    labelRow.CreateCell(startColNew).SetCellValue("NEW DATA");
                }




                // COLUMN NAME row


                if (!(log.AffectedRows > 1 && !string.IsNullOrEmpty(log.AuditTableName)))
                {

                    var colNameRow = sheet.CreateRow(rowIndex++);
                    currentRowCount++;


                    if (log.OldData != null)
                        for (int c = 0; c < log.OldData.Columns.Count; c++)
                            colNameRow.CreateCell(startColOld + c)
                                      .SetCellValue(log.OldData.Columns[c].ColumnName);

                    if (log.NewData != null)
                        for (int c = 0; c < log.NewData.Columns.Count; c++)
                            colNameRow.CreateCell(startColNew + c)
                                      .SetCellValue(log.NewData.Columns[c].ColumnName);

                    // DATA ROWS
                    int maxRows = Math.Min(maxRowsPerQuery, Math.Max(
                        log.OldData?.Rows.Count ?? 0,
                        log.NewData?.Rows.Count ?? 0
                    ));

                    for (int r = 0; r < maxRows; r++)
                    {
                        // split mid-data if limit hit
                        if (currentRowCount >= maxRowsPerFile)
                        {
                            workbook = FlushNPOI(workbook, folderPath, queryId, fileIndex, filePaths, ticketid);
                            sheet = (SXSSFSheet)workbook.CreateSheet($"OAS{ticketid}_Qid_{queryId}");
                            sheet.ProtectSheet("DB#$axis@2026");

                            fileIndex++;
                            rowIndex = 0;
                            currentRowCount = 0;
                        }

                        var dataRow = sheet.CreateRow(rowIndex++);

                        if (log.OldData != null && r < log.OldData.Rows.Count)
                            for (int c = 0; c < log.OldData.Columns.Count; c++)
                            {
                                var val = log.OldData.Rows[r][c];
                                dataRow.CreateCell(startColOld + c).SetCellValue(
                                    //val == null || val == DBNull.Value ? "" : val.ToString()
                                    val == null || val == DBNull.Value ? "No Old Value Exists" : val.ToString()
                                );
                            }

                        if (log.NewData != null && r < log.NewData.Rows.Count)
                            for (int c = 0; c < log.NewData.Columns.Count; c++)
                            {
                                var val = log.NewData.Rows[r][c];
                                dataRow.CreateCell(startColNew + c).SetCellValue(
                                    //val == null || val == DBNull.Value ? "" : val.ToString()
                                    val == null || val == DBNull.Value ? "No New Value Exists" : val.ToString()
                                );
                            }

                        currentRowCount++;
                    }
                }



                // 3 blank spacing rows between queries
                sheet.CreateRow(rowIndex++); currentRowCount++;
                sheet.CreateRow(rowIndex++); currentRowCount++;
                sheet.CreateRow(rowIndex++); currentRowCount++;

                // free memory immediately
                if (log.OldData != null) { log.OldData.Dispose(); log.OldData = null; }
                if (log.NewData != null) { log.NewData.Dispose(); log.NewData = null; }
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }

            // FINAL SAVE
            if (currentRowCount > 0)
                FlushNPOI(workbook, folderPath, queryId, fileIndex, filePaths, ticketid);
            else
                workbook.Dispose();

            return filePaths;
        }


        private SXSSFWorkbook CreateWorkbook()
        {
            return new SXSSFWorkbook(null, 100, true, true);
        }

        private SXSSFWorkbook FlushNPOI(SXSSFWorkbook workbook, string folderPath, int queryId, int fileIndex, List<string> filePaths, string ticketid)
        {
            string filePath = Path.Combine(folderPath, $"OAS{ticketid}_Qid_{queryId}_{fileIndex}.xlsx");

            using (var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write))
            {
                workbook.Write(fs);
            }
            // 🔒 Make file read-only
            System.IO.File.SetAttributes(filePath, System.IO.FileAttributes.ReadOnly);

            workbook.Dispose();
            filePaths.Add(filePath);

            return CreateWorkbook(); // fresh workbook, font tracking disabled
        }


        private string Normalize(string value)
        {
            return value?.Trim().ToLower();
        }
        public string GetConnectionStringOracle(string IPAddressId, string DatabaseName, string SID, string Port, string dbLanguage)
        {
            string controllerName = GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            try
            {
                string username;
                string encryptedPassword;

                using (OracleConnection conn = new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
                {
                    conn.Open();

                    string query = @"SELECT DB_USERNAME, DB_PASSWORD FROM MASTERDATABASE WHERE LOWER(TRIM(IP)) = LOWER(TRIM(:IP)) AND LOWER(TRIM(PORT)) = LOWER(TRIM(:PORT)) AND LOWER(TRIM(DATABASENAME)) = LOWER(TRIM(:DATABASENAME)) AND LOWER(TRIM(DBLANGUAGE)) = LOWER(TRIM(:DBLANGUAGE)) AND STATUS = '1'";

                    if (dbLanguage == "1")
                        query += @" AND LOWER(TRIM(SID)) = LOWER(TRIM(:SID))";

                    using (OracleCommand cmd = new OracleCommand(query, conn))
                    {
                        cmd.Parameters.Add("IP", OracleDbType.Varchar2).Value = Normalize(IPAddressId);
                        cmd.Parameters.Add("PORT", OracleDbType.Varchar2).Value = Normalize(Port);
                        cmd.Parameters.Add("DATABASENAME", OracleDbType.Varchar2).Value = Normalize(DatabaseName);
                        cmd.Parameters.Add("DBLANGUAGE", OracleDbType.Varchar2).Value = Normalize(dbLanguage);

                        if (dbLanguage == "1")
                            cmd.Parameters.Add("SID", OracleDbType.Varchar2).Value = Normalize(SID);

                        using (OracleDataReader reader = cmd.ExecuteReader())
                        {
                            if (!reader.Read())
                                throw new ApplicationException("Database configuration not found for the selected configuration.");

                            username = reader["DB_USERNAME"] == DBNull.Value ? string.Empty : reader["DB_USERNAME"].ToString();
                            encryptedPassword = reader["DB_PASSWORD"] == DBNull.Value ? string.Empty : reader["DB_PASSWORD"].ToString();
                        }
                    }
                }

                if (string.IsNullOrWhiteSpace(username))
                    throw new ApplicationException("Database username not configured.");

                if (string.IsNullOrWhiteSpace(encryptedPassword))
                    throw new ApplicationException("Database password not configured.");

                string password = SecurityHelper.SafeDecrypt(encryptedPassword);

                if (string.IsNullOrWhiteSpace(password))
                    throw new ApplicationException("Database password is empty.");

                switch (dbLanguage)
                {
                    case "1":
                        if (string.IsNullOrWhiteSpace(SID))
                            throw new ApplicationException("Database SID/Service Name is missing.");

                        return $"Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST={IPAddressId})(PORT={Port}))(CONNECT_DATA=(SERVICE_NAME={SID})));User Id={username};Password={password};Connection Timeout=0;";

                    case "2":
                        return $"Server={IPAddressId},{Port};Database={DatabaseName};User Id={username};Password={password};TrustServerCertificate=True;Connect Timeout=0;";

                    case "3":
                        return $"Host={IPAddressId};Port={Port};Database={DatabaseName};Username={username};Password={password};Timeout=30;Command Timeout=0;";

                    default:
                        throw new ApplicationException("Unsupported Database Language.");
                }
            }
            catch (Exception ex)
            {
                Logger.LogErrorForModel(controllerName, methodName, ex);

                string message = ex.Message;

                if (ex.InnerException != null)
                    message += " | Inner Exception: " + ex.InnerException.Message;

                throw new ApplicationException(message, ex);
            }
        }


        //public string GetConnectionStringOracle(string IPAddressId, string DatabaseName, string SID, string Port, string dbLanguage)
        //{
        //    string controllerName = GetType().Name;
        //    string methodName = MethodBase.GetCurrentMethod().Name;

        //    try
        //    {
        //        string encryptedPassword;

        //        using (OracleConnection conn = new OracleConnection(
        //            ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
        //        {
        //            conn.Open();

        //            using (OracleCommand cmd = new OracleCommand(@"
        //        SELECT DB_PASSWORD_VALUE
        //        FROM DB_PASSWORD
        //        WHERE DB_LANGUAGE_ID = :DB_LANGUAGE_ID
        //          AND STATUS = '1'", conn))
        //            {
        //                cmd.Parameters.Add("DB_LANGUAGE_ID", OracleDbType.Varchar2).Value = dbLanguage;

        //                object result = cmd.ExecuteScalar();

        //                if (result == null)
        //                    throw new ApplicationException("Database password not found.");

        //                encryptedPassword = result.ToString();
        //            }
        //        }

        //        string password = SecurityHelper.SafeDecrypt(encryptedPassword);

        //        string username = ConfigurationManager.AppSettings["DBUsername"];

        //        if (string.IsNullOrWhiteSpace(username))
        //            throw new ApplicationException("Database username not configured.");

        //        switch (dbLanguage)
        //        {
        //            case "1": // Oracle
        //                return
        //                    $"Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST={IPAddressId})(PORT={Port}))(CONNECT_DATA=(SID={SID})));User Id={username};Password={password};Connection Timeout=0;Pooling=false;";

        //            case "2": // SQL Server
        //                return
        //                    $"Server={IPAddressId},{Port};Database={DatabaseName};User Id={username};Password={password};TrustServerCertificate=True;Connect Timeout=30;";

        //            case "3": // PostgreSQL
        //                return
        //                    $"Host={IPAddressId};Port={Port};Database={DatabaseName};Username={username};Password={password};Timeout=30;Command Timeout=30;";

        //            default:
        //                throw new ApplicationException("Unsupported Database Language.");
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        Logger.LogErrorForModel(controllerName, methodName, ex);
        //        throw;
        //    }
        //}




        //------------------------------------------------------------ End  submit-------------------------------------------------------------------------------------

        //------------------------------------------------------------ data Fetch  submit-------------------------------------------------------------------------------------


        //[HttpPost]
        //[RoleAuthorize("User")]
        //public ActionResult IndexOracle(string query2, string queryId, string FILEID)
        //{
        //    string controllerName = this.GetType().Name;
        //    string methodName = MethodBase.GetCurrentMethod().Name;

        //    try
        //    {
        //        // Store FILEID
        //        ViewBag.Query2 = null;

        //        // ✅ Validate query2
        //        if (!string.IsNullOrWhiteSpace(query2))
        //        {
        //            ViewBag.Status = HttpUtility.UrlDecode(query2).Trim();
        //        }
        //        else
        //        {
        //            ViewBag.Status = "No status provided";
        //            TempData["Error"] = "status is missing";
        //            return View();
        //        }

        //        // ✅ Validate queryId
        //        if (string.IsNullOrWhiteSpace(queryId))
        //        {
        //            TempData["Error"] = "Query ID is missing";
        //            return View();
        //        }

        //        string decodedQueryId = HttpUtility.UrlDecode(queryId).Trim();

        //        // ✅ Parse queryId safely
        //        int queryIdInt;

        //        if (!int.TryParse(decodedQueryId, out queryIdInt) || queryIdInt <= 0)
        //        {
        //            TempData["Error"] = "Invalid Query ID";
        //            return View();
        //        }

        //        // ✅ Fetch data
        //        var data = FetchDataFromDatabaseOracle(queryIdInt);

        //        if (data == null)
        //        {
        //            TempData["Error"] = "No data found for given Query ID";
        //            return View();
        //        }

        //        // ✅ Assign ViewBag safely
        //        ViewBag.Query1 = data.Query;
        //        ViewBag.Command_type = data.Command_Type;
        //        ViewBag.queryId = data.Q_ID;
        //        ViewBag.TICKETID = data.TICKETID;

        //        TempData["QueryId"] = decodedQueryId;

        //        return View();
        //    }
        //    catch (Exception ex)
        //    {
        //        // Log error
        //        Logger.LogErrorForModel(controllerName, methodName, ex);

        //        ViewBag.Error = "An error occurred while processing your request.";
        //        return View("Error"); // ✅ Proper error view
        //    }
        //}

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

                    using (var cmd = new OracleCommand("SELECT * FROM QueryAllocation WHERE Q_ID = :queryId", conn))
                    {
                        cmd.CommandType = CommandType.Text;
                        cmd.Parameters.Add(new OracleParameter("queryId", OracleDbType.Int32)).Value = queryId;

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                data = new Oracle_QueryAllocation
                                {
                                    Q_ID = reader.GetInt32(reader.GetOrdinal("Q_ID")),

                                    Query = reader.IsDBNull(reader.GetOrdinal("Query"))
                                        ? null
                                        : reader.GetString(reader.GetOrdinal("Query")),

                                    Status = reader.IsDBNull(reader.GetOrdinal("Status"))
                                        ? null
                                        : reader.GetString(reader.GetOrdinal("Status")),

                                    Command_Type = reader.IsDBNull(reader.GetOrdinal("Command_Type"))
                                        ? null
                                        : reader.GetString(reader.GetOrdinal("Command_Type")),

                                    // ✅ ADD THIS (Ticket)
                                    TICKETID = reader.IsDBNull(reader.GetOrdinal("TICKETID"))
                                        ? null
                                        : reader.GetString(reader.GetOrdinal("TICKETID"))
                                };
                            }
                        }
                    }
                }
                catch (OracleException ex)
                {
                    Logger.LogErrorForModel(controllerName, methodName, ex);
                }
                finally
                {
                    conn.Close();
                }
            }

            return data;
        }


        private Oracle_QueryAllocation Fetch_Data_Database(int queryId)
        {
            string controllerName = GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            if (queryId <= 0)
                return null;

            string connectionString = ConfigurationManager
                .ConnectionStrings["OracleCnnString"]
                .ConnectionString;

            using (var conn = new OracleConnection(connectionString))
            {
                try
                {
                    conn.Open();

                    const string sql = @"SELECT *
                                 FROM QUERYALLOCATION
                                 WHERE Q_ID = :Q_ID";

                    using (var cmd = new OracleCommand(sql, conn))
                    {
                        cmd.Parameters.Add("Q_ID", OracleDbType.Int32).Value = queryId;

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (!reader.Read())
                            {
                                // No record found
                                return null;
                            }

                            return new Oracle_QueryAllocation
                            {
                                Q_ID = reader["Q_ID"] == DBNull.Value ? 0 : Convert.ToInt32(reader["Q_ID"]),
                                TICKETID = reader["TICKETID"]?.ToString(),
                                Query = reader["QUERY"]?.ToString(),
                                Status = reader["STATUS"]?.ToString(),
                                Command_Type = reader["COMMAND_TYPE"]?.ToString(),
                                EmployeeCode = reader["EMPLOYEECODE"]?.ToString(),
                                IpAddress = reader["IPADDRESS"]?.ToString(),
                                DatabaseName = reader["DATABASENAME"]?.ToString(),
                                SID = reader["SID"]?.ToString(),
                                PORT = reader["PORT"]?.ToString(),
                                QUERY_REASON = reader["QUERY_REASON"]?.ToString(),
                                ROLE = reader["ROLE"]?.ToString(),
                                DB_LANGUAGE_ID = reader["DB_LANGUAGE_ID"] == DBNull.Value
                                    ? null
                                    : reader["DB_LANGUAGE_ID"].ToString()
                            };
                        }
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogErrorForModel(controllerName, methodName, ex);
                    return null;
                }
            }
        }


        //------------------------------------------------------------ model Pop  -------------------------------------------------------------------------------------

        [HttpPost]
        [RoleAuthorize("User", "Manager", "Admin")]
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



        //[HttpPost]
        //[RoleAuthorize("User")]
        //[ValidateAntiForgeryToken]
        //public JsonResult GetQueryDetailsOracle(long queryId)
        //{
        //    try
        //    {
        //        // ==========================================
        //        // 1. SESSION VALIDATION
        //        // ==========================================

        //        string employeeCode =
        //            Convert.ToString(Session["EmployeeCode"]);

        //        if (string.IsNullOrWhiteSpace(employeeCode))
        //        {
        //            return Json(new
        //            {
        //                success = false,
        //                sessionExpired = true,
        //                message = "Session expired."
        //            });
        //        }


        //        // ==========================================
        //        // 2. VALIDATE QUERY ID
        //        // ==========================================

        //        if (queryId <= 0)
        //        {
        //            return Json(new
        //            {
        //                success = false,
        //                message = "Invalid Query ID."
        //            });
        //        }


        //        // ==========================================
        //        // 3. FETCH QUERY DETAILS FROM DAL
        //        // ==========================================

        //        DataTable dt = _IDBConfig.GetQueryDetailsOracle(
        //            queryId,
        //            employeeCode
        //        );


        //        // ==========================================
        //        // 4. VALIDATE DATABASE RESPONSE
        //        // ==========================================

        //        if (dt == null || dt.Rows.Count == 0)
        //        {
        //            return Json(new
        //            {
        //                success = false,
        //                message = "Query details not found."
        //            });
        //        }

        //        DataRow row = dt.Rows[0];


        //        // ==========================================
        //        // 5. GET COMPLETE QUERY
        //        // ==========================================

        //        string fullQuery = string.Empty;

        //        if (dt.Columns.Contains("FULL_QUERY"))
        //        {
        //            fullQuery = ReadHistoryText(
        //                row["FULL_QUERY"]
        //            );
        //        }
        //        else if (dt.Columns.Contains("QUERY"))
        //        {
        //            fullQuery = ReadHistoryText(
        //                row["QUERY"]
        //            );
        //        }


        //        // ==========================================
        //        // 6. GET QUERY REASON
        //        // ==========================================

        //        string queryReason = string.Empty;

        //        if (dt.Columns.Contains("QUERY_REASON"))
        //        {
        //            queryReason = ReadHistoryText(
        //                row["QUERY_REASON"]
        //            );
        //        }


        //        // ==========================================
        //        // 7. GET ERROR MESSAGE
        //        // ==========================================

        //        string errorMessage = string.Empty;

        //        if (dt.Columns.Contains("ERRORMESSAGE"))
        //        {
        //            errorMessage = ReadHistoryText(
        //                row["ERRORMESSAGE"]
        //            );
        //        }
        //        else if (dt.Columns.Contains("ERROR"))
        //        {
        //            errorMessage = ReadHistoryText(
        //                row["ERROR"]
        //            );
        //        }


        //        // ==========================================
        //        // 8. GET REMARK
        //        // ==========================================

        //        string remark = string.Empty;

        //        if (dt.Columns.Contains("REMARK"))
        //        {
        //            remark = ReadHistoryText(
        //                row["REMARK"]
        //            );
        //        }


        //        // ==========================================
        //        // 9. GET TRANSACTION STATUS
        //        // ==========================================

        //        string transactionStatus = string.Empty;

        //        if (dt.Columns.Contains("STATUS"))
        //        {
        //            transactionStatus = Convert.ToString(
        //                row["STATUS"]
        //            );
        //        }


        //        // ==========================================
        //        // 10. VALIDATE COMPLETE QUERY
        //        // ==========================================

        //        if (string.IsNullOrWhiteSpace(fullQuery))
        //        {
        //            return Json(new
        //            {
        //                success = false,
        //                message = "Query text is not available."
        //            });
        //        }


        //        // ==========================================
        //        // 11. SPLIT MULTIPLE QUERIES
        //        // ==========================================

        //        var splitResult = SplitQueries(fullQuery);

        //        if (splitResult == null)
        //        {
        //            throw new InvalidOperationException(
        //                "Unable to split query details."
        //            );
        //        }

        //        var queryList = splitResult
        //            .Where(q => !string.IsNullOrWhiteSpace(q))
        //            .Select(q => q.Trim())
        //            .ToList();


        //        // ==========================================
        //        // 12. PREPARE CHILD TABLE RECORDS
        //        // ==========================================

        //        var queries = queryList
        //            .Select((query, index) => new
        //            {
        //                Q_ID = queryId,

        //                QUERY_ID = queryId + "-" + (index + 1),

        //                QUERY_NO = index + 1,

        //                QUERY = query,

        //                QUERY_REASON = queryReason,

        //                STATUS = "Not tracked",

        //                FILEID = ""
        //            })
        //            .ToList();


        //        // ==========================================
        //        // 13. RETURN JSON RESPONSE
        //        // ==========================================

        //        return new JsonResult
        //        {
        //            Data = new
        //            {
        //                success = true,

        //                sessionExpired = false,

        //                Q_ID = queryId,

        //                query = fullQuery,

        //                query_reason = queryReason,

        //                remark = remark,

        //                errormessage = errorMessage,

        //                STATUS = transactionStatus,

        //                QUERY_COUNT = queries.Count,

        //                queries = queries
        //            },

        //            JsonRequestBehavior =
        //                JsonRequestBehavior.DenyGet,

        //            MaxJsonLength = int.MaxValue
        //        };
        //    }
        //    catch (Exception ex)
        //    {
        //        System.Diagnostics.Debug.WriteLine(
        //            "GetQueryDetailsOracle ERROR"
        //        );

        //        System.Diagnostics.Debug.WriteLine(
        //            ex.ToString()
        //        );

        //        return Json(new
        //        {
        //            success = false,

        //            message = "Unable to retrieve query details."
        //        });
        //    }
        //}

        //------------------------------------------------------------CheckAccessAndStatus -------------------------------------------------------------------------------------

        public JsonResult CheckAccessAndStatus(int queryId, string employeeCode)
        {



            try
            {

                // ✅ Validate input
                if (queryId <= 0)
                {
                    return null;
                }
                string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;
                using (var connection = new OracleConnection(connectionString))
                {
                    connection.Open();

                    // 1. Check access permission
                    string permissionQuery = @"
                        SELECT COUNT(*)
                        FROM QUERYALLOCATION
                        WHERE Q_ID = :QueryId
                        AND UPPER(TRIM(EMPLOYEECODE)) = UPPER(TRIM(:employeeCode))";


                    using (var permissionCmd = new OracleCommand(permissionQuery, connection))
                    {
                        permissionCmd.Parameters.Add(new OracleParameter("QueryId", queryId));
                        permissionCmd.Parameters.Add(new OracleParameter("employeeCode", employeeCode));

                        int count = Convert.ToInt32(permissionCmd.ExecuteScalar());

                        if (count == 0) // No access
                        {
                            return Json(new { statuss = "Error", message = "You do not have permission to access this query." }, JsonRequestBehavior.AllowGet);
                        }
                    }

                    // 2. Check query status
                    string statusQuery = @"SELECT STATUS FROM QUERYALLOCATION WHERE Q_ID = :QueryId";

                    using (var statusCmd = new OracleCommand(statusQuery, connection))
                    {
                        statusCmd.Parameters.Add(new OracleParameter("QueryId", queryId));

                        object result = statusCmd.ExecuteScalar();

                        if (result == null || !string.Equals(result.ToString().Trim(), "P", StringComparison.OrdinalIgnoreCase))
                        {
                            return Json(new { statuss = "Error", message = "Query is already executed or not in an approvable state." }, JsonRequestBehavior.AllowGet);
                        }
                    }
                }

                return Json(new { statuss = "Success", message = "You can proceed." }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { statuss = "Error", message = "An unexpected error occurred." }, JsonRequestBehavior.AllowGet);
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

                    // Use parameterized query with dynamic column name
                    string query = $"SELECT COUNT(*) FROM QUERYALLOCATION WHERE {idColumnName} = :idValue AND UPPER(EMPLOYEECODE) = UPPER(:employeeCode)";

                    using (var command = new OracleCommand(query, connection))
                    {
                        command.Parameters.Add(new OracleParameter("idValue", idValue));
                        command.Parameters.Add(new OracleParameter("employeeCode", employeeCode));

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


        public class SessionInfo
        {
            public string SessionId { get; set; }
            public string Username { get; set; }
            public string DatabaseType { get; set; }
        }

        private SessionInfo GetSessionInfo(OracleConnection connection)
        {
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = @"
            SELECT s.serial#, s.username
            FROM v$session s
            WHERE s.audsid = USERENV('SESSIONID')";

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return new SessionInfo
                        {
                            SessionId = reader["serial#"].ToString(),
                            Username = reader["username"].ToString(),
                            DatabaseType = "Oracle"
                        };
                    }
                }
            }

            return null;
        }

        private void SetQid(OracleConnection connection, long qId)
        {
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = "BEGIN DBMS_APPLICATION_INFO.SET_CLIENT_INFO(:qid); END;";
                var p = cmd.CreateParameter();
                p.ParameterName = "qid";
                p.Value = $"QID_{qId}";
                cmd.Parameters.Add(p);



                cmd.ExecuteNonQuery();
            }
        }

        public void SaveSessionId(long qid, string sessionId)
        {
            using (var con = new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
            {
                con.Open();

                string sql = @"UPDATE QueryAllocation 
                       SET SESSION_ID = :sid
                       WHERE Q_ID = :qid";

                using (var cmd = new OracleCommand(sql, con))
                {
                    cmd.Parameters.Add("sid", OracleDbType.Varchar2).Value = sessionId;
                    cmd.Parameters.Add("qid", OracleDbType.Int64).Value = qid;
                    cmd.ExecuteNonQuery();
                }
            }
        }


        [HttpPost]
        public JsonResult GetEncryptedParam(int qid)
        {
            try
            {
                var model = FetchDataFromDatabaseOracle(qid);

                if (model == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Record not found."
                    });
                }

                string ticketId = model.TICKETID;

                string employeeCode = "CI13433";
                string executedBy = "CI13433";
                string executedRole = "52";
                string executedSessionId = "CI13433";

                string plainText = $"{ticketId}@{employeeCode}@{executedBy}@{executedRole}@{executedSessionId}";

                string param = AESHelper.Encrypt(plainText, "DB_UPDATE");

                return Json(new
                {
                    success = true,
                    param = param
                });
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

        //---------------------------------------THis API link Display --------------------------------
 


        //---------------------------------------THis EncryptTicketId --------------------------------


        [HttpPost]
        public JsonResult EncryptTicketId(string ticketId)
        {
           

            //// Check Required Session Values
            //if (Session["TicketRaisedBy"] == null ||
            //    Session["ExecutedBy"] == null ||
            //    Session["ExecutedRole"] == null ||
            //    Session["ExecutedSessionId"] == null ||
            //    Session["Name"] == null)
            //{
            //    return Json(new
            //    {
            //        SessionExpired = true,
            //        message = "Session not found. Kindly retry."
            //    });
            //}

            string encrypted = AESHelper.Encrypt(ticketId, "DB_UPDATE");

            return Json(new
            {
                SessionExpired = false,
                encryptedTicket = encrypted
            });
        }


        //---------------------------------------THis CloseUniDeskTicket --------------------------------

        private bool CloseUniDeskTicket(string ticketId, out string responseMessage, string solution, string Closestatus)
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            responseMessage = string.Empty;

            try
            {
                using (HttpClient client = new HttpClient())
                {
                    client.DefaultRequestHeaders.Add("client-channel-name", "db-update-client");
                    client.DefaultRequestHeaders.Add("secret-PSK-key", "secret-key");
                    client.DefaultRequestHeaders.Add("user-channel", "UNIDESK.UNIDESK");
                    client.DefaultRequestHeaders.Add("requestID", "101");
                    client.DefaultRequestHeaders.Add("module-name", "Flow");

                    var request = new UniDeskUpdateRequest
                    {
                        id = ticketId,
                        updated_by = Session["ExecutedBy"].ToString(),
                        // status = "Resolved",
                        status = Closestatus,
                        assignee = Session["ExecutedBy"].ToString(),
                        //solution = solution,
                        solution = (solution ?? "").Replace("'", ""),
                        consumer_name = "UNIDESK_API_TEST"
                    };

                    string json = JsonConvert.SerializeObject(request);

                    var content = new StringContent(
                        json,
                        Encoding.UTF8,
                        "application/json");




                    HttpResponseMessage response = client.PostAsync(
                        "https://unideskuat8.axisb.com/UnideskAPI/unidesk-flow/wenc/engineer/engineer-update",
                        content).Result;





                    string responseJson = response.Content.ReadAsStringAsync().Result;

                    if (!response.IsSuccessStatusCode)
                    {
                        responseMessage = responseJson;
                       
                        Logger.LogErrorForModel(
                            controllerName,
                            methodName,
                            new Exception(
                                $"UniDesk API Error | TicketId: {ticketId} | " +
                                $"HTTP Status: {response.StatusCode} | " +
                                $"Response: {responseJson} | " +
                                $"Request: {json}"
                            )
                        );
                        return false;
                    }

                    var result = JsonConvert.DeserializeObject<TicketDetailsModel>(responseJson);

                    if (result != null && result.Status == "200")
                    {
                        return true;
                    }

                    responseMessage = responseJson;
                    // API response received but ticket not closed
                   // responseMessage = responseJson;

                    Logger.LogErrorForModel(
                        controllerName,
                        methodName,
                        new Exception(
                            $"UniDesk Ticket Close Failed | TicketId: {ticketId} | " +
                            $"Response: {responseJson} | " +
                            $"Request: {json}"
                        )
                    );
                    return false;
                }
            }
            catch (Exception ex)
            {
                responseMessage = ex.Message;
                Logger.LogErrorForModel(controllerName, methodName, ex);
                return false;
            }
        }


        //------------------------------------------------------------Admin -------------------------------------------------------------------------------------


        public ActionResult Admin(string param)
        {
            try
            {

                if (Session["ExecutedBy"] != null || Session["ExecutedRole"] != null || Session["ExecutedSessionId"] != null || Session["Name"] != null)
                {
                    TempData["ErrorMessage"] = " User is already Login.";
                    return RedirectToAction("ExistingTicket", "login");
                }
                if (string.IsNullOrWhiteSpace(param))
                {
                    TempData["ErrorMessage"] = "Invalid Request.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                param = param.Replace(" ", "+");

                string decryptedText = AESHelper.Decrypt(param, "DB_UPDATE");

                if (string.IsNullOrWhiteSpace(decryptedText))
                {
                    TempData["ErrorMessage"] = "Invalid Token.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                string[] data = decryptedText.Split('@');

                if (data == null || data.Length < 3)
                {
                    TempData["ErrorMessage"] = "Invalid Token Format.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }


                string employeeCode = data[0]?.Trim();
                string role = data[1]?.Trim();
                string sessionId = data[2]?.Trim();



                if (!role.Split(',').Contains("52"))
                {

                    TempData["ErrorMessage"] = "Unauthorizet Access.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                if (string.IsNullOrWhiteSpace(employeeCode) &&
                 string.IsNullOrWhiteSpace(role) &&
                 string.IsNullOrWhiteSpace(sessionId))
                {
                    TempData["ErrorMessage"] = "Required values are missing.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                if (string.IsNullOrWhiteSpace(employeeCode))
                {
                    TempData["ErrorMessage"] = "Employee Code is missing.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                if (string.IsNullOrWhiteSpace(role))
                {
                    TempData["ErrorMessage"] = "Role is missing.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                if (string.IsNullOrWhiteSpace(sessionId))
                {
                    TempData["ErrorMessage"] = "Session Id is missing.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                var roles = role.Split(',').Select(x => x.Trim()).ToList();

                string selectedRole = roles.FirstOrDefault(x => x == "52");

                if (string.IsNullOrWhiteSpace(selectedRole))
                {
                    TempData["ErrorMessage"] = "selectedRole is missing.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }


                // Token Role Validation
                if (!string.Equals(selectedRole, "52", StringComparison.OrdinalIgnoreCase))
                {
                    TempData["ErrorMessage"] = "Unauthorized role.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }


                var employee = _IDBConfig.GetEmployee(employeeCode);

                if (employee == null)
                {
                    TempData["ErrorMessage"] = "Employee user does not exist.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

                if (employee.Status != "1")
                {
                    TempData["ErrorMessage"] = "Employee user is inactive.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }


                
                // user Role  RedirectToAction
                if (string.Equals(employee.Role, "User", StringComparison.OrdinalIgnoreCase))
                {
                    Session["EmployeeCode"] = employeeCode;
                    Session["ExecutedBy"] = employeeCode;
                    Session["ExecutedRole"] = selectedRole;
                    Session["ExecutedSessionId"] = sessionId;
                    Session["Name"] = employeeCode;
                    Session["Role"] = employee.Role;
                    Session["DatabaseLanguage"] = employee.DB_LANGUAGE_ID;


                    return RedirectToAction("Query_History", "DBConfiguration");
                }  
                
                // Database Role Validation
                if (!string.Equals(employee.Role, "Admin", StringComparison.OrdinalIgnoreCase))
                {
                    TempData["ErrorMessage"] = "Employee is not an Admin.";
                    return RedirectToAction("ErrorMissingClaims", "Login");
                }

          
                Session["EmployeeCode"] = employeeCode;
                Session["ExecutedBy"] = employeeCode;
                Session["ExecutedRole"] = selectedRole;
                Session["ExecutedSessionId"] = sessionId;
                Session["Name"] = employeeCode;
                Session["Role"] = employee.Role; 
              
                
                // All validations passed
                return RedirectToAction("Administration", "DBConfiguration");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction("ErrorMissingClaims", "Login");
            }
        }


        [RoleAuthorize("Admin")]
        [HttpGet]
        public ActionResult Administration()
        {
            if (Session["EmployeeCode"] == null)
            {
                return RedirectToAction("LoggedOut", new { status = "SESSION_EXPIRED" });
            }
            return View();
        }


        [HttpPost]
        public ActionResult KeepSessionAlive()
        {
            var transactionManager = Session["TransactionManager"] as OracleTransactionManager;


            //if (transactionManager == null || transactionManager.Transaction == null)
            //{
            //    Session["KeepAlive"] = null;
            //    return Json(new { status = "dead" });
            //}


            Session["KeepAlive"] = DateTime.Now;
            return Json(new { status = "alive" });
        }


        [RoleAuthorize("Admin")]
        [HttpGet]
        public ActionResult BindQuery_History_Admin()
        {
            ViewBag.IsDownTime = DownTimeHelper.IsDownTime();
           // Bind_Query_History_Admin();
            return View();
        }


        [HttpGet]
        [RoleAuthorize("Admin")]
        public JsonResult Bind_Query_History_Admin()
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

                    string searchType = Request.Form["searchType"] ?? "";
                    string searchValue = Request.Form["searchValue"] ?? "";
                    int draw = Convert.ToInt32(Request.Form["draw"]);
                    int startRec = Convert.ToInt32(Request.Form["start"]);
                    int pageSize = Convert.ToInt32(Request.Form["length"]);
                    string orderColumn = Request.Form["order[0][column]"];
                    string orderDir = Request.Form["order[0][dir]"];


                    string sortColumn = Request.Form[$"columns[{orderColumn}][data]"];
                    int totalRecords;
                    int filteredRecords;

                    /* Date Filters */
                    DateTime? fromDate = null;
                    DateTime? toDate = null;

                    if (!string.IsNullOrWhiteSpace(Request.Form["fromDate"]))
                    {
                        fromDate = Convert.ToDateTime(Request.Form["fromDate"]);
                    }

                    if (!string.IsNullOrWhiteSpace(Request.Form["toDate"]))
                    {
                        toDate = Convert.ToDateTime(Request.Form["toDate"]);
                    }

                    /* Validation 1 : Both Dates Required */
                    if ((fromDate.HasValue && !toDate.HasValue) ||
                        (!fromDate.HasValue && toDate.HasValue))
                    {
                        return Json(new
                        {
                            draw,
                            recordsTotal = 0,
                            recordsFiltered = 0,
                            data = new List<object>(),
                            message = "Please select both From Date and To Date."
                        });
                    }


                    DataTable res = _IDBConfig.BindQuery_History_admin(
                       search,
                         searchType,
                       searchValue,
                       sortColumn,
                       orderDir,
                       startRec,
                       pageSize,
                       fromDate,
                       toDate,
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

        [HttpPost]
        [RoleAuthorize("Admin")]
        public JsonResult BindGridviewQuery_History_Admin()
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            if (Session["Employeecode"] == null)
            {
                // Return a JSON response indicating session has expired
                return Json(new { statuss = "SessionExpired" }, JsonRequestBehavior.AllowGet);
            }
            try
            {
                // Retrieve parameters from the request
                string search = Request.Form["search[value]"];

                string searchType = Request.Form["searchType"] ?? "";
                string searchValue = Request.Form["searchValue"] ?? "";
                int draw = Convert.ToInt32(Request.Form["draw"]);
                int startRec = Convert.ToInt32(Request.Form["start"]);
                int pageSize = Convert.ToInt32(Request.Form["length"]);
                string orderColumn = Request.Form["order[0][column]"];
                string orderDir = Request.Form["order[0][dir]"];



                string sortColumn = Request.Form[$"columns[{orderColumn}][data]"];
                int totalRecords;
                int filteredRecords;

                /* Date Filters */
                DateTime? fromDate = null;
                DateTime? toDate = null;

                if (!string.IsNullOrWhiteSpace(Request.Form["fromDate"]))
                {
                    fromDate = Convert.ToDateTime(Request.Form["fromDate"]);
                }

                if (!string.IsNullOrWhiteSpace(Request.Form["toDate"]))
                {
                    toDate = Convert.ToDateTime(Request.Form["toDate"]);
                }

                /* Validation 1 : Both Dates Required */
                if ((fromDate.HasValue && !toDate.HasValue) ||
                    (!fromDate.HasValue && toDate.HasValue))
                {
                    return Json(new
                    {
                        draw,
                        recordsTotal = 0,
                        recordsFiltered = 0,
                        data = new List<object>(),
                        message = "Please select both From Date and To Date."
                    });
                }

                /* Validation 2 : From Date > To Date */
                if (fromDate.HasValue &&
                    toDate.HasValue &&
                    fromDate.Value.Date > toDate.Value.Date)
                {
                    return Json(new
                    {
                        draw,
                        recordsTotal = 0,
                        recordsFiltered = 0,
                        data = new List<object>(),
                        message = "From Date cannot be greater than To Date."
                    });
                }

                /* Fetch Data */
                DataTable dt = _IDBConfig.BindQuery_History_admin(
                    search,
                     searchType,
                       searchValue,
                    sortColumn,
                    orderDir,
                    startRec,
                    pageSize,
                    fromDate,
                    toDate,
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

        [HttpGet]
        [RoleAuthorize("Admin")]
        public ActionResult ExportHistory(DateTime? fromDate, DateTime? toDate)
        {
            try
            {
                if (Session["Employeecode"] == null)
                {
                    return new HttpStatusCodeResult(401, "Session Expired");
                }
                if ((fromDate.HasValue && !toDate.HasValue) ||
                (!fromDate.HasValue && toDate.HasValue))
                {
                    return Content("Please select both From Date and To Date.");
                }

                if (fromDate.HasValue &&
                    toDate.HasValue &&
                    fromDate > toDate)
                {
                    return Content("From Date cannot be greater than To Date.");
                }
                DataTable dt = _IDBConfig.Bindexpoert(fromDate, toDate);

                if (dt == null || dt.Rows.Count == 0)
                {
                    return Content("No log records found.");
                }
                IWorkbook workbook = new XSSFWorkbook();

                ISheet sheet = workbook.CreateSheet("Query History");

                /* Header Row */
                IRow headerRow = sheet.CreateRow(0);

                for (int i = 0; i < dt.Columns.Count; i++)
                {
                    headerRow.CreateCell(i)
                             .SetCellValue(dt.Columns[i].ColumnName);
                }

                /* Data Rows */
                for (int i = 0; i < dt.Rows.Count; i++)
                {
                    IRow row = sheet.CreateRow(i + 1);

                    for (int j = 0; j < dt.Columns.Count; j++)
                    {
                        row.CreateCell(j)
                           .SetCellValue(Convert.ToString(dt.Rows[i][j]));
                    }
                }

                /* Auto Size Columns */
                for (int i = 0; i < dt.Columns.Count; i++)
                {
                    sheet.AutoSizeColumn(i);
                }

                using (MemoryStream stream = new MemoryStream())
                {
                    workbook.Write(stream);

                    string fileName;

                    if (fromDate.HasValue && toDate.HasValue)
                    {
                        fileName = string.Format(
                            "QueryHistory_{0}_To_{1}.xlsx",
                            fromDate.Value.ToString("ddMMyyyy"),
                            toDate.Value.ToString("ddMMyyyy"));
                    }
                    else
                    {
                        fileName = string.Format(
                            "QueryHistory_All_{0}.xlsx",
                            DateTime.Now.ToString("ddMMyyyyHHmmss"));
                    }

                    // ===========================
                    // Save Audit
                    // ===========================
                    try
                    {
                        string employeeCode = Convert.ToString(Session["Employeecode"]);
                        string role = Convert.ToString(Session["Role"]);

                        string description = fromDate.HasValue && toDate.HasValue
                            ? $"Exported Query History From {fromDate.Value:dd-MM-yyyy} To {toDate.Value:dd-MM-yyyy}. File Name: {fileName}"
                            : $"Exported All Query History. File Name: {fileName}";

                        SaveUserAudit(
                            employeeCode,
                            role,
                            "NA",
                            "Query Export History",
                            "EXPORT",
                            description,
                            "SUCCESS"
                        );
                    }
                    catch (Exception ex)
                    {
                       
                         Logger.LogErrorForModel(
                        nameof(DBConfigurationController),
                        "ExportHistory_SaveUserAudit",
                        ex);

                    }
                    return File(
                        stream.ToArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        fileName);
                }
            }
            catch (Exception ex)
            {
                Logger.LogErrorForModel(
                    this.GetType().Name,
                    MethodBase.GetCurrentMethod().Name,
                    ex);

                throw;
            }
        }


        [HttpGet]
        [RoleAuthorize("Admin")]
        public ActionResult DownloadLogs(DateTime? fromDate, DateTime? toDate)
        {
            try
            {
                // ================= SESSION VALIDATION =================
                if (Session["Employeecode"] == null)
                {
                    return new HttpStatusCodeResult(401, "Session Expired");
                }

                // ================= DATE VALIDATION =================
                if (fromDate.HasValue && toDate.HasValue && fromDate > toDate)
                {
                    return new HttpStatusCodeResult(400, "From Date cannot be greater than To Date.");
                }

                // ================= GET LOG FILES =================
                DataTable dt = _IDBConfig.GetLogFiles(fromDate, toDate);

                if (dt == null || dt.Rows.Count == 0)
                {
                    return HttpNotFound("No log records found.");
                }

                using (MemoryStream zipStream = new MemoryStream())
                {
                    using (ZipArchive archive = new ZipArchive(zipStream, ZipArchiveMode.Create, true))
                    {
                        foreach (DataRow dr in dt.Rows)
                        {
                            string spoolPath = Convert.ToString(dr["SPOOL_FILEPATH"]);

                            if (string.IsNullOrWhiteSpace(spoolPath))
                                continue;
                            DateTime createdDate;

                            if (!DateTime.TryParse(Convert.ToString(dr["CREATEDDATE"]), out createdDate))
                            {
                                createdDate = DateTime.Now;
                            }

                            string dateFolder = createdDate.ToString("yyyy-MM-dd");
                            // ================= FILE =================
                            if (System.IO.File.Exists(spoolPath))
                            {
                                archive.CreateEntryFromFile(
                                    spoolPath,
                                    Path.Combine(dateFolder, Path.GetFileName(spoolPath)).Replace("\\", "/"));
                            }
                            // ================= DIRECTORY =================
                            else if (Directory.Exists(spoolPath))
                            {
                                string folderName = Path.GetFileName(spoolPath);

                                foreach (string file in Directory.GetFiles(spoolPath, "*.*", SearchOption.AllDirectories))
                                {
                                    string relativePath = file.Substring(spoolPath.Length).TrimStart('\\');

                                    archive.CreateEntryFromFile(
                                        file,
                                        Path.Combine(dateFolder, folderName, relativePath).Replace("\\", "/"));
                                }
                            }
                        }
                    }

                    if (zipStream.Length == 0)
                    {
                        return HttpNotFound("No log files found.");
                    }

                    zipStream.Position = 0;

                    string zipFileName;

                    if (fromDate.HasValue && toDate.HasValue)
                    {
                        zipFileName = $"QueryLogs_{fromDate:ddMMyyyy}_To_{toDate:ddMMyyyy}.zip";
                    }
                    else
                    {
                        zipFileName = $"QueryLogs_All_{DateTime.Now:ddMMyyyyHHmmss}.zip";
                    }


                    // ================= SAVE AUDIT =================
                    try
                    {
                        string employeeCode = Convert.ToString(Session["Employeecode"]);
                        string role = Convert.ToString(Session["Role"]);

                        string description = fromDate.HasValue && toDate.HasValue
                            ? $"Downloaded Query Logs From {fromDate.Value:dd-MM-yyyy} To {toDate.Value:dd-MM-yyyy}. File Name: {zipFileName}"
                            : $"Downloaded All Query Logs. File Name: {zipFileName}";

                        SaveUserAudit(
                            employeeCode,
                            role,
                            "NA",
                            "Query Export Logs",
                            "DOWNLOAD",
                            description,
                            "SUCCESS"
                        );
                    }
                    catch (Exception ex)
                    {
                        // Audit failure should not stop download
                      
                        Logger.LogErrorForModel(
                       nameof(DBConfigurationController),
                       "DOWNLOAD_SaveUserAudit",
                       ex);

                    }
                    return File(
                        zipStream.ToArray(),
                        "application/zip",
                        zipFileName);
                }
            }
            catch (Exception ex)
            {
                Logger.LogErrorForModel(
                    GetType().Name,
                    nameof(DownloadLogs),
                    ex);

                return new HttpStatusCodeResult(
                    500,
                    "An unexpected error occurred while downloading log files.");
            }
        }


        [HttpGet]
        [RoleAuthorize("Admin")]
        public ActionResult DownloadFileOracle_ForSpool_Admin(int fileId)
        {
            string filePath = _IDBConfig.DownloadFileOracle_ForSpool(fileId);

            if (string.IsNullOrEmpty(filePath))
                return HttpNotFound("File path not found.");


            // ✅ CASE 1: FILE (.zip / .txt / .xlsx etc.)
            if (System.IO.File.Exists(filePath))
            {
                string fileName = Path.GetFileName(filePath);
                byte[] fileBytes = System.IO.File.ReadAllBytes(filePath);

                // ================= SAVE AUDIT =================
                try
                {
                    string employeeCode = Convert.ToString(Session["Employeecode"]);
                    string role = Convert.ToString(Session["Role"]);

                    SaveUserAudit(
                        employeeCode,
                        role,
                        "NA",
                        "Query Spool Download",
                        "DOWNLOAD",
                        $"Downloaded Spool File : {fileName}",
                        "SUCCESS"
                    );
                }
                catch (Exception ex)
                {
                    Logger.LogErrorForModel(
                     nameof(DBConfigurationController),
                     "DownloadFileOracle_ForSpool_Admin_SaveUserAudit",
                     ex);
                }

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


                // ================= SAVE AUDIT =================
                try
                {
                    string employeeCode = Convert.ToString(Session["Employeecode"]);
                    string role = Convert.ToString(Session["Role"]);

                    SaveUserAudit(
                        employeeCode,
                        role,
                        "NA",
                        "Query Spool Download",
                        "DOWNLOAD",
                        $"Downloaded Spool Folder : {Path.GetFileName(tempZipPath)}",
                        "SUCCESS"
                    );
                }
                catch (Exception ex)
                {
                    Logger.LogErrorForModel(
                     nameof(DBConfigurationController),
                     "DownloadFileOracle_ForSpool_Admin-SaveUserAudit",
                     ex);
                }

                return File(fileBytes, "application/zip", Path.GetFileName(tempZipPath));
            }

            // ❌ NOT FOUND
            else
            {
                return HttpNotFound("File not found.");
            }
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        [RoleAuthorize("User")]
        public JsonResult TestConnectionByTicket(string ticketId)
        {
            try
            {
                if (Session["EmployeeCode"] == null)
                    return Json(new
                    {
                        status = "SessionExpired",
                        message = "Session expired. Please login again."
                    });

                ticketId = (ticketId ?? string.Empty).Trim();

                if (string.IsNullOrWhiteSpace(ticketId))
                    return Json(new
                    {
                        status = "Error",
                        message = "Ticket ID is required."
                    });

                if (ContainsMaliciousInput(ticketId))
                    return Json(new
                    {
                        status = "Error",
                        message = "Invalid Ticket ID."
                    });

                TicketDetailsModel ticketDetails =
                    _IDBConfig.GetTicketDetailsByTicketId(ticketId);

                if (ticketDetails == null)
                    return Json(new
                    {
                        status = "Error",
                        message = "Ticket details not found."
                    });

                string ipAddressId = (ticketDetails.IPAddress ?? string.Empty).Trim();
                string dbName = (ticketDetails.DatabaseName ?? string.Empty).Trim();
                string sid = (ticketDetails.SID ?? string.Empty).Trim();
                string port = (ticketDetails.PORT ?? string.Empty).Trim();
                string dbLanguage = (ticketDetails.DB_LANGUAGE_ID ?? string.Empty).Trim();

                if (string.IsNullOrWhiteSpace(ipAddressId))
                    return Json(new { status = "Error", message = "IP Address not found." });

                if (string.IsNullOrWhiteSpace(dbName))
                    return Json(new { status = "Error", message = "Database Name not found." });

                if (string.IsNullOrWhiteSpace(port))
                    return Json(new { status = "Error", message = "Port not found." });

                if (string.IsNullOrWhiteSpace(dbLanguage))
                    return Json(new { status = "Error", message = "Database Language not found." });

                var dbLanguages = _IHome.GetDatabaseLanguages();

                var selectedLanguage =
                    dbLanguages.FirstOrDefault(x => x.DBID == dbLanguage);

                if (selectedLanguage == null)
                    return Json(new
                    {
                        status = "Error",
                        message = "Invalid Database Language."
                    });

                bool isOracle = selectedLanguage.DBLANGUAGE.Equals(
                    "Oracle",
                    StringComparison.OrdinalIgnoreCase);

                if (isOracle && string.IsNullOrWhiteSpace(sid))
                    return Json(new
                    {
                        status = "Error",
                        message = "SID not found."
                    });

                string result = _IHome.TestAPIConnection(
                    ipAddressId,
                    dbName,
                    sid,
                    port,
                    dbLanguage);

                if (string.IsNullOrWhiteSpace(result))
                    return Json(new
                    {
                        status = "Error",
                        message = "Connection test failed."
                    });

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
                    message = message,
                  
                });
            }
            catch (Exception ex)
            {
                Logger.LogErrorForModel(
                    nameof(HomeController),
                    nameof(TestConnectionByTicket),
                    ex);

                string message = ex.Message;

                if (ex.InnerException != null)
                    message += " | Inner Exception: " + ex.InnerException.Message;

                return Json(new
                {
                    status = "Error",
                    message = message
                });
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
                    nameof(DBConfigurationController),
                    "SaveUserAudit",
                    ex);

            }

        }




        // -------------------------DDL Uploand and other method change manger sumit ---------------------



        //[HttpPost]
        //[RoleAuthorize("User")]

        //public JsonResult InsertUpdateByQueryOracle(string QueryText, string Command_Type, int queryId)
        //{
        //    string controllerName = this.GetType().Name;
        //    string methodName = MethodBase.GetCurrentMethod().Name;

        //    bool hasFailure = false;
        //    var passedQueries = new List<string>();
        //    var failedQueries = new List<string>();
        //    var errors = new List<string>();



        //    try
        //    {
        //        if (Session["IPAddressId"] == null || Session["DatabaseName"] == null)
        //        {
        //            return Json(new { statuss = "SessionExpired" }, JsonRequestBehavior.AllowGet);
        //        }
        //        if (string.IsNullOrWhiteSpace(QueryText) || string.IsNullOrWhiteSpace(Command_Type))
        //        {
        //            return Json(new { statuss = "Error", message = "Validate input parameters NOt found" }, JsonRequestBehavior.AllowGet);
        //        }

        //        string employeecode = Convert.ToString(Session["EmployeeCode"]);
        //        JsonResult accessResult = CheckAccessAndStatus(queryId, employeecode);

        //        // Extract the data from accessResult to inspect status
        //        dynamic accessData = accessResult.Data;
        //        if (accessData.statuss != null && accessData.statuss.ToString() == "Error")
        //        {
        //            // Return error JSON immediately, stop further execution
        //            return accessResult;
        //        }


        //        if (queryId <= 0)
        //        {
        //            return Json(new { statuss = "Error", message = "Validate input parameters NOt found" }, JsonRequestBehavior.AllowGet);
        //        }

        //        var queryData = FetchDataFromDatabaseOracle(queryId);

        //        if (queryData == null)
        //        {
        //            return Json(new { statuss = "Error", message = "Query not found" });
        //        }

        //        // Example usage
        //        string Query_Text = queryData.Query;
        //        string TICKETID = queryData.TICKETID;

        //        try
        //        {
        //            int result = _IDBConfig.InsertUpdateByQueryOracle(
        //                Convert.ToString(Session["IPAddressId"]),
        //                Convert.ToString(Session["DatabaseName"]),
        //                Convert.ToString(Session["SID"]),

        //                Query_Text, queryId, TICKETID
        //            );

        //            if (result > 0)
        //            {

        //                passedQueries.Add(QueryText);
        //            }
        //            else
        //            {
        //                hasFailure = true;
        //                failedQueries.Add(QueryText);
        //                errors.Add($"Query failed: {QueryText}");
        //            }
        //        }
        //        catch (OracleException ex)
        //        {
        //            // Log the error
        //            Logger.LogErrorForModel(controllerName, methodName, ex);
        //            hasFailure = true;
        //            failedQueries.Add(QueryText);
        //            errors.Add($"Error in query: {QueryText} - {ex.Message}");
        //        }

        //        if (!hasFailure)
        //        {

        //            string status = "E";
        //            _IDBConfig.QueryAllocationOracle(status, queryId);
        //            return Json(new { statuss = "Success" }, JsonRequestBehavior.AllowGet);
        //        }
        //        else
        //        {
        //            _IDBConfig.InsertAuditDataOracle(
        //                Convert.ToString(Session["UserId"]),
        //                Convert.ToString(Session["IPAddressId"]),
        //                Convert.ToString(Session["DatabaseName"]),
        //                queryId,
        //                string.Join(", ", errors),
        //                QueryText,
        //                DateTime.Now,
        //                "DT",
        //                "DT"
        //            );

        //            _IDBConfig.QueryAllocationOracle("DT", queryId, string.Join(", ", errors));

        //            return Json(new { statuss = "Failure", message = string.Join(", ", errors), errors = errors }, JsonRequestBehavior.AllowGet);
        //        }
        //    }
        //    catch (OracleException ex)
        //    {
        //        // Log the error
        //        Logger.LogErrorForModel(controllerName, methodName, ex);
        //        errors.Add($"Unexpected Oracle error: {ex.Message}");

        //        _IDBConfig.InsertAuditDataOracle(
        //            Convert.ToString(Session["UserId"]),
        //            Convert.ToString(Session["IPAddressId"]),
        //            Convert.ToString(Session["DatabaseName"]),
        //            queryId,
        //            ex.Message,
        //            QueryText,
        //            DateTime.Now,
        //            "DT",
        //            "DT"
        //        );

        //        _IDBConfig.QueryAllocationOracle("DT", queryId, ex.Message);

        //        return Json(new { statuss = "Error", message = ex.Message, errors = errors }, JsonRequestBehavior.AllowGet);
        //    }

        //}




        //private void SetQid(OracleConnection connection, long qId)
        //{
        //    using (var cmd = connection.CreateCommand())
        //    {
        //        cmd.CommandText = "BEGIN DBMS_APPLICATION_INFO.SET_CLIENT_INFO(:qid); END;";
        //        cmd.Parameters.Add("qid", OracleDbType.Varchar2).Value = $"{qId}";
        //        cmd.ExecuteNonQuery();
        //    }
        //}




        //public ActionResult QUERY_BACKUPOracle_ForSpool(int fileId)
        //{
        //    try
        //    {
        //        // 🔹 Get base path from DB (source folder)
        //        string basePath = _IDBConfig.QUERY_BACKUPOracle_ForSpool(fileId);

        //        if (string.IsNullOrEmpty(basePath) || !Directory.Exists(basePath))
        //            return HttpNotFound("Source folder not found.");

        //        // 🔹 Permission check
        //        string employeecode = Convert.ToString(Session["EmployeeCode"]);
        //        bool hasPermission = CheckFileAccessPermission(fileId, employeecode, "Q_ID");

        //        if (!hasPermission)
        //        {
        //            return Json(new
        //            {
        //                success = false,
        //                message = "Access denied."
        //            }, JsonRequestBehavior.AllowGet);
        //        }

        //        string zipFolder = ConfigurationManager.AppSettings["SpoolBasePath_zipFolder"];




        //        if (!Directory.Exists(zipFolder))
        //            Directory.CreateDirectory(zipFolder);

        //        // 🔹 ZIP file path
        //        string zipPath = Path.Combine(zipFolder, $"Q_{fileId}.zip");

        //        // 🔥 Create ZIP only if NOT exists
        //        if (!System.IO.File.Exists(zipPath))
        //        {
        //            System.IO.Compression.ZipFile.CreateFromDirectory(
        //                basePath,
        //                zipPath,
        //                System.IO.Compression.CompressionLevel.Fastest,
        //                false
        //            );
        //        }

        //        // 🔥 Stream file (best for large files, no memory issue)
        //        var stream = new FileStream(zipPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

        //        return File(stream, "application/zip", $"Q_{fileId}.zip");
        //    }
        //    catch (Exception ex)
        //    {
        //        return Json(new
        //        {
        //            success = false,
        //            message = ex.Message
        //        }, JsonRequestBehavior.AllowGet);
        //    }
        //}



        //public ActionResult QUERY_BACKUPOracle_ForSpool_Admin(int fileId)
        //{
        //    try
        //    {
        //        // 🔹 Get base path from DB (source folder)
        //        string basePath = _IDBConfig.QUERY_BACKUPOracle_ForSpool(fileId);

        //        if (string.IsNullOrEmpty(basePath) || !Directory.Exists(basePath))
        //            return HttpNotFound("Source folder not found.");

        //        //// 🔹 Permission check
        //        //string employeecode = Convert.ToString(Session["EmployeeCode"]);
        //        //bool hasPermission = CheckFileAccessPermission(fileId, employeecode, "Q_ID");

        //        //if (!hasPermission)
        //        //{
        //        //    return Json(new
        //        //    {
        //        //        success = false,
        //        //        message = "Access denied."
        //        //    }, JsonRequestBehavior.AllowGet);
        //        //}

        //        string zipFolder = ConfigurationManager.AppSettings["SpoolBasePath_zipFolder"];




        //        if (!Directory.Exists(zipFolder))
        //            Directory.CreateDirectory(zipFolder);

        //        // 🔹 ZIP file path
        //        string zipPath = Path.Combine(zipFolder, $"Q_{fileId}.zip");

        //        // 🔥 Create ZIP only if NOT exists
        //        if (!System.IO.File.Exists(zipPath))
        //        {
        //            System.IO.Compression.ZipFile.CreateFromDirectory(
        //                basePath,
        //                zipPath,
        //                System.IO.Compression.CompressionLevel.Fastest,
        //                false
        //            );
        //        }

        //        // 🔥 Stream file (best for large files, no memory issue)
        //        var stream = new FileStream(zipPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

        //        return File(stream, "application/zip", $"Q_{fileId}.zip");
        //    }
        //    catch (Exception ex)
        //    {
        //        return Json(new
        //        {
        //            success = false,
        //            message = ex.Message
        //        }, JsonRequestBehavior.AllowGet);
        //    }
        //}



        //[RoleAuthorize("User")]
        //[HttpPost]
        //public JsonResult ChangeManager(int queryId, string managerId, string reason)
        //{
        //    string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;
        //    bool isSuccess = false;
        //    string message = "";
        //    //  string ReportingManager = Session["ReportingManager"].ToString();
        //    string ReportingManager = managerId;
        //    string IPAddressId = Session["IPAddressId"].ToString();
        //    string Employeecode = Session["Employeecode"].ToString();
        //    bool isMismatch;
        //    string errorMessage;
        //    string validManagers;
        //    // Split managers by comma and trim spaces
        //    var managers = ReportingManager.Split(',')
        //                                 .Select(m => m.Trim())
        //                                 .ToList();

        //    // Check each manager contains suffix like (something)
        //    bool allValid = managers.All(m => m.Contains("(") && m.Contains(")"));

        //    if (!allValid)
        //    {
        //        return Json(new { success = false, message = "Invalid manager specified.Employeecode not specified." });
        //    }



        //    JsonResult accessResult = CheckAccess_reportingAndStatus(queryId, Employeecode);

        //    // Inspect access status and stop if error
        //    dynamic accessData = accessResult.Data;
        //    if (accessData.statuss != null && accessData.statuss.ToString() == "Error")
        //    {
        //        return Json(new { success = false, message = "You cannot change the reporting manager query as it is already approved." });

        //    }


        //    bool isInvalid;
        //    string updatedManager = ValidateAndSelectManager(Employeecode, managerId, out isInvalid);

        //    if (isInvalid)
        //    {


        //        return Json(new { success = false, message = "You cannot raise a query as the employee and reporting manager are the same." });

        //    }


        //    try
        //    {
        //        using (OracleConnection oracleCon = new OracleConnection(connectionString))
        //        using (OracleCommand cmd = new OracleCommand("UpdateManager", oracleCon))
        //        {
        //            cmd.CommandType = CommandType.StoredProcedure;

        //            cmd.Parameters.Add("p_queryid", OracleDbType.Int32).Value = queryId;
        //            cmd.Parameters.Add("p_managerId", OracleDbType.Varchar2, updatedManager, ParameterDirection.Input);
        //            cmd.Parameters.Add("p_UpdateReason", OracleDbType.Varchar2, reason, ParameterDirection.Input);
        //            cmd.Parameters.Add("p_Employee", OracleDbType.Varchar2, Employeecode, ParameterDirection.Input);

        //            oracleCon.Open();
        //            cmd.ExecuteNonQuery();
        //            isSuccess = true;
        //        }
        //        message = "Manager updated successfully.";

        //        //SendEmail_Chnagemanger(queryId, managerId);

        //    }
        //    catch (Exception ex)
        //    {
        //        // TODO: Optionally log the exception, e.g., log.Error(ex)
        //        isSuccess = false;
        //        message = "Failed to update manager.";
        //    }

        //    // For POST, just return Json(...) (no need for JsonRequestBehavior.AllowGet)
        //    return Json(new { success = isSuccess, message = message });
        //}


        //public JsonResult CheckAccess_reportingAndStatus(int queryId, string employeeCode)
        //{



        //    try
        //    {

        //        // ✅ Validate input
        //        if (queryId <= 0)
        //        {
        //            return null;
        //        }
        //        string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;
        //        using (var connection = new OracleConnection(connectionString))
        //        {
        //            connection.Open();

        //            string permissionQuery = @"
        //                    SELECT COUNT(*)
        //                    FROM QUERYALLOCATION
        //                    WHERE Q_ID = :QueryId
        //                    AND UPPER(TRIM(EMPLOYEECODE)) = UPPER(TRIM(:employeeCode))";

        //            using (var permissionCmd = new OracleCommand(permissionQuery, connection))
        //            {
        //                permissionCmd.Parameters.Add(new OracleParameter("QueryId", queryId));
        //                permissionCmd.Parameters.Add(new OracleParameter("employeeCode", employeeCode));

        //                int count = Convert.ToInt32(permissionCmd.ExecuteScalar());

        //                if (count == 0) // No access
        //                {
        //                    return Json(new { statuss = "Error", message = "You do not have permission to access this query." }, JsonRequestBehavior.AllowGet);
        //                }
        //            }

        //            // 2. Check query status
        //            string statusQuery = @"SELECT STATUS FROM QUERYALLOCATION WHERE Q_ID = :QueryId";

        //            using (var statusCmd = new OracleCommand(statusQuery, connection))
        //            {
        //                statusCmd.Parameters.Add(new OracleParameter("QueryId", queryId));

        //                object result = statusCmd.ExecuteScalar();

        //                if (result == null || !string.Equals(result.ToString().Trim(), "P", StringComparison.OrdinalIgnoreCase))
        //                {
        //                    return Json(new { statuss = "Error", message = "Query is already executed or not in an approvable state." }, JsonRequestBehavior.AllowGet);
        //                }
        //            }
        //        }

        //        return Json(new { statuss = "Success", message = "You can proceed." }, JsonRequestBehavior.AllowGet);
        //    }
        //    catch (Exception ex)
        //    {
        //        return Json(new { statuss = "Error", message = "An unexpected error occurred." }, JsonRequestBehavior.AllowGet);
        //    }
        //}




        //[HttpGet]
        //[RoleAuthorize("User")]
        //public JsonResult GetManagerList(string searchTerm = "")
        //{
        //    string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;
        //    List<string> managers = new List<string>();

        //    using (var conn = new Oracle.ManagedDataAccess.Client.OracleConnection(connectionString))
        //    {
        //        conn.Open();

        //        // Limiting rows and case-insensitive match
        //        string query = @"
        //    SELECT rm_name 
        //    FROM serverdata 
        //    WHERE LOWER(rm_name) LIKE :searchTerm 
        //    ORDER BY rm_name 
        //    FETCH FIRST 30 ROWS ONLY";  // adjust limit as needed

        //        using (var cmd = new Oracle.ManagedDataAccess.Client.OracleCommand(query, conn))
        //        {
        //            cmd.Parameters.Add(new Oracle.ManagedDataAccess.Client.OracleParameter("searchTerm", "%" + searchTerm.ToLower() + "%"));

        //            using (var reader = cmd.ExecuteReader())
        //            {
        //                while (reader.Read())
        //                {
        //                    managers.Add(reader["rm_name"].ToString());
        //                }
        //            }
        //        }
        //    }

        //    return Json(managers, JsonRequestBehavior.AllowGet);
        //}






        //public ActionResult DownloadFileOracle_ForSpool(int fileId)
        //{
        //    string filePath = _IDBConfig.DownloadFileOracle_ForSpool(fileId);
        //    if (filePath == null)
        //    {
        //        return HttpNotFound("File not found.");
        //    }



        //    string employeecode = Convert.ToString(Session["EmployeeCode"]);
        //    bool hasPermission = CheckFileAccessPermission(fileId, employeecode, "Q_ID");

        //    // bool hasPermission = CheckFileAccessPermissionspool(fileId, employeecode);
        //    if (!hasPermission)
        //    {
        //        return Json(new { success = false, message = "Access denied. You do not have permission to download this file." }, JsonRequestBehavior.AllowGet);
        //    }

        //    string fileName = Path.GetFileName(filePath);

        //    if (System.IO.File.Exists(filePath))
        //    {
        //        byte[] fileBytes = System.IO.File.ReadAllBytes(filePath);
        //        return File(fileBytes, System.Net.Mime.MediaTypeNames.Application.Octet, fileName);
        //    }
        //    else
        //    {
        //        return HttpNotFound("File not found.");
        //    }
        //}




        //[HttpGet]
        //[RoleAuthorize("User")]
        //public ActionResult DownloadExcel()
        //{
        //    string controllerName = this.GetType().Name;
        //    string methodName = MethodBase.GetCurrentMethod().Name;
        //    try
        //    {
        //        DataTable dataTable = TempData["Grid"] as DataTable;

        //        if (dataTable == null || dataTable.Rows.Count == 0)
        //        {
        //            return new HttpStatusCodeResult(HttpStatusCode.NoContent, "No data available to download");
        //        }

        //        byte[] excelFile = GenerateExcelFile(dataTable);

        //        return File(excelFile, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "QueryResults.xlsx");
        //    }
        //    catch (Exception ex)
        //    {
        //        // Log the error
        //        Logger.LogErrorForModel(controllerName, methodName, ex);
        //        return new HttpStatusCodeResult(HttpStatusCode.InternalServerError, ex.Message);
        //    }
        //}

        //private byte[] GenerateExcelFile(DataTable dataTable)
        //{

        //    // ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        //    OfficeOpenXml.ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;

        //    using (ExcelPackage package = new ExcelPackage())
        //    {
        //        ExcelWorksheet worksheet = package.Workbook.Worksheets.Add("QueryResults");
        //        for (int i = 1; i <= dataTable.Columns.Count; i++)
        //        {
        //            worksheet.Cells[1, i].Value = dataTable.Columns[i - 1].ColumnName;
        //        }
        //        for (int i = 0; i < dataTable.Rows.Count; i++)
        //        {
        //            for (int j = 0; j < dataTable.Columns.Count; j++)
        //            {
        //                worksheet.Cells[i + 2, j + 1].Value = dataTable.Rows[i][j].ToString();
        //            }
        //        }
        //        return package.GetAsByteArray();
        //    }
        //}

        //public JsonResult DownloadFileOracle(int fileId)
        //{



        //    string employeecode = Convert.ToString(Session["EmployeeCode"]);

        //    // bool hasPermission = CheckFileAccessPermission(fileId, employeecode);
        //    bool hasPermission = CheckFileAccessPermission(fileId, employeecode, "FILEID");

        //    if (!hasPermission)
        //    {
        //        return Json(new { success = false, message = "Access denied. You do not have permission to download this file." }, JsonRequestBehavior.AllowGet);
        //    }
        //    string filePath = _IDBConfig.GetFilePathFromFileIdOracle(fileId);
        //    if (filePath == null || !System.IO.File.Exists(filePath))
        //    {
        //        return Json(new { success = false, message = "File not found." }, JsonRequestBehavior.AllowGet);
        //    }




        //    string fileName = Path.GetFileName(filePath);
        //    byte[] fileBytes = System.IO.File.ReadAllBytes(filePath);

        //    // Convert the file to Base64 to send it through JSON
        //    string fileContent = Convert.ToBase64String(fileBytes);

        //    return Json(new
        //    {
        //        success = true,
        //        fileName = fileName,
        //        fileContent = fileContent
        //    }, JsonRequestBehavior.AllowGet);
        //}

        //[HttpPost]
        //[RoleAuthorize("User")]
        //public JsonResult ProcessFileOracle(string FILEID, string Command_Type)
        //{
        //    string controllerName = this.GetType().Name;
        //    string methodName = MethodBase.GetCurrentMethod().Name;
        //    try
        //    {
        //        if (TempData["QueryId"] == null || FILEID == null)
        //        {
        //            return Json(new { status = "Error", message = "Invalid QueryId And FileID." }, JsonRequestBehavior.AllowGet);
        //        }
        //        int queryId = Convert.ToInt32(TempData["QueryId"]);

        //        if (queryId <= 0)
        //        {
        //            return Json(new { statuss = "Error", message = "Validate input parameters NOt found" }, JsonRequestBehavior.AllowGet);
        //        }

        //        var queryData = FetchDataFromDatabaseOracle(queryId);

        //        if (queryData == null)
        //        {
        //            return Json(new { statuss = "Error", message = "Query not found" });
        //        }


        //        string TICKETID = queryData.TICKETID;

        //        string tblName = "";


        //        string employeecode = Convert.ToString(Session["EmployeeCode"]);

        //        JsonResult accessResult = CheckAccessAndStatus(queryId, employeecode);

        //        // Extract the data from accessResult to inspect status
        //        dynamic accessData = accessResult.Data;
        //        if (accessData.statuss != null && accessData.statuss.ToString() == "Error")
        //        {
        //            // Return error JSON immediately, stop further execution
        //            return accessResult;
        //        }


        //        List<string> errors = new List<string>();

        //        string oracleConnectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

        //        using (OracleConnection oracleCon = new OracleConnection(oracleConnectionString))
        //        {
        //            oracleCon.Open();

        //            string Filename = "SELECT Filename FROM TableAllocation WHERE FILEID = :FILEID";
        //            string fileContent = "SELECT Filepath FROM TableAllocation WHERE FILEID = :FILEID";

        //            using (OracleCommand cmd = new OracleCommand(fileContent, oracleCon))
        //            {
        //                cmd.Parameters.Add(new OracleParameter(":FILEID", OracleDbType.Int32)).Value = FILEID;
        //                fileContent = Convert.ToString(cmd.ExecuteScalar());
        //            }

        //            using (OracleCommand cmd = new OracleCommand(Filename, oracleCon))
        //            {
        //                cmd.Parameters.Add(new OracleParameter(":FILEID", OracleDbType.Int32)).Value = FILEID;
        //                Filename = Convert.ToString(cmd.ExecuteScalar());
        //            }

        //            if (string.IsNullOrEmpty(fileContent) || !System.IO.File.Exists(fileContent))
        //            {
        //                return Json(new { status = "Error", message = "File not found." }, JsonRequestBehavior.AllowGet);
        //            }

        //            string filePath = fileContent;
        //            IWorkbook workbook;

        //            using (FileStream file = new FileStream(filePath, FileMode.Open, FileAccess.Read))
        //            {
        //                if (filePath.EndsWith(".xlsx"))
        //                {
        //                    workbook = new XSSFWorkbook(file);
        //                }
        //                else if (filePath.EndsWith(".xls"))
        //                {
        //                    workbook = new HSSFWorkbook(file);
        //                }
        //                else
        //                {
        //                    return Json(new { status = "Error", message = "Invalid file format." }, JsonRequestBehavior.AllowGet);
        //                }
        //            }

        //            ISheet sheet = workbook.GetSheetAt(0);
        //            List<string[]> queryResults = new List<string[]>();

        //            int totalQueries = 0, successQueries = 0, failedQueries = 0;
        //            for (int row = 0; row <= sheet.LastRowNum; row++)
        //            {
        //                IRow currentRow = sheet.GetRow(row);
        //                if (currentRow == null) continue;

        //                string query = currentRow.GetCell(0)?.ToString().Trim();
        //                if (string.IsNullOrEmpty(query)) continue;

        //                totalQueries++;
        //                string statusTemp = "Pending", errorMessage = string.Empty;

        //                string insertTempQuery = "INSERT INTO TempQueryStatus (QueryText, Status, FILEID) VALUES (:queryText, :status, :FILEID)";
        //                using (OracleCommand cmd = new OracleCommand(insertTempQuery, oracleCon))
        //                {
        //                    cmd.Parameters.Add(new OracleParameter(":queryText", OracleDbType.Clob)).Value = query;
        //                    cmd.Parameters.Add(new OracleParameter(":status", OracleDbType.Varchar2, 50)).Value = statusTemp;
        //                    cmd.Parameters.Add(new OracleParameter(":FILEID", OracleDbType.Int64)).Value = FILEID;
        //                    cmd.ExecuteNonQuery();
        //                }

        //                try
        //                {
        //                    int result = _IDBConfig.InsertUpdateByQueryOracle(Convert.ToString(Session["IPAddressId"]), Convert.ToString(Session["DatabaseName"]), Convert.ToString(Session["SID"]), query, queryId, TICKETID);
        //                    if (result > 0)
        //                    {
        //                        string updateTempQuery = "UPDATE TempQueryStatus SET Status = 'Success' WHERE dbms_lob.instr(QueryText, :queryText) > 0 AND FILEID = :FILEID";
        //                        using (OracleCommand cmd = new OracleCommand(updateTempQuery, oracleCon))
        //                        {
        //                            cmd.Parameters.Add(new OracleParameter(":queryText", OracleDbType.Clob)).Value = query;
        //                            cmd.Parameters.Add(new OracleParameter(":FILEID", OracleDbType.Int64)).Value = FILEID;
        //                            cmd.ExecuteNonQuery();
        //                        }
        //                        successQueries++;
        //                        queryResults.Add(new string[] { query, "Success" });
        //                    }
        //                }
        //                catch (Exception ex)
        //                {
        //                    errorMessage = ex.Message;
        //                    failedQueries++;

        //                    string updateTempQuery = "UPDATE TempQueryStatus SET Status = 'Error', ErrorMessage = :errorMessage WHERE dbms_lob.instr(QueryText, :queryText) > 0 AND FILEID = :FILEID";
        //                    using (OracleCommand cmd = new OracleCommand(updateTempQuery, oracleCon))
        //                    {
        //                        cmd.Parameters.Add(new OracleParameter(":errorMessage", OracleDbType.Clob)).Value = errorMessage;
        //                        cmd.Parameters.Add(new OracleParameter(":queryText", OracleDbType.Clob)).Value = query;
        //                        cmd.Parameters.Add(new OracleParameter(":FILEID", OracleDbType.Int64)).Value = FILEID;
        //                        cmd.ExecuteNonQuery();
        //                    }
        //                    errors.Add($"Query '{query}' failed: {ex.Message}");
        //                    queryResults.Add(new string[] { query, $"Error: {ex.Message}" });
        //                }
        //            }




        //            if (failedQueries == 0)
        //            {
        //                int result1 = _IDBConfig.InsertAuditFileDataOracle(Convert.ToString(Session["UserId"]), Convert.ToString(Session["IPAddressId"]), Convert.ToString(Session["DatabaseName"]), tblName, Filename, DateTime.Now, "Y", "Q");
        //                string status = "E";
        //                int result2 = _IDBConfig.QueryAllocationOracle(status, queryId);
        //            }
        //            else
        //            {

        //                int result1 = _IDBConfig.InsertAuditFileDataOracle(Convert.ToString(Session["UserId"]), Convert.ToString(Session["IPAddressId"]), Convert.ToString(Session["DatabaseName"]), tblName, errors.FirstOrDefault(), Filename, DateTime.Now, "N", "DT");
        //                string status = "DT";
        //                int result2 = _IDBConfig.QueryAllocationOracle(status, queryId, errors.FirstOrDefault());
        //            }



        //            using (MemoryStream stream = new MemoryStream())
        //            {
        //                IWorkbook outWorkbook = new XSSFWorkbook();
        //                ISheet outSheet = outWorkbook.CreateSheet("QueryResults");

        //                IRow headerRow = outSheet.CreateRow(0);
        //                headerRow.CreateCell(0).SetCellValue("Query");
        //                headerRow.CreateCell(1).SetCellValue("Status");

        //                for (int i = 0; i < queryResults.Count; i++)
        //                {
        //                    IRow row = outSheet.CreateRow(i + 1);
        //                    row.CreateCell(0).SetCellValue(queryResults[i][0]);
        //                    row.CreateCell(1).SetCellValue(queryResults[i][1]);
        //                }
        //                outWorkbook.Write(stream);
        //                var fileBytes = stream.ToArray();
        //                string fileNameToDownload = $"{Filename}_QueryResults.xlsx";

        //                return Json(new
        //                {
        //                    status = "FileComplete",
        //                    totalQueries,
        //                    successQueries,
        //                    failedQueries,
        //                    fileName = fileNameToDownload,
        //                    fileContent = Convert.ToBase64String(fileBytes)
        //                }, JsonRequestBehavior.AllowGet);
        //            }
        //        }
        //    }
        //    catch (Exception ex)
        //    { // Log the error
        //        Logger.LogErrorForModel(controllerName, methodName, ex);
        //        return Json(new { status = "Error", message = "An error occurred: " + ex.Message }, JsonRequestBehavior.AllowGet);
        //    }
        //}








        //private bool ValidateReportingManagerFromSession(string reportingManagersRaw, string ipAddressId, out bool isMismatch, out string errorMessage, out string validManagers)
        //{
        //    isMismatch = false;
        //    errorMessage = string.Empty;
        //    validManagers = string.Empty;

        //    try
        //    {
        //        using (OracleConnection conn = new OracleConnection(
        //            ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
        //        {
        //            conn.Open();

        //            string query = @"SELECT RM_NAME 
        //                     FROM serverdata 
        //                     WHERE TO_CHAR(PRIMARY_IP) = :ipAddressId 
        //                     AND TO_CHAR(STATUS) = 'UP'";

        //            using (OracleCommand cmd = new OracleCommand(query, conn))
        //            {
        //                cmd.Parameters.Add(new OracleParameter("ipAddressId", ipAddressId));

        //                object result = cmd.ExecuteScalar();

        //                if (result == null || result == DBNull.Value)
        //                {
        //                    errorMessage = "No Reporting Manager found for this IP address.";
        //                    isMismatch = true;
        //                    return false;
        //                }

        //                string rmNameFromDb = result.ToString().Trim();

        //                // ✅ Regex: allow ANY non-empty value inside brackets
        //                var regex = new System.Text.RegularExpressions.Regex(@"\(\s*([^)]+?)\s*\)");

        //                // 🔹 Extract input managers
        //                var inputManagers = reportingManagersRaw
        //                    .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
        //                    .Select(m => m.Trim())
        //                    .Select(m => new
        //                    {
        //                        Full = m,
        //                        Match = regex.Match(m)
        //                    })
        //                    .Where(x => x.Match.Success)
        //                    .Select(x => new
        //                    {
        //                        Full = x.Full,
        //                        Id = x.Match.Groups[1].Value.Trim()
        //                    })
        //                    .ToList();

        //                // 🔹 Extract DB managers
        //                var dbManagers = rmNameFromDb
        //                    .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
        //                    .Select(m => m.Trim())
        //                    .Select(m => new
        //                    {
        //                        Full = m,
        //                        Match = regex.Match(m)
        //                    })
        //                    .Where(x => x.Match.Success)
        //                    .Select(x => new
        //                    {
        //                        Full = x.Full,
        //                        Id = x.Match.Groups[1].Value.Trim()
        //                    })
        //                    .ToList();

        //                if (!inputManagers.Any() || !dbManagers.Any())
        //                {
        //                    errorMessage = "Invalid reporting manager format.";
        //                    isMismatch = true;
        //                    return false;
        //                }

        //                // ✅ Match by ID (case-insensitive just in case)
        //                var matchingManagers = inputManagers
        //                    .Where(im => dbManagers.Any(dm =>
        //                        string.Equals(im.Id, dm.Id, StringComparison.OrdinalIgnoreCase)))
        //                    .Select(im => im.Full)
        //                    .ToList();

        //                if (matchingManagers.Any())
        //                {
        //                    validManagers = string.Join(", ", matchingManagers);
        //                    return true;
        //                }
        //                else
        //                {
        //                    errorMessage = "Reporting Manager mismatch.";
        //                    isMismatch = true;
        //                    return false;
        //                }
        //            }
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        errorMessage = "Error during validation: " + ex.Message;
        //        isMismatch = true;
        //        return false;
        //    }
        //}

        //private string ValidateAndSelectManager(string employeeCode, string reportingManagerRaw, out bool isInvalid)
        //{
        //    isInvalid = false;

        //    if (string.IsNullOrWhiteSpace(employeeCode) || string.IsNullOrWhiteSpace(reportingManagerRaw))
        //    {
        //        isInvalid = true;
        //        return reportingManagerRaw;
        //    }

        //    reportingManagerRaw = reportingManagerRaw.Trim();



        //    employeeCode = employeeCode.Trim().ToUpper();

        //    // Remove commas and normalize spacing
        //    // reportingManagerRaw = reportingManagerRaw.Replace(",", " ").Trim();

        //    string[] managerEntries = reportingManagerRaw.Split(new[] { ')' }, StringSplitOptions.RemoveEmptyEntries);

        //    List<string> matchingManagers = new List<string>();
        //    List<string> nonMatchingManagers = new List<string>();

        //    foreach (string raw in managerEntries)
        //    {
        //        string entry = raw.Trim() + ")";
        //        int start = entry.IndexOf('(');
        //        int end = entry.IndexOf(')');

        //        if (start >= 0 && end > start)
        //        {
        //            string code = entry.Substring(start + 1, end - start - 1).Trim();
        //            if (string.Equals(code, employeeCode, StringComparison.OrdinalIgnoreCase))
        //            {
        //                matchingManagers.Add(entry);
        //            }
        //            else
        //            {
        //                nonMatchingManagers.Add(entry);
        //            }
        //        }
        //    }

        //    string finalResult = "";

        //    if (matchingManagers.Count > 1)
        //    {
        //        string lastMatching = matchingManagers.Last();
        //        finalResult = lastMatching;
        //    }
        //    else if (nonMatchingManagers.Count > 0)
        //    {


        //        finalResult = string.Join(" ", nonMatchingManagers);
        //    }
        //    else if (matchingManagers.Count == 1)
        //    {
        //        isInvalid = true;
        //        finalResult = matchingManagers[0];
        //    }

        //    // Remove only the leading comma
        //    if (finalResult.StartsWith(","))
        //    {
        //        finalResult = finalResult.Substring(1).TrimStart();
        //    }


        //    return finalResult;

        //}











        //[HttpPost]
        //[RoleAuthorize("User")]

        //public JsonResult FileUploadOracle(HttpPostedFileBase file, string queryType, string queryreason)
        //{
        //    string controllerName = this.GetType().Name;
        //    string methodName = MethodBase.GetCurrentMethod().Name;
        //    string tblName = "";
        //    try
        //    {
        //        if (file == null || file.ContentLength == 0)
        //        {
        //            return Json(new { success = false, message = "Please select a file." }, JsonRequestBehavior.AllowGet);
        //        }

        //        if (file.FileName.Length > 100)
        //        {
        //            return Json(new { success = false, message = "The filename should not exceed 100 characters." }, JsonRequestBehavior.AllowGet);
        //        }
        //        if (Session["IPAddressId"] == null ||
        //                Session["DatabaseName"] == null ||
        //                string.IsNullOrEmpty(Convert.ToString(Session["Employeecode"])) ||
        //                string.IsNullOrEmpty(Convert.ToString(Session["ReportingManager"])))
        //        {
        //            return Json(new { success = false, message = "SessionExpired" }, JsonRequestBehavior.AllowGet);
        //        }



        //        string fileName = Path.GetFileNameWithoutExtension(file.FileName);
        //        string fileExtension = Path.GetExtension(file.FileName).ToLower();

        //        if (fileExtension != ".xls" && fileExtension != ".xlsx")
        //        {
        //            return Json(new { success = false, message = "Only Excel files (.xls or .xlsx) are allowed." }, JsonRequestBehavior.AllowGet);
        //        }

        //        string dateTimeStamp = DateTime.Now.ToString("yyyyMMddHHmmss");
        //        string uniqueFileName = $"{fileName}_{dateTimeStamp}{fileExtension}";
        //        string filePath = Path.Combine(Server.MapPath("~/UploadOracle"), uniqueFileName);

        //        using (OracleConnection oracleCon = new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
        //        {
        //            oracleCon.Open();
        //            string sqlQuery = "SELECT COUNT(*) FROM TableAllocation WHERE FileName = :FileName";

        //            using (OracleCommand cmd = new OracleCommand(sqlQuery, oracleCon))
        //            {
        //                cmd.Parameters.Add(new OracleParameter(":FileName", OracleDbType.Varchar2)).Value = uniqueFileName;
        //                int fileCount = Convert.ToInt32(cmd.ExecuteScalar());

        //                if (fileCount > 0)
        //                {
        //                    return Json(new { success = false, message = "A file with the same name already exists in the database. Please upload a file with a different name." }, JsonRequestBehavior.AllowGet);
        //                }
        //            }

        //            file.SaveAs(filePath);
        //        }
        //        List<string> allowedDmlKeywords = new List<string> { "INSERT", "UPDATE", "MERGE", "DELETE" };
        //        string queryTypeNormalized = (queryType ?? "").Trim().ToUpper();

        //        List<string> allowedKeywords;

        //        if (queryTypeNormalized == "DML")
        //        {
        //            allowedKeywords = allowedDmlKeywords;
        //        }
        //        else if (queryTypeNormalized == "DDL")
        //        {

        //            allowedKeywords = null;
        //        }
        //        else
        //        {
        //            return Json(new { success = false, message = "Invalid query type specified. Must be either 'DML' or 'DDL'." }, JsonRequestBehavior.AllowGet);
        //        }

        //        string fileContent = "";
        //        using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read))
        //        {
        //            IWorkbook workbook = null;
        //            if (fileExtension == ".xlsx")
        //            {
        //                workbook = new XSSFWorkbook(fs);
        //            }
        //            else if (fileExtension == ".xls")
        //            {
        //                workbook = new HSSFWorkbook(fs);
        //            }

        //            if (workbook == null)
        //            {
        //                return Json(new { success = false, message = "The Excel file is empty or not readable. Please upload a valid file." }, JsonRequestBehavior.AllowGet);
        //            }

        //            ISheet worksheet = workbook.GetSheetAt(0);
        //            if (worksheet == null)
        //            {
        //                return Json(new { success = false, message = "The Excel file is empty or not readable. Please upload a valid file." }, JsonRequestBehavior.AllowGet);
        //            }

        //            var sb = new StringBuilder();

        //            for (int row = worksheet.FirstRowNum; row <= worksheet.LastRowNum; row++)
        //            {
        //                IRow currentRow = worksheet.GetRow(row);

        //                if (currentRow == null || currentRow.Cells.All(c => c == null || string.IsNullOrWhiteSpace(c.ToString())))
        //                {
        //                    // skip blank rows
        //                    continue;
        //                }
        //                if (currentRow != null)
        //                {
        //                    string firstCellValue = null;

        //                    for (int col = currentRow.FirstCellNum; col < currentRow.LastCellNum; col++)
        //                    {
        //                        ICell cell = currentRow.GetCell(col);
        //                        string cellValue = (cell?.ToString() ?? "").Trim();

        //                        if (!string.IsNullOrEmpty(cellValue))
        //                        {
        //                            firstCellValue = cellValue.ToUpper();
        //                            break;
        //                        }
        //                    }

        //                    if (string.IsNullOrEmpty(firstCellValue))
        //                    {
        //                        continue;
        //                    }

        //                    if (allowedKeywords != null)
        //                    {
        //                        if (firstCellValue == null || !allowedKeywords.Any(k => firstCellValue.StartsWith(k)))
        //                        {
        //                            return Json(new
        //                            {
        //                                success = false,
        //                                message = $"Invalid query found in row {row + 1}. The {queryType} file must contain only {queryType} queries."
        //                            }, JsonRequestBehavior.AllowGet);
        //                        }
        //                    }

        //                    for (int col = currentRow.FirstCellNum; col < currentRow.LastCellNum; col++)
        //                    {
        //                        ICell cell = currentRow.GetCell(col);
        //                        string cleanedValue = (cell?.ToString() ?? string.Empty)
        //                            .Replace("‘", "'")
        //                            .Replace("’", "'")
        //                            .Trim();

        //                        sb.Append(cleanedValue + "\t");
        //                    }
        //                    sb.AppendLine();
        //                }
        //            }

        //            fileContent = sb.ToString();
        //        }
        //        string employeeCode = Convert.ToString(Session["Employeecode"]);
        //        string fileType = file.ContentType;
        //        string uploadedBy = Convert.ToString(Session["Employeecode"]);
        //        string reportingManager = Convert.ToString(Session["ReportingManager"]);
        //        string query = fileContent;
        //        string status = "P";
        //        string IPAddress = Convert.ToString(Session["IPAddressId"]);
        //        string databaseName = Convert.ToString(Session["DatabaseName"]);
        //        string SID = Convert.ToString(Session["SID"]);
        //        string createdBy = Convert.ToString(Session["Employeecode"]);
        //        string QueryText = uniqueFileName;

        //        int result = _IDBConfig.UploadFileOracle(employeeCode, uniqueFileName, filePath, fileType, uploadedBy, reportingManager, query, status, IPAddress.ToString(), databaseName, createdBy, queryType, queryreason, SID);

        //        int q_id = result;

        //        if (result > 0)
        //        {
        //            //SendApprovalEmail(q_id);
        //            int result1 = _IDBConfig.InsertAuditFileDataOracle(
        //                Convert.ToString(Session["UserId"]),
        //                Convert.ToString(Session["IPAddressId"]),
        //                Convert.ToString(Session["DatabaseName"]),
        //                tblName,
        //                QueryText,
        //                DateTime.Now,
        //                "P",
        //                "DT"
        //            );

        //            return Json(new { success = true, message = "File uploaded and data inserted successfully!", redirectUrl = Url.Action("Listoracle") }, JsonRequestBehavior.AllowGet);
        //        }
        //        else
        //        {
        //            return Json(new { success = false, message = "Failed to insert data." }, JsonRequestBehavior.AllowGet);
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        Logger.LogErrorForModel(controllerName, methodName, ex);
        //        return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
        //    }
        //}









        //[HttpPost]
        //public JsonResult ValidateOracleTables(string queryText)
        //{
        //    var errors = new List<string>();

        //    if (string.IsNullOrWhiteSpace(queryText))
        //    {
        //        errors.Add("The query is empty or invalid.");
        //        return Json(new { status = false, errors });
        //    }


        //    return errors.Count == 0
        //        ? Json(new { status = true })
        //        : Json(new { status = false, errors });
        //}

        //public void SendApprovalEmail(int q_id)
        //{
        //    try
        //    {
        //        // Set security protocol
        //        System.Net.ServicePointManager.SecurityProtocol =
        //            SecurityProtocolType.Tls |
        //            SecurityProtocolType.Tls11 |
        //            SecurityProtocolType.Tls12;

        //        // Declaring Mail Variables
        //        string fromEmail = ConfigurationManager.AppSettings.Get("FromEmailID");
        //        string fromEmailPassword = ConfigurationManager.AppSettings.Get("EmailPassword");
        //        int SMTPPort = Convert.ToInt32(ConfigurationManager.AppSettings.Get("SMTPPort"));
        //        string Host = ConfigurationManager.AppSettings.Get("Host");

        //        SmtpClient smtp = new SmtpClient(Host, SMTPPort)
        //        {

        //            Credentials = new NetworkCredential(fromEmail, fromEmailPassword),
        //            EnableSsl = false,
        //            DeliveryMethod = SmtpDeliveryMethod.Network

        //        };


        //        MailMessage message = new MailMessage();
        //        string oracleConnectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

        //        using (OracleConnection oracleCon = new OracleConnection(oracleConnectionString))
        //        {
        //            oracleCon.Open();



        //            string IPAddressId = Convert.ToString(Session["IPAddressId"]);
        //            string DatabaseName = Convert.ToString(Session["DatabaseName"]);
        //            string Employeecode = Convert.ToString(Session["Employeecode"]);
        //            string ReportingManager = Convert.ToString(Session["ReportingManager"]);
        //            ///string ReportingManager = "(TP00026877), (TP00211277), (TP000024336)";

        //            List<string> emailList = new List<string>();
        //            if (!string.IsNullOrEmpty(ReportingManager))
        //            { // Extract everything inside ( )
        //                MatchCollection matches = Regex.Matches(ReportingManager, @"\(([^)]+)\)");
        //                foreach (System.Text.RegularExpressions.Match match in matches)
        //                {
        //                    string empCode = match.Groups[1].Value.Trim(); // e.g., "ci0001" 
        //                    if (!string.IsNullOrEmpty(empCode))
        //                    {
        //                        emailList.Add(empCode + "@axisbank.com");
        //                        // emailList.Add(empCode);
        //                    }
        //                }
        //            }

        //            // Prepare the email
        //            message.From = new MailAddress(fromEmail);
        //            message.Subject = "New Query Sent for Approval";
        //            message.IsBodyHtml = true;

        //            message.Body = $@"Dear Approver,<br/><br/>
        //        At {DateTime.Now}, {Employeecode} raised a new query (Query ID: {q_id}) request from Server IP {IPAddressId}, which needed to be processed in the database {DatabaseName}.<br/><br/>
        //        Please review it and take the appropriate action.<br/><br/>
        //        Please enter your login credentials in the URL mentioned below.<br/><br/>
        //        Application URL: <a href='https://dbupdate.axisb.com/'>[Dbupdate]</a><br/><br/>
        //        Regards,<br/>
        //        {Employeecode}";

        //            // message.To.Add(new MailAddress(EMAILADDRESS));

        //            foreach (string email in emailList)
        //            {
        //                message.To.Add(new MailAddress(email));
        //            }



        //            try
        //            {
        //                smtp.Send(message);
        //                smtp.Dispose();
        //                // Log success (no error message)
        //                int resultmail = _IDBConfig.SaveEmailAuditData(Convert.ToString(Session["UserId"]), IPAddressId, DatabaseName, "N/A", "User", DateTime.Now, "EMAIL", "Email sent successfully", null, q_id);
        //            }
        //            catch (Exception ex)
        //            {
        //                // Log email sending failure
        //                int resultmail = _IDBConfig.SaveEmailAuditData(Convert.ToString(Session["UserId"]), IPAddressId, DatabaseName, "N/A", "User", DateTime.Now, "EMAIL", "Email sending failed", ex.Message, q_id);
        //            }
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        throw;// Handle general failure
        //    }
        //}
        //public void SendEmail_Chnagemanger(int q_id, string managerId)
        //{
        //    try
        //    {
        //        // Set security protocol
        //        System.Net.ServicePointManager.SecurityProtocol =
        //            SecurityProtocolType.Tls |
        //            SecurityProtocolType.Tls11 |
        //            SecurityProtocolType.Tls12;

        //        // Declaring Mail Variables
        //        string fromEmail = ConfigurationManager.AppSettings.Get("FromEmailID");
        //        string fromEmailPassword = ConfigurationManager.AppSettings.Get("EmailPassword");
        //        int SMTPPort = Convert.ToInt32(ConfigurationManager.AppSettings.Get("SMTPPort"));
        //        string Host = ConfigurationManager.AppSettings.Get("Host");

        //        SmtpClient smtp = new SmtpClient(Host, SMTPPort)
        //        {

        //            Credentials = new NetworkCredential(fromEmail, fromEmailPassword),
        //            EnableSsl = false,
        //            DeliveryMethod = SmtpDeliveryMethod.Network

        //        };


        //        MailMessage message = new MailMessage();
        //        string oracleConnectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

        //        using (OracleConnection oracleCon = new OracleConnection(oracleConnectionString))
        //        {
        //            oracleCon.Open();



        //            string IPAddressId = Convert.ToString(Session["IPAddressId"]);
        //            string DatabaseName = Convert.ToString(Session["DatabaseName"]);
        //            string Employeecode = Convert.ToString(Session["Employeecode"]);
        //            string ReportingManager = managerId;
        //            ///string ReportingManager = "(TP00026877), (TP00211277), (TP000024336)";

        //            List<string> emailList = new List<string>();
        //            if (!string.IsNullOrEmpty(ReportingManager))
        //            { // Extract everything inside ( )
        //                MatchCollection matches = Regex.Matches(ReportingManager, @"\(([^)]+)\)");
        //                foreach (System.Text.RegularExpressions.Match match in matches)
        //                {
        //                    string empCode = match.Groups[1].Value.Trim(); // e.g., "ci0001" 
        //                    if (!string.IsNullOrEmpty(empCode))
        //                    {
        //                        emailList.Add(empCode + "@axisbank.com");
        //                        // emailList.Add(empCode);
        //                    }
        //                }
        //            }

        //            // Prepare the email
        //            message.From = new MailAddress(fromEmail);
        //            message.Subject = "New Query Sent for Approval";
        //            message.IsBodyHtml = true;

        //            message.Body = $@"Dear Approver,<br/><br/>
        //        At {DateTime.Now}, {Employeecode} raised a new query (Query ID: {q_id}) request from Server IP {IPAddressId}, which needed to be processed in the database {DatabaseName}.<br/><br/>
        //        Please review it and take the appropriate action.<br/><br/>
        //        Please enter your login credentials in the URL mentioned below.<br/><br/>
        //        Application URL: <a href='https://dbupdate.axisb.com/'>[Dbupdate]</a><br/><br/>
        //        Regards,<br/>
        //        {Employeecode}";

        //            // message.To.Add(new MailAddress(EMAILADDRESS));

        //            foreach (string email in emailList)
        //            {
        //                message.To.Add(new MailAddress(email));
        //            }



        //            try
        //            {
        //                smtp.Send(message);
        //                smtp.Dispose();
        //                // Log success (no error message)
        //                int resultmail = _IDBConfig.SaveEmailAuditData(Convert.ToString(Session["UserId"]), IPAddressId, DatabaseName, "N/A", "User", DateTime.Now, "EMAIL", "Email sent successfully", null, q_id);
        //            }
        //            catch (Exception ex)
        //            {
        //                // Log email sending failure
        //                int resultmail = _IDBConfig.SaveEmailAuditData(Convert.ToString(Session["UserId"]), IPAddressId, DatabaseName, "N/A", "User", DateTime.Now, "EMAIL", "Email sending failed", ex.Message, q_id);
        //            }
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        throw;// Handle general failure
        //    }
        //}



        ////[HttpPost]
        ////[RoleAuthorize("User")]

        ////public ActionResult IndexOracle(string query2, string queryId, string FILEID)
        ////{
        ////    string controllerName = this.GetType().Name;
        ////    string methodName = MethodBase.GetCurrentMethod().Name;

        ////    try
        ////    {
        ////        ViewBag.Query2 = FILEID;

        ////        if (!string.IsNullOrEmpty(query2))
        ////        {
        ////            ViewBag.Status = HttpUtility.UrlDecode(query2).Trim();
        ////        }
        ////        else
        ////        {
        ////            TempData["QueryId"] = "Invalid Query ID";
        ////        }

        ////        if (!string.IsNullOrEmpty(queryId))
        ////        {
        ////            ViewBag.Status = HttpUtility.UrlDecode(query2).Trim();
        ////        }
        ////        else
        ////        {
        ////            TempData["QueryId"] = "Invalid Query ID";
        ////        }

        ////        string decodedQueryId = HttpUtility.UrlDecode(queryId);
        ////        int queryIdInt;

        ////        if (int.TryParse(decodedQueryId, out queryIdInt))
        ////        {
        ////            // Fetch data from Oracle database
        ////            var data = FetchDataFromDatabaseOracle(queryIdInt);
        ////            ViewBag.Query1 = data.Query;
        ////            ViewBag.Command_type = data.Command_Type;
        ////            ViewBag.queryId = data.Q_ID;
        ////            ViewBag.TICKETID = data.TICKETID;


        ////            TempData["QueryId"] = decodedQueryId;
        ////        }
        ////        else
        ////        {
        ////            ViewBag.Status = "No status provided";
        ////        }

        ////        return View();
        ////    }
        ////    catch (Exception ex)
        ////    {
        ////        // Log the error
        ////        Logger.LogErrorForModel(controllerName, methodName, ex);

        ////        // Handle the error gracefully
        ////        ViewBag.ErrorMessage = "An error occurred while processing your request.";
        ////        return View("   "); // You can replace "Error" with a specific error view
        ////    }
        ////}



        //[HttpPost]
        //[RoleAuthorize("User")]

        //public ActionResult UploadOracle(string query2, string queryId, string FILEID)
        //{
        //    string controllerName = this.GetType().Name;
        //    string methodName = MethodBase.GetCurrentMethod().Name;

        //    try
        //    {
        //        ViewBag.Query2 = query2;
        //        ViewBag.QueryId = queryId;
        //        ViewBag.FILEID = FILEID;

        //        return View();
        //    }
        //    catch (Exception ex)
        //    {
        //        // Log the error
        //        Logger.LogErrorForModel(controllerName, methodName, ex);

        //        // Handle the error gracefully
        //        ViewBag.ErrorMessage = "An error occurred while processing your request.";
        //        return View("Error"); // You can replace "Error" with a specific error view
        //    }
        //}




        //========API======================



        //New Added 


        [RoleAuthorize("User")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult GetQueryHistoryDetailsV2(int queryId)
        {
            string controllerName = this.GetType().Name;

            string methodName =
                MethodBase.GetCurrentMethod().Name;

            try
            {
                if (Session["EmployeeCode"] == null)
                {
                    return Json(new
                    {
                        success = false,
                        statuss = "SessionExpired",
                        message = "Your session has expired."
                    });
                }

                if (queryId <= 0)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Invalid Query ID."
                    });
                }


                /*
                 * SECURITY PREREQUISITE:
                 *
                 * GetQueryDetailsOracle must perform an
                 * employee-level Q_ID authorization check
                 * inside its method or data-access logic.
                 *
                 * MVC action filters are not executed
                 * by this direct C# method call.
                 */


                JsonResult existingResult =
                    GetQueryDetailsOracle(queryId);


                if (existingResult == null ||
                    existingResult.Data == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Query details not found."
                    });
                }


                // Convert existing anonymous response to JObject.

                JObject details =
                    existingResult.Data is string
                    ? JObject.Parse(
                        existingResult.Data.ToString())
                    : JObject.FromObject(
                        existingResult.Data);


                if (Convert.ToString(details["statuss"])
                    == "SessionExpired")
                {
                    return Json(new
                    {
                        success = false,
                        statuss = "SessionExpired",
                        message = "Your session has expired."
                    });
                }


                string fullQuery =
                    Convert.ToString(details["query"]);

                string queryReason =
                    Convert.ToString(details["query_reason"]);

                string errorMessage =
                    Convert.ToString(details["errormessage"]);


                if (string.IsNullOrWhiteSpace(fullQuery))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Query text is not available."
                    });
                }


                // Reuse your existing SQL splitting method.

                var splitQueries = SplitQueries(fullQuery);


                var queryList = splitQueries

                    .Where(query =>
                        !string.IsNullOrWhiteSpace(query))

                    .Select((query, index) => new
                    {
                        QUERY_ID =
                            queryId + "-" + (index + 1),

                        QUERY_NO = index + 1,

                        QUERY = query.Trim(),

                        // Individual reasons are not yet tracked.
                        QUERY_REASON = (string)null,

                        // Individual statuses are not yet tracked.
                        STATUS = (string)null,

                        FILEID = (string)null
                    })

                    .ToList();


                var result = Json(new
                {
                    success = true,

                    Q_ID = queryId,

                    TOTAL_QUERIES = queryList.Count,

                    QUERY_REASON = queryReason,

                    ERROR_MESSAGE = errorMessage,

                    queries = queryList

                }, JsonRequestBehavior.DenyGet);


                result.MaxJsonLength = Int32.MaxValue;

                return result;
            }
            catch (Exception ex)
            {
                Logger.LogErrorForModel(
                    controllerName,
                    methodName,
                    ex
                );

                return Json(new
                {
                    success = false,
                    message = "Unable to retrieve query details."
                });
            }
        }



    }

}