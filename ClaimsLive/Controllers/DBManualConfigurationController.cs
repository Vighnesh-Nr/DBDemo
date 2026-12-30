using Concrete;
using Google.Protobuf.WellKnownTypes;
using gudusoft.gsqlparser;
using gudusoft.gsqlparser.nodes;
using gudusoft.gsqlparser.stmt;
using Interfaces;
using MathNet.Numerics;
using MathNet.Numerics.Distributions;
using MathNet.Numerics.LinearAlgebra.Factorization;
//using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.FileSystemGlobbing;
using Models;
using MongoDB.Driver;
using Mysqlx.Crud;
using Mysqlx.Cursor;
using Mysqlx.Datatypes;
using Newtonsoft.Json;
using Npgsql;
using NPOI.HPSF;
using NPOI.HSSF.UserModel;  // For .xls files
using NPOI.OpenXmlFormats.Wordprocessing;
using NPOI.SS.Formula.Functions;
using NPOI.SS.UserModel;
using NPOI.XSSF.Streaming;
using NPOI.XSSF.Streaming.Values;
using NPOI.XSSF.UserModel;  // For .xlsx files
using OfficeOpenXml;
using OfficeOpenXml.FormulaParsing.FormulaExpressions;
using Oracle.ManagedDataAccess.Client;
using Org.BouncyCastle.Utilities.Collections;
using Org.BouncyCastle.Utilities.Net;
using SkiaSharp;
using Sustainsys.Saml2.Metadata;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Entity.Core.Common.CommandTrees.ExpressionBuilder;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Net.NetworkInformation;
using System.Net.PeerToPeer;
using System.Reflection;
using System.Reflection.Metadata;
using System.Security.Cryptography;
using System.Security.Policy;
using System.ServiceProcess;
using System.Text;
using System.Text.RegularExpressions;
using System.Transactions;
using System.Web;
using System.Web.Mvc;
using System.Web.Services.Description;
using System.Web.UI.WebControls.WebParts;
using System.Web.UI.WebControls;
using System.Windows.Input;
using System.Xml.Linq;
using static Microsoft.AspNetCore.Razor.Language.TagHelperMetadata;
using static NPOI.HSSF.Util.HSSFColor;
using static System.Net.Mime.MediaTypeNames;
using static System.Web.Razor.Parser.SyntaxConstants;


namespace ClaimsLive.Controllers
{
    public class DBManualConfigurationController : Controller
    {
        private IDBConfiguration _IDBConfig = new DBConfigurationConcrete();
        private IHome _IHome = new HomeConcrete();



        //============================        old controller 
        //============================  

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


        public class SqlServerTransactionManager : IDisposable
        {
            private SqlConnection _connection;
            private SqlTransaction _transaction;
            private readonly string _connectionString;

            public SqlServerTransactionManager(string connectionString)
            {
                _connectionString = connectionString;
            }

            public void StartTransaction()
            {
                if (_connection == null)
                {
                    _connection = new SqlConnection(_connectionString);
                    _connection.Open();
                }

                if (_transaction == null)
                {
                    _transaction = _connection.BeginTransaction();
                }
            }

            public SqlConnection Connection
            {
                get { return _connection; }
            }

            public SqlTransaction Transaction
            {
                get { return _transaction; }
            }

            public void CommitTransaction()
            {
                if (_transaction != null)
                {
                    _transaction.Commit();
                }
            }

            public void RollbackTransaction()
            {
                if (_transaction != null)
                {
                    _transaction.Rollback();
                }
            }

            public void Dispose()
            {
                if (_transaction != null)
                {
                    _transaction.Dispose();
                    _transaction = null;
                }

                if (_connection != null)
                {
                    if (_connection.State != ConnectionState.Closed)
                        _connection.Close();

                    _connection.Dispose();
                    _connection = null;
                }
            }
        }


        public class PostgreSqlTransactionManager : IDisposable
        {
            private NpgsqlConnection _connection;
            private NpgsqlTransaction _transaction;
            private readonly string _connectionString;

            public PostgreSqlTransactionManager(string connectionString)
            {
                _connectionString = connectionString;
            }

            public void StartTransaction()
            {
                if (_connection == null)
                {
                    _connection = new NpgsqlConnection(_connectionString);
                    _connection.Open();
                }

                if (_transaction == null)
                {
                    _transaction = _connection.BeginTransaction();
                }
            }

            public NpgsqlConnection Connection
            {
                get { return _connection; }
            }

            public NpgsqlTransaction Transaction
            {
                get { return _transaction; }
            }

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
                    _transaction = null;
                }

