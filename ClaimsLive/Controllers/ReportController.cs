
using Concrete;
using Interfaces;
using Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Reflection;
using System.Web;
using System.Web.Mvc;

namespace Bajaj.Controllers
{
    public class ReportController : Controller
    {
        // GET: Report
        private IReport _IReport = new ReportConcrete();

        private readonly string connStr =
        ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;



        public ActionResult Index()
        {
            if (Session["EmployeeCode"] == null)
            {
                return RedirectToAction("LoggedOut", new { status = "SESSION_EXPIRED" });
            }
            return View();
        }

      
  
        public JsonResult Bind(DateTime? fromDate, DateTime? toDate)
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            try
            {
                if (Session["EmployeeCode"] == null)
                    return Json(new { status = "SessionExpired" }, JsonRequestBehavior.AllowGet);

                string search = Request.Form["search[value]"];
                int startRec = Convert.ToInt32(Request.Form["start"] ?? "0");
                int pageSize = Convert.ToInt32(Request.Form["length"] ?? "10");

                string orderColumn = Request.Form["order[0][column]"];
                string orderDir = Request.Form["order[0][dir"];
                string sortColumn = Request.Form[$"columns[{orderColumn}][data]"];

                DateTime from = fromDate ?? DateTime.Today;
                DateTime to = toDate ?? DateTime.Today;

                DataSet ds = _IReport.BindGrid(
                    search,
                    sortColumn,
                    orderDir,
                    startRec,
                    pageSize,
                    from,
                    to
                );

                DataTable dt = ds.Tables[0];   // ✅ GRID ONLY

                var columnList = new List<string[]>();

                foreach (DataColumn col in dt.Columns)
                {
                    columnList.Add(new[]
                    {
                col.ColumnName,
                col.DataType.Name
            });
                }

                return Json(JsonConvert.SerializeObject(columnList),
                    JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Logger.LogErrorForModel(controllerName, methodName, ex);
                throw;
            }
        }




        [HttpPost]
     
        public ActionResult BindGridPost()
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            try
            {
                if (Session["EmployeeCode"] == null)
                    return Json(new { status = "SessionExpired" });

                string search = Request.Form["search[value]"];
                int draw = Convert.ToInt32(Request.Form["draw"] ?? "1");
                int startRec = Convert.ToInt32(Request.Form["start"] ?? "0");
                int pageSize = Convert.ToInt32(Request.Form["length"] ?? "10");

                string orderColumn = Request.Form["order[0][column]"];
                string orderDir = Request.Form["order[0][dir]"];
                string sortColumn = Request.Form[$"columns[{orderColumn}][data]"];


                if (pageSize <= 0)
                {
                    pageSize = 10000; // or int.MaxValue
                }
                DateTime fromDate, toDate;

                DateTime.TryParse(Request.Form["fromDate"], out fromDate);
                DateTime.TryParse(Request.Form["toDate"], out toDate);

                if (fromDate == DateTime.MinValue) fromDate = DateTime.Today;
                if (toDate == DateTime.MinValue) toDate = DateTime.Today;

                if (fromDate > toDate)
                {
                    return Json(new
                    {
                        draw,
                        recordsTotal = 0,
                        recordsFiltered = 0,
                        data = new List<object>(),
                        totals = new List<object>()
                    });
                }

                DataSet ds = _IReport.BindGrid(
                    search,
                    sortColumn,
                    orderDir,
                    startRec,
                    pageSize,
                    fromDate,
                    toDate
                );

                DataTable gridTable = ds.Tables[0];
                DataTable totalsTable = ds.Tables[1];

                var listData = new List<Dictionary<string, object>>();

                foreach (DataRow row in gridTable.Rows)
                {
                    var dict = new Dictionary<string, object>();

                    foreach (DataColumn col in gridTable.Columns)
                        dict[col.ColumnName] = row[col];

                    listData.Add(dict);
                }

                var totalsList = new List<Dictionary<string, object>>();

                foreach (DataRow row in totalsTable.Rows)
                {
                    var dict = new Dictionary<string, object>();

                    foreach (DataColumn col in totalsTable.Columns)
                        dict[col.ColumnName] = row[col];

                    totalsList.Add(dict);
                }

                return Json(new
                {
                    draw,
                    recordsTotal = listData.Count,
                    recordsFiltered = listData.Count,
                    data = listData,
                    totals = totalsList   // ✅ ALL ROWS PRESERVED
                });
            }
            catch (Exception ex)
            {
                Logger.LogErrorForModel(controllerName, methodName, ex);
                throw;
            }
        }


   
        public JsonResult BindDB(DateTime? fromDate, DateTime? toDate)
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            try
            {
                if (Session["EmployeeCode"] == null)
                    return Json(new { status = "SessionExpired" }, JsonRequestBehavior.AllowGet);

                string search = Request.Form["search[value]"];
                int startRec = Convert.ToInt32(Request.Form["start"] ?? "0");
                int pageSize = Convert.ToInt32(Request.Form["length"] ?? "10");

                string orderColumn = Request.Form["order[0][column]"];
                string orderDir = Request.Form["order[0][dir"];
                string sortColumn = Request.Form[$"columns[{orderColumn}][data]"];

                DateTime from = fromDate ?? DateTime.Today;
                DateTime to = toDate ?? DateTime.Today;

                DataSet ds = _IReport.BindGridDB(
                    search,
                    sortColumn,
                    orderDir,
                    startRec,
                    pageSize
                   
                );

                DataTable dt = ds.Tables[0];   // ✅ GRID ONLY

                var columnList = new List<string[]>();

                foreach (DataColumn col in dt.Columns)
                {
                    columnList.Add(new[]
                    {
             col.ColumnName,
             col.DataType.Name
         });
                }

                return Json(JsonConvert.SerializeObject(columnList),
                    JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Logger.LogErrorForModel(controllerName, methodName, ex);
                throw;
            }
        }