                if (_connection != null)
                {
                    if (_connection.State != ConnectionState.Closed)
                    {
                        _connection.Close();
                    }

                    _connection.Dispose();
                    _connection = null;
                }
            }
        }





        //============================        old controller



        [RoleAuthorize("User")]
        [HttpGet]
        public ActionResult IndexoracleManual()
        {
          
            ViewBag.ShowPopup = false;
            ViewBag.ShowBanner = false;
            ViewBag.IsDownTime = false;

            // 👑 Admin bypass
           
                if (DownTimeHelper.IsWarningNow())
                {
                    ViewBag.ShowPopup = true;
                    ViewBag.ShowBanner = true;
                return View(); // redirect
                }

                if (DownTimeHelper.IsDownTime())
                {
                    ViewBag.IsDownTime = true;
                return View(); // ❌ no redirect
                }
            

            return View(); // ❌ no redirect
        }





        ////------------------------------------------------------------User View--------------------------------------------------------------------------------------


        //[RoleAuthorize("NONACTION")]
        //[HttpGet]
        //public ActionResult Listoracle()
        //{
        //    if (Session["EmployeeCode"] == null)
        //    {
        //        return RedirectToAction("LoggedOut", new { status = "SESSION_EXPIRED" });
        //    }
        //    Session["QueryLogs"] = null;
        //    Session["TransactionManager"] = null;
        //    return View();
        //}




        ////------------------------------------------------------------User Allocation --------------------------------------------------------------------------------------

        //[HttpGet]
        //[RoleAuthorize("NONACTION")]
        //public JsonResult BindOracle()
        //{
        //    string controllerName = this.GetType().Name;
        //    string methodName = MethodBase.GetCurrentMethod().Name;
        //    try
        //    {
        //        if (Session["IPAddressId"] == null || Session["DatabaseName"] == null || Session["Employeecode"] == null || Session["DatabaseLanguage"] == null)
        //        {
        //            return Json(new
        //            {
        //                statuss = "SessionExpired",
        //                message = "Your session has expired. Please login again."
        //            }, JsonRequestBehavior.AllowGet);
        //        }


        //        else
        //        {
        //            string databaseLanguage = Convert.ToString(Session["DatabaseLanguage"]);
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
        //            DataTable res = _IDBConfig.BindGridOracle(
        //                Convert.ToString(Session["IPAddressId"]),
        //                Convert.ToString(Session["DatabaseName"]),
        //                Convert.ToString(Session["EmployeeCode"]),
        //                databaseLanguage,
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





        //            List<string[]> _ListColumn = new List<string[]>();

        //            foreach (DataColumn col in res.Columns)
        //            {
        //                _ListColumn.Add(new string[]
        //                {
        //            col.ColumnName,
        //            col.DataType.Name
        //                });
        //            }

        //            var list = JsonConvert.SerializeObject(_ListColumn,
        //                Formatting.None,
        //                new JsonSerializerSettings()
        //                {
        //                    ReferenceLoopHandling = ReferenceLoopHandling.Ignore
        //                });

        //            var jsonResult = Json(list, JsonRequestBehavior.AllowGet);
        //            jsonResult.MaxJsonLength = int.MaxValue;
        //            return jsonResult;
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        // Log the error
        //        Logger.LogErrorForModel(controllerName, methodName, ex);
        //        // Consider logging the exception
        //        // Example: Logger.LogError(ex.ToString());
        //        throw; // Re-throw the exception after logging
        //    }
        //}

        //[HttpPost]
        //[RoleAuthorize("NONACTION")]
        //public JsonResult BindGridOracle()
        //{
        //    try
        //    {
        //        string search = Request.Form["search[value]"] ?? "";

        //        int draw = Convert.ToInt32(Request.Form["draw"] ?? "1");
        //        int startRec = Convert.ToInt32(Request.Form["start"] ?? "0");
        //        int pageSize = Convert.ToInt32(Request.Form["length"] ?? "10");

        //        string orderColumn = Request.Form["order[0][column]"] ?? "0";
        //        string orderDir = Request.Form["order[0][dir]"] ?? "Desc";

        //        // Optional: Check for invalid session early
        //        if (Session["IPAddressId"] == null ||
        //         Session["DatabaseName"] == null ||
        //         Session["EmployeeCode"] == null ||
        //         Session["DatabaseLanguage"] == null)
        //        {
        //            return Json(new { statuss = "SessionExpired" }, JsonRequestBehavior.AllowGet);
        //        }

        //        string databaseLanguage = Convert.ToString(Session["DatabaseLanguage"]);

        //        string sortColumn = Request.Form[$"columns[{orderColumn}][data]"];
        //        int totalRecords;
        //        int filteredRecords;
        //        // Optimized call to fetch paged data from Oracle
        //        DataTable dt = _IDBConfig.BindGridOracle(
        //             Convert.ToString(Session["IPAddressId"]),
        //             Convert.ToString(Session["DatabaseName"]),
        //             Convert.ToString(Session["EmployeeCode"]),
        //             databaseLanguage,
        //             search,
        //             sortColumn,
        //             orderDir,
        //             startRec,
        //             pageSize,
        //             out totalRecords,
        //             out filteredRecords
        //         );



        //        // Show SID only for DatabaseLanguage = 1
        //        string dbLanguage = Convert.ToString(Session["DatabaseLanguage"]);

        //        if (dbLanguage != "1" && dt.Columns.Contains("SID"))
        //        {
        //            dt.Columns.Remove("SID");
        //        }
        //        // Serialize as list of dictionaries for dynamic column binding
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
        //        //Logger.LogError("DBConfiguration", "BindGridOracle", ex);
        //        throw;
        //    }
        //}



        ////------------------------------------------------------------User Audit--------------------------------------------------------------------------------------

        //[RoleAuthorize("NONACTION")]
        //[HttpGet]
        //public JsonResult BindAuditOracle()
        //{
        //    string controllerName = this.GetType().Name;
        //    string methodName = MethodBase.GetCurrentMethod().Name;
        //    try
        //    {
        //        if (Session["IPAddressId"] == null ||
        //         Session["DatabaseName"] == null ||
        //         Session["EmployeeCode"] == null ||
        //         Session["DatabaseLanguage"] == null)
        //        {
        //            return Json(new { statuss = "SessionExpired" }, JsonRequestBehavior.AllowGet);
        //        }
        //        else
        //        {
        //            // Fetch audit data from the database based on employee code
        //            //DataTable res = _IDBConfig.BindAuditOracle(Convert.ToString(Session["IPAddressId"]), Convert.ToString(Session["DatabaseName"]), Convert.ToString(Session["EmployeeCode"]));

        //            string databaseLanguage = Convert.ToString(Session["DatabaseLanguage"]);
        //            string search = Request.Form["search[value]"] ?? "";

        //            int draw = Convert.ToInt32(Request.Form["draw"] ?? "1");
        //            int startRec = Convert.ToInt32(Request.Form["start"] ?? "0");
        //            int pageSize = Convert.ToInt32(Request.Form["length"] ?? "10");

        //            string orderColumn = Request.Form["order[0][column]"] ?? "0";
        //            string orderDir = Request.Form["order[0][dir]"] ?? "Desc";

        //            // Optional: Check for invalid session early
        //            if (Session["IPAddressId"] == null || Session["DatabaseName"] == null || Session["EmployeeCode"] == null)
        //            {
        //                return Json(new { statuss = "SessionExpired" }, JsonRequestBehavior.AllowGet);
        //            }

        //            string sortColumn = Request.Form[$"columns[{orderColumn}][data]"];
        //            int totalRecords;
        //            int filteredRecords;


        //            DataTable res = _IDBConfig.BindAuditOracle(
        //                Convert.ToString(Session["IPAddressId"]),
        //                Convert.ToString(Session["DatabaseName"]),
        //                Convert.ToString(Session["EmployeeCode"]),
        //                databaseLanguage,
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



        //[RoleAuthorize("NONACTION")]
        //[HttpPost]
        //public JsonResult BindGridviewAuditOracle()
        //{
        //    string controllerName = this.GetType().Name;
        //    string methodName = MethodBase.GetCurrentMethod().Name;
        //    try
        //    {

        //        string search = Request.Form["search[value]"] ?? "";

        //        int draw = Convert.ToInt32(Request.Form["draw"] ?? "1");
        //        int startRec = Convert.ToInt32(Request.Form["start"] ?? "0");
        //        int pageSize = Convert.ToInt32(Request.Form["length"] ?? "10");

        //        string orderColumn = Request.Form["order[0][column]"] ?? "0";
        //        string orderDir = Request.Form["order[0][dir]"] ?? "Desc";


        //        string sortColumn = Request.Form[$"columns[{orderColumn}][data]"];
        //        int totalRecords;
        //        int filteredRecords;



        //        string databaseLanguage = Convert.ToString(Session["DatabaseLanguage"]);
        //        DataTable dt = _IDBConfig.BindAuditOracle(
        //                Convert.ToString(Session["IPAddressId"]),
        //                Convert.ToString(Session["DatabaseName"]),
        //                Convert.ToString(Session["EmployeeCode"]),
        //                databaseLanguage,
        //                search,
        //                sortColumn,
        //                orderDir,
        //                startRec,
        //                pageSize,
        //                out totalRecords,
        //                out filteredRecords
        //            );



        //        // Show SID only for DatabaseLanguage = 1
        //        string dbLanguage = Convert.ToString(Session["DatabaseLanguage"]);

        //        if (dbLanguage != "1" && dt.Columns.Contains("SID"))
        //        {
        //            dt.Columns.Remove("SID");
        //        }








        //        // Total records in the DataTable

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




        ////------------------------------------------------------------user view Query_History-------------------------------------------------------------------------------------


        //[RoleAuthorize("NONACTION")]
        //[HttpGet]
        //public ActionResult Query_History()
        //{


        //    if (Session["EmployeeCode"] == null)
        //    {
        //        return RedirectToAction("LoggedOut", new { status = "SESSION_EXPIRED" });
        //    }

        //    //  ViewBag.IsDownTime = DownTimeHelper.IsDownTime();
        //    BindQuery_History();
        //    return View();
        //}


        //[RoleAuthorize("NONACTION")]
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


        //[HttpPost]
        //[ValidateAntiForgeryToken]
        ////[RoleAuthorize("NONACTION")]
        //public JsonResult InsertQueryOracle(string QueryText, string Command_Type, string queryreason, string TicketInput)
        //{
        //    string controllerName = GetType().Name;
        //    string methodName = MethodBase.GetCurrentMethod().Name;

        //    // Trim Inputs
        //    QueryText = (QueryText ?? string.Empty).Trim();
        //    Command_Type = (Command_Type ?? string.Empty).Trim().ToUpperInvariant();
        //    queryreason = (queryreason ?? string.Empty).Trim();
        //    TicketInput = (TicketInput ?? string.Empty).Trim();

        //    // Required Validation
        //    if (string.IsNullOrWhiteSpace(QueryText) ||
        //        string.IsNullOrWhiteSpace(Command_Type) ||
        //        string.IsNullOrWhiteSpace(queryreason))
        //    {
        //        return Json(new
        //        {
        //            statuss = "Error",
        //            message = "Required fields are missing."
        //        });
        //    }

        //    // Session Validation
        //    if (Session["IPAddressId"] == null ||
        //        Session["DatabaseName"] == null ||
        //        Session["Employeecode"] == null ||
        //        Session["DatabaseLanguage"] == null)
        //    {
        //        return Json(new
        //        {
        //            statuss = "SessionExpired",
        //            message = "Your session has expired. Please login again."
        //        }, JsonRequestBehavior.AllowGet);
        //    }

        //    string dbLanguageId = Session["DatabaseLanguage"].ToString();

        //    // Oracle SID Validation
        //    if (dbLanguageId == "1" && Session["SID"] == null)
        //    {
        //        return Json(new
        //        {
        //            statuss = "SessionExpired",
        //            message = "Oracle SID not found. Please reconnect and try again."
        //        }, JsonRequestBehavior.AllowGet);
        //    }



        //    if (queryreason.Length > 500)
        //    {
        //        return Json(new
        //        {
        //            statuss = "Error",
        //            message = "Query reason cannot exceed 500 characters."
        //        });
        //    }

        //    if (TicketInput.Length > 50)
        //    {
        //        return Json(new
        //        {
        //            statuss = "Error",
        //            message = "Invalid Ticket ID."
        //        });
        //    }

        //    // Ticket Validation
        //    if (string.IsNullOrWhiteSpace(TicketInput))
        //    {
        //        return Json(new
        //        {
        //            statuss = "Error",
        //            message = "Ticket number is required."
        //        });
        //    }

        //    if (!Regex.IsMatch(TicketInput, @"^\d+$"))
        //    {
        //        return Json(new
        //        {
        //            statuss = "Error",
        //            message = "Ticket ID must contain only numbers."
        //        });
        //    }

        //    // Security Validation
        //    if (ContainsMaliciousInput(QueryText) ||
        //        ContainsMaliciousInput(queryreason) ||
        //        ContainsMaliciousInput(TicketInput))
        //    {
        //        return Json(new
        //        {
        //            statuss = "Error",
        //            message = "Potentially dangerous input detected."
        //        }, JsonRequestBehavior.AllowGet);
        //    }

        //    if (!IsSafeInput(queryreason) || !IsSafeInput(TicketInput))
        //    {
        //        return Json(new
        //        {
        //            statuss = "Error",
        //            message = "Malicious input blocked."
        //        });
        //    }

        //    // Command Type Validation
        //    if (Command_Type != "DML" && Command_Type != "SELECT")
        //    {
        //        return Json(new
        //        {
        //            statuss = "Error",
        //            message = "Only DML and SELECT query types are allowed."
        //        });
        //    }

        //    // SQL Validation
        //    if (Command_Type == "DML")
        //    {
        //        if (!(QueryText.StartsWith("INSERT", StringComparison.OrdinalIgnoreCase) ||
        //              QueryText.StartsWith("UPDATE", StringComparison.OrdinalIgnoreCase) ||
        //              QueryText.StartsWith("DELETE", StringComparison.OrdinalIgnoreCase)))
        //        {
        //            return Json(new
        //            {
        //                statuss = "Error",
        //                message = "Only INSERT, UPDATE and DELETE statements are allowed."
        //            });
        //        }
        //    }


        //    try
        //    {
        //        string sid = dbLanguageId == "1"
        //            ? Session["SID"]?.ToString()
        //                        : string.Empty;


        //        int result = _IDBConfig.InsertQueryOracle(
        //            Session["IPAddressId"].ToString(),
        //            Session["DatabaseName"].ToString(),
        //            Session["Employeecode"].ToString(),
        //            dbLanguageId,
        //            "P",
        //            QueryText,
        //            Command_Type,
        //            queryreason,
        //            TicketInput,
        //            sid
        //        );

        //        if (result == -1)
        //        {
        //            return Json(new
        //            {
        //                statuss = "Error",
        //                message = "This Ticket ID has already been raised."
        //            }, JsonRequestBehavior.AllowGet);
        //        }

        //        if (result > 0)
        //        {
        //            return Json(new
        //            {
        //                statuss = "Success",
        //                message = "Query submitted successfully."
        //            }, JsonRequestBehavior.AllowGet);
        //        }

        //        return Json(new
        //        {
        //            statuss = "Failure",
        //            message = "Unable to submit the query. Please try again."
        //        }, JsonRequestBehavior.AllowGet);
        //    }
        //    catch (Exception ex)
        //    {
        //        Logger.LogErrorForModel(controllerName, methodName, ex);

        //        return Json(new
        //        {
        //            statuss = "Error",
        //            message = "An unexpected error occurred. Please contact the administrator."
        //        }, JsonRequestBehavior.AllowGet);
        //    }
        //}
        //------------------------------------------------------------New Query Raise--------------------------------------------------------------------------------------



        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult InsertQueryOracle(List<Oracle_QueryAllocation> queryList,string Command_Type,string TicketInput)
        {
            string controllerName = GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            try
            {
                // ==========================================
                // 1. NORMALIZE INPUTS
                // ==========================================

                Command_Type = (Command_Type ?? string.Empty) .Trim().ToUpperInvariant();

                TicketInput = (TicketInput ?? string.Empty).Trim();

                // ==========================================
                // 2. REQUIRED FIELD VALIDATION
                // ==========================================

                if (queryList == null || queryList.Count == 0 ||string.IsNullOrWhiteSpace(Command_Type))
                {
                    return Json(new
                    {
                        statuss = "Error",
                        message = "Required fields are missing."
                    });
                }

                // ==========================================
                // 3. SESSION VALIDATION
                // ==========================================

                if (Session["IPAddressId"] == null ||
                    Session["DatabaseName"] == null ||
                    Session["Employeecode"] == null ||
                    Session["DatabaseLanguage"] == null)
                {
                    return Json(new
                    {
                        statuss = "SessionExpired",
                        message = "Your session has expired. Please login again."
                    });
                }

                string ipAddressId = Session["IPAddressId"].ToString();

                string databaseName = Session["DatabaseName"].ToString();

                string employeeCode = Session["Employeecode"].ToString();

                string dbLanguageId = Session["DatabaseLanguage"].ToString();

                // ==========================================
                // 4. ORACLE SID VALIDATION
                // ==========================================

                if (dbLanguageId == "1" && Session["SID"] == null)
                {
                    return Json(new
                    {
                        statuss = "SessionExpired",
                        message = "Oracle SID not found. Please reconnect and try again."
                    });
                }

                string sid = dbLanguageId == "1" ? Session["SID"].ToString(): string.Empty;

                // ==========================================
                // 5. TICKET VALIDATION
                // ==========================================

                if (string.IsNullOrWhiteSpace(TicketInput))
                {
                    return Json(new
                    {
                        statuss = "Error",
                        message = "Ticket ID is required."
                    });
                }

                if (TicketInput.Length > 10 ||!Regex.IsMatch(TicketInput, @"^[0-9]+$"))
                {
                    return Json(new
                    {
                        statuss = "Error",
                        message = "Invalid Ticket ID."
                    });
                }

                if (ContainsMaliciousInput(TicketInput) ||!IsSafeInput(TicketInput))
                {
                    return Json(new
                    {
                        statuss = "Error",
                        message = "Invalid Ticket ID."
                    });
                }

                // ==========================================
                // 6. COMMAND TYPE VALIDATION
                // ==========================================

                if (Command_Type != "DML")
                {
                    return Json(new
                    {
                        statuss = "Error",
                        message = "Only DML query types are allowed."
                    });
                }

                // ==========================================
                // 7. VALIDATE EVERY QUERY GROUP
                // ==========================================

                for (int i = 0; i < queryList.Count; i++)
                {
                    Oracle_QueryAllocation item = queryList[i];

                    if (item == null)
                    {
                        return Json(new
                        {
                            statuss = "Error",
                            message = "Invalid Query " + (i + 1)
                        });
                    }

                    item.QueryNo = i + 1;

                    item.QueryText =
                        (item.QueryText ?? string.Empty).Trim();

                    item.QueryReason =
                        (item.QueryReason ?? string.Empty).Trim();

                    string currentQuery = item.QueryText;

                    string currentReason = item.QueryReason;

                    // Query and Reason validation
                    if (string.IsNullOrWhiteSpace(currentQuery) || string.IsNullOrWhiteSpace(currentReason))
                    {
                        return Json(new
                        {
                            statuss = "Error",
                            message = "Please enter query and reason for Query "
                                      + (i + 1) + "."
                        });
                    }

                    // Query Reason Length Validation
                    if (currentReason.Length > 500)
                    {
                        return Json(new
                        {
                            statuss = "Error",
                            message = "Query reason cannot exceed 500 characters. Query "
                                      + (i + 1)
                        });
                    }

                    // Security Validation
                    if (ContainsMaliciousInput(currentQuery) || ContainsMaliciousInput(currentReason))
                    {
                        return Json(new
                        {
                            statuss = "Error",
                            message = "Potentially dangerous input detected in Query "
                                      + (i + 1)
                        });
                    }

                    if (!IsSafeInput(currentReason))
                    {
                        return Json(new
                        {
                            statuss = "Error",
                            message = "Malicious input blocked in Query "
                                      + (i + 1)
                        });
                    }

                    // ======================================
                    // VALIDATE EVERY SQL STATEMENT
                    // ======================================

                    var individualQueries =  SplitQueries(currentQuery);

                    int statementNo = 0;

                    foreach (string statement in individualQueries)
                    {
                        if (string.IsNullOrWhiteSpace(statement))
                        {
                            continue;
                        }

                        statementNo++;

                        string sql = statement.Trim();

                        // Validate DML command
                        if (!Regex.IsMatch( sql,  @"^(INSERT|UPDATE|DELETE)\b", RegexOptions.IgnoreCase))
                        {
                            return Json(new
                            {
                                statuss = "Error",
                                message = "Only INSERT, UPDATE and DELETE are allowed."
                                          + " Query " + (i + 1)
                                          + ", Statement " + statementNo
                            });
                        }

                        if (IsStandaloneSelectQuery(sql) ||
                            !IsValidDMLQuery(sql))
                        {
                            return Json(new
                            {
                                statuss = "Error",
                                message = "Invalid DML statement in Query "
                                          + (i + 1)
                                          + ", Statement "
                                          + statementNo
                            });
                        }
                    }

                    if (statementNo == 0)
                    {
                        return Json(new
                        {
                            statuss = "Error",
                            message = "No valid SQL statements found in Query "
                                      + (i + 1)
                        });
                    }
                }

                // ==========================================
                // 8. DATABASE AND TABLE AUTHORIZATION
                // ==========================================

                // Integrate your existing server-side
                // database and table allocation validation.
                //
                // All query groups must be authorized
                // before inserting any records.



                // ==========================================
                // 9. INSERT COMPLETE QUERY LIST
                // ==========================================

                int latestRecordId = _IDBConfig.InsertQueryOracle(ipAddressId,
                    databaseName,
                    employeeCode,

                    dbLanguageId,

                    "P",

                    queryList,

                    Command_Type,

                    TicketInput,

                    sid

                );

                // ==========================================
                // 10. VALIDATE DATABASE RESPONSE
                // ==========================================

                if (latestRecordId == -1)
                {
                    return Json(new
                    {
                        statuss = "Error",
                        message = "This Ticket ID has already been raised."
                    });
                }

                if (latestRecordId == -2)
                {
                    return Json(new
                    {
                        statuss = "Failed",
                        message = "Employee and reporting manager cannot be same."
                    });
                }

                if (latestRecordId <= 0)
                {
                    return Json(new
                    {
                        statuss = "Failure",
                        message = "Unable to submit queries."
                    });
                }

                // ==========================================
                // 11. SUCCESS RESPONSE
                // ==========================================

                return Json(new
                {
                    statuss = "Success",

                    message = queryList.Count +
                              " queries submitted successfully.",

                    recordId = latestRecordId,

                    totalQueries = queryList.Count
                });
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
                    statuss = "Error",
                    message = "An unexpected error occurred. Please contact the administrator."
                });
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


        //------------------------------------------------------------ValidateOracleQuery--------------------------------------------------------------------------------------

        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public JsonResult ValidateOracleQuery(string queryText)
        //{
        //    var errors = new List<string>();

        //    try
        //    {
        //        // Session Validation
        //        if (Session["Employeecode"] == null)
        //        {
        //            return Json(new
        //            {
        //                status = false,
        //                sessionExpired = true,
        //                errors = new[] { "Session expired." }
        //            });
        //        }

        //        // Required Validation
        //        if (string.IsNullOrWhiteSpace(queryText))
        //        {
        //            errors.Add("Query cannot be empty.");
        //            return Json(new { status = false, errors });
        //        }

        //        queryText = queryText.Trim();


        //        var individualQueries = SplitQueries(queryText);

        //        string[] disallowedCommands =
        //        {
        //    "COMMIT",
        //    "ROLLBACK"
        //};

        //        foreach (string query in individualQueries)
        //        {
        //            string trimmedStatement = query.Trim().ToUpperInvariant();

        //            if (string.IsNullOrWhiteSpace(trimmedStatement))
        //                continue;

        //            // Block COMMIT / ROLLBACK
        //            if (disallowedCommands.Contains(trimmedStatement))
        //            {
        //                errors.Add($"The command '{trimmedStatement}' is not allowed.");
        //                return Json(new { status = false, errors });
        //            }

        //            // Allow only DML
        //            if (!IsValidDMLQuery(trimmedStatement))
        //            {
        //                errors.Add("Only INSERT, UPDATE and DELETE statements are allowed.");
        //                return Json(new { status = false, errors });
        //            }

        //            // Block standalone SELECT
        //            if (IsStandaloneSelectQuery(trimmedStatement))
        //            {
        //                errors.Add("Standalone SELECT statements are not allowed.");
        //                return Json(new { status = false, errors });
        //            }
        //        }

        //        return Json(new
        //        {
        //            status = true
        //        });
        //    }
        //    catch (Exception ex)
        //    {
        //        Logger.LogErrorForModel(
        //            GetType().Name,
        //            nameof(ValidateOracleQuery),
        //            ex);

        //        return Json(new
        //        {
        //            status = false,
        //            errors = new[]
        //            {
        //        "An unexpected error occurred during validation."
        //    }
        //        });
        //    }
        //}


        //============================  



        [HttpPost]
        [ValidateAntiForgeryToken]

        public JsonResult ValidateOracleQuery( List<Oracle_QueryAllocation> queryList,string queryType, string TicketInput)
        {
            var errors = new List<string>();

            int validatedQueryCount = 0;
            int validatedStatementCount = 0;

            try
            {
                // 1. Session Validation
                if (Session["Employeecode"] == null)
                {
                    return Json(new
                    {
                        status = false,
                        sessionExpired = true,
                        errors = new[]
                        {
                    "Session expired."
                }
                    });
                }

                // 2. Validate Query Type
                if (!string.Equals( queryType,"DML", StringComparison.OrdinalIgnoreCase))
                {
                    return Json(new
                    {
                        status = false, errors = new[] { "Only DML queries are allowed."  }
                    });
                }

                // 3. Validate Ticket ID
                if (string.IsNullOrWhiteSpace(TicketInput) || TicketInput.Trim().Length > 10)
                {
                    return Json(new
                    {
                        status = false,
                        errors = new[]
                        {
                    "Please enter a valid Ticket ID."
                }
                    });
                }

                // 4. Validate Query List
                if (queryList == null || queryList.Count == 0)
                {
                    return Json(new
                    {
                        status = false,
                        errors = new[]
                        {
                    "At least one query is required."
                }
                    });
                }

                string[] disallowedCommands ={ "COMMIT","ROLLBACK" };

                int queryNo = 0;

                // 5. Loop Through All Query Boxes
                foreach (var queryItem in queryList)
                {
                    queryNo++;

                    if (queryItem == null)
                    {
                        errors.Add(
                            $"Query {queryNo}: Invalid query group.");

                        continue;
                    }

                    int errorsBeforeValidation = errors.Count;

                    // Validate Query Text
                    if (string.IsNullOrWhiteSpace(queryItem.QueryText))
                    {
                        errors.Add( $"Query {queryNo}: Query cannot be empty.");
                    }

                    // Validate Query Reason
                    if (string.IsNullOrWhiteSpace(queryItem.QueryReason))
                    {
                        errors.Add( $"Query {queryNo}: Query reason is required.");
                    }

                    if (string.IsNullOrWhiteSpace(queryItem.QueryText))
                    {
                        continue;
                    }

                    string queryText = queryItem.QueryText.Trim();

                    // 6. Split Individual SQL Statements
                    var individualQueries = SplitQueries(queryText);

                    int statementNo = 0;

                    // 7. Loop Through Individual Statements
                    foreach (string query in individualQueries)
                    {
                        if (string.IsNullOrWhiteSpace(query))
                        {
                            continue;
                        }

                        statementNo++;

                        string trimmedStatement =
                            query.Trim().ToUpperInvariant();

                        string errorPrefix =
                            $"Query {queryNo}, Statement {statementNo}:";

                        // Block COMMIT / ROLLBACK
                        if (disallowedCommands.Contains(trimmedStatement))
                        {
                            errors.Add(
                                $"{errorPrefix} The command " +
                                $"'{trimmedStatement}' is not allowed.");

                            continue;
                        }

                        // Block Standalone SELECT
                        if (IsStandaloneSelectQuery(trimmedStatement))
                        {
                            errors.Add( $"{errorPrefix} Standalone SELECT " + "statements are not allowed.");

                            continue;
                        }

                        // Allow Only DML
                        if (!IsValidDMLQuery(trimmedStatement))
                        {
                            errors.Add( $"{errorPrefix} Only INSERT, UPDATE " + "and DELETE statements are allowed.");

                            continue;
                        }

                        // Statement Successfully Validated
                        validatedStatementCount++;
                    }

                    // Handle empty statements
                    if (statementNo == 0)
                    {
                        errors.Add( $"Query {queryNo}: No valid SQL statements found.");
                    }

                    // Complete Query Group Successfully Validated
                    if (errors.Count == errorsBeforeValidation)
                    {
                        validatedQueryCount++;
                    }
                }

                // 8. If Any Query Failed
                if (errors.Count > 0)
                {
                    return Json(new
                    {
                        status = false,

                        totalQueries = queryList.Count,

                        validatedQueries = validatedQueryCount,

                        validatedStatements = validatedStatementCount,

                        errors = errors
                    });
                }

                // 9. All Queries Successfully Validated
                return Json(new
                {
                    status = true,

                    totalQueries = queryList.Count,

                    validatedQueries = validatedQueryCount,

                    validatedStatements = validatedStatementCount,

                    message = "All queries validated successfully."
                });
            }
            catch (Exception ex)
            {
                Logger.LogErrorForModel( GetType().Name, nameof(ValidateOracleQuery), ex);

                return Json(new
                {
                    status = false,

                    errors = new[] { "An unexpected error occurred during validation."  }
                });
            }
        }




        public JsonResult CheckPasswordStatus()
        {
            try
            {
                string status = GetPasswordStatus();

                if (status == "0") // ❌ BLOCK
                {
                    return Json(new
                    {
                        status = "BLOCKED",
                        message = "Admin has changed password. Query execution not allowed."
                    }, JsonRequestBehavior.AllowGet);
                }

                return Json(new
                {
                    status = "ALLOW"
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
        [NonAction]
        public string GetPasswordStatus()
        {
            string status = "1";
            string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;
            using (OracleConnection conn = new OracleConnection(connectionString))
            {
                conn.Open();

                using (OracleCommand cmd = new OracleCommand("SP_CHECK_DB_PASSWORD", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("P_STATUS", OracleDbType.Varchar2, 10)
                                  .Direction = ParameterDirection.Output;

                    cmd.ExecuteNonQuery();

                    if (cmd.Parameters["P_STATUS"].Value != null)
                    {
                        status = cmd.Parameters["P_STATUS"].Value.ToString();
                    }
                }
            }

            return status;
        }

     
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

        //[HttpPost]
        //[RoleAuthorize("User")]

        //public JsonResult GetDataByQueryOracle(string QueryText)
        //{
        //    string controllerName = this.GetType().Name;
        //    string methodName = MethodBase.GetCurrentMethod().Name;

           
        //    string spoolDirectory = ConfigurationManager.AppSettings["SpoolBasePath"];

        //    //if (Command_Type != "SELECT")
        //    //{
        //    //    return Json(new { statuss = "Error", message = "Invalid command Type Only DML && Select is Allowed" });

        //    //}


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

        private void LogSpoolAndSaveToDatabase(int queryId, string queryText, bool isSuccess,string TICKETID, string errorMessage = null)
        {





            string spoolBasePath = ConfigurationManager.AppSettings["SpoolBasePath"];

            string spoolDirectory = Path.Combine(spoolBasePath, DateTime.Now.ToString("yyyy-MM-dd"));

          
            if (!Directory.Exists(spoolDirectory))
            {
                Directory.CreateDirectory(spoolDirectory);
            }
            string uniqueFileName = $"OAS{TICKETID}Qid_{queryId}";

          //  string uniqueFileName = $"Qid_{queryId}_{TICKETID}";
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

        [HttpPost]
        [RoleAuthorize("NONACTION")]

        public JsonResult InsertUpdateByQueryOracle(string QueryText, string Command_Type, int queryId)
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            bool hasFailure = false;
            var passedQueries = new List<string>();
            var failedQueries = new List<string>();
            var errors = new List<string>();



            try
            {
                if (Session["IPAddressId"] == null || Session["DatabaseName"] == null)
                {
                    return Json(new { statuss = "SessionExpired" }, JsonRequestBehavior.AllowGet);
                }
                if (string.IsNullOrWhiteSpace(QueryText) || string.IsNullOrWhiteSpace(Command_Type))
                {
                    return Json(new { statuss = "Error", message = "Validate input parameters NOt found" }, JsonRequestBehavior.AllowGet);
                }

                string employeecode = Convert.ToString(Session["EmployeeCode"]);
                JsonResult accessResult = CheckAccessAndStatus(queryId, employeecode);

                // Extract the data from accessResult to inspect status
                dynamic accessData = accessResult.Data;
                if (accessData.statuss != null && accessData.statuss.ToString() == "Error")
                {
                    // Return error JSON immediately, stop further execution
                    return accessResult;
                }


                if (queryId <= 0)
                {
                    return Json(new { statuss = "Error", message = "Validate input parameters NOt found" }, JsonRequestBehavior.AllowGet);
                }

                var queryData = FetchDataFromDatabaseOracle(queryId);

                if (queryData == null)
                {
                    return Json(new { statuss = "Error", message = "Query not found" });
                }

                // Example usage
                string Query_Text = queryData.Query;
                string TICKETID = queryData.TICKETID;

                try
                {
                    int result = _IDBConfig.InsertUpdateByQueryOracle(
                        Convert.ToString(Session["IPAddressId"]),
                        Convert.ToString(Session["DatabaseName"]),
                        Convert.ToString(Session["SID"]),

                        Query_Text, queryId, TICKETID
                    );

                    if (result > 0)
                    {

                        passedQueries.Add(QueryText);
                    }
                    else
                    {
                        hasFailure = true;
                        failedQueries.Add(QueryText);
                        errors.Add($"Query failed: {QueryText}");
                    }
                }
                catch (OracleException ex)
                {
                    // Log the error
                    Logger.LogErrorForModel(controllerName, methodName, ex);
                    hasFailure = true;
                    failedQueries.Add(QueryText);
                    errors.Add($"Error in query: {QueryText} - {ex.Message}");
                }

                if (!hasFailure)
                {

                    string status = "E";
                    _IDBConfig.QueryAllocationOracle(status, queryId);
                    return Json(new { statuss = "Success" }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    _IDBConfig.InsertAudit_errorDataOracle(
                        Convert.ToString(Session["UserId"]),
                        Convert.ToString(Session["UserId"]),
                        Convert.ToString(Session["IPAddressId"]),
                        Convert.ToString(Session["DatabaseName"]),
                        queryId,
                        string.Join(", ", errors),
                        QueryText,
                        DateTime.Now,
                        "DT",
                        "DT"
                    );

                    _IDBConfig.QueryAllocationOracle("DT", queryId, string.Join(", ", errors));

                    return Json(new { statuss = "Failure", message = string.Join(", ", errors), errors = errors }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (OracleException ex)
            {
                // Log the error
                Logger.LogErrorForModel(controllerName, methodName, ex);
                errors.Add($"Unexpected Oracle error: {ex.Message}");

                _IDBConfig.InsertAudit_errorDataOracle(
                    Convert.ToString(Session["UserId"]),
                    Convert.ToString(Session["UserId"]),
                    Convert.ToString(Session["IPAddressId"]),
                    Convert.ToString(Session["DatabaseName"]),
                    queryId,
                    ex.Message,
                    QueryText,
                    DateTime.Now,
                    "DT",
                    "DT"
                );

                _IDBConfig.QueryAllocationOracle("DT", queryId, ex.Message);

                return Json(new { statuss = "Error", message = ex.Message, errors = errors }, JsonRequestBehavior.AllowGet);
            }

        }




        //[HttpPost]
        //[RoleAuthorize("NONACTION")]
        //public JsonResult DMLUpdateFileOracle(string FILEID, string Command_Type, int queryId)
        //{
        //    string controllerName = this.GetType().Name;
        //    string methodName = MethodBase.GetCurrentMethod().Name;

        //    if (Session["IPAddressId"] == null || Session["DatabaseName"] == null)
        //    {
        //        return Json(new { statuss = "SessionExpired" }, JsonRequestBehavior.AllowGet);
        //    }
        //    if ( string.IsNullOrWhiteSpace(Command_Type))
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

        //    string QueryText = "";
        //    try
        //    {
        //        using (OracleConnection conn = new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
        //        {
        //            conn.Open();
        //            string sql = "SELECT FILEQUERY FROM tableallocation WHERE FILEID = :FILEID";

        //            using (OracleCommand cmd = new OracleCommand(sql, conn))
        //            {
        //                cmd.Parameters.Add(new OracleParameter("FILEID", FILEID));
        //                object result = cmd.ExecuteScalar();
        //                if (result != null)
        //                {
        //                    QueryText = result.ToString();
        //                    QueryText = Regex.Replace(QueryText, @"\s+", " ").Trim();
        //                }
        //            }
        //        }

        //        if (string.IsNullOrWhiteSpace(QueryText))
        //        {
        //            return Json(new { status = "Error", message = "No query found for the given FILEID" }, JsonRequestBehavior.AllowGet);
        //        }

        //        if (Command_Type == "DML")
        //        {
        //            JsonResult result = CommandExecute(
        //                Convert.ToString(Session["IPAddressId"]),
        //                Convert.ToString(Session["DatabaseName"]),
        //                Convert.ToString(Session["SID"]),

        //                QueryText,
        //                queryId,
        //                Command_Type,
        //                TICKETID

        //            );



        //            var data = result.Data;
        //            string responsestatus = null;
        //            string errorMessage = null;

        //            if (data != null)
        //            {
        //                var type = data.GetType();
        //                var responseStatusProp = type.GetProperty("responseStatus");
        //                var messageProp = type.GetProperty("message");

        //                if (responseStatusProp != null)
        //                    responsestatus = responseStatusProp.GetValue(data)?.ToString();

        //                if (messageProp != null)
        //                    errorMessage = messageProp.GetValue(data)?.ToString();


        //                if (string.Equals(responsestatus, "Error", StringComparison.OrdinalIgnoreCase)
        //                    && !string.IsNullOrEmpty(errorMessage)
        //                    && errorMessage.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0)
        //                {

        //                    return Json(new { statuss = "Error", message = errorMessage }, JsonRequestBehavior.AllowGet);
        //                }
        //            }


        //            var transactionManager = Session["TransactionManager"];



        //            if (transactionManager == null)
        //            {
        //                if ((responsestatus ?? "").ToString().ToLower() == "error")
        //                {
        //                    return Json(new { statuss = "Error", message = errorMessage }, JsonRequestBehavior.AllowGet);
        //                }

        //                return Json(new { statuss = "Error", message = "Query Execution Failed" }, JsonRequestBehavior.AllowGet);
        //            }


        //            //var transactionManager = Session["TransactionManager"];

        //            //if (transactionManager == null)
        //            //{
        //            //    return Json(new { statuss = "Error", message = "TransactionManager not found in session" }, JsonRequestBehavior.AllowGet);
        //            //}

        //            var jsonData = result.Data as dynamic;
        //            var affectedRowsList = jsonData.affectedRowsList;

        //            return Json(new { statuss = "PendingConfirmation", queryId, transactionManager, affectedRowsList }, JsonRequestBehavior.AllowGet);
        //        }
        //        else
        //        {
        //            return Json(new { statuss = "InvalidCommandType" }, JsonRequestBehavior.AllowGet);
        //        }
        //    }
        //    catch (Exception ex)
        //    {

              
        //        string spoolDirectory = ConfigurationManager.AppSettings["SpoolBasePath"];

        //        string uniqueFileName = $"Qid_{queryId}_{TICKETID}";

        //        string spoolFileName = $"{uniqueFileName}.txt";
        //        string spoolFilePath = Path.Combine(spoolDirectory, spoolFileName);

        //        string errorLog = $"\nError: {ex.Message}\nTimestamp: {DateTime.Now}";
        //        System.IO.File.AppendAllText(spoolFilePath, errorLog);


        //        LogSpool(queryId, spoolFilePath, spoolFileName);

        //        string status = "DT";

        //        _IDBConfig.QueryAllocationOracle(status, queryId, ex.Message);

        //        _IDBConfig.InsertAudit_errorDataOracle(
        //          Convert.ToString(Session["UserId"]),
        //          Convert.ToString(Session["UserId"]),
        //          Convert.ToString(Session["IPAddressId"]),
        //          Convert.ToString(Session["DatabaseName"]),
        //          queryId,
        //          ex.Message,
        //          QueryText,
        //          DateTime.Now,
        //          "DT",
        //          "DT"
        //         );


        //        Session["TransactionManager"] = null;

        //        Session["QueryLogs"] = null;




        //        Logger.LogErrorForModel(controllerName, methodName, ex);
        //        return Json(new { statuss = "Error", message = ex.Message }, JsonRequestBehavior.AllowGet);
        //    }
        //}





        //---------------------------------------THis Submit --------------------------------


        [RoleAuthorize("User")]
        [HttpPost]
        public JsonResult DMLUpdateQueryOracle(string QueryText, string Command_Type, int queryId,string DB_LANGUAGE_ID)
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;
            // Check if session is valid
            if (Session["IPAddressId"] == null || Session["DatabaseName"] == null)
            {
                return Json(new { statuss = "SessionExpired" }, JsonRequestBehavior.AllowGet);
            }


            if (Session["QueryLogs"] != null || Session["TransactionManager"] != null)
            {
                return Json(new { statuss = "SessionExpired", message = "Session Already Available kindly open in New Window" }, JsonRequestBehavior.AllowGet);

            }

            if (string.IsNullOrWhiteSpace(QueryText) || string.IsNullOrWhiteSpace(Command_Type))
            {
                return Json(new { statuss = "Error", message = "Validate input parameters NOt found" }, JsonRequestBehavior.AllowGet);
            }

            if (queryId <= 0)
            {
                return Json(new { statuss = "Error", message = "Validate input parameters NOt found" }, JsonRequestBehavior.AllowGet);
            }

            var queryData = FetchDataFromDatabaseOracle(queryId);

            if (queryData == null)
            {
                return Json(new { statuss = "Error", message = "Query not found" });
            }

            // Example usage
            string Query_Text = queryData.Query;
            string TICKETID = queryData.TICKETID;
            string DBLANGUAGE = queryData.DB_LANGUAGE_ID;
            // Validate input parameters



            // Validate input parameters
            if (string.IsNullOrWhiteSpace(Query_Text) || string.IsNullOrWhiteSpace(Command_Type))
            {
                return Json(new { statuss = "Error", message = "Validate input parameters NOt found" }, JsonRequestBehavior.AllowGet);
            }


            string employeecode = Convert.ToString(Session["EmployeeCode"]);



            JsonResult accessResult = CheckAccessAndStatus(queryId, employeecode);

            // Inspect access status and stop if error
            dynamic accessData = accessResult.Data;
            if (accessData.statuss != null && accessData.statuss.ToString() == "Error")
            {
                return accessResult;
            }


            UpdateExecutedEmployeeCode(queryId);



            try
            {

                JsonResult result = null;

                // Ensure the Command_Type is DML
                if (Command_Type == "DML")
                {
                    // Execute the command
                    //JsonResult result = CommandExecute(
                    //    Convert.ToString(Session["IPAddressId"]),
                    //    Convert.ToString(Session["DatabaseName"]),
                    //    Convert.ToString(Session["SID"]),
                    //    Query_Text,
                    //    queryId,
                    //    Command_Type,
                    //    TICKETID
                    //);





                    if (DBLANGUAGE == "1")
                    {

                        result = CommandExecuteOracle(
                        Convert.ToString(Session["IPAddressId"]),
                        Convert.ToString(Session["DatabaseName"]),
                        Convert.ToString(Session["SID"]),
                        Query_Text,
                        queryId,
                        Command_Type,
                        TICKETID,
                        DBLANGUAGE
                        );
                    }

                    else if (DBLANGUAGE == "2")
                    {
                        result = CommandExecuteMSSQL(
                        Convert.ToString(Session["IPAddressId"]),
                        Convert.ToString(Session["DatabaseName"]),
                        Convert.ToString(Session["SID"]),
                        Query_Text,
                        queryId,
                        Command_Type,
                        TICKETID,
                        DBLANGUAGE
                        );
                    }



                    else if (DBLANGUAGE == "3")
                    {
                        result = CommandExecutePostgreSQL(
                        Convert.ToString(Session["IPAddressId"]),
                        Convert.ToString(Session["DatabaseName"]),
                        Convert.ToString(Session["SID"]),
                        Query_Text,
                        queryId,
                        Command_Type,
                        TICKETID,
                        DBLANGUAGE
                        );
                    }
                    else
                    {
                        return Json(new
                        {
                            statuss = "Error",
                            message = "Unsupported database language."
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

                    var transactionManager = Session["TransactionManager"];



                    if (transactionManager == null)
                    {
                        if ((responsestatus ?? "").ToString().ToLower() == "error")
                        {
                            return Json(new { statuss = "Error", message = errorMessage }, JsonRequestBehavior.AllowGet);
                        }

                        return Json(new { statuss = "Error", message = "Query Execution Failed" }, JsonRequestBehavior.AllowGet);
                    }


                    var jsonData = result.Data as dynamic;
                    var affectedRowsList = jsonData.affectedRowsList;
                    //return Json(new { statuss = "PendingConfirmation", queryId, transactionManager, affectedRowsList }, JsonRequestBehavior.AllowGet);
                    return Json(new { statuss = "PendingConfirmation", queryId, affectedRowsList }, JsonRequestBehavior.AllowGet);


                }
                else
                {
                    // If Command_Type is invalid, return an error response
                    return Json(new { statuss = "InvalidCommandType" }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {





                string spoolBasePath = ConfigurationManager.AppSettings["SpoolBasePath"];

                string spoolDirectory = Path.Combine(spoolBasePath, DateTime.Now.ToString("yyyy-MM-dd"));

                if (!Directory.Exists(spoolDirectory))
                {
                    Directory.CreateDirectory(spoolDirectory);
                }

                string uniqueFileName = $"OAS{TICKETID}Qid_{queryId}";
                string spoolFileName = $"{uniqueFileName}.txt";
                string spoolFilePath = Path.Combine(spoolDirectory, spoolFileName);

                string errorLog = $"\nError: {ex.Message}\nTimestamp: {DateTime.Now}";
                System.IO.File.AppendAllText(spoolFilePath, errorLog);


                LogSpool(queryId, spoolFilePath, spoolFileName);

                string status = "DT";

                _IDBConfig.QueryAllocationOracle(status, queryId, ex.Message);

                _IDBConfig.InsertAudit_errorDataOracle(
                  Convert.ToString(Session["UserId"]),
                  Convert.ToString(Session["UserId"]),
                  Convert.ToString(Session["IPAddressId"]),
                  Convert.ToString(Session["DatabaseName"]),
                  queryId,
                  ex.Message,
                  QueryText,
                  DateTime.Now,
                  "DT",
                  "DT"
                 );


                Session["TransactionManager"] = null;

                Session["QueryLogs"] = null;


                Logger.LogErrorForModel(controllerName, methodName, ex);
                // Handle any exceptions and return error message
                return Json(new { statuss = "Error", message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }


        public JsonResult CommandExecuteOracle(string IPAddressId, string DatabaseName, string SID, string QueryText, int queryId, string Command_Type, string TICKETID, string DB_LANGUAGE_ID)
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


            string TESTspoolDirectory = ConfigurationManager.AppSettings["TESTspoolDirectory"];


            string spoolBasePath = ConfigurationManager.AppSettings["SpoolBasePath"];

            string spoolDirectory = Path.Combine(spoolBasePath, DateTime.Now.ToString("yyyy-MM-dd"));

            if (!Directory.Exists(spoolDirectory))
            {
                Directory.CreateDirectory(spoolDirectory);
            }
            List<int> affectedRowsList = new List<int>();
            int totalAffectedRows = 0;
            string dbLanguageId = Session["DatabaseLanguage"].ToString();

            string conString = GetConnectionString(IPAddressId, DatabaseName, SID, dbLanguageId);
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




                        DataTable oldData = GetOldDataForQueryOracle(cleanedQuery, conString, out tableName, out whereClause, out hasWhereClause);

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
                            oldData = HandleUpdateFallbackOracle(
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







                        //if (!Directory.Exists(TESTspoolDirectory))
                        //{
                        //    Directory.CreateDirectory(TESTspoolDirectory);
                        //}

                        //string TestuniqueFileName = $"OAS{TICKETID}Qid_{queryId}_olddataTestingFile";
                        //string TestspoolFileName = $"{TestuniqueFileName}.txt";
                        //string TestspoolFilePath = Path.Combine(TESTspoolDirectory, TestspoolFileName);

                        //// Use large buffer for better performance
                        //using (FileStream fs = new FileStream(
                        //    TestspoolFilePath,
                        //    FileMode.Append,
                        //    FileAccess.Write,
                        //    FileShare.Read,
                        //    1024 * 1024))
                        //using (StreamWriter sw = new StreamWriter(fs))
                        //{
                        //    sw.AutoFlush = false;

                        //    sw.WriteLine("========================================================");
                        //    sw.WriteLine($"Query     : {formattedQuery}");
                        //    sw.WriteLine($"QueryId   : {queryId}");
                        //    sw.WriteLine($"Timestamp : {DateTime.Now}");
                        //    sw.WriteLine("========================================================");
                        //    sw.WriteLine();

                        //    if (oldData != null && oldData.Rows.Count > 0)
                        //    {
                        //        sw.WriteLine($"Total Rows Found = {oldData.Rows.Count}");
                        //        sw.WriteLine();

                        //        for (int i = 0; i < oldData.Rows.Count; i++)
                        //        {
                        //            sw.WriteLine(ConvertRowToString(oldData.Rows[i]));

                        //            // flush every 5000 rows
                        //            if (i % 5000 == 0)
                        //            {
                        //                sw.Flush();
                        //            }
                        //        }
                        //    }
                        //    else
                        //    {
                        //        sw.WriteLine("No old data found");
                        //    }

                        //    sw.WriteLine();
                        //    sw.WriteLine("========================================================");
                        //    sw.WriteLine();

                        //    sw.Flush();
                        //}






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

                string status = "DT";

                _IDBConfig.QueryAllocationOracle(status, queryId, ex.Message);

                _IDBConfig.InsertAudit_errorDataOracle(
                  Convert.ToString(Session["UserId"]),
                  Convert.ToString(Session["UserId"]),
                  Convert.ToString(Session["IPAddressId"]),
                  Convert.ToString(Session["DatabaseName"]),
                  queryId,
                  ex.Message,
                  QueryText,
                  DateTime.Now,
                  "DT",
                  "DT"
                 );


                Session["TransactionManager"] = null;

                Session["QueryLogs"] = null;

                return Json(new { responseStatus = "Error", message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }


        private DataTable GetDataTableOracle(string query, string conString)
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

        private DataTable GetOldDataForQueryOracle(string query, string conString, out string tableName, out string whereClause, out bool hasWhereClause)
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
                    oldData = HandleUpdateOracle(remainingQuery, cteBlock, conString, out tableName, out whereClause, out hasWhereClause);

                else if (upperQuery.StartsWith("DELETE"))
                    oldData = HandleDeleteOracle(remainingQuery, cteBlock, conString, out tableName, out whereClause, out hasWhereClause);

                else if (upperQuery.StartsWith("MERGE"))
                    oldData = HandleMergeOracle(remainingQuery, cteBlock, conString, out tableName);

            }
            catch (Exception ex)
            {
                Console.WriteLine("Error parsing SQL: " + ex.Message);
            }

            return oldData;
        }

        private DataTable HandleUpdateOracle(string query, string cteBlock, string conString, out string tableName, out string whereClause, out bool hasWhereClause)
        {
            tableName = null;
            whereClause = null;
            hasWhereClause = false;

            if (string.IsNullOrWhiteSpace(query))
                return null;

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






                DataTable oldData = GetDataTableOracle(innerQuery, conString);

                if (oldData != null && oldData.Rows.Count > 0 && !oldData.Columns.Contains("ROW_ID"))
                {

                    string rowIdQuery =
                        $"{(string.IsNullOrWhiteSpace(cteBlock) ? "" : cteBlock.Trim() + "\n")}" +
                        $"SELECT ROWID AS ROW_ID FROM {fullTable}" +
                        $"{(!string.IsNullOrWhiteSpace(alias) ? " " + alias : "")}" +
                        $"{(hasWhereClause ? " WHERE " + whereText : "")}";

                    DataTable rowIdTable = GetDataTableOracle(rowIdQuery, conString);

                    if (rowIdTable != null && rowIdTable.Rows.Count == oldData.Rows.Count)
                    {
                        oldData.Columns.Add("ROW_ID");
                        for (int i = 0; i < oldData.Rows.Count; i++)
                            oldData.Rows[i]["ROW_ID"] = rowIdTable.Rows[i]["ROW_ID"];

                    }
                    //else
                    //{
                        
                    //}
                }

                // ✅ If oldData itself is null — fetch ONLY ROWIDs so new data can still be fetched
                if (oldData == null || oldData.Rows.Count == 0)
                {

                    string rowIdOnlyQuery =
                        $"{(string.IsNullOrWhiteSpace(cteBlock) ? "" : cteBlock.Trim() + "\n")}" +
                        $"SELECT ROWID AS ROW_ID FROM {fullTable}" +
                        $"{(!string.IsNullOrWhiteSpace(alias) ? " " + alias : "")}" +
                        $"{(hasWhereClause ? " WHERE " + whereText : "")}";

                    DataTable rowIdOnly = GetDataTableOracle(rowIdOnlyQuery, conString);




                    if (rowIdOnly != null && rowIdOnly.Rows.Count > 0)
                    {
                        // ✅ Return a DataTable with ONLY ROW_ID column
                        // This ensures RowIds get saved in logs even when old data fetch fails
                        return rowIdOnly; // downstream code will extract ROW_ID and remove it
                    }

                    return null;
                }

                return oldData;

            }
            catch (Exception ex)
            {
                Logger.LogError("HandleUpdate Error", ex);

                Console.WriteLine("HandleUpdate Error: " + ex.ToString());


                return null;
            }
        }

        private DataTable HandleUpdateFallbackOracle(string query, string cteBlock, string conString, out string tableName, out string whereClause, out bool hasWhereClause)
        {
            tableName = null;
            whereClause = null;
            hasWhereClause = false;

            try
            {
                TGSqlParser parser = new TGSqlParser(EDbVendor.dbvoracle);
                parser.sqltext = query;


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



                return GetDataTableOracle(finalQuery, conString);
            }
            catch (Exception ex)
            {
                Logger.LogError("HandleUpdateFallback Error", ex);

                return null;
            }
        }

        private DataTable HandleUpdateNewBatchOracle(string query, string cteBlock, string conString, List<string> rowIds)
        {
            if (rowIds == null || rowIds.Count == 0)
                return null;

            DataTable finalResult = null;
            int batchSize = 999;


            for (int i = 0; i < rowIds.Count; i += batchSize)
            {
                var batchRowIds = rowIds.Skip(i).Take(batchSize).ToList();

         

                DataTable batchResult = HandleUpdateNewOracle(query, cteBlock, conString, batchRowIds);

                if (batchResult != null)
                {
                    if (finalResult == null)
                        finalResult = batchResult.Clone();

                    finalResult.Merge(batchResult);
                }
            }

            return finalResult;
        }

        private DataTable HandleUpdateNewOracle(string query, string cteBlock, string conString, List<string> rowIds)
        {
            if (rowIds == null || rowIds.Count == 0)
                return null;

 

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





                return GetDataTableOracle(finalQuery, conString);
            }
            catch (Exception ex)
            {

                return null;
            }


        }

        private DataTable HandleMergeOracle(string query,string cteBlock,string conString,out string tableName)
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


                return GetDataTableOracle(finalQuery, conString);
            }
            catch
            {
                return null;
            }
        }


        private DataTable HandleDeleteOracle(string query, string cteBlock, string conString, out string tableName, out string whereClause, out bool hasWhereClause)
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


                    return GetDataTableOracle(select, conString);
                }
            }

            return null;
        }







        //=========================Mssql======================



        public JsonResult CommandExecuteMSSQL(string IPAddressId, string DatabaseName, string SID, string QueryText, int queryId, string Command_Type, string TICKETID, string DB_LANGUAGE)
        {
            if (Session["QueryLogs"] != null || Session["TransactionManager"] != null)
            {
                return Json(new
                {
                    statuss = "SessionExpired",
                    message = "Session Already Available kindly open in New Window"
                }, JsonRequestBehavior.AllowGet);
            }

            Session["QueryLogs"] = null;
            Session["TransactionManager"] = null;

            string tableName = null;
            string whereClause = null;
            bool hasWhereClause = false;
            string formattedQuery = "";

            SqlServerTransactionManager transactionManager = null;

            string spoolBasePath = ConfigurationManager.AppSettings["SpoolBasePath"];
            string spoolDirectory = Path.Combine(spoolBasePath, DateTime.Now.ToString("yyyy-MM-dd"));


            List<int> affectedRowsList = new List<int>();
            int totalAffectedRows = 0;

            string conString = GetConnectionString(IPAddressId, DatabaseName, SID, DB_LANGUAGE);


            transactionManager = new SqlServerTransactionManager(conString);

            List<QueryExecutionLog> logs = new List<QueryExecutionLog>();

            try
            {
                if (Command_Type != "DML")
                    throw new ArgumentException("Invalid Command_Type.");

                var queries = SplitQueries(QueryText);

                foreach (var query in queries)
                {
                    string cleanedQuery = Regex.Replace(query, @"--.*?$", "", RegexOptions.Multiline);
                    cleanedQuery = Regex.Replace(cleanedQuery, @"/\*.*?\*/", "", RegexOptions.Singleline).Trim();

                    //DataTable oldData = GetOldDataForMSSQL(
                    //    cleanedQuery,
                    //    conString,
                    //    out tableName,
                    //    out whereClause,
                    //    out hasWhereClause);

                    //logs.Add(new QueryExecutionLog
                    //{
                    //    Query = cleanedQuery,
                    //    OldData = oldData,
                    //    Status = "Pending",
                    //    Timestamp = DateTime.Now
                    //});



                    DataTable oldData = GetOldDataForMSSQL(
                                cleanedQuery,
                                conString,
                                out tableName,
                                out whereClause,
                                out hasWhereClause);

                    List<string> primaryKeyColumns = new List<string>();

                    if (!string.IsNullOrWhiteSpace(tableName))
                    {
                        primaryKeyColumns = GetPrimaryKeyColumnsMSSQL(
                            tableName,
                            conString);
                    }

                    logs.Add(new QueryExecutionLog
                    {
                        Query = cleanedQuery,
                        OldData = oldData,
                        NewData = null,
                        TableName = tableName,
                        PrimaryKeyColumns = primaryKeyColumns,
                        Status = "Pending",
                        Timestamp = DateTime.Now
                    });








                }

                transactionManager.StartTransaction();

                try
                {
                    SetQidMSSQL(
                        transactionManager.Connection,
                        transactionManager.Transaction,
                        queryId);

                    var session = GetSessionInfoMSSQL(
                        transactionManager.Connection,
                        transactionManager.Transaction);

                    if (session != null)
                        SaveSessionId(queryId, session.SessionId);
                }
                catch (Exception ex)
                {
                    Logger.LogError("SessionInitError", ex);
                }

                for (int i = 0; i < logs.Count; i++)
                {
                    formattedQuery = logs[i].Query;

                    int affectedRows;

                    using (SqlCommand cmd = new SqlCommand(formattedQuery, transactionManager.Connection))
                    {
                        cmd.Transaction = transactionManager.Transaction;
                        cmd.CommandTimeout = 0;
                        affectedRows = cmd.ExecuteNonQuery();
                    }

                    logs[i].AffectedRows = affectedRows;
                    logs[i].Status = "Success";

                    affectedRowsList.Add(affectedRows);
                    totalAffectedRows += affectedRows;
                }

                Session["QueryLogs"] = logs;
                Session["TransactionManager"] = transactionManager;

                return Json(new
                {
                    responseStatus = "PendingConfirmation",
                    affectedRowsList = affectedRowsList
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                try
                {

                    transactionManager?.RollbackTransaction();
                    transactionManager?.Dispose();
                }
                catch
                {
                }

                if (!Directory.Exists(spoolDirectory))
                    Directory.CreateDirectory(spoolDirectory);

                string uniqueFileName = $"OAS{TICKETID}Qid_{queryId}";
                string spoolFileName = $"{uniqueFileName}.txt";
                string spoolFilePath = Path.Combine(spoolDirectory, spoolFileName);

                string errorLog =
                    $"\n\nQuery: {formattedQuery}" +
                    $"\nError: {ex.Message}" +
                    $"\nTimestamp: {DateTime.Now}" +
                    $"\n\n** ALL Query has been RollBacked As Error Occured while Executing Query";

                System.IO.File.AppendAllText(spoolFilePath, errorLog);

                LogSpool(queryId, spoolFilePath, spoolFileName);

                _IDBConfig.QueryAllocationOracle("DT", queryId, ex.Message);

                //_IDBConfig.InsertAuditDataOracle(
                //    Convert.ToString(Session["UserId"]),
                //    Convert.ToString(Session["IPAddressId"]),
                //    Convert.ToString(Session["DatabaseName"]),
                //    queryId,
                //    ex.Message,
                //    QueryText,
                //    DateTime.Now,
                //    "DT",
                //    "DT");




                _IDBConfig.InsertAudit_errorDataOracle(
                   Convert.ToString(Session["UserId"]),
                   Convert.ToString(Session["UserId"]),
                   Convert.ToString(Session["IPAddressId"]),
                   Convert.ToString(Session["DatabaseName"]),
                   queryId,
                   ex.Message,
                   QueryText,
                   DateTime.Now,
                   "DT",
                   "DT" );






                Session["TransactionManager"] = null;
                Session["QueryLogs"] = null;

                return Json(new
                {
                    responseStatus = "Error",
                    message = ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }


        private DataTable GetOldDataForMSSQL(string query, string conString, out string tableName, out string whereClause, out bool hasWhereClause)
        {
            tableName = null;
            whereClause = null;
            hasWhereClause = false;

            DataTable oldData = null;

            // Remove comments
            string cleanedQuery = Regex.Replace(query, @"--.*?$", "", RegexOptions.Multiline);
            cleanedQuery = Regex.Replace(cleanedQuery, @"/\*.*?\*/", "", RegexOptions.Singleline).Trim();

            // Extract CTE block
            string cteBlock = "";
            string remainingQuery = cleanedQuery;

            var cteMatch = Regex.Match(
                cleanedQuery,
                @"^(WITH\s+(?:.|\n)*?)\b(UPDATE|DELETE|MERGE|INSERT)\b",
                RegexOptions.IgnoreCase);

            if (cteMatch.Success)
            {
                cteBlock = cteMatch.Groups[1].Value.Trim();
                remainingQuery = cleanedQuery.Substring(cteBlock.Length).TrimStart();
            }

            string upperQuery = remainingQuery.ToUpperInvariant();

            try
            {
                if (upperQuery.StartsWith("UPDATE"))
                {
                    oldData = HandleUpdateMSSQL(
                        remainingQuery,
                        cteBlock,
                        conString,
                        out tableName,
                        out whereClause,
                        out hasWhereClause);

                }
                else if (upperQuery.StartsWith("DELETE"))
                {
                    oldData = HandleDeleteMSSQL(
                        remainingQuery,
                        cteBlock,
                        conString,
                        out tableName,
                        out whereClause,
                        out hasWhereClause);

                }
                else if (upperQuery.StartsWith("MERGE"))
                {
                    oldData = HandleMergeMSSQL(
                        remainingQuery,
                        cteBlock,
                        conString,
                        out tableName);
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("GetOldDataForQueryMSSQL", ex);
            }

            return oldData;
        }

        private DataTable HandleUpdateMSSQL(string query, string cteBlock, string conString, out string tableName, out string whereClause, out bool hasWhereClause)
        {

          //  DebugLog("HandleUpdateMSSQL triggered");

            tableName = null;
            whereClause = null;
            hasWhereClause = false;

            if (string.IsNullOrWhiteSpace(query))
                return null;


            TGSqlParser parser = new TGSqlParser(EDbVendor.dbvmssql);
            parser.sqltext = query;

            if (parser.parse() != 0 || parser.sqlstatements.Count == 0)
                return null;

            var stmt = parser.sqlstatements[0] as TUpdateSqlStatement;
            if (stmt == null)
                return null;

            try
            {
                //------------------------------------------------------------
                // TABLE
                //------------------------------------------------------------
                var target = stmt.TargetTable;
                if (target?.TableName == null)
                    return null;


                string targetName = target.TableName?.ToString();
                string parserAlias = target.AliasName;

                // First try normal UPDATE Product syntax
                string fullTable = null;
                string alias = parserAlias;

                // If UPDATE target is actually an alias, e.g. UPDATE p FROM Product p
                if (!string.IsNullOrWhiteSpace(targetName))
                {
                    string extractedTable;
                    string extractedAlias;

                    if (GetFromTableMSSQL(query,targetName,out extractedTable,out extractedAlias))
                    {
                        fullTable = extractedTable;
                        alias = extractedAlias;
                    }
                    else
                    {
                        string schema = target.TableName.SchemaString;
                        string table = target.TableName.ToString();

                        fullTable =
                            !string.IsNullOrEmpty(schema) &&
                            !table.StartsWith(schema + ".")
                                ? $"{schema}.{table}"
                                : table;
                    }
                }

                if (string.IsNullOrWhiteSpace(fullTable))
                    return null;

                tableName = fullTable;


                //string schema = target.TableName.SchemaString;
                //string table = target.TableName.ToString();
                //string alias = target.AliasName;

                //string fullTable =
                //    !string.IsNullOrEmpty(schema) && !table.StartsWith(schema + ".")
                //    ? $"{schema}.{table}"
                //    : table;

                //tableName = fullTable;



                //------------------------------------------------------------
                // WHERE
                //------------------------------------------------------------
                string whereText = stmt.WhereClause?.ToString()?.Trim() ?? "";

                if (whereText.StartsWith("WHERE ", StringComparison.OrdinalIgnoreCase))
                    whereText = whereText.Substring(6).Trim();

                whereClause = whereText;
                hasWhereClause = !string.IsNullOrWhiteSpace(whereText);

                //------------------------------------------------------------
                // SELECT OLD DATA
                //------------------------------------------------------------
                string innerQuery;

                if (!string.IsNullOrWhiteSpace(alias))
                {
                    innerQuery =
                        $"{(string.IsNullOrWhiteSpace(cteBlock) ? "" : cteBlock.Trim() + "\n")}" +
                        $"SELECT {alias}.* FROM {fullTable} {alias}" +
                        $"{(hasWhereClause ? " WHERE " + whereText : "")}";
                }
                else
                {
                    innerQuery =
                        $"{(string.IsNullOrWhiteSpace(cteBlock) ? "" : cteBlock.Trim() + "\n")}" +
                        $"SELECT * FROM {fullTable}" +
                        $"{(hasWhereClause ? " WHERE " + whereText : "")}";
                }

                DataTable oldData = GetDataTableMSSQL(innerQuery, conString);
                // DataTable oldData = GetDataTableMSSQL(innerQuery, conn, tran);


                return oldData;
            }
            catch (Exception ex)
            {
                Logger.LogError("HandleUpdateMSSQL Error", ex);

                return null;
            }
        }

        private bool GetUpdateFromTableMSSQL(string query,string targetAlias,out string fullTable,out string alias)
        {

            //DebugLog("GetUpdateFromTableMSSQL triggered");

            fullTable = null;
            alias = null;

            if (string.IsNullOrWhiteSpace(query))
                return false;

            // Find FROM ... WHERE / end
            var match = Regex.Match(
                query,
                @"\bFROM\s+((?:\[[^\]]+\]|[\w]+)(?:\s*\.\s*(?:\[[^\]]+\]|[\w]+))?)\s+(?:AS\s+)?(\[[^\]]+\]|\w+)",
                RegexOptions.IgnoreCase);

            if (!match.Success)
                return false;

            fullTable = match.Groups[1].Value.Trim();
            alias = match.Groups[2].Value.Trim();

            // Remove [] from alias for comparison
            string cleanTargetAlias = targetAlias?.Trim('[', ']');
            string cleanAlias = alias.Trim('[', ']');

            if (!string.Equals(cleanTargetAlias, cleanAlias, StringComparison.OrdinalIgnoreCase))
                return false;

            return true;
        }


        //private DataTable HandleDeleteMSSQL(string query, string cteBlock, string conString, out string tableName, out string whereClause, out bool hasWhereClause)
        //{
        //    tableName = null;
        //    whereClause = null;
        //    hasWhereClause = false;

        //    TGSqlParser parser = new TGSqlParser(EDbVendor.dbvmssql);
        //    parser.sqltext = query;

        //    if (parser.parse() == 0 && parser.sqlstatements.Count > 0)
        //    {
        //        var stmt = parser.sqlstatements[0] as TDeleteSqlStatement;
        //        if (stmt != null)
        //        {
        //            var target = stmt.TargetTable;

        //            string schema = target?.TableName?.SchemaString;
        //            string table = target?.TableName?.ToString();
        //            string alias = target?.AliasName;


        //            string fullTable = null;



        //            if (!string.IsNullOrWhiteSpace(table))
        //            {
        //                string fromTable;
        //                string fromAlias;

        //                if (GetDeleteFromTableMSSQL(
        //                        query,
        //                        table,
        //                        out fromTable,
        //                        out fromAlias))
        //                {
        //                    fullTable = fromTable;
        //                    alias = fromAlias;
        //                }
        //                else
        //                {
        //                    fullTable =
        //                        !string.IsNullOrEmpty(schema) &&
        //                        !table.StartsWith(schema + ".")
        //                            ? $"{schema}.{table}"
        //                            : table;
        //                }
        //            }

        //            if (string.IsNullOrWhiteSpace(fullTable))
        //                return null;

        //            tableName = fullTable;











        //            //string fullTable =
        //            //    !string.IsNullOrEmpty(schema) && !table.StartsWith(schema + ".")
        //            //    ? $"{schema}.{table}"
        //            //    : table;

        //            //tableName = fullTable;

        //            string whereText = stmt.WhereClause?.ToString()?.Trim() ?? "";

        //            if (whereText.StartsWith("WHERE ", StringComparison.OrdinalIgnoreCase))
        //                whereText = whereText.Substring(6).Trim();

        //            whereClause = whereText;
        //            hasWhereClause = !string.IsNullOrWhiteSpace(whereText);

        //            string select =
        //                $"{(string.IsNullOrWhiteSpace(cteBlock) ? "" : cteBlock + "\n")}" +
        //                $"SELECT * FROM {fullTable} {(string.IsNullOrWhiteSpace(alias) ? "" : alias)} " +
        //                $"{(hasWhereClause ? $"WHERE {whereText}" : "")}";


        //            //  return GetDataTableMSSQL(select, conString);
        //            // DataTable oldData = GetDataTableMSSQL(select, conn, tran);
        //            DataTable oldData = GetDataTableMSSQL(select, conString);


        //            return oldData;

        //        }
        //    }

        //    return null;
        //}


        private DataTable HandleDeleteMSSQL(string query,string cteBlock,string conString,out string tableName,out string whereClause,out bool hasWhereClause)
        {
            tableName = null;
            whereClause = null;
            hasWhereClause = false;

            try
            {
                TGSqlParser parser = new TGSqlParser(EDbVendor.dbvmssql);
                parser.sqltext = query;

                if (parser.parse() != 0 ||
                    parser.sqlstatements.Count == 0)
                    return null;

                var stmt = parser.sqlstatements[0] as TDeleteSqlStatement;

                if (stmt == null)
                    return null;

                var target = stmt.TargetTable;

                string schema = target?.TableName?.SchemaString;
                string table = target?.TableName?.ToString();
                string alias = target?.AliasName;

                string fullTable = null;

                if (!string.IsNullOrWhiteSpace(table))
                {
                    string fromTable;
                    string fromAlias;

                    if (GetFromTableMSSQL(
                            query,
                            table,
                            out fromTable,
                            out fromAlias))
                    {
                        fullTable = fromTable;
                        alias = fromAlias;
                    }
                    else
                    {
                        fullTable =
                            !string.IsNullOrEmpty(schema) &&
                            !table.StartsWith(schema + ".")
                                ? $"{schema}.{table}"
                                : table;
                    }
                }

                if (string.IsNullOrWhiteSpace(fullTable))
                    return null;

                tableName = fullTable;

                // ------------------------------------------------------------
                // WHERE
                // ------------------------------------------------------------

                string whereText =
                    stmt.WhereClause?.ToString()?.Trim() ?? "";

                if (whereText.StartsWith(
                        "WHERE ",
                        StringComparison.OrdinalIgnoreCase))
                {
                    whereText = whereText.Substring(6).Trim();
                }

                whereClause = whereText;
                hasWhereClause = !string.IsNullOrWhiteSpace(whereText);

                // ------------------------------------------------------------
                // SELECT OLD DATA
                // ------------------------------------------------------------

                string select;

                if (!string.IsNullOrWhiteSpace(alias))
                {
                    select =
                        $"{(string.IsNullOrWhiteSpace(cteBlock) ? "" : cteBlock.Trim() + "\n")}" +
                        $"SELECT {alias}.* FROM {fullTable} {alias}" +
                        $"{(hasWhereClause ? " WHERE " + whereText : "")}";
                }
                else
                {
                    select =
                        $"{(string.IsNullOrWhiteSpace(cteBlock) ? "" : cteBlock.Trim() + "\n")}" +
                        $"SELECT * FROM {fullTable}" +
                        $"{(hasWhereClause ? " WHERE " + whereText : "")}";
                }

                return GetDataTableMSSQL(select, conString);
            }
            catch (Exception ex)
            {
                Logger.LogError("HandleDeleteMSSQL Error", ex);
                return null;
            }
        }


        private bool GetFromTableMSSQL(string query,string targetAlias,out string fullTable,out string alias)
        {
            fullTable = null;
            alias = null;

            if (string.IsNullOrWhiteSpace(query))
                return false;

            var match = Regex.Match(
                query,
                @"\bFROM\s+" +
                @"((?:\[[^\]]+\]|[\w]+)" +
                @"(?:\s*\.\s*(?:\[[^\]]+\]|[\w]+))?)" +
                @"\s+(?:AS\s+)?" +
                @"(\[[^\]]+\]|\w+)",
                RegexOptions.IgnoreCase);

            if (!match.Success)
                return false;

            fullTable = match.Groups[1].Value.Trim();
            alias = match.Groups[2].Value.Trim();

            string cleanTargetAlias =
                targetAlias?.Trim('[', ']');

            string cleanAlias =
                alias.Trim('[', ']');

            if (!string.Equals(
                    cleanTargetAlias,
                    cleanAlias,
                    StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return true;
        }

        //private bool GetDeleteFromTableMSSQL(string query,string targetAlias,out string fullTable,out string alias)
        //{
        //    fullTable = null;
        //    alias = null;

        //    if (string.IsNullOrWhiteSpace(query))
        //        return false;



        //    var match = Regex.Match(
        //        query,
        //        @"\bFROM\s+" +
        //        @"((?:\[[^\]]+\]|[\w]+)" +
        //        @"(?:\s*\.\s*(?:\[[^\]]+\]|[\w]+))?)" +
        //        @"\s+(?:AS\s+)?" +
        //        @"(\[[^\]]+\]|\w+)",
        //        RegexOptions.IgnoreCase);

        //    if (!match.Success)
        //        return false;

        //    fullTable = match.Groups[1].Value.Trim();
        //    alias = match.Groups[2].Value.Trim();

        //    string cleanTargetAlias =
        //        targetAlias?.Trim('[', ']');

        //    string cleanAlias =
        //        alias.Trim('[', ']');

        //    if (!string.Equals(
        //            cleanTargetAlias,
        //            cleanAlias,
        //            StringComparison.OrdinalIgnoreCase))
        //    {
        //        return false;
        //    }

        //    return true;
        //}


        private DataTable HandleMergeMSSQL(string query, string cteBlock, string conString, out string tableName)
        {
            tableName = null;

            if (string.IsNullOrWhiteSpace(query))
                return null;

            TGSqlParser parser = new TGSqlParser(EDbVendor.dbvmssql)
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
                var target = stmt.TargetTable;

                if (target?.TableName == null)
                    return null;

                string table = target.TableName.ToString();
                string alias = target.AliasName ?? "tgt";

                tableName = table;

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

                string onClause = null;

                var onMatch = Regex.Match(query,
                    @"ON\s*\((.*?)\)",
                    RegexOptions.IgnoreCase | RegexOptions.Singleline);

                if (onMatch.Success)
                    onClause = onMatch.Groups[1].Value.Trim();

                List<string> updateCols = new List<string>();

                var updateMatch = Regex.Match(query,
                    @"UPDATE\s+SET\s+(.*?)(WHEN|DELETE|INSERT|$)",
                    RegexOptions.IgnoreCase | RegexOptions.Singleline);

                if (updateMatch.Success)
                {
                    foreach (var part in updateMatch.Groups[1].Value.Split(','))
                    {
                        string col = part.Split('=')[0].Trim().Replace("\"", "");

                        if (!string.IsNullOrWhiteSpace(col))
                            updateCols.Add(col);
                    }
                }

                List<string> insertCols = new List<string>();

                var insertMatch = Regex.Match(query,
                    @"INSERT\s*\((.*?)\)",
                    RegexOptions.IgnoreCase | RegexOptions.Singleline);

                if (insertMatch.Success)
                {
                    foreach (var col in insertMatch.Groups[1].Value.Split(','))
                    {
                        string c = col.Trim().Replace("\"", "");

                        if (!string.IsNullOrWhiteSpace(c))
                            insertCols.Add(c);
                    }
                }

                List<string> finalCols = updateCols
                    .Concat(insertCols)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                string columnList =
                    finalCols.Count > 0
                    ? string.Join(", ", finalCols.Select(c => $"{alias}.{c}"))
                    : $"{alias}.*";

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

                DataTable oldData = GetDataTableMSSQL(innerQuery, conString);

                return oldData;
            }
            catch (Exception ex)
            {
                Logger.LogError("HandleMergeMSSQL Error", ex);
                return null;
            }
        }


        private DataTable GetDataTableMSSQL(string query, string conString)
        {

            //DebugLog("GetDataTableMSSQL triggered");

            using (SqlConnection conn = new SqlConnection(conString))
            {
                conn.Open();

                using (SqlCommand cmd = new SqlCommand(query, conn))
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }

        private List<string> GetPrimaryKeyColumnsMSSQL(string tableName, string conString)
        {
            var columns = new List<string>();

            const string sql = @"
        SELECT c.name
        FROM sys.indexes i
        INNER JOIN sys.index_columns ic
            ON i.object_id = ic.object_id
            AND i.index_id = ic.index_id
        INNER JOIN sys.columns c
            ON ic.object_id = c.object_id
            AND ic.column_id = c.column_id
        WHERE i.is_primary_key = 1
          AND i.object_id = OBJECT_ID(@TableName)
        ORDER BY ic.key_ordinal;";

            using (var conn = new SqlConnection(conString))
            using (var cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@TableName", tableName);

                conn.Open();

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        columns.Add(reader.GetString(0));
                    }
                }
            }

            return columns;
        }


        private DataTable BuildSelectByPrimaryKeysBatchMSSQL(string tableName,DataTable oldData,List<string> primaryKeyColumns, string conString)
        {
            //DebugLog("BuildSelectByPrimaryKeysBatchMSSQL triggered");


            if (oldData == null ||oldData.Rows.Count == 0 ||primaryKeyColumns == null ||primaryKeyColumns.Count == 0)
            {
                return null;
            }

            DataTable finalResult = null;

            int batchSize = 1000;

            for (int i = 0; i < oldData.Rows.Count; i += batchSize)
            {
                int count = Math.Min(
                    batchSize,
                    oldData.Rows.Count - i);

                DataTable batchData = oldData.AsEnumerable().Skip(i).Take(count).CopyToDataTable();

                string batchQuery = BuildSelectByPrimaryKeysMSSQL(tableName,batchData,primaryKeyColumns);

                if (string.IsNullOrWhiteSpace(batchQuery))
                    continue;

                DataTable batchResult = GetDataTableMSSQL(batchQuery, conString);

                if (batchResult == null)
                    continue;

                if (finalResult == null)
                    finalResult = batchResult.Clone();

                finalResult.Merge(batchResult);
            }

            return finalResult;
        }

        private string BuildSelectByPrimaryKeysMSSQL(string tableName, DataTable oldData, List<string> primaryKeyColumns)
        {

            //DebugLog("BuildSelectByPrimaryKeysMSSQL triggered");


            if (oldData == null || oldData.Rows.Count == 0 || primaryKeyColumns == null || primaryKeyColumns.Count == 0)
            {
                return null;
            }

            var conditions = new List<string>();

            foreach (string pkColumn in primaryKeyColumns)
            {
                if (!oldData.Columns.Contains(pkColumn))
                    return null;
            }

            // Single primary key
            if (primaryKeyColumns.Count == 1)
            {
                string pk = primaryKeyColumns[0];

                var values = new List<string>();

                foreach (DataRow row in oldData.Rows)
                {
                    object value = row[pk];

                    if (value == DBNull.Value)
                        continue;

                    values.Add(ToSqlLiteral(value));
                }

                if (values.Count == 0)
                    return null;

                return
                    $"SELECT * FROM {tableName} " +
                    $"WHERE {QuoteIdentifier(pk)} IN ({string.Join(",", values)})";
            }

            // Composite primary key
            var rowConditions = new List<string>();

            foreach (DataRow row in oldData.Rows)
            {
                var parts = new List<string>();

                foreach (string pk in primaryKeyColumns)
                {
                    object value = row[pk];

                    if (value == DBNull.Value)
                        return null;

                    parts.Add(
                        $"{QuoteIdentifier(pk)} = {ToSqlLiteral(value)}");
                }

                rowConditions.Add("(" + string.Join(" AND ", parts) + ")");
            }

            return
                $"SELECT * FROM {tableName} " +
                $"WHERE {string.Join(" OR ", rowConditions)}";
        }

     
        private string ToSqlLiteral(object value)
        {
            if (value == null || value == DBNull.Value)
                return "NULL";

            if (value is string ||value is char || value is Guid)
            {
                return "'" +
                    value.ToString().Replace("'", "''") +
                    "'";
            }

            if (value is DateTime)
            {
                DateTime dt = (DateTime)value;

                return "'" +
                    dt.ToString("yyyy-MM-dd HH:mm:ss.fff") +
                    "'";
            }

            if (value is bool)
            {
                bool b = (bool)value;

                return b ? "1" : "0";
            }

            if (value is decimal || value is double || value is float || value is int || value is long || value is short || value is byte)
            {
                return Convert.ToString(
                    value,
                    System.Globalization.CultureInfo.InvariantCulture);
            }

            return "'" +
                value.ToString().Replace("'", "''") +
                "'";
        }

        private string QuoteIdentifier(string name)
        {
            return "[" + name.Replace("]", "]]") + "]";
        }





        //+++++++++++++++++++POSTGRESQL==========================




        //private DataTable HandleUpdatePostgreSQL(string query,string cteBlock,string conString,out string tableName,out string whereClause, out bool hasWhereClause)
        //{
        //    tableName = null;
        //    whereClause = null;
        //    hasWhereClause = false;

        //    if (string.IsNullOrWhiteSpace(query))
        //        return null;

        //    TGSqlParser parser = new TGSqlParser(EDbVendor.dbvpostgresql);

        //    parser.sqltext = query;

        //    if (parser.parse() != 0 ||
        //        parser.sqlstatements.Count == 0)
        //    {
        //        Logger.LogError("PostgreSQLParserError",new Exception(parser.Errormessage));

        //        return null;
        //    }

        //    var stmt =
        //        parser.sqlstatements[0]
        //        as TUpdateSqlStatement;

        //    if (stmt == null)
        //        return null;

        //    try
        //    {
        //        // ---------------------------------------------------------
        //        // TABLE
        //        // ---------------------------------------------------------

        //        var target = stmt.TargetTable;

        //        if (target?.TableName == null)
        //            return null;

        //        string schema = target.TableName.SchemaString;

        //        string table = target.TableName.ToString();

        //        string alias = target.AliasName;

        //        string fullTable;

        //        if (!string.IsNullOrEmpty(schema) &&
        //            !table.StartsWith(
        //                schema + ".",
        //                StringComparison.OrdinalIgnoreCase))
        //        {
        //            fullTable = $"{schema}.{table}";
        //        }
        //        else
        //        {
        //            fullTable = table;
        //        }

        //        tableName = fullTable;

        //        // ---------------------------------------------------------
        //        // WHERE
        //        // ---------------------------------------------------------

        //        string whereText =stmt.WhereClause?.ToString()?.Trim()?? "";

        //        if (whereText.StartsWith(
        //            "WHERE ",
        //            StringComparison.OrdinalIgnoreCase))
        //        {
        //            whereText =
        //                whereText.Substring(6).Trim();
        //        }

        //        whereClause = whereText;

        //        hasWhereClause = !string.IsNullOrWhiteSpace(whereText);

        //        // ---------------------------------------------------------
        //        // SELECT OLD DATA
        //        //
        //        // PostgreSQL:
        //        // ctid = physical row version identifier
        //        // ---------------------------------------------------------

        //        string innerQuery;

        //        if (!string.IsNullOrWhiteSpace(alias))
        //        {
        //            innerQuery =
        //                $"{(string.IsNullOrWhiteSpace(cteBlock)
        //                    ? ""
        //                    : cteBlock.Trim() + "\n")}" +

        //                $"SELECT {alias}.*, " +
        //                $"{alias}.ctid AS ROW_ID " +

        //                $"FROM {fullTable} {alias} " +

        //                $"{(hasWhereClause
        //                    ? "WHERE " + whereText
        //                    : "")}";
        //        }
        //        else
        //        {
        //            innerQuery =
        //                $"{(string.IsNullOrWhiteSpace(cteBlock)
        //                    ? ""
        //                    : cteBlock.Trim() + "\n")}" +

        //                $"SELECT a.*, " +
        //                $"a.ctid AS ROW_ID " +

        //                $"FROM {fullTable} a " +

        //                $"{(hasWhereClause
        //                    ? "WHERE " + whereText
        //                    : "")}";
        //        }

        //        DataTable oldData = GetDataTablePostgreSQL(innerQuery,conString);

        //        return oldData;
        //    }
        //    catch (Exception ex)
        //    {
        //        Logger.LogError("HandleUpdatePostgreSQL Error",ex);

        //        return null;
        //    }
        //}

        //private DataTable HandleDeletePostgreSQL(string query,string cteBlock,string conString,out string tableName,out string whereClause,out bool hasWhereClause)
        //{
        //    tableName = null;
        //    whereClause = null;
        //    hasWhereClause = false;

        //    if (string.IsNullOrWhiteSpace(query))
        //        return null;

        //    TGSqlParser parser =new TGSqlParser(EDbVendor.dbvpostgresql);

        //    parser.sqltext = query;

        //    if (parser.parse() == 0 &&
        //        parser.sqlstatements.Count > 0)
        //    {
        //        var stmt =parser.sqlstatements[0]as TDeleteSqlStatement;

        //        if (stmt != null)
        //        {
        //            var target =stmt.TargetTable;

        //            if (target?.TableName == null)
        //                return null;

        //            string schema = target.TableName.SchemaString;

        //            string table = target.TableName.ToString();

        //            string alias = target.AliasName;

        //            string fullTable;

        //            if (!string.IsNullOrEmpty(schema) &&
        //                !table.StartsWith(
        //                    schema + ".",
        //                    StringComparison.OrdinalIgnoreCase))
        //            {
        //                fullTable =$"{schema}.{table}";
        //            }
        //            else
        //            {
        //                fullTable = table;
        //            }

        //            tableName = fullTable;

        //            // -----------------------------------------------------
        //            // WHERE
        //            // -----------------------------------------------------

        //            string whereText = stmt.WhereClause?.ToString()?.Trim()?? "";

        //            if (whereText.StartsWith(
        //                "WHERE ",
        //                StringComparison.OrdinalIgnoreCase))
        //            {
        //                whereText = whereText.Substring(6).Trim();
        //            }

        //            whereClause = whereText;

        //            hasWhereClause = !string.IsNullOrWhiteSpace(whereText);

        //            // -----------------------------------------------------
        //            // SELECT OLD DATA
        //            // -----------------------------------------------------

        //            string select =
        //                $"{(string.IsNullOrWhiteSpace(cteBlock)
        //                    ? ""
        //                    : cteBlock + "\n")}" +

        //                $"SELECT * FROM {fullTable} " +

        //                $"{(string.IsNullOrWhiteSpace(alias)
        //                    ? ""
        //                    : alias + " ")}" +

        //                $"{(hasWhereClause
        //                    ? $"WHERE {whereText}"
        //                    : "")}";

        //            return GetDataTablePostgreSQL(select,conString);
        //        }
        //    }

        //    return null;
        //}

        //private DataTable HandleMergePostgreSQL(string query,string cteBlock,string conString,out string tableName)
        //{
        //    tableName = null;

        //    if (string.IsNullOrWhiteSpace(query))
        //        return null;

        //    TGSqlParser parser =new TGSqlParser(EDbVendor.dbvpostgresql);

        //    parser.sqltext = query;

        //    if (parser.parse() != 0 || parser.sqlstatements.Count == 0)
        //    {
        //        Logger.LogError("PostgreSQL MERGE Parser Error", new Exception(parser.Errormessage));

        //        return null;
        //    }

        //    var stmt =
        //        parser.sqlstatements[0]
        //        as TMergeSqlStatement;

        //    if (stmt == null)
        //        return null;

        //    try
        //    {
        //        // ---------------------------------------------------------
        //        // TARGET TABLE
        //        // ---------------------------------------------------------

        //        var target =
        //            stmt.TargetTable;

        //        if (target?.TableName == null)
        //            return null;

        //        string schema =target.TableName.SchemaString;

        //        string table =target.TableName.ToString();

        //        string alias =target.AliasName ?? "tgt";

        //        string fullTable;

        //        if (!string.IsNullOrEmpty(schema) &&
        //            !table.StartsWith(
        //                schema + ".",
        //                StringComparison.OrdinalIgnoreCase))
        //        {
        //            fullTable =
        //                $"{schema}.{table}";
        //        }
        //        else
        //        {
        //            fullTable = table;
        //        }

        //        tableName = fullTable;

        //        // ---------------------------------------------------------
        //        // USING
        //        // ---------------------------------------------------------

        //        string usingBlock = null;
        //        string srcAlias = "src";

        //        var usingMatch = Regex.Match(
        //            query,
        //            @"USING\s*(\((?>[^()]+|\((?<Depth>)|\)(?<-Depth>))*(?(Depth)(?!))\))\s*(\w+)?",
        //            RegexOptions.IgnoreCase |
        //            RegexOptions.Singleline);

        //        if (usingMatch.Success)
        //        {
        //            usingBlock =
        //                usingMatch.Groups[1]
        //                .Value
        //                .Trim();

        //            if (usingMatch.Groups[3].Success)
        //            {
        //                srcAlias =
        //                    usingMatch.Groups[3]
        //                    .Value
        //                    .Trim();
        //            }
        //        }

        //        // ---------------------------------------------------------
        //        // ON
        //        // ---------------------------------------------------------

        //        string onClause = null;

        //        var onMatch = Regex.Match(
        //            query,
        //            @"ON\s*\((.*?)\)",
        //            RegexOptions.IgnoreCase |
        //            RegexOptions.Singleline);

        //        if (onMatch.Success)
        //        {
        //            onClause =
        //                onMatch.Groups[1]
        //                .Value
        //                .Trim();
        //        }

        //        // ---------------------------------------------------------
        //        // UPDATE COLUMNS
        //        // ---------------------------------------------------------

        //        List<string> updateCols =
        //            new List<string>();

        //        var updateMatch = Regex.Match(
        //            query,
        //            @"UPDATE\s+SET\s+(.*?)(WHEN|DELETE|INSERT|$)",
        //            RegexOptions.IgnoreCase |
        //            RegexOptions.Singleline);

        //        if (updateMatch.Success)
        //        {
        //            string setPart =
        //                updateMatch.Groups[1].Value;

        //            foreach (string part
        //                     in setPart.Split(','))
        //            {
        //                string col =
        //                    part
        //                    .Split('=')[0]
        //                    .Trim()
        //                    .Replace("\"", "");

        //                if (!string.IsNullOrWhiteSpace(col) &&
        //                    !updateCols.Contains(
        //                        col,
        //                        StringComparer.OrdinalIgnoreCase))
        //                {
        //                    updateCols.Add(col);
        //                }
        //            }
        //        }

        //        // ---------------------------------------------------------
        //        // INSERT COLUMNS
        //        // ---------------------------------------------------------

        //        List<string> insertCols =
        //            new List<string>();

        //        var insertMatch = Regex.Match(
        //            query,
        //            @"INSERT\s*\((.*?)\)",
        //            RegexOptions.IgnoreCase |
        //            RegexOptions.Singleline);

        //        if (insertMatch.Success)
        //        {
        //            foreach (string col
        //                     in insertMatch.Groups[1]
        //                     .Value
        //                     .Split(','))
        //            {
        //                string c =
        //                    col
        //                    .Trim()
        //                    .Replace("\"", "");

        //                if (!string.IsNullOrWhiteSpace(c))
        //                {
        //                    insertCols.Add(c);
        //                }
        //            }
        //        }

        //        // ---------------------------------------------------------
        //        // FINAL COLUMNS
        //        // ---------------------------------------------------------

        //        List<string> finalCols =
        //            updateCols
        //            .Concat(insertCols)
        //            .Distinct(
        //                StringComparer.OrdinalIgnoreCase)
        //            .ToList();

        //        string columnList;

        //        if (finalCols.Count > 0)
        //        {
        //            columnList =
        //                string.Join(
        //                    ", ",
        //                    finalCols.Select(
        //                        c => $"{alias}.{c}"));
        //        }
        //        else
        //        {
        //            columnList =
        //                $"{alias}.*";
        //        }

        //        // ---------------------------------------------------------
        //        // BUILD SELECT
        //        // ---------------------------------------------------------

        //        string innerQuery;

        //        if (!string.IsNullOrEmpty(usingBlock) &&
        //            !string.IsNullOrEmpty(onClause))
        //        {
        //            innerQuery =
        //                $"{(string.IsNullOrEmpty(cteBlock)
        //                    ? ""
        //                    : cteBlock + "\n")}" +

        //                $"SELECT {columnList}, " +
        //                $"{alias}.ctid AS ROW_ID " +

        //                $"FROM {fullTable} {alias} " +

        //                $"JOIN {usingBlock} {srcAlias} " +

        //                $"ON {onClause}";
        //        }
        //        else
        //        {
        //            innerQuery =
        //                $"SELECT {columnList}, " +
        //                $"{alias}.ctid AS ROW_ID " +

        //                $"FROM {fullTable} {alias}";
        //        }

        //        return GetDataTablePostgreSQL(innerQuery,conString);
        //    }
        //    catch (Exception ex)
        //    {
        //        Logger.LogError("HandleMergePostgreSQL Error",ex);

        //        return null;
        //    }
        //}


        //===============================================PostgreSql=======================================================



        public JsonResult CommandExecutePostgreSQL(string IPAddressId,string DatabaseName,string SID,string QueryText,int queryId,string Command_Type,string TICKETID,string DB_LANGUAGE)
        {
            if (Session["QueryLogs"] != null ||Session["TransactionManager"] != null)
            {
                return Json(new
                {
                    statuss = "SessionExpired",
                    message = "Session Already Available kindly open in New Window"
                }, JsonRequestBehavior.AllowGet);
            }

            Session["QueryLogs"] = null;
            Session["TransactionManager"] = null;

            string tableName = null;
            string whereClause = null;
            bool hasWhereClause = false;
            string formattedQuery = "";

            PostgreSqlTransactionManager transactionManager = null;

            string spoolBasePath = ConfigurationManager.AppSettings["SpoolBasePath"];
            string spoolDirectory = Path.Combine(spoolBasePath, DateTime.Now.ToString("yyyy-MM-dd"));

            List<int> affectedRowsList = new List<int>();

            int totalAffectedRows = 0;

            string conString = GetConnectionString(IPAddressId,DatabaseName,SID,DB_LANGUAGE);

            transactionManager =new PostgreSqlTransactionManager(conString);

            List<QueryExecutionLog> logs =new List<QueryExecutionLog>();

            try
            {
                if (!string.Equals(Command_Type,"DML",StringComparison.OrdinalIgnoreCase))
                {
                    throw new ArgumentException("Invalid Command_Type.");
                }
                var queries = SplitQueries(QueryText);

                foreach (var query in queries)
                {
                    string cleanedQuery = Regex.Replace(query,@"--.*?$","",RegexOptions.Multiline);

                    cleanedQuery = Regex.Replace(cleanedQuery,@"/\*.*?\*/","",RegexOptions.Singleline).Trim();

                    if (string.IsNullOrWhiteSpace(cleanedQuery))
                        continue;

                    DataTable oldData = GetOldDataForPostgreSQL(
                                        cleanedQuery,
                                        conString,
                                        out tableName,
                                        out whereClause,
                                        out hasWhereClause);




                    //List<string> rowIds = new List<string>();
                    //if (oldData != null && oldData.Rows.Count > 0 && oldData.Columns.Contains("ROW_ID"))
                    //{
                    //    foreach (DataRow row in oldData.Rows)
                    //    {
                    //        rowIds.Add(row["ROW_ID"].ToString());
                    //    }

                    //    oldData.Columns.Remove("ROW_ID");
                    //}




                    List<string> primaryKeyColumns = new List<string>();

                    if (!string.IsNullOrWhiteSpace(tableName))
                    {
                        primaryKeyColumns = GetPrimaryKeyColumnsPostgreSQL(tableName,conString);
                    }


                    logs.Add(new QueryExecutionLog
                    {
                        Query = cleanedQuery,
                        OldData = oldData,
                        TableName = tableName,
                        PrimaryKeyColumns = primaryKeyColumns,
                        Status = "Pending",
                        Timestamp = DateTime.Now
                    });
                }
                transactionManager.StartTransaction();

                //try
                //{
                //    SetQidPostgreSQL(transactionManager.Connection,transactionManager.Transaction,queryId);

                //    var session = GetSessionInfoPostgreSQL(transactionManager.Connection,transactionManager.Transaction);

                //    if (session != null)
                //    {
                //        SaveSessionId(queryId,session.SessionId);
                //    }
                //}
                //catch (Exception ex)
                //{
                //    Logger.LogError("SessionInitError",ex);
                //}


                for (int i = 0; i < logs.Count; i++)
                {
                    formattedQuery = logs[i].Query;

                    int affectedRows;

                    using (NpgsqlCommand cmd =new NpgsqlCommand(formattedQuery,transactionManager.Connection,transactionManager.Transaction))
                    {
                        affectedRows = cmd.ExecuteNonQuery();
                    }

                    logs[i].AffectedRows = affectedRows;
                    logs[i].Status = "Success";

                    affectedRowsList.Add(affectedRows);
                    totalAffectedRows += affectedRows;
                }

                Session["QueryLogs"] = logs;
                Session["TransactionManager"] = transactionManager;

                return Json(new
                {
                    responseStatus = "PendingConfirmation",
                    affectedRowsList = affectedRowsList
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                try
                {
                    transactionManager?.RollbackTransaction();
                    transactionManager?.Dispose();
                }
                catch
                {

                    Logger.LogErrorForModel("CommandExecutePostgreSQL", "ExceptionError", ex);

                }

                if (!Directory.Exists(spoolDirectory))
                {
                    Directory.CreateDirectory(spoolDirectory);
                }

                string uniqueFileName = $"OAS{TICKETID}Qid_{queryId}";

                string spoolFileName = $"{uniqueFileName}.txt";

                string spoolFilePath =Path.Combine(spoolDirectory,spoolFileName);

                string errorLog =$"\n\nQuery: {formattedQuery}" +
                    $"\nError: {ex.Message}" +
                    $"\nTimestamp: {DateTime.Now}" +
                    "\n\n** ALL Query has been RollBacked " +
                    "As Error Occured while Executing Query";

                System.IO.File.AppendAllText(spoolFilePath,errorLog);

                LogSpool(queryId,spoolFilePath,spoolFileName);

                _IDBConfig.QueryAllocationOracle("DT",queryId,ex.Message);

                _IDBConfig.InsertAudit_errorDataOracle(
                    Convert.ToString(Session["UserId"]),
                    Convert.ToString(Session["UserId"]),
                    Convert.ToString(Session["IPAddressId"]),
                    Convert.ToString(Session["DatabaseName"]),
                    queryId,
                    ex.Message,
                    QueryText,
                    DateTime.Now,
                    "DT",
                    "DT");

                Session["TransactionManager"] = null;
                Session["QueryLogs"] = null;

                return Json(new
                {
                    responseStatus = "Error",
                    message = ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }

        //private DataTable GetOldDataForPostgreSQL(string query,string conString,out string tableName,out string whereClause,out bool hasWhereClause)
        //{
        //    tableName = null;
        //    whereClause = null;
        //    hasWhereClause = false;

        //    DataTable oldData = null;

        //    // Remove comments
        //    string cleanedQuery = Regex.Replace(query,@"--.*?$","",RegexOptions.Multiline);

        //    cleanedQuery = Regex.Replace(cleanedQuery,@"/\*.*?\*/","",RegexOptions.Singleline).Trim();

        //    // Extract CTE block
        //    string cteBlock = "";
        //    string remainingQuery = cleanedQuery;

        //    var cteMatch = Regex.Match(cleanedQuery,@"^(WITH\s+(?:.|\n)*?)\b(UPDATE|DELETE|MERGE|INSERT)\b",RegexOptions.IgnoreCase);

        //    if (cteMatch.Success)
        //    {
        //        cteBlock = cteMatch.Groups[1].Value.Trim();

        //        remainingQuery =cleanedQuery.Substring(cteBlock.Length).TrimStart();
        //    }

        //    string upperQuery =remainingQuery.ToUpperInvariant();

        //    try
        //    {
        //        if (upperQuery.StartsWith("UPDATE"))
        //        {
        //            oldData = HandleUpdatePostgreSQL(
        //                remainingQuery,
        //                cteBlock,
        //                conString,
        //                out tableName,
        //                out whereClause,
        //                out hasWhereClause);
        //        }
        //        else if (upperQuery.StartsWith("DELETE"))
        //        {
        //            oldData = HandleDeletePostgreSQL(
        //                remainingQuery,
        //                cteBlock,
        //                conString,
        //                out tableName,
        //                out whereClause,
        //                out hasWhereClause);
        //        }
        //        else if (upperQuery.StartsWith("MERGE"))
        //        {
        //            oldData = HandleMergePostgreSQL(
        //                remainingQuery,
        //                cteBlock,
        //                conString,
        //                out tableName);
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        Logger.LogError("GetOldDataForQueryPostgreSQL",ex);
        //    }

        //    return oldData;
        //}
















        //private DataTable HandleUpdatePostgreSQL(string query,string cteBlock,string conString,out string tableName,out string whereClause,out bool hasWhereClause)
        //{
        //    tableName = null;
        //    whereClause = null;
        //    hasWhereClause = false;

        //    if (string.IsNullOrWhiteSpace(query))
        //        return null;

        //    try
        //    {
        //        TGSqlParser parser = new TGSqlParser(EDbVendor.dbvpostgresql);
        //        parser.sqltext = query;

        //        if (parser.parse() != 0 || parser.sqlstatements.Count == 0)
        //        {
        //            Logger.LogError(
        //                "PostgreSQLParserError",
        //                new Exception(parser.Errormessage)
        //            );

        //            return null;
        //        }

        //        TUpdateSqlStatement stmt =
        //            parser.sqlstatements[0] as TUpdateSqlStatement;

        //        if (stmt == null)
        //            return null;

        //        var target = stmt.TargetTable;

        //        if (target == null || target.TableName == null)
        //            return null;

        //        string schema = target.TableName.SchemaString;
        //        string table = target.TableName.ToString();
        //        string alias = target.AliasName;

        //        string fullTable;

        //        if (!string.IsNullOrWhiteSpace(schema) &&
        //            !table.StartsWith(
        //                schema + ".",
        //                StringComparison.OrdinalIgnoreCase))
        //        {
        //            fullTable = schema + "." + table;
        //        }
        //        else
        //        {
        //            fullTable = table;
        //        }

        //        tableName = fullTable;


        //        string whereText = stmt.WhereClause == null ? "" : stmt.WhereClause.ToString().Trim();

        //        if (whereText.StartsWith("WHERE ",StringComparison.OrdinalIgnoreCase))
        //        {
        //            whereText = whereText.Substring(6).Trim();
        //        }

        //        whereClause = whereText;
        //        hasWhereClause = !string.IsNullOrWhiteSpace(whereText);

        //        string innerQuery;

        //        if (!string.IsNullOrWhiteSpace(alias))
        //        {
        //            innerQuery =
        //                (string.IsNullOrWhiteSpace(cteBlock)
        //                    ? ""
        //                    : cteBlock.Trim() + Environment.NewLine)
        //                +
        //                "SELECT " + alias + ".*, " +
        //                alias + ".ctid::text AS ROW_ID " +
        //                "FROM " + fullTable + " " + alias + " " +
        //                (hasWhereClause
        //                    ? "WHERE " + whereText
        //                    : "");
        //        }
        //        else
        //        {
        //            innerQuery =
        //                (string.IsNullOrWhiteSpace(cteBlock)
        //                    ? ""
        //                    : cteBlock.Trim() + Environment.NewLine)
        //                +
        //                "SELECT a.*, " +
        //                "a.ctid::text AS ROW_ID " +
        //                "FROM " + fullTable + " a " +
        //                (hasWhereClause
        //                    ? "WHERE " + whereText
        //                    : "");
        //        }

        //        return GetDataTablePostgreSQL(
        //            innerQuery,
        //            conString
        //        );
        //    }
        //    catch (Exception ex)
        //    {
        //        Logger.LogError(
        //            "HandleUpdatePostgreSQL Error",
        //            ex
        //        );

        //        return null;
        //    }
        //}


        //private DataTable HandleDeletePostgreSQL(string query,string cteBlock,string conString,out string tableName,out string whereClause,out bool hasWhereClause)
        //{
        //    tableName = null;
        //    whereClause = null;
        //    hasWhereClause = false;

        //    if (string.IsNullOrWhiteSpace(query))
        //        return null;

        //    try
        //    {
        //        TGSqlParser parser = new TGSqlParser(EDbVendor.dbvpostgresql);

        //        parser.sqltext = query;

        //        if (parser.parse() != 0 || parser.sqlstatements.Count == 0)
        //        {
        //            Logger.LogError(
        //                "PostgreSQLDeleteParserError",
        //                new Exception(parser.Errormessage)
        //            );

        //            return null;
        //        }

        //        TDeleteSqlStatement stmt = parser.sqlstatements[0] as TDeleteSqlStatement;

        //        if (stmt == null)
        //            return null;


        //        var target = stmt.TargetTable;

        //        if (target == null || target.TableName == null)
        //            return null;

        //        string schema = target.TableName.SchemaString;
        //        string table = target.TableName.ToString();
        //        string alias = target.AliasName;

        //        string fullTable;

        //        if (!string.IsNullOrWhiteSpace(schema) && !table.StartsWith(schema + ".",StringComparison.OrdinalIgnoreCase))
        //        {
        //            fullTable = schema + "." + table;
        //        }
        //        else
        //        {
        //            fullTable = table;
        //        }

        //        tableName = fullTable;



        //        string whereText =
        //            stmt.WhereClause == null
        //                ? ""
        //                : stmt.WhereClause.ToString().Trim();

        //        if (whereText.StartsWith(
        //            "WHERE ",
        //            StringComparison.OrdinalIgnoreCase))
        //        {
        //            whereText = whereText.Substring(6).Trim();
        //        }

        //        whereClause = whereText;
        //        hasWhereClause = !string.IsNullOrWhiteSpace(whereText);


        //        string select =
        //            (string.IsNullOrWhiteSpace(cteBlock)
        //                ? ""
        //                : cteBlock.Trim() + Environment.NewLine)
        //            +
        //            "SELECT * FROM " +
        //            fullTable +
        //            (string.IsNullOrWhiteSpace(alias)
        //                ? ""
        //                : " " + alias) +
        //            (hasWhereClause
        //                ? " WHERE " + whereText
        //                : "");

        //        return GetDataTablePostgreSQL(
        //            select,
        //            conString
        //        );
        //    }
        //    catch (Exception ex)
        //    {
        //        Logger.LogError(
        //            "HandleDeletePostgreSQL Error",
        //            ex
        //        );

        //        return null;
        //    }
        //}


        //private DataTable HandleMergePostgreSQL(string query,string cteBlock,string conString,out string tableName)
        //{
        //    tableName = null;

        //    if (string.IsNullOrWhiteSpace(query))
        //        return null;

        //    try
        //    {
        //        TGSqlParser parser = new TGSqlParser(EDbVendor.dbvpostgresql);

        //        parser.sqltext = query;

        //        if (parser.parse() != 0 || parser.sqlstatements.Count == 0)
        //        {
        //            Logger.LogError(
        //                "PostgreSQLMergeParserError",
        //                new Exception(parser.Errormessage)
        //            );

        //            return null;
        //        }

        //        TMergeSqlStatement stmt = parser.sqlstatements[0] as TMergeSqlStatement;

        //        if (stmt == null)
        //            return null;

        //        var target = stmt.TargetTable;

        //        if (target == null || target.TableName == null)
        //            return null;

        //        string schema = target.TableName.SchemaString;
        //        string table = target.TableName.ToString();
        //        string alias = target.AliasName;

        //        if (string.IsNullOrWhiteSpace(alias))
        //            alias = "tgt";

        //        string fullTable;

        //        if (!string.IsNullOrWhiteSpace(schema) && !table.StartsWith(schema + ".",StringComparison.OrdinalIgnoreCase))
        //        {
        //            fullTable = schema + "." + table;
        //        }
        //        else
        //        {
        //            fullTable = table;
        //        }

        //        tableName = fullTable;


        //        string usingBlock = null;
        //        string srcAlias = "src";

        //        System.Text.RegularExpressions.Match usingMatch = Regex.Match(query,
        //            @"USING\s*(\((?>[^()]+|\((?<Depth>)|\)(?<-Depth>))*(?(Depth)(?!))\))\s*(\w+)?",
        //            RegexOptions.IgnoreCase |
        //            RegexOptions.Singleline
        //        );

        //        if (usingMatch.Success)
        //        {
        //            usingBlock =
        //                usingMatch.Groups[1].Value.Trim();

        //            if (usingMatch.Groups.Count > 2 &&
        //                usingMatch.Groups[2].Success)
        //            {
        //                srcAlias =
        //                    usingMatch.Groups[2].Value.Trim();
        //            }
        //        }


        //        string onClause = null;

        //        System.Text.RegularExpressions.Match onMatch = Regex.Match(
        //            query,
        //            @"\bON\s*\((.*?)\)",
        //            RegexOptions.IgnoreCase |
        //            RegexOptions.Singleline
        //        );

        //        if (onMatch.Success)
        //        {
        //            onClause =
        //                onMatch.Groups[1].Value.Trim();
        //        }

        //        // =========================================================
        //        // UPDATE COLUMNS
        //        // =========================================================

        //        List<string> updateCols = new List<string>();

        //        System.Text.RegularExpressions.Match updateMatch = Regex.Match(
        //            query,
        //            @"UPDATE\s+SET\s+(.*?)(WHEN|DELETE|INSERT|$)",
        //            RegexOptions.IgnoreCase |
        //            RegexOptions.Singleline
        //        );

        //        if (updateMatch.Success)
        //        {
        //            string setPart =
        //                updateMatch.Groups[1].Value;

        //            string[] parts =
        //                setPart.Split(',');

        //            foreach (string part in parts)
        //            {
        //                int equalIndex =
        //                    part.IndexOf('=');

        //                if (equalIndex < 0)
        //                    continue;

        //                string col =
        //                    part.Substring(
        //                        0,
        //                        equalIndex)
        //                    .Trim()
        //                    .Replace("\"", "");


        //                int dotIndex = col.LastIndexOf('.');

        //                if (dotIndex >= 0)
        //                {
        //                    col =
        //                        col.Substring(dotIndex + 1)
        //                        .Trim();
        //                }

        //                if (!string.IsNullOrWhiteSpace(col) &&
        //                    !updateCols.Contains(
        //                        col,
        //                        StringComparer.OrdinalIgnoreCase))
        //                {
        //                    updateCols.Add(col);
        //                }
        //            }
        //        }

        //        List<string> insertCols =
        //            new List<string>();

        //        System.Text.RegularExpressions.Match insertMatch = Regex.Match(
        //            query,
        //            @"INSERT\s*\((.*?)\)",
        //            RegexOptions.IgnoreCase |
        //            RegexOptions.Singleline
        //        );

        //        if (insertMatch.Success)
        //        {
        //            string columnPart =
        //                insertMatch.Groups[1].Value;

        //            string[] columns =
        //                columnPart.Split(',');

        //            foreach (string column in columns)
        //            {
        //                string col =
        //                    column
        //                    .Trim()
        //                    .Replace("\"", "");

        //                if (!string.IsNullOrWhiteSpace(col) &&
        //                    !insertCols.Contains(
        //                        col,
        //                        StringComparer.OrdinalIgnoreCase))
        //                {
        //                    insertCols.Add(col);
        //                }
        //            }
        //        }

        //        List<string> finalCols =
        //            updateCols
        //            .Concat(insertCols)
        //            .Distinct(
        //                StringComparer.OrdinalIgnoreCase)
        //            .ToList();

        //        string columnList;

        //        if (finalCols.Count > 0)
        //        {
        //            columnList =
        //                string.Join(
        //                    ", ",
        //                    finalCols.Select(
        //                        c => alias + "." + c
        //                    )
        //                );
        //        }
        //        else
        //        {
        //            columnList =
        //                alias + ".*";
        //        }


        //        string innerQuery;

        //        if (!string.IsNullOrWhiteSpace(usingBlock) &&
        //            !string.IsNullOrWhiteSpace(onClause))
        //        {
        //            innerQuery =
        //                (string.IsNullOrWhiteSpace(cteBlock)
        //                    ? ""
        //                    : cteBlock.Trim() + Environment.NewLine)
        //                +
        //                "SELECT " +
        //                columnList +
        //                ", " +
        //                alias +
        //                ".ctid::text AS ROW_ID " +
        //                "FROM " +
        //                fullTable +
        //                " " +
        //                alias +
        //                " JOIN " +
        //                usingBlock +
        //                " " +
        //                srcAlias +
        //                " ON " +
        //                onClause;
        //        }
        //        else
        //        {
        //            innerQuery =
        //                (string.IsNullOrWhiteSpace(cteBlock)
        //                    ? ""
        //                    : cteBlock.Trim() + Environment.NewLine)
        //                +
        //                "SELECT " +
        //                columnList +
        //                ", " +
        //                alias +
        //                ".ctid::text AS ROW_ID " +
        //                "FROM " +
        //                fullTable +
        //                " " +
        //                alias;
        //        }

        //        return GetDataTablePostgreSQL(
        //            innerQuery,
        //            conString
        //        );
        //    }
        //    catch (Exception ex)
        //    {
        //        Logger.LogError(
        //            "HandleMergePostgreSQL Error",
        //            ex
        //        );

        //        return null;
        //    }
        //}






        // ================================================================
        // UPDATE
        // ================================================================




        private DataTable GetOldDataForPostgreSQL(string query, string conString, out string tableName, out string whereClause, out bool hasWhereClause)
        {
            tableName = null; whereClause = null; hasWhereClause = false; if (string.IsNullOrWhiteSpace(query)) return null;
            
            string cleanedQuery = RemoveSqlCommentsPostgreSQL(query).Trim(); 
            if (string.IsNullOrWhiteSpace(cleanedQuery)) return null; 
            string keyword = GetFirstSqlKeywordPostgreSQL(cleanedQuery); 
            try
            {
                switch (keyword)
                {
                    case "UPDATE": return HandleUpdatePostgreSQL(cleanedQuery, conString, out tableName, out whereClause, out hasWhereClause);
                    case "DELETE": return HandleDeletePostgreSQL(cleanedQuery, conString, out tableName, out whereClause, out hasWhereClause);
                    case "MERGE": return HandleMergePostgreSQL(cleanedQuery, conString, out tableName);
                    case "INSERT": return null;
                                  
                    default: throw new InvalidOperationException( "Only INSERT, UPDATE, DELETE and MERGE statements are supported.");
                }
            } 
            catch (Exception ex)
            { Logger.LogError( "GetOldDataForPostgreSQL", ex);
                
      
               
               throw; 
            }
        }


        //private DataTable HandleUpdatePostgreSQL(string query,string conString,out string tableName,out string whereClause,out bool hasWhereClause)
        //{
        //    tableName = null;
        //    whereClause = null;
        //    hasWhereClause = false;

        //    if (string.IsNullOrWhiteSpace(query))
        //        return null;

        //    try
        //    {
        //        TGSqlParser parser = new TGSqlParser(EDbVendor.dbvpostgresql);

        //        parser.sqltext = query;

        //        if (parser.parse() != 0 || parser.sqlstatements.Count == 0)
        //        {
        //            throw new InvalidOperationException(
        //                "PostgreSQL UPDATE parser error: " +
        //                parser.Errormessage);
        //        }

        //        TUpdateSqlStatement stmt = parser.sqlstatements[0] as TUpdateSqlStatement;

        //        if (stmt == null || stmt.TargetTable == null)
        //        {
        //            throw new InvalidOperationException(
        //                "Unable to identify UPDATE target table.");
        //        }

        //        var target = stmt.TargetTable;

        //        if (target.TableName == null)
        //        {
        //            throw new InvalidOperationException(
        //                "Unable to identify UPDATE table name.");
        //        }

        //        string fullTable = BuildPostgreSQLTableName(target.TableName);

        //        string alias = target.AliasName;

        //        tableName = fullTable;


        //        string whereText =stmt.WhereClause == null? "": stmt.WhereClause.ToString().Trim();

        //        if (whereText.StartsWith("WHERE ",StringComparison.OrdinalIgnoreCase))
        //        {
        //            whereText =
        //                whereText.Substring(6).Trim();
        //        }

        //        whereClause = whereText;

        //        hasWhereClause =!string.IsNullOrWhiteSpace(whereText);

        //        string selectAlias;

        //        if (!string.IsNullOrWhiteSpace(alias))
        //        {
        //            selectAlias = alias;
        //        }
        //        else
        //        {
        //            selectAlias = "t";
        //        }

        //        string fromClause = ExtractUpdateFromClausePostgreSQL(query);

        //        StringBuilder sql = new StringBuilder();

        //        sql.Append("SELECT ");
        //        sql.Append(selectAlias);
        //        sql.Append(".*, ");
        //        sql.Append(selectAlias);
        //        sql.Append(".ctid::text AS ROW_ID ");

        //        sql.Append("FROM ");
        //        sql.Append(fullTable);
        //        sql.Append(" ");
        //        sql.Append(selectAlias);

        //        if (!string.IsNullOrWhiteSpace(fromClause))
        //        {
        //            sql.Append(" FROM ");
        //            sql.Append(fromClause);
        //        }

        //        if (hasWhereClause)
        //        {
        //            sql.Append(" WHERE ");
        //            sql.Append(
        //                NormalizeWhereAliasPostgreSQL(
        //                    whereText,
        //                    alias,
        //                    selectAlias));
        //        }

        //        return GetDataTablePostgreSQL(sql.ToString(),conString);
        //    }
        //    catch (Exception ex)
        //    {
        //        Logger.LogError("HandleUpdatePostgreSQL",ex);

        //        // throw;
        //        return null;

        //    }
        //}




        private DataTable HandleUpdatePostgreSQL(string query,string conString,out string tableName,out string whereClause,out bool hasWhereClause)
        {
            tableName = null;
            whereClause = null;
            hasWhereClause = false;

            if (string.IsNullOrWhiteSpace(query))
                return null;

            try
            {
                TGSqlParser parser = new TGSqlParser(EDbVendor.dbvpostgresql);

                parser.sqltext = query;

                if (parser.parse() != 0 || parser.sqlstatements.Count == 0)
                {
                    throw new InvalidOperationException(
                        "PostgreSQL UPDATE parser error: " +
                        parser.Errormessage);
                }

                TUpdateSqlStatement stmt =
                    parser.sqlstatements[0] as TUpdateSqlStatement;

                if (stmt == null || stmt.TargetTable == null)
                {
                    throw new InvalidOperationException(
                        "Unable to identify UPDATE target table.");
                }

                var target = stmt.TargetTable;

                if (target.TableName == null)
                {
                    throw new InvalidOperationException(
                        "Unable to identify UPDATE table name.");
                }

                string fullTable = BuildPostgreSQLTableName(target.TableName);

                string alias = target.AliasName;

                tableName = fullTable;

 
                string whereText =
                    stmt.WhereClause == null
                        ? ""
                        : stmt.WhereClause.ToString().Trim();

                if (whereText.StartsWith(
                    "WHERE ",
                    StringComparison.OrdinalIgnoreCase))
                {
                    whereText =
                        whereText.Substring(6).Trim();
                }

                whereClause = whereText;

                hasWhereClause =
                    !string.IsNullOrWhiteSpace(whereText);


                string selectAlias;

                if (!string.IsNullOrWhiteSpace(alias))
                {
                    selectAlias = alias;
                }
                else
                {
                    selectAlias = "t";
                }


                string fromClause = ExtractUpdateFromClausePostgreSQL(query);



                StringBuilder sql =
                    new StringBuilder();

                sql.Append("SELECT ");
                sql.Append(selectAlias);
                sql.Append(".* ");

                sql.Append("FROM ");
                sql.Append(fullTable);
                sql.Append(" ");
                sql.Append(selectAlias);


                if (!string.IsNullOrWhiteSpace(fromClause))
                {
                    sql.Append(", ");
                    sql.Append(fromClause);
                }


                if (hasWhereClause)
                {
                    sql.Append(" WHERE ");

                    sql.Append(
                        NormalizeWhereAliasPostgreSQL(
                            whereText,
                            alias,
                            selectAlias));
                }


                return GetDataTablePostgreSQL(sql.ToString(),conString);
            }
            catch (Exception ex)
            {
                Logger.LogError("HandleUpdatePostgreSQL",ex);

                return null;
            }
        }


        //private DataTable HandleDeletePostgreSQL(string query,string conString,out string tableName,out string whereClause,out bool hasWhereClause)
        //{
        //    tableName = null;
        //    whereClause = null;
        //    hasWhereClause = false;

        //    if (string.IsNullOrWhiteSpace(query))
        //        return null;

        //    try
        //    {
        //        TGSqlParser parser =new TGSqlParser(EDbVendor.dbvpostgresql);

        //        parser.sqltext = query;

        //        if (parser.parse() != 0 ||parser.sqlstatements.Count == 0)
        //        {
        //            throw new InvalidOperationException(
        //                "PostgreSQL DELETE parser error: " +
        //                parser.Errormessage);
        //        }

        //        TDeleteSqlStatement stmt =parser.sqlstatements[0] as TDeleteSqlStatement;

        //        if (stmt == null || stmt.TargetTable == null)
        //        {
        //            throw new InvalidOperationException(
        //                "Unable to identify DELETE target table.");
        //        }

        //        var target = stmt.TargetTable;

        //        if (target.TableName == null)
        //        {
        //            throw new InvalidOperationException(
        //                "Unable to identify DELETE table name.");
        //        }

        //        string fullTable =BuildPostgreSQLTableName(target.TableName);

        //        string alias = target.AliasName;

        //        tableName = fullTable;

        //        string whereText =
        //            stmt.WhereClause == null
        //                ? ""
        //                : stmt.WhereClause.ToString().Trim();

        //        if (whereText.StartsWith(
        //                "WHERE ",
        //                StringComparison.OrdinalIgnoreCase))
        //        {
        //            whereText =
        //                whereText.Substring(6).Trim();
        //        }

        //        whereClause = whereText;

        //        hasWhereClause =
        //            !string.IsNullOrWhiteSpace(whereText);

        //        string selectAlias =
        //            !string.IsNullOrWhiteSpace(alias)
        //                ? alias
        //                : "t";


        //        string usingClause = ExtractDeleteUsingClausePostgreSQL(query);

        //        StringBuilder sql =
        //            new StringBuilder();

        //        sql.Append("SELECT ");
        //        sql.Append(selectAlias);
        //        sql.Append(".*, ");
        //        sql.Append(selectAlias);
        //        sql.Append(".ctid::text AS ROW_ID ");

        //        sql.Append("FROM ");
        //        sql.Append(fullTable);
        //        sql.Append(" ");
        //        sql.Append(selectAlias);

        //        if (!string.IsNullOrWhiteSpace(usingClause))
        //        {
        //            sql.Append(", ");
        //            sql.Append(usingClause);
        //        }

        //        if (hasWhereClause)
        //        {
        //            sql.Append(" WHERE ");
        //            sql.Append(
        //                NormalizeWhereAliasPostgreSQL(
        //                    whereText,
        //                    alias,
        //                    selectAlias));
        //        }

        //        return GetDataTablePostgreSQL(sql.ToString(),conString);
        //    }
        //    catch (Exception ex)
        //    {
        //        Logger.LogError("HandleDeletePostgreSQL",ex);

        //        //  throw;
        //         return null;

        //    }
        //}

        private DataTable HandleDeletePostgreSQL(string query,string conString,out string tableName,out string whereClause,out bool hasWhereClause)
        {
            tableName = null;
            whereClause = null;
            hasWhereClause = false;

            if (string.IsNullOrWhiteSpace(query))
                return null;

            try
            {
                TGSqlParser parser = new TGSqlParser(EDbVendor.dbvpostgresql);

                parser.sqltext = query;

                if (parser.parse() != 0 || parser.sqlstatements.Count == 0)
                {
                    throw new InvalidOperationException(
                        "PostgreSQL DELETE parser error: " +
                        parser.Errormessage);
                }

                TDeleteSqlStatement stmt = parser.sqlstatements[0] as TDeleteSqlStatement;

                if (stmt == null || stmt.TargetTable == null)
                {
                    throw new InvalidOperationException(
                        "Unable to identify DELETE target table.");
                }

                var target = stmt.TargetTable;

                if (target.TableName == null)
                {
                    throw new InvalidOperationException(
                        "Unable to identify DELETE table name.");
                }

                // Build schema.table name
                string fullTable = BuildPostgreSQLTableName(target.TableName);

                // Original DELETE target alias
                string alias = target.AliasName;

                tableName = fullTable;

                // ---------------------------------------------------------
                // Extract WHERE clause
                // ---------------------------------------------------------

                string whereText =
                    stmt.WhereClause == null
                        ? ""
                        : stmt.WhereClause.ToString().Trim();

                if (whereText.StartsWith(
                    "WHERE ",
                    StringComparison.OrdinalIgnoreCase))
                {
                    whereText =
                        whereText.Substring(6).Trim();
                }

                whereClause = whereText;

                hasWhereClause = !string.IsNullOrWhiteSpace(whereText);

                string selectAlias =
                    !string.IsNullOrWhiteSpace(alias)
                        ? alias
                        : "t";

              
                string usingClause =
                    ExtractDeleteUsingClausePostgreSQL(query);

             
                StringBuilder sql =
                    new StringBuilder();

                sql.Append("SELECT ");
                sql.Append(selectAlias);
                sql.Append(".* ");

                sql.Append("FROM ");
                sql.Append(fullTable);
                sql.Append(" ");
                sql.Append(selectAlias);

           
                //
                if (!string.IsNullOrWhiteSpace(usingClause))
                {
                    sql.Append(", ");
                    sql.Append(usingClause);
                }

                if (hasWhereClause)
                {
                    sql.Append(" WHERE ");

                    sql.Append(
                        NormalizeWhereAliasPostgreSQL(
                            whereText,
                            alias,
                            selectAlias));
                }

            
                return GetDataTablePostgreSQL(
                    sql.ToString(),
                    conString);
            }
            catch (Exception ex)
            {
                Logger.LogError(
                    "HandleDeletePostgreSQL",
                    ex);

                return null;
            }
        }


        //private DataTable HandleMergePostgreSQL(string query,string conString,out string tableName)
        //{
        //    tableName = null;

        //    if (string.IsNullOrWhiteSpace(query))
        //        return null;

        //    try
        //    {
        //        TGSqlParser parser =
        //            new TGSqlParser(EDbVendor.dbvpostgresql);

        //        parser.sqltext = query;

        //        if (parser.parse() != 0 ||
        //            parser.sqlstatements.Count == 0)
        //        {
        //            throw new InvalidOperationException(
        //                "PostgreSQL MERGE parser error: " +
        //                parser.Errormessage);
        //        }

        //        TMergeSqlStatement stmt =
        //            parser.sqlstatements[0] as TMergeSqlStatement;

        //        if (stmt == null || stmt.TargetTable == null)
        //        {
        //            throw new InvalidOperationException(
        //                "Unable to identify MERGE target table.");
        //        }

        //        var target = stmt.TargetTable;

        //        if (target.TableName == null)
        //        {
        //            throw new InvalidOperationException(
        //                "Unable to identify MERGE target table name.");
        //        }

        //        string fullTable =
        //            BuildPostgreSQLTableName(target.TableName);

        //        string targetAlias =
        //            target.AliasName;

        //        if (string.IsNullOrWhiteSpace(targetAlias))
        //            targetAlias = "tgt";

        //        tableName = fullTable;


        //        string usingSource;
        //        string sourceAlias;

        //        ExtractMergeUsingPostgreSQL(query,out usingSource,out sourceAlias);

        //        if (string.IsNullOrWhiteSpace(usingSource))
        //        {
        //            throw new InvalidOperationException(
        //                "Unable to identify MERGE USING source.");
        //        }

        //        if (string.IsNullOrWhiteSpace(sourceAlias))
        //            sourceAlias = "src";


        //        string onClause =
        //            ExtractMergeOnClausePostgreSQL(query);

        //        if (string.IsNullOrWhiteSpace(onClause))
        //        {
        //            throw new InvalidOperationException(
        //                "Unable to identify MERGE ON condition.");
        //        }


        //        string matchedCondition = ExtractMergeMatchedConditionsPostgreSQL(query);

        //        StringBuilder sql =
        //            new StringBuilder();

        //        sql.Append("SELECT ");
        //        sql.Append(targetAlias);
        //        sql.Append(".*, ");
        //        sql.Append(targetAlias);
        //        sql.Append(".ctid::text AS ROW_ID ");

        //        sql.Append("FROM ");
        //        sql.Append(fullTable);
        //        sql.Append(" ");
        //        sql.Append(targetAlias);

        //        sql.Append(" JOIN ");
        //        sql.Append(usingSource);
        //        sql.Append(" ");
        //        sql.Append(sourceAlias);

        //        sql.Append(" ON ");
        //        sql.Append(
        //            NormalizeMergeAliasesPostgreSQL(
        //                onClause,
        //                targetAlias,
        //                sourceAlias));

        //        if (!string.IsNullOrWhiteSpace(
        //                matchedCondition))
        //        {
        //            sql.Append(" WHERE ");
        //            sql.Append(
        //                NormalizeMergeAliasesPostgreSQL(
        //                    matchedCondition,
        //                    targetAlias,
        //                    sourceAlias));
        //        }

        //        return GetDataTablePostgreSQL(
        //            sql.ToString(),
        //            conString);
        //    }
        //    catch (Exception ex)
        //    {
        //        Logger.LogError("HandleMergePostgreSQL",ex);

        //         return null;


        //        // throw;
        //    }
        //}

        private DataTable HandleMergePostgreSQL(string query,string conString,out string tableName)
        {
            tableName = null;

            if (string.IsNullOrWhiteSpace(query))
                return null;

            try
            {
                TGSqlParser parser = new TGSqlParser(EDbVendor.dbvpostgresql);

                parser.sqltext = query;

                if (parser.parse() != 0 ||
                    parser.sqlstatements.Count == 0)
                {
                    throw new InvalidOperationException(
                        "PostgreSQL MERGE parser error: " +
                        parser.Errormessage);
                }

                TMergeSqlStatement stmt = parser.sqlstatements[0] as TMergeSqlStatement;

                if (stmt == null || stmt.TargetTable == null)
                {
                    throw new InvalidOperationException(
                        "Unable to identify MERGE target table.");
                }

                var target = stmt.TargetTable;

                if (target.TableName == null)
                {
                    throw new InvalidOperationException(
                        "Unable to identify MERGE target table name.");
                }

             
                string fullTable = BuildPostgreSQLTableName(target.TableName);

                string targetAlias =
                    target.AliasName;

                if (string.IsNullOrWhiteSpace(targetAlias))
                    targetAlias = "tgt";

                tableName = fullTable;

            
                string usingSource;
                string sourceAlias;

                ExtractMergeUsingPostgreSQL(
                    query,
                    out usingSource,
                    out sourceAlias);

                if (string.IsNullOrWhiteSpace(usingSource))
                {
                    throw new InvalidOperationException(
                        "Unable to identify MERGE USING source.");
                }

                if (string.IsNullOrWhiteSpace(sourceAlias))
                    sourceAlias = "src";

             
                string onClause =
                    ExtractMergeOnClausePostgreSQL(query);

                if (string.IsNullOrWhiteSpace(onClause))
                {
                    throw new InvalidOperationException(
                        "Unable to identify MERGE ON condition.");
                }


                string matchedCondition = ExtractMergeMatchedConditionsPostgreSQL(query);

             
                StringBuilder sql =
                    new StringBuilder();

                sql.Append("SELECT ");
                sql.Append(targetAlias);
                sql.Append(".* ");

                sql.Append("FROM ");
                sql.Append(fullTable);
                sql.Append(" ");
                sql.Append(targetAlias);

                sql.Append(" JOIN ");
                sql.Append(usingSource);
                sql.Append(" ");
                sql.Append(sourceAlias);

                sql.Append(" ON ");

                sql.Append(
                    NormalizeMergeAliasesPostgreSQL(
                        onClause,
                        targetAlias,
                        sourceAlias));

                // ---------------------------------------------------------
                // MATCHED condition
                // ---------------------------------------------------------

                if (!string.IsNullOrWhiteSpace(matchedCondition))
                {
                    sql.Append(" WHERE ");

                    sql.Append(
                        NormalizeMergeAliasesPostgreSQL(
                            matchedCondition,
                            targetAlias,
                            sourceAlias));
                }

                // ---------------------------------------------------------
                // Execute OLD DATA using separate connection
                // ---------------------------------------------------------

                return GetDataTablePostgreSQL(sql.ToString(),conString);
            }
            catch (Exception ex)
            {
                Logger.LogError(
                    "HandleMergePostgreSQL",
                    ex);

                return null;
            }
        }



        private string BuildPostgreSQLTableName(object tableNameObject)
        {
            if (tableNameObject == null)
                throw new InvalidOperationException(
                    "PostgreSQL table name is missing.");

            string value =
                tableNameObject.ToString().Trim();

            if (string.IsNullOrWhiteSpace(value))
                throw new InvalidOperationException(
                    "PostgreSQL table name is empty.");

            return value;
        }


        private string ExtractUpdateFromClausePostgreSQL(string query)
        {
            int setIndex =FindTopLevelKeywordPostgreSQL(query,"SET",0);

            if (setIndex < 0)
                return null;

            int fromIndex =FindTopLevelKeywordPostgreSQL(query,"FROM",setIndex + 3);

            if (fromIndex < 0)
                return null;

            int whereIndex =FindTopLevelKeywordPostgreSQL(query,"WHERE",fromIndex + 4);

            int returningIndex =FindTopLevelKeywordPostgreSQL(query,"RETURNING",fromIndex + 4);

            int end = query.Length;

            if (whereIndex >= 0)end = Math.Min(end, whereIndex);

            if (returningIndex >= 0)end = Math.Min(end, returningIndex);

            return query.Substring(fromIndex + 4,end - (fromIndex + 4)).Trim();
        }

        private string ExtractDeleteUsingClausePostgreSQL(string query)
        {
            int usingIndex =
                FindTopLevelKeywordPostgreSQL(
                    query,
                    "USING",
                    0);

            if (usingIndex < 0)
                return null;

            int whereIndex =
                FindTopLevelKeywordPostgreSQL(
                    query,
                    "WHERE",
                    usingIndex + 5);

            int returningIndex =
                FindTopLevelKeywordPostgreSQL(
                    query,
                    "RETURNING",
                    usingIndex + 5);

            int end = query.Length;

            if (whereIndex >= 0)
                end = Math.Min(end, whereIndex);

            if (returningIndex >= 0)
                end = Math.Min(end, returningIndex);

            return query.Substring(
                    usingIndex + 5,
                    end - (usingIndex + 5))
                .Trim();
        }

        private void ExtractMergeUsingPostgreSQL(string query,out string source,out string alias)
        {
            source = null;
            alias = null;

            int usingIndex =
                FindTopLevelKeywordPostgreSQL(
                    query,
                    "USING",
                    0);

            if (usingIndex < 0)
                return;

            int whenIndex =
                FindTopLevelKeywordPostgreSQL(
                    query,
                    "WHEN",
                    usingIndex + 5);

            if (whenIndex < 0)
                whenIndex = query.Length;

            string section =
                query.Substring(
                    usingIndex + 5,
                    whenIndex - (usingIndex + 5))
                .Trim();

            if (section.StartsWith("("))
            {
                int close =
                    FindMatchingParenthesisPostgreSQL(
                        section,
                        0);

                if (close < 0)
                    throw new InvalidOperationException(
                        "Invalid MERGE USING subquery.");

                source =
                    section.Substring(
                        0,
                        close + 1)
                    .Trim();

                string remaining =
                    section.Substring(
                        close + 1)
                    .Trim();

                if (remaining.StartsWith("AS ",
                        StringComparison.OrdinalIgnoreCase))
                {
                    remaining =
                        remaining.Substring(3).Trim();
                }

                alias =
                    ReadIdentifierPostgreSQL(
                        remaining);
            }
            else
            {
                System.Text.RegularExpressions.Match match =
                    Regex.Match(
                        section,
                        @"^(?<source>.+?)\s+(?:AS\s+)?(?<alias>[A-Za-z_][A-Za-z0-9_$]*)$",
                        RegexOptions.IgnoreCase |
                        RegexOptions.Singleline);

                if (match.Success)
                {
                    source =
                        match.Groups["source"]
                            .Value
                            .Trim();

                    alias =
                        match.Groups["alias"]
                            .Value
                            .Trim();
                }
                else
                {
                    source = section;
                }
            }
        }


        private string ExtractMergeOnClausePostgreSQL(string query)
        {
            int onIndex =
                FindTopLevelKeywordPostgreSQL(
                    query,
                    "ON",
                    0);

            if (onIndex < 0)
                return null;

            int whenIndex =
                FindTopLevelKeywordPostgreSQL(
                    query,
                    "WHEN",
                    onIndex + 2);

            int end =
                whenIndex >= 0
                    ? whenIndex
                    : query.Length;

            string result =
                query.Substring(
                    onIndex + 2,
                    end - (onIndex + 2))
                .Trim();

            if (result.StartsWith("(") &&
                FindMatchingParenthesisPostgreSQL(
                    result,
                    0) == result.Length - 1)
            {
                result =
                    result.Substring(
                        1,
                        result.Length - 2)
                    .Trim();
            }

            return result;
        }

        private string ExtractMergeMatchedConditionsPostgreSQL(string query)
        {
            List<string> conditions =
                new List<string>();

            int search = 0;

            while (true)
            {
                int matchedIndex =
                    FindTopLevelPhrasePostgreSQL(
                        query,
                        "WHEN MATCHED",
                        search);

                if (matchedIndex < 0)
                    break;

                int thenIndex =
                    FindTopLevelKeywordPostgreSQL(
                        query,
                        "THEN",
                        matchedIndex + 12);

                if (thenIndex < 0)
                    break;

                string matchedPart =
                    query.Substring(
                        matchedIndex + 12,
                        thenIndex - (matchedIndex + 12))
                    .Trim();

                if (matchedPart.StartsWith("AND ",
                    StringComparison.OrdinalIgnoreCase))
                {
                    string condition =
                        matchedPart.Substring(4).Trim();

                    if (!string.IsNullOrWhiteSpace(condition))
                    {
                        conditions.Add(
                            "(" + condition + ")");
                    }
                }
                else
                {
                    // Unconditional WHEN MATCHED.
                    // All rows matching ON are candidates.
                    conditions.Clear();
                    return null;
                }

                search = thenIndex + 4;
            }

            if (conditions.Count == 0)
                return null;

            return string.Join(
                " OR ",
                conditions);
        }

        private int FindTopLevelKeywordPostgreSQL(string sql,string keyword,int startIndex)
        {
            if (string.IsNullOrWhiteSpace(sql) ||
                string.IsNullOrWhiteSpace(keyword))
                return -1;

            int depth = 0;

            bool singleQuote = false;
            bool doubleQuote = false;

            for (int i = startIndex;
                 i <= sql.Length - keyword.Length;
                 i++)
            {
                char c = sql[i];

                if (c == '\'' && !doubleQuote)
                {
                    if (singleQuote &&
                        i + 1 < sql.Length &&
                        sql[i + 1] == '\'')
                    {
                        i++;
                        continue;
                    }

                    singleQuote = !singleQuote;
                    continue;
                }

                if (c == '"' && !singleQuote)
                {
                    if (doubleQuote &&
                        i + 1 < sql.Length &&
                        sql[i + 1] == '"')
                    {
                        i++;
                        continue;
                    }

                    doubleQuote = !doubleQuote;
                    continue;
                }

                if (singleQuote || doubleQuote)
                    continue;

                if (c == '(')
                {
                    depth++;
                    continue;
                }

                if (c == ')')
                {
                    if (depth > 0)
                        depth--;

                    continue;
                }

                if (depth != 0)
                    continue;

                if (string.Compare(
                        sql,
                        i,
                        keyword,
                        0,
                        keyword.Length,
                        StringComparison.OrdinalIgnoreCase) != 0)
                {
                    continue;
                }

                bool before =
                    i == 0 ||
                    !IsSqlIdentifierCharPostgreSQL(
                        sql[i - 1]);

                int afterIndex =
                    i + keyword.Length;

                bool after =
                    afterIndex >= sql.Length ||
                    !IsSqlIdentifierCharPostgreSQL(
                        sql[afterIndex]);

                if (before && after)
                    return i;
            }

            return -1;
        }


        private int FindTopLevelPhrasePostgreSQL(string sql,string phrase,int startIndex)
        {
            int position = startIndex;

            while (position < sql.Length)
            {
                int found =
                    FindTopLevelKeywordPostgreSQL(
                        sql,
                        phrase,
                        position);

                if (found < 0)
                    return -1;

                return found;
            }

            return -1;
        }


        private int FindMatchingParenthesisPostgreSQL(string text,int openIndex)
        {
            if (openIndex < 0 ||
                openIndex >= text.Length ||
                text[openIndex] != '(')
                return -1;

            int depth = 0;

            bool singleQuote = false;
            bool doubleQuote = false;

            for (int i = openIndex;
                 i < text.Length;
                 i++)
            {
                char c = text[i];

                if (c == '\'' && !doubleQuote)
                {
                    if (singleQuote &&
                        i + 1 < text.Length &&
                        text[i + 1] == '\'')
                    {
                        i++;
                        continue;
                    }

                    singleQuote = !singleQuote;
                    continue;
                }

                if (c == '"' && !singleQuote)
                {
                    if (doubleQuote &&
                        i + 1 < text.Length &&
                        text[i + 1] == '"')
                    {
                        i++;
                        continue;
                    }

                    doubleQuote = !doubleQuote;
                    continue;
                }

                if (singleQuote || doubleQuote)
                    continue;

                if (c == '(')
                {
                    depth++;
                }
                else if (c == ')')
                {
                    depth--;

                    if (depth == 0)
                        return i;
                }
            }

            return -1;
        }

        private string ReadIdentifierPostgreSQL(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;

            text = text.Trim();

            if (text.StartsWith("\""))
            {
                int end = 1;

                while (end < text.Length)
                {
                    if (text[end] == '"')
                    {
                        if (end + 1 < text.Length &&
                            text[end + 1] == '"')
                        {
                            end += 2;
                            continue;
                        }

                        return text.Substring(
                            0,
                            end + 1);
                    }

                    end++;
                }

                return null;
            }

            System.Text.RegularExpressions.Match match =
                Regex.Match(
                    text,
                    @"^[A-Za-z_][A-Za-z0-9_$]*");

            return match.Success
                ? match.Value
                : null;
        }


        private string NormalizeWhereAliasPostgreSQL(string whereText,string originalAlias,string selectAlias)
        {
            if (string.IsNullOrWhiteSpace(whereText))
                return whereText;

            // If original query already had an alias,
            // preserve it exactly.
            if (!string.IsNullOrWhiteSpace(originalAlias))
                return whereText;

            // No original alias.
            //
            // Do NOT automatically prefix every column with "t".
            // PostgreSQL can contain:
            //
            // functions
            // subqueries
            // operators
            // casts
            // quoted identifiers
            //
            // Leaving unqualified columns untouched is safer.
            return whereText;
        }

        private string NormalizeMergeAliasesPostgreSQL(string expression,string targetAlias,string sourceAlias)
        {
            if (string.IsNullOrWhiteSpace(expression))
                return expression;

            return expression.Trim();
        }
   
        private bool IsSqlIdentifierCharPostgreSQL(char c)
        {
            return char.IsLetterOrDigit(c) ||
                   c == '_' ||
                   c == '$';
        }


        private string RemoveSqlCommentsPostgreSQL(string sql)
        {
            if (string.IsNullOrWhiteSpace(sql))
                return sql;

            StringBuilder result =
                new StringBuilder();

            bool singleQuote = false;
            bool doubleQuote = false;
            bool lineComment = false;
            bool blockComment = false;

            for (int i = 0; i < sql.Length; i++)
            {
                char c = sql[i];

                char next =
                    i + 1 < sql.Length
                        ? sql[i + 1]
                        : '\0';

                if (lineComment)
                {
                    if (c == '\n')
                    {
                        lineComment = false;
                        result.Append(c);
                    }

                    continue;
                }

                if (blockComment)
                {
                    if (c == '*' && next == '/')
                    {
                        blockComment = false;
                        i++;
                    }

                    continue;
                }

                if (!doubleQuote && c == '\'')
                {
                    result.Append(c);

                    if (singleQuote &&
                        next == '\'')
                    {
                        result.Append(next);
                        i++;
                        continue;
                    }

                    singleQuote = !singleQuote;
                    continue;
                }

                if (!singleQuote && c == '"')
                {
                    result.Append(c);

                    if (doubleQuote &&
                        next == '"')
                    {
                        result.Append(next);
                        i++;
                        continue;
                    }

                    doubleQuote = !doubleQuote;
                    continue;
                }

                if (!singleQuote &&
                    !doubleQuote &&
                    c == '-' &&
                    next == '-')
                {
                    lineComment = true;
                    i++;
                    continue;
                }

                if (!singleQuote &&
                    !doubleQuote &&
                    c == '/' &&
                    next == '*')
                {
                    blockComment = true;
                    i++;
                    continue;
                }

                result.Append(c);
            }

            return result.ToString();
        }

        private string GetFirstSqlKeywordPostgreSQL(string sql)
        {
            if (string.IsNullOrWhiteSpace(sql))
                return "";

            System.Text.RegularExpressions.Match match =
                Regex.Match(
                    sql.TrimStart(),
                    @"^([A-Za-z]+)\b",
                    RegexOptions.IgnoreCase);

            return match.Success
                ? match.Groups[1].Value.ToUpperInvariant()
                : "";
        }

        private DataTable GetDataTablePostgreSQL(string query,string conString)
        {
            if (string.IsNullOrWhiteSpace(query))
                return null;

            try
            {
                using (NpgsqlConnection conn =new NpgsqlConnection(conString))
                {
                    conn.Open();
                    using (NpgsqlCommand cmd =new NpgsqlCommand(query, conn))
                    {
                        cmd.CommandTimeout = 0;
                        using (NpgsqlDataAdapter da =new NpgsqlDataAdapter(cmd))
                        {
                            DataTable dt =new DataTable();
                            da.Fill(dt);
                            return dt;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("GetDataTablePostgreSQL Error",ex);
                return null;
            }
        }


        private List<string> GetPrimaryKeyColumnsPostgreSQL(string tableName,string conString)
        {
            var columns = new List<string>();

            const string sql = @"
        SELECT a.attname
        FROM pg_index i
        INNER JOIN pg_attribute a
            ON a.attrelid = i.indrelid
           AND a.attnum = ANY(i.indkey)
        WHERE i.indrelid = @tableName::regclass
          AND i.indisprimary
        ORDER BY array_position(i.indkey, a.attnum);";

            using (var conn = new NpgsqlConnection(conString))
            using (var cmd = new NpgsqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("tableName", tableName);

                conn.Open();

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        columns.Add(reader.GetString(0));
                    }
                }
            }

            return columns;
        }


        private DataTable BuildSelectByPrimaryKeysBatchPostgreSQL(string tableName,DataTable oldData,List<string> primaryKeyColumns,string conString)
        {
            if (oldData == null ||oldData.Rows.Count == 0 ||primaryKeyColumns == null ||primaryKeyColumns.Count == 0)
            {
                return null;
            }

            DataTable finalResult = null;

            int batchSize = 1000;

            for (int i = 0; i < oldData.Rows.Count; i += batchSize)
            {
                int count = Math.Min(
                    batchSize,
                    oldData.Rows.Count - i);

                DataTable batchData =oldData.AsEnumerable().Skip(i).Take(count).CopyToDataTable();

                DataTable batchResult =BuildSelectByPrimaryKeysPostgreSQL(tableName,batchData,primaryKeyColumns,conString);

                if (batchResult == null)
                    continue;

                if (finalResult == null)
                    finalResult = batchResult.Clone();

                finalResult.Merge(batchResult);
            }

            return finalResult;
        }


        private DataTable BuildSelectByPrimaryKeysPostgreSQL(string tableName,DataTable oldData,List<string> primaryKeyColumns,string conString)
        {
            if (oldData == null ||oldData.Rows.Count == 0 ||primaryKeyColumns == null ||primaryKeyColumns.Count == 0)
            {
                return null;
            }

            // Make sure every PK column exists in OLD DATA
            foreach (string pkColumn in primaryKeyColumns)
            {
                if (!oldData.Columns.Contains(pkColumn))
                    return null;
            }

            StringBuilder sql = new StringBuilder();

            sql.Append("SELECT * ");
            sql.Append("FROM ");
            sql.Append(tableName);
            sql.Append(" WHERE ");

            var parameters = new List<NpgsqlParameter>();

            // ---------------------------------------------------------
            // SINGLE PRIMARY KEY
            // ---------------------------------------------------------

            if (primaryKeyColumns.Count == 1)
            {
                string pk = primaryKeyColumns[0];

                var parameterNames = new List<string>();

                int parameterIndex = 0;

                foreach (DataRow row in oldData.Rows)
                {
                    object value = row[pk];

                    if (value == DBNull.Value)
                        continue;

                    string parameterName = "@p" + parameterIndex++;

                    parameterNames.Add(parameterName);

                    parameters.Add(
                        new NpgsqlParameter(
                            parameterName,
                            value));
                }

                if (parameterNames.Count == 0)
                    return null;

                sql.Append(
                    QuoteIdentifierPostgreSQL(pk));

                sql.Append(" IN (");
                sql.Append(
                    string.Join(",", parameterNames));
                sql.Append(")");
            }

            // ---------------------------------------------------------
            // COMPOSITE PRIMARY KEY
            // ---------------------------------------------------------

            else
            {
                var rowConditions = new List<string>();

                int parameterIndex = 0;

                foreach (DataRow row in oldData.Rows)
                {
                    var parts = new List<string>();

                    foreach (string pk in primaryKeyColumns)
                    {
                        object value = row[pk];

                        if (value == DBNull.Value)
                            return null;

                        string parameterName =
                            "@p" + parameterIndex++;

                        parts.Add(
                            QuoteIdentifierPostgreSQL(pk) +
                            " = " +
                            parameterName);

                        parameters.Add(
                            new NpgsqlParameter(
                                parameterName,
                                value));
                    }

                    rowConditions.Add(
                        "(" +
                        string.Join(" AND ", parts) +
                        ")");
                }

                if (rowConditions.Count == 0)
                    return null;

                sql.Append(
                    string.Join(
                        " OR ",
                        rowConditions));
            }

            // ---------------------------------------------------------
            // Execute using a NEW PostgreSQL connection
            // ---------------------------------------------------------

            try
            {
                using (NpgsqlConnection conn =
                    new NpgsqlConnection(conString))
                {
                    conn.Open();

                    using (NpgsqlCommand cmd =
                        new NpgsqlCommand(
                            sql.ToString(),
                            conn))
                    {
                        cmd.CommandTimeout = 0;

                        foreach (NpgsqlParameter parameter in parameters)
                        {
                            cmd.Parameters.Add(parameter);
                        }

                        using (NpgsqlDataAdapter da =
                            new NpgsqlDataAdapter(cmd))
                        {
                            DataTable dt = new DataTable();

                            da.Fill(dt);

                            return dt;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.LogError(
                    "BuildSelectByPrimaryKeysPostgreSQL",
                    ex);

                throw;
            }
        }













        //private DataTable BuildSelectByPrimaryKeysBatchPostgreSQL(string tableName,DataTable oldData,List<string> primaryKeyColumns,string conString)
        //{
        //    if (oldData == null ||oldData.Rows.Count == 0 ||primaryKeyColumns == null ||primaryKeyColumns.Count == 0)
        //    {
        //        return null;
        //    }

        //    DataTable finalResult = null;

        //    int batchSize = 1000;

        //    for (int i = 0; i < oldData.Rows.Count; i += batchSize)
        //    {
        //        int count = Math.Min(batchSize,oldData.Rows.Count - i);

        //        DataTable batchData =oldData.AsEnumerable().Skip(i).Take(count).CopyToDataTable();

        //        string batchQuery =BuildSelectByPrimaryKeysPostgreSQL(tableName,batchData,primaryKeyColumns);

        //        if (string.IsNullOrWhiteSpace(batchQuery))
        //            continue;

        //        DataTable batchResult =GetDataTablePostgreSQL(batchQuery,conString);

        //        if (batchResult == null)
        //            continue;

        //        if (finalResult == null)
        //            finalResult = batchResult.Clone();

        //        finalResult.Merge(batchResult);
        //    }

        //    return finalResult;
        //}

        //private string BuildSelectByPrimaryKeysPostgreSQL(string tableName,DataTable oldData,List<string> primaryKeyColumns)
        //{
        //    if (oldData == null ||oldData.Rows.Count == 0 ||primaryKeyColumns == null ||primaryKeyColumns.Count == 0)
        //    {
        //        return null;
        //    }

        //    // Make sure every PK column exists in OLD DATA
        //    foreach (string pkColumn in primaryKeyColumns)
        //    {
        //        if (!oldData.Columns.Contains(pkColumn))
        //            return null;
        //    }

        //    // ---------------------------------------------------------
        //    // SINGLE PRIMARY KEY
        //    // ---------------------------------------------------------

        //    if (primaryKeyColumns.Count == 1)
        //    {
        //        string pk = primaryKeyColumns[0];

        //        var values = new List<string>();

        //        foreach (DataRow row in oldData.Rows)
        //        {
        //            object value = row[pk];

        //            if (value == DBNull.Value)
        //                continue;

        //            values.Add(ToSqlLiteralPostgreSQL(value));
        //        }

        //        if (values.Count == 0)
        //            return null;

        //        return
        //            $"SELECT * FROM {tableName} " +
        //            $"WHERE {QuoteIdentifierPostgreSQL(pk)} " +
        //            $"IN ({string.Join(",", values)})";
        //    }

        //    // ---------------------------------------------------------
        //    // COMPOSITE PRIMARY KEY
        //    // ---------------------------------------------------------

        //    var rowConditions = new List<string>();

        //    foreach (DataRow row in oldData.Rows)
        //    {
        //        var parts = new List<string>();

        //        foreach (string pk in primaryKeyColumns)
        //        {
        //            object value = row[pk];

        //            if (value == DBNull.Value)
        //                return null;

        //            parts.Add($"{QuoteIdentifierPostgreSQL(pk)} = " +$"{ToSqlLiteralPostgreSQL(value)}");
        //        }

        //        rowConditions.Add(
        //            "(" + string.Join(" AND ", parts) + ")");
        //    }

        //    return
        //        $"SELECT * FROM {tableName} " +
        //        $"WHERE {string.Join(" OR ", rowConditions)}";
        //}


        private string QuoteIdentifierPostgreSQL(string identifier)
        {
            if (string.IsNullOrWhiteSpace(identifier))
                throw new ArgumentException("Invalid identifier.");

            return "\"" +
                identifier.Replace("\"", "\"\"") +
                "\"";
        }


        //private string ToSqlLiteralPostgreSQL(object value)
        //{
        //    if (value == null || value == DBNull.Value)
        //        return "NULL";

        //    if (value is bool boolValue)
        //        return boolValue ? "TRUE" : "FALSE";

        //    if (value is byte ||
        //        value is short ||
        //        value is int ||
        //        value is long ||
        //        value is float ||
        //        value is double ||
        //        value is decimal)
        //    {
        //        return Convert.ToString(
        //            value,
        //            System.Globalization.CultureInfo.InvariantCulture);
        //    }

        //    if (value is DateTime dateTime)
        //    {
        //        return
        //            $"TIMESTAMP '{dateTime:yyyy-MM-dd HH:mm:ss.ffffff}'";
        //    }

        //    if (value is Guid guid)
        //    {
        //        return $"'{guid}'::uuid";
        //    }

        //    string text = Convert.ToString(value);

        //    return "'" + text.Replace("'", "''") + "'";
        //}

        //==============/*==*/===========================================






        [RoleAuthorize("User")]
        [HttpPost]
        public JsonResult ConfirmTransaction(string decision, int queryId, string QueryText, string DB_LANGUAGE_ID, string ticketid)
        {
            string dbLanguage = Convert.ToString(Session["DatabaseLanguage"]);

            //if (dbLanguage == null)
            //{
            //    return Json(new
            //    {
            //        status = "Error",
            //        message = "dbLanguage Session NOT FOUND "
            //    });
            //}


            if (string.IsNullOrWhiteSpace(dbLanguage))
            {
                return Json(new
                {
                    status = "Error",
                    message = "dbLanguage Session NOT FOUND"
                });
            }

            switch (dbLanguage)
            {
                case "1":
                    return ConfirmTransactionOracle(decision, queryId, QueryText, DB_LANGUAGE_ID, ticketid);

                case "2":
                    return ConfirmTransactionMSSQL(decision, queryId, QueryText, DB_LANGUAGE_ID, ticketid);


                case "3":
                    return ConfirmTransactionPostgreSQL(decision, queryId, QueryText, DB_LANGUAGE_ID, ticketid);

                //case "4":
                //    return ConfirmTransactionMySQL(decision, queryId);

                //case "5":
                //    return ConfirmTransactionMongoDB(decision, queryId);

                default:
                    return Json(new
                    {
                        status = "Error",
                        message = "Unsupported database."
                    });
            }
        }



        [RoleAuthorize("User")]
        [HttpPost]
        public JsonResult ConfirmTransactionOracle(string decision, int queryId, string QueryText, string DB_LANGUAGE_ID, string ticketid)
        {
            string spoolBasePath = ConfigurationManager.AppSettings["SpoolBasePath"];

            string spoolDirectory = Path.Combine(spoolBasePath, DateTime.Now.ToString("yyyy-MM-dd"));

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
                    string dbLanguageId = Session["DatabaseLanguage"].ToString();

                    string conString =GetConnectionString(
                        Convert.ToString(Session["IPAddressId"]),
                        Convert.ToString(Session["DatabaseName"]),
                        Convert.ToString(Session["SID"]),
                        dbLanguageId
                    );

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





                            logs[k].NewData = GetOldDataForQueryOracle(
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

                                logs[k].NewData = HandleUpdateNewBatchOracle(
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

                        _IDBConfig.QueryAllocationOracle("C", queryId, ex.Message  );


                        //_IDBConfig.InsertAuditDataOracle(
                        // Convert.ToString(Session["UserId"]),
                        // Convert.ToString(Session["UserId"]),
                        // Convert.ToString(Session["IPAddressId"]),
                        // Convert.ToString(Session["DatabaseName"]),
                        // queryId,
                        // QueryText,
                        // DateTime.Now,
                        // "C",
                        // "E"
                        //);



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


                   // _IDBConfig.InsertAuditDataOracle(
                   // Convert.ToString(Session["UserId"]),
                   // Convert.ToString(Session["UserId"]),
                   // Convert.ToString(Session["IPAddressId"]),
                   // Convert.ToString(Session["DatabaseName"]),
                   // queryId,
                   // QueryText,
                   // DateTime.Now,
                   // "C",
                   // "E"
                   //);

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


                    //_IDBConfig.InsertAuditDataOracle(
                    //  Convert.ToString(Session["UserId"]),
                    //  Convert.ToString(Session["UserId"]),
                    //  Convert.ToString(Session["IPAddressId"]),
                    //  Convert.ToString(Session["DatabaseName"]),
                    //  queryId,
                    //  QueryText,
                    //  DateTime.Now,
                    //  "RB",
                    //  "DT"
                    // );


                    Session["TransactionManager"] = null;

                    Session["QueryLogs"] = null;

                    return Json(new { status = "RolledBack", message = "Transaction rolled back successfully." });
                }
                return Json(new { status = "Error", message = "Invalid decision." });
            }
            catch (Exception ex)
            {
                if (alreadyCommitted)
                {
                    if (!Directory.Exists(spoolDirectory))
                    {
                        Directory.CreateDirectory(spoolDirectory);
                    }

                    string CommituniqueFileName = $"OAS{ticketid}_Qid_{queryId}";

                    string CommitspoolFileName = $"{CommituniqueFileName}.txt";
                    string CommitspoolFilePath = Path.Combine(spoolDirectory, CommitspoolFileName);
                    string CommitRemark = "Transaction was committed successfully, but an error occurred during post-processing (audit/spool).";

                    string errorLog = $"\n\nError: {ex.Message}\nTimestamp: {DateTime.Now}\n\n** {CommitRemark} \n\n Details: " + ex.Message;
                    System.IO.File.AppendAllText(CommitspoolFilePath, errorLog);


                    LogSpool(queryId, CommitspoolFilePath, CommitspoolFileName);

                    string status = "C";

                    _IDBConfig.QueryAllocationRemark(status, queryId, ex.Message, CommitRemark);

                    //_IDBConfig.InsertAudit_errorDataOracle(
                    //  Convert.ToString(Session["UserId"]),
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
                    string RollbackRemark = "Transaction was rolled back successfully, but an error occurred during post-processing (logging).";

                    string errorLog = $"\n\nError: {ex.Message}\nTimestamp: {DateTime.Now}\n\n**{RollbackRemark}\n\n Details: {ex.Message}";
                    System.IO.File.AppendAllText(RollbackspoolFilePath, errorLog);

                    LogSpool(queryId, RollbackspoolFilePath, RollbackspoolFileName);

                    _IDBConfig.QueryAllocationRemark("RB", queryId, ex.Message , RollbackRemark);

                    //_IDBConfig.InsertAudit_errorDataOracle(
                    // Convert.ToString(Session["UserId"]),
                    // Convert.ToString(Session["UserId"]),
                    // Convert.ToString(Session["IPAddressId"]),
                    // Convert.ToString(Session["DatabaseName"]),
                    // queryId,
                    // ex.Message,
                    // QueryText,
                    // DateTime.Now,
                    // "RB",
                    // "DT"
                    //);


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
                string ErrorRemark = "No changes were saved to the database. A rollback was attempted as a safety measure.";


                string errorLogs = $"\n\nTimestamp: {DateTime.Now}\n\n**{ErrorRemark} \n\n Details: " + ex.Message;
                System.IO.File.AppendAllText(ErrorspoolFilePath, errorLogs);


                LogSpool(queryId, ErrorspoolFilePath, ErrorspoolFileName);

                _IDBConfig.QueryAllocationRemark("RB", queryId, ex.Message , ErrorRemark);

                //_IDBConfig.InsertAudit_errorDataOracle(
                // Convert.ToString(Session["UserId"]),
                // Convert.ToString(Session["UserId"]),
                // Convert.ToString(Session["IPAddressId"]),
                // Convert.ToString(Session["DatabaseName"]),
                // queryId,
                // ex.Message,
                // QueryText,
                // DateTime.Now,
                // "RB",
                // "F"
                //);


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


        [RoleAuthorize("User")]
        [HttpPost]
        public JsonResult ConfirmTransactionMSSQL(string decision, int queryId, string QueryText, string DB_LANGUAGE_ID, string ticketid)
        {
            string spoolBasePath = ConfigurationManager.AppSettings["SpoolBasePath"];

            string spoolDirectory = Path.Combine(spoolBasePath, DateTime.Now.ToString("yyyy-MM-dd"));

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
                var transactionManager = Session["TransactionManager"] as SqlServerTransactionManager;

                if (transactionManager == null)
                    return Json(new { status = "Error", message = "Transaction lost." });

                if (decision.Equals("commit", StringComparison.OrdinalIgnoreCase))
                {
                    transactionManager.CommitTransaction();
                    transactionManager.Dispose();
                    alreadyCommitted = true;


                    string conString = GetConnectionString(
                        Convert.ToString(Session["IPAddressId"]),
                        Convert.ToString(Session["DatabaseName"]),
                        Convert.ToString(Session["SID"]),
                        Convert.ToString(Session["DatabaseLanguage"])

                    );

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


                            logs[k].NewData = GetOldDataForMSSQL(
                                cleanedQuery,
                                conString,
                                out tableName,
                                out whereClause,
                                out hasWhereClause
                            );



                            if ((logs[k].NewData == null || logs[k].NewData.Rows.Count == 0) && cleanedQuery.StartsWith("UPDATE",StringComparison.OrdinalIgnoreCase))
                            {
                                List<string> primaryKeyColumns = logs[k].PrimaryKeyColumns;

                                if (!string.IsNullOrWhiteSpace(tableName) && logs[k].OldData != null && logs[k].OldData.Rows.Count > 0 &&
                                    primaryKeyColumns != null && primaryKeyColumns.Count > 0)
                                {
                                    //string pkSelectQuery = BuildSelectByPrimaryKeysMSSQL(
                                    //        tableName,
                                    //        logs[k].OldData,
                                    //        primaryKeyColumns);

                                    //if (!string.IsNullOrWhiteSpace(pkSelectQuery))
                                    //{
                                    //    logs[k].NewData =
                                    //        GetDataTableMSSQL(
                                    //            pkSelectQuery,
                                    //            conString);
                                    //}




                                    logs[k].NewData =
                                              BuildSelectByPrimaryKeysBatchMSSQL(
                                                  tableName,
                                                  logs[k].OldData,
                                                  logs[k].PrimaryKeyColumns,
                                                  conString);

                                }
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
                                    IF OBJECT_ID('{auditTableName}', 'U') IS NULL
                                    BEGIN
                                        CREATE TABLE {auditTableName}
                                        (
                                            ID INT IDENTITY(1,1) PRIMARY KEY,
                                            OLD_VALUE NVARCHAR(MAX),
                                            NEW_VALUE NVARCHAR(MAX)
                                        )
                                    END";



                        using (SqlConnection sqlConnection = new SqlConnection(conString))
                        {
                            sqlConnection.Open();

                            // Create audit table
                            using (SqlCommand cmd = new SqlCommand(createTableQuery, sqlConnection))
                            {
                                cmd.ExecuteNonQuery();
                            }

                            int maxRows = Math.Max(
                                log.OldData?.Rows.Count ?? 0,
                                log.NewData?.Rows.Count ?? 0
                            );


                            string insertQuery = $@"
                                    INSERT INTO {auditTableName}
                                    (
                                        OLD_VALUE,
                                        NEW_VALUE
                                    )
                                    VALUES
                                    (
                                        @oldVal,
                                        @newVal
                                    )";


                            SqlTransaction txn = sqlConnection.BeginTransaction();

                            using (SqlCommand insertCmd = new SqlCommand(insertQuery, sqlConnection, txn))
                            {
                                //insertCmd.Transaction = txn;
                                //insertCmd.BindByName = true;

                                //insertCmd.Parameters.Add("oldVal", OracleDbType.Clob);
                                //insertCmd.Parameters.Add("newVal", OracleDbType.Clob);


                                insertCmd.Parameters.Add("@oldVal", SqlDbType.NVarChar, -1);
                                insertCmd.Parameters.Add("@newVal", SqlDbType.NVarChar, -1);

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




                                    insertCmd.Parameters["@oldVal"].Value = string.IsNullOrWhiteSpace(oldValue) ? "No Old Value Exists" : oldValue;

                                    insertCmd.Parameters["@newVal"].Value = string.IsNullOrWhiteSpace(newValue) ? "No New Value Exists" : newValue;

                                    insertCmd.ExecuteNonQuery();

                                    if ((r + 1) % batchSize == 0)
                                    {
                                        txn.Commit();
                                        txn.Dispose();

                                        txn = sqlConnection.BeginTransaction();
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


                        //_IDBConfig.InsertAuditDataOracle(
                        // Convert.ToString(Session["UserId"]),
                        // Convert.ToString(Session["IPAddressId"]),
                        // Convert.ToString(Session["DatabaseName"]),
                        // queryId,
                        // QueryText,
                        // DateTime.Now,
                        // "C",
                        // "E"
                        //);




                        //_IDBConfig.InsertAuditDataOracle(
                        // Convert.ToString(Session["UserId"]),
                        // Convert.ToString(Session["UserId"]),
                        // Convert.ToString(Session["IPAddressId"]),
                        // Convert.ToString(Session["DatabaseName"]),
                        // queryId,
                        // QueryText,
                        // DateTime.Now,
                        // "C",
                        // "E"
                        //);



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


                    //_IDBConfig.InsertAuditDataOracle(
                    //Convert.ToString(Session["UserId"]),
                    //Convert.ToString(Session["UserId"]),
                    //Convert.ToString(Session["IPAddressId"]),
                    //Convert.ToString(Session["DatabaseName"]),
                    //queryId,
                    //QueryText,
                    //DateTime.Now,
                    //"C",
                    //"E"
                    // );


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


                    //_IDBConfig.InsertAuditDataOracle(
                    //  Convert.ToString(Session["UserId"]),
                    //  Convert.ToString(Session["UserId"]),
                    //  Convert.ToString(Session["IPAddressId"]),
                    //  Convert.ToString(Session["DatabaseName"]),
                    //  queryId,
                    //  QueryText,
                    //  DateTime.Now,
                    //  "RB",
                    //  "DT"
                    // );


                    Session["TransactionManager"] = null;

                    Session["QueryLogs"] = null;

                    return Json(new { status = "RolledBack", message = "Transaction rolled back successfully." });
                }
                return Json(new { status = "Error", message = "Invalid decision." });
            }
            catch (Exception ex)
            {
                if (alreadyCommitted)
                {
                    if (!Directory.Exists(spoolDirectory))
                    {
                        Directory.CreateDirectory(spoolDirectory);
                    }

                    string CommituniqueFileName = $"OAS{ticketid}_Qid_{queryId}";

                    string CommitspoolFileName = $"{CommituniqueFileName}.txt";
                    string CommitspoolFilePath = Path.Combine(spoolDirectory, CommitspoolFileName);

                    String CommitRemark = "Transaction was committed successfully, but an error occurred during post-processing (audit/spool).";

                    string errorLog = $"\n\nError: {ex.Message}\nTimestamp: {DateTime.Now}\n\n**{CommitRemark}\n\n Details: " + ex.Message;
                    System.IO.File.AppendAllText(CommitspoolFilePath, errorLog);


                    LogSpool(queryId, CommitspoolFilePath, CommitspoolFileName);

                    string status = "C";

                    _IDBConfig.QueryAllocationRemark(status, queryId, ex.Message , CommitRemark);

                    //_IDBConfig.InsertAuditDataOracle(
                    //  Convert.ToString(Session["UserId"]),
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




                    //_IDBConfig.InsertAudit_errorDataOracle(
                    //  Convert.ToString(Session["UserId"]),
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

                    string Rollbackremark = "Transaction was rolled back successfully, but an error occurred during post-processing (logging).";

                    string errorLog = $"\n\nError: {ex.Message}\nTimestamp: {DateTime.Now}\n\n** {Rollbackremark} \n\n Details: {ex.Message}";
                    System.IO.File.AppendAllText(RollbackspoolFilePath, errorLog);

                    LogSpool(queryId, RollbackspoolFilePath, RollbackspoolFileName);

                    _IDBConfig.QueryAllocationRemark("RB", queryId, ex.Message , Rollbackremark);

                    //_IDBConfig.InsertAuditDataOracle(
                    // Convert.ToString(Session["UserId"]),
                    // Convert.ToString(Session["IPAddressId"]),
                    // Convert.ToString(Session["DatabaseName"]),
                    // queryId,
                    // ex.Message,
                    // QueryText,
                    // DateTime.Now,
                    // "RB",
                    // "DT"
                    //);




                    //_IDBConfig.InsertAudit_errorDataOracle(
                    //  Convert.ToString(Session["UserId"]),
                    //  Convert.ToString(Session["UserId"]),
                    //  Convert.ToString(Session["IPAddressId"]),
                    //  Convert.ToString(Session["DatabaseName"]),
                    //  queryId,
                    //  ex.Message,
                    //  QueryText,
                    //  DateTime.Now,
                    // "RB",
                    // "DT"
                    // );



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
                    var tm = Session["TransactionManager"] as SqlServerTransactionManager;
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
                string Errorremark = "No changes were saved to the database. A rollback was attempted as a safety measure.";


                string errorLogs = $"\n\nTimestamp: {DateTime.Now}\n\n** {Errorremark}  \n\n Details: " + ex.Message;
                System.IO.File.AppendAllText(ErrorspoolFilePath, errorLogs);


                LogSpool(queryId, ErrorspoolFilePath, ErrorspoolFileName);

                _IDBConfig.QueryAllocationRemark("RB", queryId, ex.Message, Errorremark);

                //_IDBConfig.InsertAuditDataOracle(
                // Convert.ToString(Session["UserId"]),
                // Convert.ToString(Session["IPAddressId"]),
                // Convert.ToString(Session["DatabaseName"]),
                // queryId,
                // ex.Message,
                // QueryText,
                // DateTime.Now,
                // "RB",
                // "F"
                //);





                //_IDBConfig.InsertAudit_errorDataOracle(
                //  Convert.ToString(Session["UserId"]),
                //  Convert.ToString(Session["UserId"]),
                //  Convert.ToString(Session["IPAddressId"]),
                //  Convert.ToString(Session["DatabaseName"]),
                //  queryId,
                //  ex.Message,
                //  QueryText,
                //  DateTime.Now,
                //  "RB",
                //  "F"
                // );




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



        [RoleAuthorize("User")]
        [HttpPost]
        public JsonResult ConfirmTransactionPostgreSQL(string decision,int queryId,string QueryText,string DB_LANGUAGE_ID,string ticketid)
        {
            string spoolBasePath = ConfigurationManager.AppSettings["SpoolBasePath"];

            string spoolDirectory = Path.Combine(spoolBasePath,DateTime.Now.ToString("yyyy-MM-dd"));

            long folderSize = 0;
            string zipPath = null;
            string finalPath = "";

            if (!Directory.Exists(spoolDirectory))
                Directory.CreateDirectory(spoolDirectory);

            string queryFolder = Path.Combine(spoolDirectory,$"OAS{ticketid}_Qid_{queryId}");

            if (!Directory.Exists(queryFolder))
                Directory.CreateDirectory(queryFolder);

            bool alreadyCommitted = false;
            bool rollbackCompleted = false;

            try
            {
                
                var transactionManager = Session["TransactionManager"] as PostgreSqlTransactionManager;

                if (transactionManager == null)
                {
                    return Json(new
                    {
                        status = "Error",
                        message = "Transaction lost."
                    });
                }

                if (decision.Equals("commit",StringComparison.OrdinalIgnoreCase))
                {
                    
                    transactionManager.CommitTransaction();
                    transactionManager.Dispose();
                    alreadyCommitted = true;


                    string conString = GetConnectionString(
                        Convert.ToString(Session["IPAddressId"]),
                        Convert.ToString(Session["DatabaseName"]),
                        Convert.ToString(Session["SID"]),
                        Convert.ToString(Session["DatabaseLanguage"])
                    );


                    var logs = Session["QueryLogs"] as List<QueryExecutionLog>;

                    if (logs == null || logs.Count == 0)
                    {
                        return Json(new
                        {
                            status = "Error",
                            message = "No logs found."
                        });
                    }


                    var queries = SplitQueries(QueryText);

                    int k = 0;

                    foreach (var query in queries)
                    {
                        if (k >= logs.Count)
                            break;

                        string trimmedQuery = query.TrimStart();


                        if (trimmedQuery.StartsWith("INSERT",StringComparison.OrdinalIgnoreCase))
                        {
                            logs[k].NewData = null;
                        }

                        else if (trimmedQuery.StartsWith("DELETE",StringComparison.OrdinalIgnoreCase))
                        {
                            logs[k].NewData = null;
                        }

                        // ----------------------------------------------------
                        // UPDATE / MERGE
                        // ----------------------------------------------------

                        else
                        {
                            string cleanedQuery = Regex.Replace(query,@"--.*?$","",RegexOptions.Multiline);

                            cleanedQuery = Regex.Replace(cleanedQuery,@"/\*.*?\*/","",RegexOptions.Singleline).Trim();

                            string tableName;
                            string whereClause;
                            bool hasWhereClause;


                            logs[k].NewData =
                                GetOldDataForPostgreSQL(
                                    cleanedQuery,
                                    conString,
                                    out tableName,
                                    out whereClause,
                                    out hasWhereClause
                                );



                            if ((logs[k].NewData == null ||logs[k].NewData.Rows.Count == 0) &&cleanedQuery.StartsWith("UPDATE",StringComparison.OrdinalIgnoreCase))
                            {
                                List<string> primaryKeyColumns =logs[k].PrimaryKeyColumns;

                                if (!string.IsNullOrWhiteSpace(tableName) &&logs[k].OldData != null &&logs[k].OldData.Rows.Count > 0 &&primaryKeyColumns != null && primaryKeyColumns.Count > 0)
                                {
                                    logs[k].NewData =BuildSelectByPrimaryKeysBatchPostgreSQL(tableName,logs[k].OldData,primaryKeyColumns,conString);
                                }
                            }

                            //if (logs[k].NewData != null &&logs[k].NewData.Rows.Count > 0 && logs[k].NewData.Columns.Contains("ROW_ID"))
                            //{
                            //    logs[k].NewData.Columns.Remove("ROW_ID");
                            //}
                        }

                        k++;
                    }


                    for (int i = 0; i < logs.Count; i++)
                    {
                        var log = logs[i];

                        if (i >= queries.Count)
                            break;

                        string query =queries[i].TrimStart().ToUpperInvariant();


                        if (query.StartsWith("INSERT"))
                            continue;

                        if (log.AffectedRows <= 1)
                            continue;


                        string tableName = ExtractTableName(query);

                        if (string.IsNullOrWhiteSpace(tableName)) tableName = "TABLE";

                        string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");

                        string baseName = $"OAS{i + 1}_{ticketid}_{tableName}_{timestamp}";

                        baseName = Regex.Replace(baseName,@"[^A-Za-z0-9_]","");

                        baseName = baseName.ToUpperInvariant();


                        if (baseName.Length > 60)
                        {
                            baseName = baseName.Substring(0, 60);
                        }

                        string auditTableName = baseName;

                        log.AuditTableName = auditTableName;

                        string createTableQuery = $@"
                            CREATE TABLE IF NOT EXISTS ""{auditTableName}""
                            (
                                ID BIGSERIAL PRIMARY KEY,
                                OLD_VALUE TEXT,
                                NEW_VALUE TEXT
                            );";

                        using (NpgsqlConnection pgConnection = new NpgsqlConnection(conString))
                        {
                            pgConnection.Open();

                            using (NpgsqlCommand cmd =new NpgsqlCommand(createTableQuery,pgConnection))
                            {
                                cmd.ExecuteNonQuery();
                            }

                            
                            int maxRows = Math.Max(
                                log.OldData?.Rows.Count ?? 0,
                                log.NewData?.Rows.Count ?? 0
                            );

                            if (maxRows == 0)
                                continue;

                           
                            string insertQuery = $@"
                                    INSERT INTO ""{auditTableName}""
                                    (
                                        OLD_VALUE,
                                        NEW_VALUE
                                    )
                                    VALUES
                                    (
                                        @oldVal,
                                        @newVal
                                    );";

                            using (NpgsqlTransaction txn =pgConnection.BeginTransaction())
                            using (NpgsqlCommand insertCmd =new NpgsqlCommand(insertQuery,pgConnection,txn))
                            {
                                insertCmd.Parameters.Add("@oldVal",NpgsqlTypes.NpgsqlDbType.Text);

                                insertCmd.Parameters.Add("@newVal",NpgsqlTypes.NpgsqlDbType.Text);
                                for (int r = 0; r < maxRows; r++)
                                {
                                    string oldValue =
                                        "No Old Value Exists";

                                    string newValue =
                                        "No New Value Exists";

                                    if (log.OldData != null && r < log.OldData.Rows.Count)
                                    {
                                        oldValue =ConvertRowToString(log.OldData.Rows[r]);
                                    }

                                    if (log.NewData != null && r < log.NewData.Rows.Count)
                                    {
                                        newValue = ConvertRowToString(log.NewData.Rows[r]);
                                    }

                                    insertCmd.Parameters["@oldVal"].Value =string.IsNullOrWhiteSpace(oldValue)? "No Old Value Exists": oldValue;

                                    insertCmd.Parameters["@newVal"].Value =string.IsNullOrWhiteSpace(newValue)? "No New Value Exists": newValue;

                                    insertCmd.ExecuteNonQuery();
                                }

                                txn.Commit();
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
                        var files = CreateExcelMultiFile(queryFolder,logs,queryId,ticketid);
                    }
                    catch (Exception ex)
                    {
                        folderSize =GetFolderSize(queryFolder);

                        zipPath = Path.Combine(spoolDirectory,$"OAS{ticketid}_Qid_{queryId}.zip");

                        if (folderSize > 20 * 1024 * 1024)
                        {
                            if (System.IO.File.Exists(zipPath))
                                System.IO.File.Delete(zipPath);

                            ZipFile.CreateFromDirectory(queryFolder,zipPath);

                            Directory.Delete(queryFolder,true);

                            finalPath = zipPath;
                        }
                        else
                        {
                            finalPath = queryFolder;
                        }

                        LogSpool(queryId,finalPath,null);

        
                        _IDBConfig.QueryAllocationRemark("C",queryId,ex.Message,"Transaction was committed successfully, but an error occurred while generating the spool file.");


                        //_IDBConfig.InsertAuditDataOracle(
                        // Convert.ToString(Session["UserId"]),
                        // Convert.ToString(Session["IPAddressId"]),
                        // Convert.ToString(Session["DatabaseName"]),
                        // queryId,
                        // QueryText,
                        // DateTime.Now,
                        // "C",
                        // "E"
                        //);




                        //_IDBConfig.InsertAuditDataOracle(
                        // Convert.ToString(Session["UserId"]),
                        // Convert.ToString(Session["UserId"]),
                        // Convert.ToString(Session["IPAddressId"]),
                        // Convert.ToString(Session["DatabaseName"]),
                        // queryId,
                        // QueryText,
                        // DateTime.Now,
                        // "C",
                        // "E"
                        //);


                        Logger.LogErrorForModel("ConfirmTransactionPostgreSQL", "FolderError", ex);


                        Session["TransactionManager"] = null;
                        Session["QueryLogs"] = null;

                        return Json(new
                        {
                            status = "Error",
                            message ="Transaction has been committed, but an error occurred while generating the spool file. Details: " + ex.Message
                        });
                    }

                    folderSize = GetFolderSize(queryFolder);

                    zipPath = Path.Combine(spoolDirectory,$"OAS{ticketid}_Qid_{queryId}.zip");

                    if (folderSize > 20 * 1024 * 1024)
                    {
                        if (System.IO.File.Exists(zipPath))
                            System.IO.File.Delete(zipPath);

                        ZipFile.CreateFromDirectory(queryFolder,zipPath);

                        Directory.Delete(queryFolder,true);

                        finalPath = zipPath;
                    }
                    else
                    {
                        finalPath = queryFolder;
                    }

                    LogSpool(queryId,finalPath,null);


                    string status = "C";

                    _IDBConfig.QueryAllocationOracle(status,queryId);

                    //_IDBConfig.InsertAuditDataOracle(
                    //Convert.ToString(Session["UserId"]),
                    //Convert.ToString(Session["UserId"]),
                    //Convert.ToString(Session["IPAddressId"]),
                    //Convert.ToString(Session["DatabaseName"]),
                    //queryId,
                    //QueryText,
                    //DateTime.Now,
                    //"C",
                    //"E"
                    // );


                    Session["TransactionManager"] = null;
                    Session["QueryLogs"] = null;

                    return Json(new
                    {
                        status = "Committed",
                        message ="Transaction committed successfully."
                    });
                }           
                else if (decision.Equals("rollback",StringComparison.OrdinalIgnoreCase))
                {
                    
                    transactionManager.RollbackTransaction();
                    transactionManager.Dispose();

                    rollbackCompleted = true;

                   
                    if (!Directory.Exists(spoolDirectory))
                            Directory.CreateDirectory(spoolDirectory);

                    string uniqueFileName =$"OAS{ticketid}_Qid_{queryId}";
                    string spoolFileName =$"{uniqueFileName}.txt";
                    string spoolFilePath =Path.Combine(spoolDirectory,spoolFileName);

                   
                    var logs =Session["QueryLogs"]as List<QueryExecutionLog>;

                   
                    using (StreamWriter sw =new StreamWriter(spoolFilePath,true))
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
                                sw.WriteLine("Status        : Rolled Back");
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
                        sw.WriteLine(
                            "======================================================="
                        );
                    }

                    
                    LogSpool(queryId,spoolFilePath,spoolFileName);
                    
                    _IDBConfig.QueryAllocationOracle("RB",queryId);


                    //_IDBConfig.InsertAuditDataOracle(
                    //  Convert.ToString(Session["UserId"]),
                    //  Convert.ToString(Session["UserId"]),
                    //  Convert.ToString(Session["IPAddressId"]),
                    //  Convert.ToString(Session["DatabaseName"]),
                    //  queryId,
                    //  QueryText,
                    //  DateTime.Now,
                    //  "RB",
                    //  "DT"
                    // );


                    Session["TransactionManager"] = null;
                    Session["QueryLogs"] = null;

                    return Json(new
                    {
                        status = "RolledBack",
                        message ="Transaction rolled back successfully."
                    });
                }

                return Json(new
                {
                    status = "Error",message = "Invalid decision."
                });
            }
            catch (Exception ex)
            {
                string errorLog = "";

                if (alreadyCommitted)
                {
                   
                        if (!Directory.Exists(spoolDirectory))
                            Directory.CreateDirectory(spoolDirectory);

                        string CommituniqueFileName = $"OAS{ticketid}_Qid_{queryId}";
                        string CommitspoolFileName = $"{CommituniqueFileName}.txt";
                        string CommitspoolFilePath = Path.Combine(spoolDirectory, CommitspoolFileName);
                        string Commitremark = "Transaction was committed successfully, but an error occurred during post-processing (audit/spool).";

                        errorLog =$"\n\nError: {ex.Message}\nTimestamp: {DateTime.Now}\n\n** {Commitremark}\n\nDetails: {ex.Message}";

                        System.IO.File.AppendAllText(CommitspoolFilePath, errorLog);

                        LogSpool(queryId, CommitspoolFilePath, CommitspoolFileName);

                        _IDBConfig.QueryAllocationRemark("C",queryId,ex.Message, Commitremark);

                    //_IDBConfig.InsertAuditDataOracle(
                    //  Convert.ToString(Session["UserId"]),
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


                    //_IDBConfig.InsertAudit_errorDataOracle(
                    //  Convert.ToString(Session["UserId"]),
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

                    Logger.LogErrorForModel("ConfirmTransactionPostgreSQL", "alreadyCommitted", ex);


                    Session["TransactionManager"] = null;
                    Session["QueryLogs"] = null;

                    return Json(new
                    {
                        status = "Error",
                        message = "Transaction was committed successfully, but an error occurred during post-processing (Audit/spool File). ErrorDetails: " + ex.Message
                    });
                }


                if (rollbackCompleted)
                {
                   
                        if (!Directory.Exists(spoolDirectory))
                            Directory.CreateDirectory(spoolDirectory);

                        string RollbackuniqueFileName = $"OAS{ticketid}_Qid_{queryId}";
                        string RollbackspoolFileName = $"{RollbackuniqueFileName}.txt";
                        string RollbackspoolFilePath = Path.Combine(spoolDirectory, RollbackspoolFileName);
                        string Rollbackremark = "Transaction was rolled back successfully, but an error occurred during post-processing (logging).";
                        errorLog =$"\n\nError: {ex.Message}\nTimestamp: {DateTime.Now}\n\n** {Rollbackremark}\n\nErrorDetails: {ex.Message}";

                        System.IO.File.AppendAllText(RollbackspoolFilePath, errorLog);

                        LogSpool(queryId, RollbackspoolFilePath, RollbackspoolFileName);

                        _IDBConfig.QueryAllocationRemark("RB",queryId,ex.Message, Rollbackremark);

                    //_IDBConfig.InsertAuditDataOracle(
                    // Convert.ToString(Session["UserId"]),
                    // Convert.ToString(Session["IPAddressId"]),
                    // Convert.ToString(Session["DatabaseName"]),
                    // queryId,
                    // ex.Message,
                    // QueryText,
                    // DateTime.Now,
                    // "RB",
                    // "DT"
                    //);




                    //_IDBConfig.InsertAudit_errorDataOracle(
                    //  Convert.ToString(Session["UserId"]),
                    //  Convert.ToString(Session["UserId"]),
                    //  Convert.ToString(Session["IPAddressId"]),
                    //  Convert.ToString(Session["DatabaseName"]),
                    //  queryId,
                    //  ex.Message,
                    //  QueryText,
                    //  DateTime.Now,
                    // "RB",
                    // "DT"
                    // );

                    Logger.LogErrorForModel("ConfirmTransactionPostgreSQL", "rollbackCompleted", ex);


                    Session["TransactionManager"] = null;
                    Session["QueryLogs"] = null;

                    return Json(new
                    {
                        status = "Error",
                        message ="Your transaction was ROLLED BACK successfully. An error occurred afterward while logging this action. ErrorDetails: "+ ex.Message
                    });
                }


                try
                {
                    var tm =Session["TransactionManager"] as PostgreSqlTransactionManager;

                    tm?.RollbackTransaction();
                    tm?.Dispose();
                }
                catch
                {
                    Logger.LogErrorForModel("ConfirmTransactionPostgreSQL", "ErrorDispose", ex);

                }



                if (!Directory.Exists(spoolDirectory))
                        Directory.CreateDirectory(spoolDirectory);

                    string ErroruniqueFileName = $"OAS{ticketid}_Qid_{queryId}";
                    string ErrorspoolFileName = $"{ErroruniqueFileName}.txt";
                    string ErrorspoolFilePath = Path.Combine(spoolDirectory, ErrorspoolFileName);
                    string Errorremark = "No changes were saved to the database. A rollback was attempted as a safety measure.";
                    errorLog =$"\n\nTimestamp: {DateTime.Now}\n\n** {Errorremark}\n\nErrorDetails: {ex.Message}";

                    System.IO.File.AppendAllText(ErrorspoolFilePath, errorLog);

                    LogSpool(queryId, ErrorspoolFilePath, ErrorspoolFileName);

                    _IDBConfig.QueryAllocationRemark("RB",queryId,ex.Message, Errorremark);


                //_IDBConfig.InsertAuditDataOracle(
                // Convert.ToString(Session["UserId"]),
                // Convert.ToString(Session["IPAddressId"]),
                // Convert.ToString(Session["DatabaseName"]),
                // queryId,
                // ex.Message,
                // QueryText,
                // DateTime.Now,
                // "RB",
                // "F"
                //);





                //_IDBConfig.InsertAudit_errorDataOracle(
                //  Convert.ToString(Session["UserId"]),
                //  Convert.ToString(Session["UserId"]),
                //  Convert.ToString(Session["IPAddressId"]),
                //  Convert.ToString(Session["DatabaseName"]),
                //  queryId,
                //  ex.Message,
                //  QueryText,
                //  DateTime.Now,
                //  "RB",
                //  "F"
                // );

                Logger.LogErrorForModel("ConfirmTransactionPostgreSQL", "ErrorTransaction", ex);



                Session["TransactionManager"] = null;
                Session["QueryLogs"] = null;

                string attemptedAction = decision.Equals("commit",StringComparison.OrdinalIgnoreCase)
                        ? "commit": decision.Equals("rollback",StringComparison.OrdinalIgnoreCase)
                            ? "rollback"
                            : "process";

                return Json(new
                {
                    status = "Error",
                    message =$"Failed to {attemptedAction} the transaction. No changes were saved to the database.A rollback was attempted as a safety measure. ErrorDetails: " + ex.Message
                });
            }
        }


        private void UpdateExecutedEmployeeCode(int qId)
        {
            string controllerName = "DBConfiguration";
            string methodName = nameof(UpdateExecutedEmployeeCode);

            try
            {
                string employeeCode = Session["EmployeeCode"]?.ToString();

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
                SET EXECUTEDBY = :EmployeeCode,ACTIONTYPE='Manual'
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


        //public  void DebugLog(string msg)
        //{
        //    string path = @"D:\Logfiles\DebugLog\dbupdate_debug.txt";
        //    System.IO.File.AppendAllText(path, DateTime.Now + ":" + msg + Environment.NewLine);
        //}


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





        //============================        old controller





        public class QueryExecutionLog
        {
            public string Query { get; set; }
            public DataTable OldData { get; set; }
            public DataTable NewData { get; set; }

            public int AffectedRows { get; set; }
            public string Status { get; set; }
            public string AuditTableName { get; set; }
            public DateTime Timestamp { get; set; }
            public List<string> RowIds {  get; set; }


            public string TableName { get; set; }

            public List<string> PrimaryKeyColumns { get; set; }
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






        private bool ContainsMalicious_query(string input)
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
    {   "<img", "<iframe",  "javascript:", "onerror=", "onload=", "onclick=", "alert(",  "document.cookie", "eval(", "http://", "https://",  "www."
   };

            foreach (var pattern in blockedPatterns)
            {
                if (decodedInput.Contains(pattern))
                    return true;
            }

            return false;
        }


        private bool ValidateReportingManagerFromSession(string reportingManagersRaw, string ipAddressId,out bool isMismatch,out string errorMessage, out string validManagers)
        {
            isMismatch = false;
            errorMessage = string.Empty;
            validManagers = string.Empty;

            try
            {
                using (OracleConnection conn = new OracleConnection(
                    ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
                {
                    conn.Open();

                    string query = @"SELECT RM_NAME 
                             FROM serverdata 
                             WHERE TO_CHAR(PRIMARY_IP) = :ipAddressId 
                             AND TO_CHAR(STATUS) = 'UP'";

                    using (OracleCommand cmd = new OracleCommand(query, conn))
                    {
                        cmd.Parameters.Add(new OracleParameter("ipAddressId", ipAddressId));

                        object result = cmd.ExecuteScalar();

                        if (result == null || result == DBNull.Value)
                        {
                            errorMessage = "No Reporting Manager found for this IP address.";
                            isMismatch = true;
                            return false;
                        }

                        string rmNameFromDb = result.ToString().Trim();

                        // ✅ Regex: allow ANY non-empty value inside brackets
                        var regex = new System.Text.RegularExpressions.Regex(@"\(\s*([^)]+?)\s*\)");

                        // 🔹 Extract input managers
                        var inputManagers = reportingManagersRaw
                            .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                            .Select(m => m.Trim())
                            .Select(m => new
                            {
                                Full = m,
                                Match = regex.Match(m)
                            })
                            .Where(x => x.Match.Success)
                            .Select(x => new
                            {
                                Full = x.Full,
                                Id = x.Match.Groups[1].Value.Trim()
                            })
                            .ToList();

                        // 🔹 Extract DB managers
                        var dbManagers = rmNameFromDb
                            .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                            .Select(m => m.Trim())
                            .Select(m => new
                            {
                                Full = m,
                                Match = regex.Match(m)
                            })
                            .Where(x => x.Match.Success)
                            .Select(x => new
                            {
                                Full = x.Full,
                                Id = x.Match.Groups[1].Value.Trim()
                            })
                            .ToList();

                        if (!inputManagers.Any() || !dbManagers.Any())
                        {
                            errorMessage = "Invalid reporting manager format.";
                            isMismatch = true;
                            return false;
                        }

                        // ✅ Match by ID (case-insensitive just in case)
                        var matchingManagers = inputManagers
                            .Where(im => dbManagers.Any(dm =>
                                string.Equals(im.Id, dm.Id, StringComparison.OrdinalIgnoreCase)))
                            .Select(im => im.Full)
                            .ToList();

                        if (matchingManagers.Any())
                        {
                            validManagers = string.Join(", ", matchingManagers);
                            return true;
                        }
                        else
                        {
                            errorMessage = "Reporting Manager mismatch.";
                            isMismatch = true;
                            return false;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                errorMessage = "Error during validation: " + ex.Message;
                isMismatch = true;
                return false;
            }
        }

        private string ValidateAndSelectManager(string employeeCode, string reportingManagerRaw, out bool isInvalid)
        {
            isInvalid = false;

            if (string.IsNullOrWhiteSpace(employeeCode) || string.IsNullOrWhiteSpace(reportingManagerRaw))
            {
                isInvalid = true;
                return reportingManagerRaw;
            }

            reportingManagerRaw = reportingManagerRaw.Trim();



            employeeCode = employeeCode.Trim().ToUpper();

            // Remove commas and normalize spacing
            // reportingManagerRaw = reportingManagerRaw.Replace(",", " ").Trim();

            string[] managerEntries = reportingManagerRaw.Split(new[] { ')' }, StringSplitOptions.RemoveEmptyEntries);

            List<string> matchingManagers = new List<string>();
            List<string> nonMatchingManagers = new List<string>();

            foreach (string raw in managerEntries)
            {
                string entry = raw.Trim() + ")";
                int start = entry.IndexOf('(');
                int end = entry.IndexOf(')');

                if (start >= 0 && end > start)
                {
                    string code = entry.Substring(start + 1, end - start - 1).Trim();
                    if (string.Equals(code, employeeCode, StringComparison.OrdinalIgnoreCase))
                    {
                        matchingManagers.Add(entry);
                    }
                    else
                    {
                        nonMatchingManagers.Add(entry);
                    }
                }
            }

            string finalResult = "";

            if (matchingManagers.Count > 1)
            {
                string lastMatching = matchingManagers.Last();
                finalResult = lastMatching;
            }
            else if (nonMatchingManagers.Count > 0)
            {


                finalResult = string.Join(" ", nonMatchingManagers);
            }
            else if (matchingManagers.Count == 1)
            {
                isInvalid = true;
                finalResult = matchingManagers[0];
            }

            // Remove only the leading comma
            if (finalResult.StartsWith(","))
            {
                finalResult = finalResult.Substring(1).TrimStart();
            }


            return finalResult;

        }


     

        //[HttpPost]
        //[RoleAuthorize("User")]

        //public ActionResult IndexOracle(string query2, string queryId, string FILEID)
        //{
        //    string controllerName = this.GetType().Name;
        //    string methodName = MethodBase.GetCurrentMethod().Name;

        //    try
        //    {
        //        ViewBag.Query2 = FILEID;

        //        if (!string.IsNullOrEmpty(query2))
        //        {
        //            ViewBag.Status = HttpUtility.UrlDecode(query2).Trim();
        //        }
        //        else
        //        {
        //            TempData["QueryId"] = "Invalid Query ID";
        //        }

        //        if (!string.IsNullOrEmpty(queryId))
        //        {
        //            ViewBag.Status = HttpUtility.UrlDecode(query2).Trim();
        //        }
        //        else
        //        {
        //            TempData["QueryId"] = "Invalid Query ID";
        //        }

        //        string decodedQueryId = HttpUtility.UrlDecode(queryId);
        //        int queryIdInt;

        //        if (int.TryParse(decodedQueryId, out queryIdInt))
        //        {
        //            // Fetch data from Oracle database
        //            var data = FetchDataFromDatabaseOracle(queryIdInt);
        //            ViewBag.Query1 = data.Query;
        //            ViewBag.Command_type = data.Command_Type;
        //            ViewBag.queryId = data.Q_ID;
        //            ViewBag.TICKETID = data.TICKETID;


        //            TempData["QueryId"] = decodedQueryId;
        //        }
        //        else
        //        {
        //            ViewBag.Status = "No status provided";
        //        }

        //        return View();
        //    }
        //    catch (Exception ex)
        //    {
        //        // Log the error
        //        Logger.LogErrorForModel(controllerName, methodName, ex);

        //        // Handle the error gracefully
        //        ViewBag.ErrorMessage = "An error occurred while processing your request.";
        //        return View("   "); // You can replace "Error" with a specific error view
        //    }
        //}

        [HttpPost]
        [RoleAuthorize("User")]
        public ActionResult IndexoracleManual(string query2, string queryId, string FILEID)
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            try
            {
                // Store FILEID
                ViewBag.Query2 = null;

                // ✅ Validate query2
                if (!string.IsNullOrWhiteSpace(query2))
                {
                    ViewBag.Status = HttpUtility.UrlDecode(query2).Trim();
                }
                else
                {
                    ViewBag.Status = "No status provided";
                    TempData["Error"] = "status is missing";
                    return View();
                }

                // ✅ Validate queryId
                if (string.IsNullOrWhiteSpace(queryId))
                {
                    TempData["Error"] = "Query ID is missing";
                    return View();
                }

                string decodedQueryId = HttpUtility.UrlDecode(queryId).Trim();

                // ✅ Parse queryId safely
                int queryIdInt;

                if (!int.TryParse(decodedQueryId, out queryIdInt) || queryIdInt <= 0)
                {
                    TempData["Error"] = "Invalid Query ID";
                    return View();
                }

                // ✅ Fetch data
                var data = FetchDataFromDatabaseOracle(queryIdInt);

                if (data == null)
                {
                    TempData["Error"] = "No data found for given Query ID";
                    return View();
                }

                // ✅ Assign ViewBag safely
                ViewBag.Query1 = data.Query;
                ViewBag.Command_type = data.Command_Type;
                ViewBag.queryId = data.Q_ID;
                ViewBag.TICKETID = data.TICKETID;
                ViewBag.DB_LANGUAGE_ID = data.DB_LANGUAGE_ID;

                TempData["QueryId"] = decodedQueryId;

                return View();
            }
            catch (Exception ex)
            {
                // Log error
                Logger.LogErrorForModel(controllerName, methodName, ex);

                ViewBag.Error = "An error occurred while processing your request.";
                return View("Error"); // ✅ Proper error view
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

                    using (var cmd = new OracleCommand("SELECT * FROM querymaster WHERE Q_ID = :queryId", conn))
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
                                        : reader.GetString(reader.GetOrdinal("TICKETID")),



                                    // ✅ ADD THIS (Ticket)
                                    DB_LANGUAGE_ID = reader.IsDBNull(reader.GetOrdinal("DB_LANGUAGE_ID"))
                                        ? null
                                        : reader.GetString(reader.GetOrdinal("DB_LANGUAGE_ID"))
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

        [HttpPost]
        [RoleAuthorize("User", "Admin")]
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


        [HttpGet]
        [RoleAuthorize("User")]
        public ActionResult DownloadExcel()
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;
            try
            {
                DataTable dataTable = TempData["Grid"] as DataTable;

                if (dataTable == null || dataTable.Rows.Count == 0)
                {
                    return new HttpStatusCodeResult(HttpStatusCode.NoContent, "No data available to download");
                }

                byte[] excelFile = GenerateExcelFile(dataTable);

                return File(excelFile, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "QueryResults.xlsx");
            }
            catch (Exception ex)
            {
                // Log the error
                Logger.LogErrorForModel(controllerName, methodName, ex);
                return new HttpStatusCodeResult(HttpStatusCode.InternalServerError, ex.Message);
            }
        }
        private byte[] GenerateExcelFile(DataTable dataTable)
        {

            // ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            OfficeOpenXml.ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;

            using (ExcelPackage package = new ExcelPackage())
            {
                ExcelWorksheet worksheet = package.Workbook.Worksheets.Add("QueryResults");
                for (int i = 1; i <= dataTable.Columns.Count; i++)
                {
                    worksheet.Cells[1, i].Value = dataTable.Columns[i - 1].ColumnName;
                }
                for (int i = 0; i < dataTable.Rows.Count; i++)
                {
                    for (int j = 0; j < dataTable.Columns.Count; j++)
                    {
                        worksheet.Cells[i + 2, j + 1].Value = dataTable.Rows[i][j].ToString();
                    }
                }
                return package.GetAsByteArray();
            }
        }
        [RoleAuthorize("NONACTION")]
        public JsonResult DownloadFileOracle(int fileId)
        {



            string employeecode = Convert.ToString(Session["EmployeeCode"]);

            // bool hasPermission = CheckFileAccessPermission(fileId, employeecode);
            bool hasPermission = CheckFileAccessPermission(fileId, employeecode, "FILEID");

            if (!hasPermission)
            {
                return Json(new { success = false, message = "Access denied. You do not have permission to download this file." }, JsonRequestBehavior.AllowGet);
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

        [HttpPost]
        [RoleAuthorize("NONACTION")]
        public JsonResult ProcessFileOracle(string FILEID, string Command_Type)
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;
            try
            {
                if (TempData["QueryId"] == null || FILEID == null)
                {
                    return Json(new { status = "Error", message = "Invalid QueryId And FileID." }, JsonRequestBehavior.AllowGet);
                }
                int queryId = Convert.ToInt32(TempData["QueryId"]);

                if (queryId <= 0)
                {
                    return Json(new { statuss = "Error", message = "Validate input parameters NOt found" }, JsonRequestBehavior.AllowGet);
                }

                var queryData = FetchDataFromDatabaseOracle(queryId);

                if (queryData == null)
                {
                    return Json(new { statuss = "Error", message = "Query not found" });
                }

             
                string TICKETID = queryData.TICKETID;

                string tblName = "";


                string employeecode = Convert.ToString(Session["EmployeeCode"]);

                JsonResult accessResult = CheckAccessAndStatus(queryId, employeecode);

                // Extract the data from accessResult to inspect status
                dynamic accessData = accessResult.Data;
                if (accessData.statuss != null && accessData.statuss.ToString() == "Error")
                {
                    // Return error JSON immediately, stop further execution
                    return accessResult;
                }


                List<string> errors = new List<string>();

                string oracleConnectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

                using (OracleConnection oracleCon = new OracleConnection(oracleConnectionString))
                {
                    oracleCon.Open();

                    string Filename = "SELECT Filename FROM TableAllocation WHERE FILEID = :FILEID";
                    string fileContent = "SELECT Filepath FROM TableAllocation WHERE FILEID = :FILEID";

                    using (OracleCommand cmd = new OracleCommand(fileContent, oracleCon))
                    {
                        cmd.Parameters.Add(new OracleParameter(":FILEID", OracleDbType.Int32)).Value = FILEID;
                        fileContent = Convert.ToString(cmd.ExecuteScalar());
                    }

                    using (OracleCommand cmd = new OracleCommand(Filename, oracleCon))
                    {
                        cmd.Parameters.Add(new OracleParameter(":FILEID", OracleDbType.Int32)).Value = FILEID;
                        Filename = Convert.ToString(cmd.ExecuteScalar());
                    }

                    if (string.IsNullOrEmpty(fileContent) || !System.IO.File.Exists(fileContent))
                    {
                        return Json(new { status = "Error", message = "File not found." }, JsonRequestBehavior.AllowGet);
                    }

                    string filePath = fileContent;
                    IWorkbook workbook;

                    using (FileStream file = new FileStream(filePath, FileMode.Open, FileAccess.Read))
                    {
                        if (filePath.EndsWith(".xlsx"))
                        {
                            workbook = new XSSFWorkbook(file);
                        }
                        else if (filePath.EndsWith(".xls"))
                        {
                            workbook = new HSSFWorkbook(file);
                        }
                        else
                        {
                            return Json(new { status = "Error", message = "Invalid file format." }, JsonRequestBehavior.AllowGet);
                        }
                    }

                    ISheet sheet = workbook.GetSheetAt(0);
                    List<string[]> queryResults = new List<string[]>();

                    int totalQueries = 0, successQueries = 0, failedQueries = 0;
                    for (int row = 0; row <= sheet.LastRowNum; row++)
                    {
                        IRow currentRow = sheet.GetRow(row);
                        if (currentRow == null) continue;

                        string query = currentRow.GetCell(0)?.ToString().Trim();
                        if (string.IsNullOrEmpty(query)) continue;

                        totalQueries++;
                        string statusTemp = "Pending", errorMessage = string.Empty;

                        string insertTempQuery = "INSERT INTO TempQueryStatus (QueryText, Status, FILEID) VALUES (:queryText, :status, :FILEID)";
                        using (OracleCommand cmd = new OracleCommand(insertTempQuery, oracleCon))
                        {
                            cmd.Parameters.Add(new OracleParameter(":queryText", OracleDbType.Clob)).Value = query;
                            cmd.Parameters.Add(new OracleParameter(":status", OracleDbType.Varchar2, 50)).Value = statusTemp;
                            cmd.Parameters.Add(new OracleParameter(":FILEID", OracleDbType.Int64)).Value = FILEID;
                            cmd.ExecuteNonQuery();
                        }

                        try
                        {
                            int result = _IDBConfig.InsertUpdateByQueryOracle(Convert.ToString(Session["IPAddressId"]), Convert.ToString(Session["DatabaseName"]), Convert.ToString(Session["SID"]), query, queryId, TICKETID);
                            if (result > 0)
                            {
                                string updateTempQuery = "UPDATE TempQueryStatus SET Status = 'Success' WHERE dbms_lob.instr(QueryText, :queryText) > 0 AND FILEID = :FILEID";
                                using (OracleCommand cmd = new OracleCommand(updateTempQuery, oracleCon))
                                {
                                    cmd.Parameters.Add(new OracleParameter(":queryText", OracleDbType.Clob)).Value = query;
                                    cmd.Parameters.Add(new OracleParameter(":FILEID", OracleDbType.Int64)).Value = FILEID;
                                    cmd.ExecuteNonQuery();
                                }
                                successQueries++;
                                queryResults.Add(new string[] { query, "Success" });
                            }
                        }
                        catch (Exception ex)
                        {
                            errorMessage = ex.Message;
                            failedQueries++;

                            string updateTempQuery = "UPDATE TempQueryStatus SET Status = 'Error', ErrorMessage = :errorMessage WHERE dbms_lob.instr(QueryText, :queryText) > 0 AND FILEID = :FILEID";
                            using (OracleCommand cmd = new OracleCommand(updateTempQuery, oracleCon))
                            {
                                cmd.Parameters.Add(new OracleParameter(":errorMessage", OracleDbType.Clob)).Value = errorMessage;
                                cmd.Parameters.Add(new OracleParameter(":queryText", OracleDbType.Clob)).Value = query;
                                cmd.Parameters.Add(new OracleParameter(":FILEID", OracleDbType.Int64)).Value = FILEID;
                                cmd.ExecuteNonQuery();
                            }
                            errors.Add($"Query '{query}' failed: {ex.Message}");
                            queryResults.Add(new string[] { query, $"Error: {ex.Message}" });
                        }
                    }




                    if (failedQueries == 0)
                    {
                        int result1 = _IDBConfig.InsertAuditFileDataOracle(Convert.ToString(Session["UserId"]), Convert.ToString(Session["IPAddressId"]), Convert.ToString(Session["DatabaseName"]), tblName, Filename, DateTime.Now, "Y", "Q");
                        string status = "E";
                        int result2 = _IDBConfig.QueryAllocationOracle(status, queryId);
                    }
                    else
                    {

                        int result1 = _IDBConfig.InsertAuditFileDataOracle(Convert.ToString(Session["UserId"]), Convert.ToString(Session["IPAddressId"]), Convert.ToString(Session["DatabaseName"]), tblName, errors.FirstOrDefault(), Filename, DateTime.Now, "N", "DT");
                        string status = "DT";
                        int result2 = _IDBConfig.QueryAllocationOracle(status, queryId, errors.FirstOrDefault());
                    }



                    using (MemoryStream stream = new MemoryStream())
                    {
                        IWorkbook outWorkbook = new XSSFWorkbook();
                        ISheet outSheet = outWorkbook.CreateSheet("QueryResults");

                        IRow headerRow = outSheet.CreateRow(0);
                        headerRow.CreateCell(0).SetCellValue("Query");
                        headerRow.CreateCell(1).SetCellValue("Status");

                        for (int i = 0; i < queryResults.Count; i++)
                        {
                            IRow row = outSheet.CreateRow(i + 1);
                            row.CreateCell(0).SetCellValue(queryResults[i][0]);
                            row.CreateCell(1).SetCellValue(queryResults[i][1]);
                        }
                        outWorkbook.Write(stream);
                        var fileBytes = stream.ToArray();
                        string fileNameToDownload = $"{Filename}_QueryResults.xlsx";

                        return Json(new
                        {
                            status = "FileComplete",
                            totalQueries,
                            successQueries,
                            failedQueries,
                            fileName = fileNameToDownload,
                            fileContent = Convert.ToBase64String(fileBytes)
                        }, JsonRequestBehavior.AllowGet);
                    }
                }
            }
            catch (Exception ex)
            { // Log the error
                Logger.LogErrorForModel(controllerName, methodName, ex);
                return Json(new { status = "Error", message = "An error occurred: " + ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        public string GetConnectionString(string IPAddressId, string DatabaseName, string SID,string dbLanguage)
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            string ipAddressName = null;
            string port = null;
            string dbSid = null;
            string decryptedPassword = null;
            string serviceName = null;

           

                try
                {
                    using (OracleConnection conn = new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
                    {
                        conn.Open();

                        using (OracleCommand langCmd = new OracleCommand(@"
                SELECT COUNT(*)
                FROM DatabaseLanguages
                WHERE DBID = :DBID
                AND STATUS = '1'", conn))
                        {
                            langCmd.Parameters.Add("DBID", OracleDbType.Varchar2).Value = Normalize(dbLanguage);

                            int count = Convert.ToInt32(langCmd.ExecuteScalar());

                            if (count == 0)
                                return "Error|Invalid Database Language.";
                        }

                        string query = @"
                SELECT IP,
                       PORT,
                       SID,
                       DB_USERNAME,
                       DB_PASSWORD
                FROM MASTERDATABASE
                WHERE LOWER(TRIM(IP)) = LOWER(TRIM(:IPAddressId))
                AND LOWER(TRIM(DATABASENAME)) = LOWER(TRIM(:DatabaseName))
                AND LOWER(TRIM(DBLANGUAGE)) = LOWER(TRIM(:DBLANGUAGE))
                AND STATUS = '1'";

                        if (dbLanguage == "1")
                        {
                            query += @"
                    AND LOWER(TRIM(SID)) = LOWER(TRIM(:SID))";
                        }

                        using (OracleCommand cmd = new OracleCommand(query, conn))
                        {
                            cmd.Parameters.Add("IPAddressId", OracleDbType.Varchar2).Value = Normalize(IPAddressId);
                            cmd.Parameters.Add("DatabaseName", OracleDbType.Varchar2).Value = Normalize(DatabaseName);
                            cmd.Parameters.Add("DBLANGUAGE", OracleDbType.Varchar2).Value = Normalize(dbLanguage);

                            if (dbLanguage == "1")
                            {
                                cmd.Parameters.Add("SID", OracleDbType.Varchar2).Value = Normalize(SID);
                            }

                            using (OracleDataReader reader = cmd.ExecuteReader())
                            {
                                if (!reader.Read())
                                    return "Error|Database configuration not found.";

                                string ip = SafeTrim(reader["IP"]);
                                string Port = SafeTrim(reader["PORT"]);
                                string Dbsid = SafeTrim(reader["SID"]);
                                string username = SafeTrim(reader["DB_USERNAME"]);
                                string encryptedPassword = SafeTrim(reader["DB_PASSWORD"]);

                                if (string.IsNullOrWhiteSpace(ip))
                            throw new ApplicationException("Database Host/IP Address  not configured.");

                            if (string.IsNullOrWhiteSpace(Port))  
                            throw new ApplicationException("Database Port not configured.");



                            if (string.IsNullOrWhiteSpace(username))
                                throw new ApplicationException("Database username not configured.");

                            if (string.IsNullOrWhiteSpace(encryptedPassword))
                                throw new ApplicationException("Database password not configured.");

                            string password = SecurityHelper.SafeDecrypt(encryptedPassword);

                            if (string.IsNullOrWhiteSpace(password))
                                throw new ApplicationException("Database password is empty.");
                     
                                //string connectionString;


                            switch (dbLanguage)
                            {
                                case "1":
                                    if (string.IsNullOrWhiteSpace(SID))
                                        throw new ApplicationException("Database SID/Service Name is missing.");

                                    return $"Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST={IPAddressId})(PORT={Port}))(CONNECT_DATA=(SERVICE_NAME={SID})));User Id={username};Password={password};Connection Timeout=0;";

                                case "2":
                                    return $"Server={IPAddressId},{Port};Database={DatabaseName};User Id={username};Password={password};TrustServerCertificate=True;Connect Timeout=0;";

                                case "3":
                                    return $"Host={IPAddressId};Port={Port};Database={DatabaseName};Username={username};Password={password};Command Timeout=0;";

                                default:
                                    throw new ApplicationException("Unsupported Database Language.");
                            }



                        }
                        }
                    }
                }


            
            catch (Exception ex)
            {
                Logger.LogErrorForModel(controllerName, methodName, ex);

                // 👇 Important: show real error
                throw new ApplicationException($"Oracle connection error: {ex.Message}", ex);
            }
        }

        private string Normalize(string value)
        {
            return value?.Trim().ToLower();
        }

        private string SafeTrim(object value)
        {
            return value?.ToString()?.Trim();
        }

        private bool IsValidDMLQuery(string query)
        {
            query = Regex.Replace(query, @"--.*?$|/\*.*?\*/", "", RegexOptions.Multiline).Trim();

            string dmlPattern = @"^\s*(INSERT|UPDATE|DELETE|MERGE)\s+[\s\S]*$";

            return Regex.IsMatch(query, dmlPattern, RegexOptions.IgnoreCase);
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


        private bool IsStandaloneSelectQuery(string queryTextUpper)
        {
            var selectOnlyPattern = @"^\s*SELECT\s+.+\s+FROM\s+.+$";


            var isStandaloneSelect = Regex.IsMatch(queryTextUpper, selectOnlyPattern);

            return isStandaloneSelect;
        }

        [HttpPost]
        public JsonResult ValidateOracleTables(string queryText)
        {
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(queryText))
            {
                errors.Add("The query is empty or invalid.");
                return Json(new { status = false, errors });
            }


            return errors.Count == 0
                ? Json(new { status = true })
                : Json(new { status = false, errors });
        }

        public void SendApprovalEmail(int q_id)
        {
            try
            {
                // Set security protocol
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


                MailMessage message = new MailMessage();
                string oracleConnectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

                using (OracleConnection oracleCon = new OracleConnection(oracleConnectionString))
                {
                    oracleCon.Open();



                    string IPAddressId = Convert.ToString(Session["IPAddressId"]);
                    string DatabaseName = Convert.ToString(Session["DatabaseName"]);
                    string Employeecode = Convert.ToString(Session["Employeecode"]);
                    string ReportingManager = Convert.ToString(Session["ReportingManager"]);
                    ///string ReportingManager = "(TP00026877), (TP00211277), (TP000024336)";

                    List<string> emailList = new List<string>();
                    if (!string.IsNullOrEmpty(ReportingManager))
                    { // Extract everything inside ( )
                        MatchCollection matches = Regex.Matches(ReportingManager, @"\(([^)]+)\)");
                        foreach (System.Text.RegularExpressions.Match match in matches)
                        {
                            string empCode = match.Groups[1].Value.Trim(); // e.g., "ci0001" 
                            if (!string.IsNullOrEmpty(empCode))
                            {
                                emailList.Add(empCode + "@axisbank.com");
                                // emailList.Add(empCode);
                            }
                        }
                    }

                    // Prepare the email
                    message.From = new MailAddress(fromEmail);
                    message.Subject = "New Query Sent for Approval";
                    message.IsBodyHtml = true;

                    message.Body = $@"Dear Approver,<br/><br/>
                At {DateTime.Now}, {Employeecode} raised a new query (Query ID: {q_id}) request from Server IP {IPAddressId}, which needed to be processed in the database {DatabaseName}.<br/><br/>
                Please review it and take the appropriate action.<br/><br/>
                Please enter your login credentials in the URL mentioned below.<br/><br/>
                Application URL: <a href='https://dbupdate.axisb.com/'>[Dbupdate]</a><br/><br/>
                Regards,<br/>
                {Employeecode}";

                    // message.To.Add(new MailAddress(EMAILADDRESS));

                    foreach (string email in emailList)
                    {
                        message.To.Add(new MailAddress(email));
                    }



                    try
                    {
                        smtp.Send(message);
                        smtp.Dispose();
                        // Log success (no error message)
                        int resultmail = _IDBConfig.SaveEmailAuditData(Convert.ToString(Session["UserId"]), IPAddressId, DatabaseName, "N/A", "User", DateTime.Now, "EMAIL", "Email sent successfully", null, q_id);
                    }
                    catch (Exception ex)
                    {
                        // Log email sending failure
                        int resultmail = _IDBConfig.SaveEmailAuditData(Convert.ToString(Session["UserId"]), IPAddressId, DatabaseName, "N/A", "User", DateTime.Now, "EMAIL", "Email sending failed", ex.Message, q_id);
                    }
                }
            }
            catch (Exception ex)
            {
                throw;// Handle general failure
            }
        }
        public void SendEmail_Chnagemanger(int q_id, string managerId)
        {
            try
            {
                // Set security protocol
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


                MailMessage message = new MailMessage();
                string oracleConnectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

                using (OracleConnection oracleCon = new OracleConnection(oracleConnectionString))
                {
                    oracleCon.Open();



                    string IPAddressId = Convert.ToString(Session["IPAddressId"]);
                    string DatabaseName = Convert.ToString(Session["DatabaseName"]);
                    string Employeecode = Convert.ToString(Session["Employeecode"]);
                    string ReportingManager = managerId;
                    ///string ReportingManager = "(TP00026877), (TP00211277), (TP000024336)";

                    List<string> emailList = new List<string>();
                    if (!string.IsNullOrEmpty(ReportingManager))
                    { // Extract everything inside ( )
                        MatchCollection matches = Regex.Matches(ReportingManager, @"\(([^)]+)\)");
                        foreach (System.Text.RegularExpressions.Match match in matches)
                        {
                            string empCode = match.Groups[1].Value.Trim(); // e.g., "ci0001" 
                            if (!string.IsNullOrEmpty(empCode))
                            {
                                emailList.Add(empCode + "@axisbank.com");
                                // emailList.Add(empCode);
                            }
                        }
                    }

                    // Prepare the email
                    message.From = new MailAddress(fromEmail);
                    message.Subject = "New Query Sent for Approval";
                    message.IsBodyHtml = true;

                    message.Body = $@"Dear Approver,<br/><br/>
                At {DateTime.Now}, {Employeecode} raised a new query (Query ID: {q_id}) request from Server IP {IPAddressId}, which needed to be processed in the database {DatabaseName}.<br/><br/>
                Please review it and take the appropriate action.<br/><br/>
                Please enter your login credentials in the URL mentioned below.<br/><br/>
                Application URL: <a href='https://dbupdate.axisb.com/'>[Dbupdate]</a><br/><br/>
                Regards,<br/>
                {Employeecode}";

                    // message.To.Add(new MailAddress(EMAILADDRESS));

                    foreach (string email in emailList)
                    {
                        message.To.Add(new MailAddress(email));
                    }



                    try
                    {
                        smtp.Send(message);
                        smtp.Dispose();
                        // Log success (no error message)
                        int resultmail = _IDBConfig.SaveEmailAuditData(Convert.ToString(Session["UserId"]), IPAddressId, DatabaseName, "N/A", "User", DateTime.Now, "EMAIL", "Email sent successfully", null, q_id);
                    }
                    catch (Exception ex)
                    {
                        // Log email sending failure
                        int resultmail = _IDBConfig.SaveEmailAuditData(Convert.ToString(Session["UserId"]), IPAddressId, DatabaseName, "N/A", "User", DateTime.Now, "EMAIL", "Email sending failed", ex.Message, q_id);
                    }
                }
            }
            catch (Exception ex)
            {
                throw;// Handle general failure
            }
        }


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


        public ActionResult DownloadFileOracle_ForSpool(int fileId)
        {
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

        [RoleAuthorize("NONACTION")]
        [HttpGet]
        public ActionResult Index()
        {
            return RedirectToAction("Listoracle");
        }

        [HttpGet]
        [RoleAuthorize("User")]
        public JsonResult GetManagerList(string searchTerm = "")
        {
            string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;
            List<string> managers = new List<string>();

            using (var conn = new Oracle.ManagedDataAccess.Client.OracleConnection(connectionString))
            {
                conn.Open();

                // Limiting rows and case-insensitive match
                string query = @"
            SELECT rm_name 
            FROM serverdata 
            WHERE LOWER(rm_name) LIKE :searchTerm 
            ORDER BY rm_name 
            FETCH FIRST 30 ROWS ONLY";  // adjust limit as needed

                using (var cmd = new Oracle.ManagedDataAccess.Client.OracleCommand(query, conn))
                {
                    cmd.Parameters.Add(new Oracle.ManagedDataAccess.Client.OracleParameter("searchTerm", "%" + searchTerm.ToLower() + "%"));

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            managers.Add(reader["rm_name"].ToString());
                        }
                    }
                }
            }

            return Json(managers, JsonRequestBehavior.AllowGet);
        }

       
        [HttpPost]
        [RoleAuthorize("NONACTION")]
        public JsonResult ChangeManager(int queryId, string managerId, string reason)
        {
            string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;
            bool isSuccess = false;
            string message = "";
            //  string ReportingManager = Session["ReportingManager"].ToString();
            string ReportingManager = managerId;
            string IPAddressId = Session["IPAddressId"].ToString();
            string Employeecode = Session["Employeecode"].ToString();
            bool isMismatch;
            string errorMessage;
            string validManagers;
            // Split managers by comma and trim spaces
            var managers = ReportingManager.Split(',')
                                         .Select(m => m.Trim())
                                         .ToList();

            // Check each manager contains suffix like (something)
            bool allValid = managers.All(m => m.Contains("(") && m.Contains(")"));

            if (!allValid)
            {
                return Json(new { success = false, message = "Invalid manager specified.Employeecode not specified." });
            }



            JsonResult accessResult = CheckAccess_reportingAndStatus(queryId, Employeecode);

            // Inspect access status and stop if error
            dynamic accessData = accessResult.Data;
            if (accessData.statuss != null && accessData.statuss.ToString() == "Error")
            {
                return Json(new { success = false, message = "You cannot change the reporting manager query as it is already approved." });

            }


            bool isInvalid;
            string updatedManager = ValidateAndSelectManager(Employeecode, managerId, out isInvalid);

            if (isInvalid)
            {


                return Json(new { success = false, message = "You cannot raise a query as the employee and reporting manager are the same." });

            }


            try
            {
                using (OracleConnection oracleCon = new OracleConnection(connectionString))
                using (OracleCommand cmd = new OracleCommand("UpdateManager", oracleCon))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("p_queryid", OracleDbType.Int32).Value = queryId;
                    cmd.Parameters.Add("p_managerId", OracleDbType.Varchar2, updatedManager, ParameterDirection.Input);
                    cmd.Parameters.Add("p_UpdateReason", OracleDbType.Varchar2, reason, ParameterDirection.Input);
                    cmd.Parameters.Add("p_Employee", OracleDbType.Varchar2, Employeecode, ParameterDirection.Input);

                    oracleCon.Open();
                    cmd.ExecuteNonQuery();
                    isSuccess = true;
                }
                message = "Manager updated successfully.";

                //SendEmail_Chnagemanger(queryId, managerId);

            }
            catch (Exception ex)
            {
                // TODO: Optionally log the exception, e.g., log.Error(ex)
                isSuccess = false;
                message = "Failed to update manager.";
            }

            // For POST, just return Json(...) (no need for JsonRequestBehavior.AllowGet)
            return Json(new { success = isSuccess, message = message });
        }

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

                        if (result == null || !string.Equals(result.ToString().Trim(), "A", StringComparison.OrdinalIgnoreCase))
                        {
                            return Json(new { statuss = "Error", message = "Query is already executed or not in an Pending state." }, JsonRequestBehavior.AllowGet);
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

        public JsonResult CheckAccess_reportingAndStatus(int queryId, string employeeCode)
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
        [RoleAuthorize("NONACTION")]
        public ActionResult QUERY_BACKUPOracle_ForSpool(int fileId)
        {
            try
            {
                // 🔹 Get base path from DB (source folder)
                string basePath = _IDBConfig.QUERY_BACKUPOracle_ForSpool(fileId);

                if (string.IsNullOrEmpty(basePath) || !Directory.Exists(basePath))
                    return HttpNotFound("Source folder not found.");

                // 🔹 Permission check
                string employeecode = Convert.ToString(Session["EmployeeCode"]);
                bool hasPermission = CheckFileAccessPermission(fileId, employeecode, "Q_ID");

                if (!hasPermission)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Access denied."
                    }, JsonRequestBehavior.AllowGet);
                }

                string zipFolder = ConfigurationManager.AppSettings["SpoolBasePath_zipFolder"];




                if (!Directory.Exists(zipFolder))
                    Directory.CreateDirectory(zipFolder);

                // 🔹 ZIP file path
                string zipPath = Path.Combine(zipFolder, $"Q_{fileId}.zip");

                // 🔥 Create ZIP only if NOT exists
                if (!System.IO.File.Exists(zipPath))
                {
                    System.IO.Compression.ZipFile.CreateFromDirectory(
                        basePath,
                        zipPath,
                        System.IO.Compression.CompressionLevel.Fastest,
                        false
                    );
                }

                // 🔥 Stream file (best for large files, no memory issue)
                var stream = new FileStream(zipPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

                return File(stream, "application/zip", $"Q_{fileId}.zip");
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }
        [RoleAuthorize("NONACTION")]
        public ActionResult QUERY_BACKUPOracle_ForSpool_Admin(int fileId)
        {
            try
            {
                // 🔹 Get base path from DB (source folder)
                string basePath = _IDBConfig.QUERY_BACKUPOracle_ForSpool(fileId);

                if (string.IsNullOrEmpty(basePath) || !Directory.Exists(basePath))
                    return HttpNotFound("Source folder not found.");

                //// 🔹 Permission check
                //string employeecode = Convert.ToString(Session["EmployeeCode"]);
                //bool hasPermission = CheckFileAccessPermission(fileId, employeecode, "Q_ID");

                //if (!hasPermission)
                //{
                //    return Json(new
                //    {
                //        success = false,
                //        message = "Access denied."
                //    }, JsonRequestBehavior.AllowGet);
                //}

                string zipFolder = ConfigurationManager.AppSettings["SpoolBasePath_zipFolder"];




                if (!Directory.Exists(zipFolder))
                    Directory.CreateDirectory(zipFolder);

                // 🔹 ZIP file path
                string zipPath = Path.Combine(zipFolder, $"Q_{fileId}.zip");

                // 🔥 Create ZIP only if NOT exists
                if (!System.IO.File.Exists(zipPath))
                {
                    System.IO.Compression.ZipFile.CreateFromDirectory(
                        basePath,
                        zipPath,
                        System.IO.Compression.CompressionLevel.Fastest,
                        false
                    );
                }

                // 🔥 Stream file (best for large files, no memory issue)
                var stream = new FileStream(zipPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

                return File(stream, "application/zip", $"Q_{fileId}.zip");
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }



        //public class SessionInfo
        //{
        //    public string SessionId { get; set; }
        //    public string Username { get; set; }
        //    public string DatabaseType { get; set; }
        //}



        public class SessionInfo
        {
            public string SessionId { get; set; }
            public string Username { get; set; }
            public string DatabaseType { get; set; }



            public string HostName { get; set; }

            public string ProgramName { get; set; }

            public string DatabaseName { get; set; }

        }


        //==========Oracle===================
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



        //==========MSSQl===================
        private void SetQidMSSQL(SqlConnection connection, SqlTransaction transaction, long qId)
        {
            using (SqlCommand cmd = connection.CreateCommand())
            {
                cmd.Transaction = transaction;

                cmd.CommandText = @"
        EXEC sp_set_session_context
            @key = N'QID',
            @value = @qid";

                cmd.Parameters.AddWithValue("@qid", $"QID_{qId}");

                cmd.ExecuteNonQuery();
            }
        }

        private SessionInfo GetSessionInfoMSSQL(SqlConnection connection, SqlTransaction transaction)
        {
            using (SqlCommand cmd = connection.CreateCommand())
            {
                cmd.Transaction = transaction;

                cmd.CommandText = @"
        SELECT
            @@SPID AS SessionId,
            HOST_NAME() AS HostName,
            PROGRAM_NAME() AS ProgramName,
            DB_NAME() AS DatabaseName";

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return new SessionInfo
                        {
                            SessionId = reader["SessionId"].ToString(),
                            HostName = reader["HostName"].ToString(),
                            ProgramName = reader["ProgramName"].ToString(),
                            DatabaseName = reader["DatabaseName"].ToString()
                        };
                    }
                }
            }

            return null;
        }


        //==========POSTGRESQL===================
        //public void SetQidPostgreSQL(NpgsqlConnection connection,NpgsqlTransaction transaction,int queryId)
        //{
        //    using (NpgsqlCommand cmd =new NpgsqlCommand("SET application_name = @appName",connection,transaction))
        //    {
        //        cmd.Parameters.AddWithValue("appName","OAS_QID_" + queryId);
        //        cmd.ExecuteNonQuery();
        //    }
        //}





        public void SetQidPostgreSQL(NpgsqlConnection connection,NpgsqlTransaction transaction,int queryId)
        {
            using (NpgsqlCommand cmd = new NpgsqlCommand("SELECT set_config('application_name', @appName, false)",connection,transaction))
            {
                cmd.Parameters.AddWithValue("appName","OAS_QID_" + queryId);
                cmd.ExecuteNonQuery();
            }
        }


        public SessionInfo GetSessionInfoPostgreSQL(NpgsqlConnection connection,NpgsqlTransaction transaction)
        {
            using (NpgsqlCommand cmd = new NpgsqlCommand("SELECT pg_backend_pid()",connection,transaction))
            {
                object result = cmd.ExecuteScalar();

                if (result == null || result == DBNull.Value)
                {
                    return null;
                }

                return new SessionInfo
                {
                    SessionId = result.ToString()
                };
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


     


       




    }

}



















