        public ActionResult BindGridPostDB()
        {
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            try
            {
                if (Session["EmployeeCode"] == null)
                    return Json(new { status = "SessionExpired" });

                string search = Request.Form["search[value]"];
                int draw = Convert.ToInt32(Request.Form["draw"] ?? "1");
                int startRec = Convert.ToInt32(Request.Form["start"] ?? "0");
                int pageSize = Convert.ToInt32(Request.Form["length"] ?? "10");

                string orderColumn = Request.Form["order[0][column]"];
                string orderDir = Request.Form["order[0][dir]"];
                string sortColumn = Request.Form[$"columns[{orderColumn}][data]"];

                DateTime fromDate, toDate;

                DateTime.TryParse(Request.Form["fromDate"], out fromDate);
                DateTime.TryParse(Request.Form["toDate"], out toDate);

                if (fromDate == DateTime.MinValue) fromDate = DateTime.Today;
                if (toDate == DateTime.MinValue) toDate = DateTime.Today;

                if (fromDate > toDate)
                {
                    return Json(new
                    {
                        draw,
                        recordsTotal = 0,
                        recordsFiltered = 0,
                        data = new List<object>(),
                        totals = new List<object>()
                    });
                }

                DataSet ds = _IReport.BindGridDB(
                    search,
                    sortColumn,
                    orderDir,
                    startRec,
                    pageSize
                   
                );

                DataTable grdTableDBwise = ds.Tables[0];
                DataTable grdTotalsDBwise_Totals = ds.Tables[1];

                var listData = new List<Dictionary<string, object>>();

                foreach (DataRow row in grdTableDBwise.Rows)
                {
                    var dict = new Dictionary<string, object>();

                    foreach (DataColumn col in grdTableDBwise.Columns)
                        dict[col.ColumnName] = row[col];

                    listData.Add(dict);
                }

                var totalsList = new List<Dictionary<string, object>>();

                foreach (DataRow row in grdTotalsDBwise_Totals.Rows)
                {
                    var dict = new Dictionary<string, object>();

                    foreach (DataColumn col in grdTotalsDBwise_Totals.Columns)
                        dict[col.ColumnName] = row[col];

                    totalsList.Add(dict);
                }

                return Json(new
                {
                    draw,
                    recordsTotal = listData.Count,
                    recordsFiltered = listData.Count,
                    data = listData,
                    totals = totalsList   // ✅ ALL ROWS PRESERVED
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