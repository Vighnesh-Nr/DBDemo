    using Interfaces;
using Models;
using MongoDB.Driver.Core.Configuration;
using NPOI.SS.Formula.Functions;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using Org.BouncyCastle.Crypto.Tls;
using Org.BouncyCastle.Utilities.Net;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Entity.Infrastructure;
using System.Data.Entity.Migrations.Model;
using System.Data.Odbc;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.PeerToPeer;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Transactions;
using System.Web;
using System.Web.UI.WebControls;
using static System.Net.WebRequestMethods;
using File = System.IO.File;
using Newtonsoft.Json;


namespace Concrete
{
    public class DBConfigurationConcrete : IDBConfiguration
    {
        string Username = ConfigurationManager.AppSettings.Get("DBUsername");
        string Password = ConfigurationManager.AppSettings.Get("DBPassword");

        private readonly string constr = ConfigurationManager
           .ConnectionStrings["OracleCnnString"]
           .ConnectionString;


        public string GetConnectionStringOracle(string IPAddressId, string DatabaseName, string SID)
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
                using (var conn = new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
                {
                    conn.Open();

                    // 🔹 STEP 1: GET DB CONFIG
                                        string queryDatabase = @"
                    SELECT Port, SID, IP, DATABASENAME, SERVICE_NAME
                    FROM MasterDatabase
                    WHERE UPPER(TRIM(IP)) = UPPER(TRIM(:IPAddressId))
                    AND UPPER(TRIM(DATABASENAME)) = UPPER(TRIM(:DBDATABASE))
                    AND UPPER(TRIM(SID)) = UPPER(TRIM(:SID))";

                    using (var cmd = new OracleCommand(queryDatabase, conn))
                    {
                        cmd.Parameters.Add("IPAddressId", OracleDbType.Varchar2).Value = IPAddressId;
                        cmd.Parameters.Add("DBDATABASE", OracleDbType.Varchar2).Value = DatabaseName;
                        cmd.Parameters.Add("SID", OracleDbType.Varchar2).Value = SID;

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                port = reader["Port"]?.ToString();
                                dbSid = reader["SID"]?.ToString();
                                ipAddressName = reader["IP"]?.ToString();
                                serviceName = reader["SERVICE_NAME"]?.ToString();
                            }
                        }
                    }

                    // 🔴 VALIDATION
                    if (string.IsNullOrWhiteSpace(ipAddressName) ||
                        string.IsNullOrWhiteSpace(port) ||
                        (string.IsNullOrWhiteSpace(dbSid) && string.IsNullOrWhiteSpace(serviceName)))
                    {
                        throw new ApplicationException("Invalid database configuration.");
                    }

                    // 🔹 STEP 2: GET PASSWORD
                    string passwordQuery = "SELECT DB_PASSWORD_VALUE FROM DB_PASSWORD WHERE PASSWORD_NAME = 'MAIN'";

                    using (var passCmd = new OracleCommand(passwordQuery, conn))
                    {
                        var result = passCmd.ExecuteScalar();

                        if (result == null)
                            throw new ApplicationException("Password not found in DB_PASSWORD.");

                        string encryptedPassword = result.ToString();

                        // 🔓 STEP 3: DECRYPT
                        decryptedPassword = SecurityHelper.SafeDecrypt(encryptedPassword);
                    }

                    // 🔹 STEP 4: BUILD CONNECTION STRING
                    string connectionString;

                    if (!string.IsNullOrWhiteSpace(serviceName))
                    {
                        // ✅ Prefer SERVICE_NAME (modern Oracle)
                        connectionString =
                            $"Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST={ipAddressName})(PORT={port}))" +
                            $"(CONNECT_DATA=(SERVICE_NAME={serviceName})));" +
                            $"User Id={Username};Password={decryptedPassword};Connection Timeout=0;Pooling=true;Min Pool Size=5;Max Pool Size=50;";
                    }
                    else
                    {
                        // Fallback to SID
                        connectionString =
                            $"Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST={ipAddressName})(PORT={port}))" +
                            $"(CONNECT_DATA=(SID={dbSid})));" +
                            $"User Id={Username};Password={decryptedPassword};Connection Timeout=0;Pooling=true;Min Pool Size=5;Max Pool Size=50;";
                    }

                    return connectionString;
                }
            }
            catch (Exception ex)
            {
                Logger.LogErrorForModel(controllerName, methodName, ex);

                // 👇 Important: show real error
                throw new ApplicationException($"Oracle connection error: {ex.Message}", ex);
            }
        }


       

  
        public DataTable BindQuery_History( string employeeCode, string searchText, string sortColumn, string sortDirection, int start, int pageSize, out int totalRecords, out int filteredRecords)
        {
            DataTable dt = new DataTable();
            string controllerName = GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            totalRecords = 0;
            filteredRecords = 0;
            using (OracleConnection oracleCon = new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
            {


                try
                {
                           using (OracleCommand cmd = new OracleCommand("GET_QUERY_HISTORY_PAGED", oracleCon))
                           {
                                cmd.CommandType = CommandType.StoredProcedure;


                                cmd.Parameters.Add("p_EmployeeCode", OracleDbType.Varchar2).Value = employeeCode;
                                cmd.Parameters.Add("p_searchText", OracleDbType.Varchar2).Value = searchText ?? "";
                                cmd.Parameters.Add("p_sortColumn", OracleDbType.Varchar2).Value = sortColumn ?? "Q_ID";
                                cmd.Parameters.Add("p_sortDirection", OracleDbType.Varchar2).Value = sortDirection ?? "desc";
                                cmd.Parameters.Add("p_startRow", OracleDbType.Int32).Value = start;
                                cmd.Parameters.Add("p_pageSize", OracleDbType.Int32).Value = pageSize;
                                cmd.Parameters.Add("p_totalRecords", OracleDbType.Int32).Direction = ParameterDirection.Output;
                                cmd.Parameters.Add("p_filteredRecords", OracleDbType.Int32).Direction = ParameterDirection.Output;

                                OracleParameter refCursor = new OracleParameter("result_cursor", OracleDbType.RefCursor)
                                {
                                    Direction = ParameterDirection.Output
                                };
                                cmd.Parameters.Add(refCursor);


                                  oracleCon.Open();

                                using (OracleDataReader dr = cmd.ExecuteReader())
                                {
                                    dt.Load(dr);
                                }

                                totalRecords = Convert.ToInt32(cmd.Parameters["p_TotalRecords"].Value.ToString());
                                filteredRecords = Convert.ToInt32(cmd.Parameters["p_FilteredRecords"].Value.ToString());


                           }
                }
                catch (Exception ex)
                {
                    Logger.LogErrorForModel(controllerName, methodName, ex);
                    throw;
                }
              //  ConnectionEnd
                finally
                {
                    if (oracleCon.State == ConnectionState.Open)
                    {
                        oracleCon.Close();
                    }
                }

            }





            return dt;
        }

        public DataTable BindGridOracle(string ipAddressId,string databaseName,string employeeCode, string databaseLanguage, string searchText,string sortColumn,string sortDirection,int start,int pageSize,out int totalRecords,out int filteredRecords)
        {
            DataTable dt = new DataTable();
            string controllerName = GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            totalRecords = 0;
            filteredRecords = 0;
            using (OracleConnection oracleCon = new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
            {

                try
                {
                  
                    using (OracleCommand cmd = new OracleCommand("SELECT_CLAIMS_USER_PAGED", oracleCon))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.Add("p_IPAddressId", OracleDbType.Varchar2).Value = ipAddressId;
                        cmd.Parameters.Add("p_DatabaseName", OracleDbType.Varchar2).Value = databaseName;
                        cmd.Parameters.Add("p_EmployeeCode", OracleDbType.Varchar2).Value = employeeCode;
                        cmd.Parameters.Add("p_DB_LANGUAGE_ID", OracleDbType.Varchar2).Value = databaseLanguage;
                        cmd.Parameters.Add("p_searchText", OracleDbType.Varchar2).Value = searchText ?? "";
                        cmd.Parameters.Add("p_sortColumn", OracleDbType.Varchar2).Value = sortColumn ?? "Q_ID";
                        cmd.Parameters.Add("p_sortDirection", OracleDbType.Varchar2).Value = sortDirection ?? "desc";
                        cmd.Parameters.Add("p_startRow", OracleDbType.Int32).Value = start;
                        cmd.Parameters.Add("p_pageSize", OracleDbType.Int32).Value = pageSize;
                        cmd.Parameters.Add("p_totalRecords", OracleDbType.Int32).Direction = ParameterDirection.Output;
                        cmd.Parameters.Add("p_filteredRecords", OracleDbType.Int32).Direction = ParameterDirection.Output;

                        OracleParameter refCursor = new OracleParameter("result_cursor", OracleDbType.RefCursor)
                        {
                            Direction = ParameterDirection.Output
                        };
                        cmd.Parameters.Add(refCursor);


                        oracleCon.Open();

                        using (OracleDataReader dr = cmd.ExecuteReader())
                        {
                            dt.Load(dr);
                        }

                        totalRecords = Convert.ToInt32(cmd.Parameters["p_TotalRecords"].Value.ToString());
                        filteredRecords = Convert.ToInt32(cmd.Parameters["p_FilteredRecords"].Value.ToString());
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogErrorForModel(controllerName, methodName, ex);
                    throw;
                }
                //  ConnectionEnd
                finally
                {
                    if (oracleCon.State == ConnectionState.Open)
                    {
                        oracleCon.Close();
                    }
                }

            }
            return dt;
        }
       

        public DataTable BindAuditOracle(string ipAddressId,string databaseName,string employeeCode, string databaseLanguage, string searchText,string sortColumn,string sortDirection,int start,int pageSize,out int totalRecords,out int filteredRecords)
        {
            DataTable dt = new DataTable();
            string controllerName = GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            totalRecords = 0;
            filteredRecords = 0;

            using (OracleConnection oracleCon = new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
            {

                try
                {
                    using (OracleCommand cmd = new OracleCommand("GET_USERAUDIT_2_PAGED", oracleCon))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.Add("p_IPAddressId", OracleDbType.Varchar2).Value = ipAddressId;
                        cmd.Parameters.Add("p_DatabaseName", OracleDbType.Varchar2).Value = databaseName;
                        cmd.Parameters.Add("p_EmployeeCode", OracleDbType.Varchar2).Value = employeeCode;
                        cmd.Parameters.Add("p_DB_LANGUAGE_ID", OracleDbType.Varchar2).Value = databaseLanguage;
                        cmd.Parameters.Add("p_searchText", OracleDbType.Varchar2).Value = searchText ?? "";
                        cmd.Parameters.Add("p_sortColumn", OracleDbType.Varchar2).Value = sortColumn ?? "Q_ID";
                        cmd.Parameters.Add("p_sortDirection", OracleDbType.Varchar2).Value = sortDirection ?? "desc";
                        cmd.Parameters.Add("p_startRow", OracleDbType.Int32).Value = start;
                        cmd.Parameters.Add("p_pageSize", OracleDbType.Int32).Value = pageSize;
                        cmd.Parameters.Add("p_totalRecords", OracleDbType.Int32).Direction = ParameterDirection.Output;
                        cmd.Parameters.Add("p_filteredRecords", OracleDbType.Int32).Direction = ParameterDirection.Output;

                        OracleParameter refCursor = new OracleParameter("result_cursor", OracleDbType.RefCursor)
                        {
                            Direction = ParameterDirection.Output
                        };
                        cmd.Parameters.Add(refCursor);


                        oracleCon.Open();

                        using (OracleDataReader dr = cmd.ExecuteReader())
                        {
                            dt.Load(dr);
                        }

                        totalRecords = Convert.ToInt32(cmd.Parameters["p_TotalRecords"].Value.ToString());
                        filteredRecords = Convert.ToInt32(cmd.Parameters["p_FilteredRecords"].Value.ToString());
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogErrorForModel(controllerName, methodName, ex);
                    throw;
                }
                //  ConnectionEnd
                finally
                {
                    if (oracleCon.State == ConnectionState.Open)
                    {
                        oracleCon.Close();
                    }
                }

            }
            return dt;
        }


        public DataTable GetChildQueryHistory( int qid,string searchText, int start, int pageSize, out int totalRecords, out int filteredRecords)
        {
            DataTable dt = new DataTable();

            string controllerName = GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            totalRecords = 0;
            filteredRecords = 0;

            using (OracleConnection oracleCon = new OracleConnection(
                ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
            {
                try
                {
                    using (OracleCommand cmd = new OracleCommand(
                        "GET_CHILD_QUERY_HISTORY", oracleCon))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.BindByName = true;

                        cmd.Parameters.Add("P_QID", OracleDbType.Int64)
                            .Value = qid;

                        cmd.Parameters.Add("P_START", OracleDbType.Int32)
                            .Value = start;

                        cmd.Parameters.Add("P_LENGTH", OracleDbType.Int32)
                            .Value = pageSize;

                        cmd.Parameters.Add("P_SEARCH", OracleDbType.Varchar2)
                            .Value = searchText ?? "";

                        cmd.Parameters.Add("P_TOTAL_RECORDS", OracleDbType.Int32)
                            .Direction = ParameterDirection.Output;

                        cmd.Parameters.Add("P_FILTERED_RECORDS", OracleDbType.Int32)
                            .Direction = ParameterDirection.Output;

                        OracleParameter refCursor = new OracleParameter(
                            "RESULT_CURSOR", OracleDbType.RefCursor)
                        {
                            Direction = ParameterDirection.Output
                        };

                        cmd.Parameters.Add(refCursor);

                        oracleCon.Open();

                        using (OracleDataReader dr = cmd.ExecuteReader())
                        {
                            dt.Load(dr);
                        }

                        totalRecords = Convert.ToInt32(
                            cmd.Parameters["P_TOTAL_RECORDS"].Value.ToString());

                        filteredRecords = Convert.ToInt32(
                            cmd.Parameters["P_FILTERED_RECORDS"].Value.ToString());

                        // Convert CLOB to string
                        foreach (DataRow row in dt.Rows)
                        {
                            foreach (DataColumn col in dt.Columns)
                            {
                                if (row[col] is Oracle.ManagedDataAccess.Types.OracleClob)
                                {
                                    var clob =
                                        (Oracle.ManagedDataAccess.Types.OracleClob)row[col];

                                    row[col] = clob.IsNull ? "" : clob.Value;
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogErrorForModel(controllerName, methodName, ex);
                    throw;
                }
                finally
                {
                    if (oracleCon.State == ConnectionState.Open)
                        oracleCon.Close();
                }
            }

            return dt;
        }




        public DataTable BindQuery_History_admin(string searchText, string searchType, string searchValue, string sortColumn, string sortDirection, int start, int pageSize, DateTime? fromDate, DateTime? toDate, out int totalRecords, out int filteredRecords)
        {
            DataTable dt = new DataTable();

            string controllerName = GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            totalRecords = 0;
            filteredRecords = 0;

            using (OracleConnection oracleCon =
                new OracleConnection(
                    ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
            {
                try
                {
                    using (OracleCommand cmd =
                        new OracleCommand("GET_QUERY_HISTORY_PAGED_ADMIN", oracleCon))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.BindByName = true;


                        cmd.Parameters.Add("p_searchText", OracleDbType.Varchar2)
                            .Value = searchText ?? "";
                        
                        cmd.Parameters.Add("p_searchType", OracleDbType.Varchar2)
                            .Value = searchType ?? "";
                        
                        cmd.Parameters.Add("p_searchValue", OracleDbType.Varchar2)
                            .Value = searchValue ?? "";

                        cmd.Parameters.Add("p_sortColumn", OracleDbType.Varchar2)
                            .Value = sortColumn ?? "Q_ID";

                        cmd.Parameters.Add("p_sortDirection", OracleDbType.Varchar2)
                            .Value = sortDirection ?? "DESC";

                        cmd.Parameters.Add("p_startRow", OracleDbType.Int32)
                            .Value = start;

                        cmd.Parameters.Add("p_pageSize", OracleDbType.Int32)
                            .Value = pageSize;

                        /* Date Filters */
                        cmd.Parameters.Add("p_fromdate", OracleDbType.Date)
                            .Value = fromDate.HasValue
                                ? (object)fromDate.Value
                                : DBNull.Value;

                        cmd.Parameters.Add("p_todate", OracleDbType.Date)
                            .Value = toDate.HasValue
                                ? (object)toDate.Value
                                : DBNull.Value;

                        cmd.Parameters.Add("p_totalRecords", OracleDbType.Int32)
                            .Direction = ParameterDirection.Output;

                        cmd.Parameters.Add("p_filteredRecords", OracleDbType.Int32)
                            .Direction = ParameterDirection.Output;

                        cmd.Parameters.Add("result_cursor", OracleDbType.RefCursor)
                            .Direction = ParameterDirection.Output;

                        oracleCon.Open();

                        using (OracleDataReader dr = cmd.ExecuteReader())
                        {
                            dt.Load(dr);
                        }

                        totalRecords = Convert.ToInt32(
                            cmd.Parameters["p_totalRecords"].Value.ToString());

                        filteredRecords = Convert.ToInt32(
                            cmd.Parameters["p_filteredRecords"].Value.ToString());
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogErrorForModel(controllerName, methodName, ex);
                    throw;
                }
                finally
                {
                    if (oracleCon.State == ConnectionState.Open)
                        oracleCon.Close();
                }
            }

            return dt;
        }


        public DataTable Bindexpoert(DateTime? fromDate, DateTime? toDate)
        {
            DataTable dt = new DataTable();

            using (OracleConnection oracleCon =
                new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
            {
                using (OracleCommand cmd =
                    new OracleCommand("GET_QUERY_HISTORY_EXPORT", oracleCon))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.BindByName = true;

                    cmd.Parameters.Add("p_fromdate", OracleDbType.Date)
                        .Value = fromDate.HasValue
                            ? (object)fromDate.Value
                            : DBNull.Value;

                    cmd.Parameters.Add("p_todate", OracleDbType.Date)
                        .Value = toDate.HasValue
                            ? (object)toDate.Value
                            : DBNull.Value;

                    cmd.Parameters.Add("result_cursor", OracleDbType.RefCursor)
                        .Direction = ParameterDirection.Output;

                    oracleCon.Open();

                    using (OracleDataAdapter da = new OracleDataAdapter(cmd))
                    {
                        da.Fill(dt);
                    }
                }
            }

            return dt;
        }


        public DataTable GetLogFiles(DateTime? fromDate, DateTime? toDate)
        {
            DataTable dt = new DataTable();

            using (OracleConnection con =
                new OracleConnection(
                    ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
            {
                using (OracleCommand cmd =
                    new OracleCommand("GET_LOG_FILES", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.BindByName = true;

                    cmd.Parameters.Add("p_fromdate", OracleDbType.Date)
                        .Value = fromDate.HasValue
                            ? (object)fromDate.Value
                            : DBNull.Value;

                    cmd.Parameters.Add("p_todate", OracleDbType.Date)
                        .Value = toDate.HasValue
                            ? (object)toDate.Value
                            : DBNull.Value;

                    cmd.Parameters.Add("result_cursor", OracleDbType.RefCursor)
                        .Direction = ParameterDirection.Output;

                    con.Open();

                    using (OracleDataAdapter da = new OracleDataAdapter(cmd))
                    {
                        da.Fill(dt);
                    }
                }
            }

            return dt;
        }


        public Oracle_Employee GetEmployee(string employeeCode)
        {
            if (string.IsNullOrWhiteSpace(employeeCode))
                return null;

            Oracle_Employee employee = null;

            using (OracleConnection con = new OracleConnection(constr))
            {
                con.Open();

                const string sql = @"
            SELECT EMPLOYEECODE,
                   EMPLOYEENAME,
                   ROLE,
                   STATUS,
                   DB_LANGUAGE_ID
            FROM EMPLOYEE_MASTER
            WHERE UPPER(EMPLOYEECODE) = UPPER(:EMPLOYEECODE)";

                using (OracleCommand cmd = new OracleCommand(sql, con))
                {
                    cmd.BindByName = true;
                    cmd.Parameters.Add(":EMPLOYEECODE", OracleDbType.Varchar2).Value = employeeCode.Trim();

                    using (OracleDataReader dr = cmd.ExecuteReader())
                    {
                        if (dr.Read())
                        {
                            employee = new Oracle_Employee
                            {
                                EmployeeCode = dr["EMPLOYEECODE"] == DBNull.Value ? "" : dr["EMPLOYEECODE"].ToString(),
                                EmployeeName = dr["EMPLOYEENAME"] == DBNull.Value ? "" : dr["EMPLOYEENAME"].ToString(),
                                Role = dr["ROLE"] == DBNull.Value ? "" : dr["ROLE"].ToString(),
                                Status = dr["STATUS"] == DBNull.Value ? "" : dr["STATUS"].ToString(),
                                DB_LANGUAGE_ID = dr["DB_LANGUAGE_ID"] == DBNull.Value ? "" : dr["DB_LANGUAGE_ID"].ToString()
                            };
                        }
                    }
                }
            }

            return employee;
        }
        public TicketDetailsModel GetTicketDetailsByTicketId(string ticketId)
        {
            try
            {
                var conn = ConfigurationManager.ConnectionStrings["OracleCnnString"];

                if (conn == null)
                    throw new Exception("Connection string 'OracleCnnString' not found.");

                TicketDetailsModel model = null;

                using (OracleConnection con = new OracleConnection(conn.ConnectionString))
                using (OracleCommand cmd = new OracleCommand("GET_TICKET_DETAILS", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("P_TICKETID", OracleDbType.Varchar2).Value = ticketId;

                    cmd.Parameters.Add("P_CURSOR", OracleDbType.RefCursor)
                                  .Direction = ParameterDirection.Output;

                    con.Open();

                    using (OracleDataReader dr = cmd.ExecuteReader())
                    {
                        if (dr.Read())
                        {
                            model = new TicketDetailsModel
                            {
                                // Q_ID = dr["Q_ID"]?.ToString() ?? "",
                                Q_ID = Convert.ToInt32(dr["Q_ID"]),

                                TicketId = dr["TICKETID"]?.ToString() ?? "",
                                EmployeeCode = dr["EMPLOYEECODE"]?.ToString() ?? "",
                                IPAddress = dr["IPADDRESS"]?.ToString() ?? "",
                                DatabaseName = dr["DATABASENAME"]?.ToString() ?? "",
                                Query = dr["QUERY"]?.ToString() ?? "",
                                CommandType = dr["COMMAND_TYPE"]?.ToString() ?? "",
                                Status = dr["STATUS"]?.ToString() ?? "",
                                QueryReason = dr["QUERY_REASON"]?.ToString() ?? "",
                                SID = dr["SID"]?.ToString() ?? "",
                                PORT = dr["PORT"]?.ToString() ?? "",
                                DB_LANGUAGE_ID = dr["DB_LANGUAGE_ID"]?.ToString() ?? ""


                            };
                        }
                    }
                }

                return model;
            }
            catch (Exception ex)
            {
                throw new Exception(
                    "GetTicketDetailsByTicketId Error : " + ex.Message, ex);
            }
        }




        public List<DatabaseLanguage> GetDatabaseLanguages()
        {
            List<DatabaseLanguage> dbLanguages = new List<DatabaseLanguage>();

            string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

            using (OracleConnection con = new OracleConnection(connectionString))
            {
                using (OracleCommand cmd = new OracleCommand())
                {
                    cmd.Connection = con;
                    cmd.CommandType = CommandType.Text;
                    cmd.CommandText = @"
                SELECT DBID,
                       DBLANGUAGE
                FROM DatabaseLanguages
                WHERE STATUS = '1'
                ORDER BY DBID";

                    con.Open();

                    using (OracleDataReader dr = cmd.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            dbLanguages.Add(new DatabaseLanguage
                            {
                                DBID = dr["DBID"].ToString(),
                                DBLANGUAGE = dr["DBLANGUAGE"].ToString()
                            });
                        }
                    }
                }
            }

            return dbLanguages;
        }







        public DataTable GetDataByQueryOracle(string IPAddressId, string DatabaseName, string SID,int queryId, string QueryText)
        {
            // Get the connection string for Oracle
            string conString = GetConnectionStringOracle(IPAddressId, DatabaseName,SID);
            string query = null;
            // Create a DataTable to hold the results
            DataTable dt = new DataTable();

            // Use the Oracle namespace for Oracle-specific classes
            using (OracleConnection con = new OracleConnection(conString))
            {
                try
                {
                    // Open the connection
                    con.Open();


                    try
                    {
                       
                        // ✅ Set QID (Oracle)
                        SetQid(con, queryId);

                        // ✅ Get Session Info
                        var session = GetSessionInfo(con);

                        if (session != null)
                            SaveSessionId(queryId, session.SessionId);
                    }
                    catch (Exception ex)
                    {
                        Logger.LogError("SessionInitError", ex);
                    }


                    if (QueryText.EndsWith(";"))
                    {
                        QueryText = QueryText.Substring(0, QueryText.Length - 1).TrimEnd();
                    }
                    // Create the OracleCommand object with the query text
                    using (OracleCommand cmd = new OracleCommand(QueryText, con))
                    {
                        // Check if the query is a SELECT statement
                        if (IsSelectQuery(QueryText))
                        {
                            // Execute the query and load the result into the DataTable
                            using (OracleDataReader dr = cmd.ExecuteReader())
                            {
                                dt.Load(dr);
                            }


                        }
                        else
                        {
                            throw new ArgumentException("The query is not a SELECT statement.");
                        }
                    }
                }
                catch (Exception ex)
                {
                    // Get controller and method name for logging
                    string controllerName = this.GetType().Name;
                    string methodName = MethodBase.GetCurrentMethod().Name;

                    // Log the error
                    Logger.LogErrorForModel(controllerName, methodName, ex);

                    // Throw a new application-specific exception
                    //throw new ApplicationException("Error executing query in Oracle.", ex);

                    throw ex;
                }
                finally
                {
                    // Ensure the connection is closed
                    if (con.State == ConnectionState.Open)
                    {
                        con.Close();
                    }
                }
            }

            return dt;
        }


        private bool IsSelectQuery(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
                return false;

            query = query.Trim();

            // Remove ending semicolon if exists
            query = query.TrimEnd(';');

            // Check SELECT statement
            return query.StartsWith(
                "SELECT",
                StringComparison.OrdinalIgnoreCase
            );
        }

        public int InsertUpdateByQueryOracle(string IPAddressId, string DatabaseName, string SID, string QueryText, int queryId,string TICKETID)
        {
            int status = 0;
             string spoolDirectory = ConfigurationManager.AppSettings["SpoolBasePath"];

            if (!Directory.Exists(spoolDirectory))
                Directory.CreateDirectory(spoolDirectory);

            string uniqueFileName = $"Qid_{queryId}_{TICKETID}";
            string spoolFileName = $"{uniqueFileName}.txt";
            string spoolFilePath = Path.Combine(spoolDirectory, spoolFileName);

            try
            {
                string conString = GetConnectionStringOracle(IPAddressId, DatabaseName, SID);

                using (OracleConnection con = new OracleConnection(conString))
                {
                    con.Open();



                    try
                    {

                        // ✅ Set QID (Oracle)
                        SetQid(con, queryId);

                        // ✅ Get Session Info
                        var session = GetSessionInfo(con);

                        if (session != null)
                            SaveSessionId(queryId, session.SessionId);
                    }
                    catch (Exception ex)
                    {
                        Logger.LogError("SessionInitError", ex);
                    }


                    BackupDDLAndDataIfRequired(con, QueryText, spoolFilePath);

                    try
                    {
                        string formattedQuery = FormatQuery(QueryText);

                        using (OracleCommand cmd = new OracleCommand(formattedQuery, con))
                        {
                            status = cmd.ExecuteNonQuery();
                            if (status == -1) status = 1;

                            File.AppendAllText(spoolFilePath, "\n\nQuery Executed: " + QueryText + "\nStatus: Success\nTimestamp: " + DateTime.Now + "\n");


                            if (formattedQuery.TrimStart().StartsWith("ALTER", StringComparison.OrdinalIgnoreCase))
                            {

                                if (IsDDLCommand(formattedQuery, out var objectType, out var schema, out var objectName))
                                {
                                    if (string.IsNullOrEmpty(schema))
                                    {
                                        File.AppendAllText(spoolFilePath, $"\n---- NO backup for {objectType} {objectName} (schema not provided or wrongly provided in query) ----\n");
                                    }
                                    else
                                    {
                                        string allObjectsType = NormalizeForAllObjects(objectType);
                                        if (ObjectExistsSafe(con, schema, objectName, allObjectsType))
                                        {
                                            
                                            File.AppendAllText(spoolFilePath, GetSafeDDLALter(con, allObjectsType, schema, objectName));
                                            
                                        }
                                        else
                                        {
                                            File.AppendAllText(spoolFilePath, $"\n---- No backup for {objectType} {schema}.{objectName} (object does not exist) ----\n");
                                        }
                                    }
                                }

                            }
                        }

                        con.Close();
                        InsertSpoolRecordIfNeeded(queryId, spoolFilePath, spoolFileName);
                    }
                    catch (Exception ex)
                    {
                        File.AppendAllText(spoolFilePath, "\n\nQuery: " + QueryText + "\nError: " + ex.Message + "\nTimestamp: " + DateTime.Now + "\n");
                        InsertSpoolRecordIfNeeded(queryId, spoolFilePath, spoolFileName);
                        throw;
                    }
                }
            }
            catch
            {
                throw;
            }

            return status;
        }


        private void BackupDDLAndDataIfRequired(OracleConnection con, string query, string spoolFilePath)
        {
            if (IsDDLCommand(query, out var objectType, out var schema, out var objectName))
            {
                if (string.IsNullOrEmpty(schema))
                {
                    File.AppendAllText(spoolFilePath, $"\n---- NO backup for {objectType} {objectName} (schema not provided or wrongly provided in query) ----\n");
                }
                else
                {
                    string allObjectsType = NormalizeForAllObjects(objectType);
                    if (ObjectExistsSafe(con, schema, objectName, allObjectsType))
                    {
                        if (allObjectsType == "PACKAGE")
                        {
                            // Backup spec
                            File.AppendAllText(spoolFilePath, GetSafeDDL(con, "PACKAGE", schema, objectName));
                            //// Backup body if exists
                            //if (ObjectExistsSafe(con, schema, objectName, "PACKAGE BODY"))
                            //    File.AppendAllText(spoolFilePath, GetSafeDDL(con, "PACKAGE BODY", schema, objectName));
                        }
                        else
                        {
                            File.AppendAllText(spoolFilePath, GetSafeDDL(con, allObjectsType, schema, objectName));
                        }
                    }
                    else
                    {
                        File.AppendAllText(spoolFilePath, $"\n---- No backup for {objectType} {schema}.{objectName} (object does not exist) ----\n");
                    }
                }
            }


            string ddlType, tblSchema, tblName;
            if (IsTableRelatedDDL(query, out ddlType, out tblSchema, out tblName))
            {
                if (string.IsNullOrEmpty(tblSchema))
                {
                    File.AppendAllText(spoolFilePath, "\n---- No table backup for " + tblName + " (schema not provided or wrongly provided in query) ----\n");
                }
                else
                {
                    string fullTable = tblSchema + "." + tblName;
                    string backupLog = "";

                    if (ObjectExistsSafe(con, tblSchema, tblName, "TABLE"))
                    {

                        //if (ddlType == "DROP" || ddlType == "ALTER")
                        //{
                        //    backupLog += GetSafeDDL(con, "TABLE", tblSchema, tblName);
                        //}


                        if (ddlType == "DROP" || ddlType == "TRUNCATE" || ddlType == "ALTER")
                        {
                            backupLog += GetSafeTableData(con, fullTable);
                        }
                    }
                    else
                    {
                        backupLog += "\n---- No table backup for " + fullTable + " (table does not exist) ----\n";
                    }

                    File.AppendAllText(spoolFilePath, backupLog);
                }
            }


         
        }


        private string GetSafeTableData(OracleConnection con, string fullTable)
        {
            try
            {
                using (OracleCommand cmd = new OracleCommand($"SELECT * FROM {fullTable}", con))
                {
                    cmd.BindByName = true;
                    cmd.AddToStatementCache = false;

                    using (OracleDataReader reader = cmd.ExecuteReader())
                    {
                        StringBuilder sb = new StringBuilder();
                        sb.AppendLine($"\n---- Data for table {fullTable} ----\n");

                        // Write column headers
                        for (int i = 0; i < reader.FieldCount; i++)
                            sb.Append(reader.GetName(i)).Append("\t");
                        sb.AppendLine();

                        // Write rows
                        while (reader.Read())
                        {
                            for (int i = 0; i < reader.FieldCount; i++)
                            {
                                object val = reader.IsDBNull(i) ? "NULL" : reader.GetValue(i);

                                // Handle LOBs nicely
                                if (val is byte[]) val = "[BLOB]";
                                else if (val is string s && s.Length > 4000) val = "[CLOB]";

                                sb.Append(val).Append("\t");
                            }
                            sb.AppendLine();
                        }

                        return sb.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                return $"\n---- Failed to get data for table {fullTable}: {ex.Message} ----\n";
            }
        }

        private string DataTableToString(DataTable table)
        {
            if (table == null || table.Rows.Count == 0)
                return "No rows found";

            var sb = new StringBuilder();
            int[] columnWidths = new int[table.Columns.Count];
            int maxColumnWidthLimit = 100;
            // Calculate column widths
            for (int i = 0; i < table.Columns.Count; i++)
            {
                int maxWidth = table.Columns[i].ColumnName.Length;
                foreach (DataRow row in table.Rows)
                {
                    string value = row[i]?.ToString() ?? "";
                    if (value.Length > maxColumnWidthLimit)
                        continue;
                    value = value.Replace("\r\n", " ").Replace("\n", " ").Replace("\r", " ");
                    if (value.Length > maxWidth)
                        maxWidth = value.Length;
                }
                columnWidths[i] = Math.Min(maxWidth + 2, maxColumnWidthLimit); // add padding
            }
            // Calculate full table width
            int totalTableWidth = columnWidths.Sum();

            // Add headers
            for (int i = 0; i < table.Columns.Count; i++)
            {
                sb.Append(table.Columns[i].ColumnName.PadRight(columnWidths[i]));
            }
            sb.AppendLine();

            // Add header separator
            sb.AppendLine(new string('-', totalTableWidth));

            // Add rows
            foreach (DataRow row in table.Rows)
            {
                for (int i = 0; i < table.Columns.Count; i++)
                {
                    string colName = table.Columns[i].ColumnName;
                    string value = row[i]?.ToString() ?? "";
                    if (value.Length > maxColumnWidthLimit || colName.ToUpper().Contains("QUERY") || colName.ToUpper().Contains("REMARK"))
                    {
                        sb.AppendLine();
                        sb.AppendLine($"{colName}:");
                        sb.AppendLine(value);
                    }
                    else
                    {
                        string cleaned = value.Replace("\r\n", " ").Replace("\n", " ").Replace("\r", " ");
                        sb.Append(cleaned.PadRight(columnWidths[i]));
                    }
                }
                // Add row separator (matches table width)
                sb.AppendLine();
                sb.AppendLine(new string('=', totalTableWidth));
            }

            return sb.ToString();
        }


        private string NormalizeForAllObjects(string objectType)
        {
            if (string.IsNullOrEmpty(objectType))
                return objectType;

            string upper = objectType.ToUpper().Trim();
            if (upper == "PACKAGE_BODY" || upper == "PACKAGE BODY") return "PACKAGE BODY";
            if (upper == "MATERIALIZED_VIEW") return "MATERIALIZED VIEW";
            if (upper == "DB_LINK" || upper == "DATABASE LINK") return "DATABASE LINK";
            return upper;
        }

        private bool ObjectExistsSafe(OracleConnection con, string schema, string objectName, string objectType)
        {
            string sql = "SELECT COUNT(*) FROM ALL_OBJECTS WHERE OWNER = :schema AND OBJECT_NAME = :objectName AND OBJECT_TYPE = :objectType";
            using (OracleCommand cmd = new OracleCommand(sql, con))
            {
                cmd.Parameters.Add("schema", OracleDbType.Varchar2).Value = schema.ToUpper();
                cmd.Parameters.Add("objectName", OracleDbType.Varchar2).Value = objectName.ToUpper();
                cmd.Parameters.Add("objectType", OracleDbType.Varchar2).Value = objectType.ToUpper();
                int count = Convert.ToInt32(cmd.ExecuteScalar());
                return count > 0;
            }
        }

        private string MapToMetadataType(string objectType)
        {
            if (string.IsNullOrEmpty(objectType)) return objectType;
            string upper = objectType.ToUpperInvariant();
            return upper.Replace(" ", "_"); 
        }

        private string GetSafeDDL(OracleConnection con, string objectType, string schema, string name)
        {
            string metadataType = MapToMetadataType(objectType);
            try
            {
                using (var cmd = new OracleCommand("SELECT DBMS_METADATA.GET_DDL(:type, :name, :schema) FROM DUAL", con))
                {
                    cmd.Parameters.Add("type", OracleDbType.Varchar2).Value = metadataType;
                    cmd.Parameters.Add("name", OracleDbType.Varchar2).Value = name;
                    cmd.Parameters.Add("schema", OracleDbType.Varchar2).Value = schema;

                    object res = cmd.ExecuteScalar();
                    if (res != null && res != DBNull.Value)
                        return $"\n---- Backup of {objectType} {schema}.{name} ----\n{res}\n";
                }
            }
            catch (OracleException ex)
            {
                if (ex.Number == 31603)
                {
                    // Fallback for PL/SQL objects
                    if (objectType == "PACKAGE" || objectType == "PACKAGE BODY" || objectType == "PROCEDURE" || objectType == "FUNCTION" || objectType == "TRIGGER" || objectType == "TABLE")
                    {
                        return GetDDLFromAllSource(con, schema, name, objectType);
                    }
                    return $"\n---- No backup for {objectType} {schema}.{name} (not accessible to DBMS_METADATA) ----\n";
                }
                return $"\n---- Failed to get DDL for {objectType} {schema}.{name}: {ex.Message} ----\n";
            }
            return "";
        }


        private string GetSafeDDLALter(OracleConnection con, string objectType, string schema, string name)
        {
            string metadataType = MapToMetadataType(objectType);
            try
            {
                using (var cmd = new OracleCommand("SELECT DBMS_METADATA.GET_DDL(:type, :name, :schema) FROM DUAL", con))
                {
                    cmd.Parameters.Add("type", OracleDbType.Varchar2).Value = metadataType;
                    cmd.Parameters.Add("name", OracleDbType.Varchar2).Value = name;
                    cmd.Parameters.Add("schema", OracleDbType.Varchar2).Value = schema;

                    object res = cmd.ExecuteScalar();
                    if (res != null && res != DBNull.Value)
                        return $"\n---- New Structure of {objectType} {schema}.{name} ----\n{res}\n";
                }
            }
            catch (OracleException ex)
            {
                if (ex.Number == 31603)
                {
                    // Fallback for PL/SQL objects
                    if (objectType == "PACKAGE" || objectType == "PACKAGE BODY" || objectType == "PROCEDURE" || objectType == "FUNCTION" || objectType == "TRIGGER" || objectType == "TABLE")
                    {
                        return GetDDLFromAllSource(con, schema, name, objectType);
                    }
                    return $"\n---- No backup for {objectType} {schema}.{name} (not accessible to DBMS_METADATA) ----\n";
                }
                return $"\n---- Failed to get DDL for {objectType} {schema}.{name}: {ex.Message} ----\n";
            }
            return "";
        }




        private string GetDDLFromAllSource(OracleConnection con, string schema, string name, string type)
        {
            StringBuilder sb = new StringBuilder();
            string sql = @"SELECT TEXT FROM ALL_SOURCE
                   WHERE OWNER = :schema AND NAME = :name AND TYPE = :type
                   ORDER BY LINE";
            using (var cmd = new OracleCommand(sql, con))
            {
                cmd.Parameters.Add("schema", OracleDbType.Varchar2).Value = schema;
                cmd.Parameters.Add("name", OracleDbType.Varchar2).Value = name;
                cmd.Parameters.Add("type", OracleDbType.Varchar2).Value = type;
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                        sb.Append(reader.GetString(0));
                }
            }
            if (sb.Length > 0)
                return $"\n---- Backup of {type} {schema}.{name} (from ALL_SOURCE) ----\n{sb}\n";
            return "";
        }


        private bool IsDDLCommand(string query, out string objectType, out string schema, out string objectName)
        {
            objectType = null;
            schema = null;
            objectName = null;

          
            var match = Regex.Match(query,
                @"\b(CREATE|ALTER|DROP|TRUNCATE|RENAME|COMMENT)\s+(OR\s+REPLACE\s+)?(PROCEDURE|FUNCTION|PACKAGE(?:\s+BODY)?|TRIGGER|SEQUENCE|INDEX|TABLE|VIEW|SYNONYM|TYPE|MATERIALIZED\s+VIEW|DATABASE\s+LINK)\s+(([""`]?[\w$#]+[""`]?)\.)?([""`]?[\w$#]+[""`]?)",
                RegexOptions.IgnoreCase);

            if (match.Success)
            {
                objectType = match.Groups[3].Value.ToUpper();
                schema = match.Groups[5].Success ? match.Groups[5].Value.Trim('"').ToUpper() : null;
                objectName = match.Groups[6].Value.Trim('"').ToUpper();
                return true;
            }

            // Handle RENAME
            var renameMatch = Regex.Match(query,
                @"\bRENAME\s+(([""`]?[\w$#]+[""`]?)\.)?([""`]?[\w$#]+[""`]?)\s+TO\s+([""`]?[\w$#]+[""`]?)",
                RegexOptions.IgnoreCase);

            if (renameMatch.Success)
            {
                objectType = "RENAME";
                schema = renameMatch.Groups[2].Success ? renameMatch.Groups[2].Value.Trim('"').ToUpper() : null;
                objectName = renameMatch.Groups[3].Value.Trim('"').ToUpper();
                return true;
            }

            return false;
        }
        private bool IsTableRelatedDDL(string query, out string ddlType, out string schema, out string tableName)
        {
            ddlType = null;
            schema = null;
            tableName = null;

            var match = Regex.Match(query, @"\b(DROP|ALTER|TRUNCATE)\s+TABLE\s+((\w+)\.)?(\w+)", RegexOptions.IgnoreCase);
            if (match.Success)
            {
                ddlType = match.Groups[1].Value.ToUpper();
                schema = match.Groups[3].Success ? match.Groups[3].Value.ToUpper() : null;
                tableName = match.Groups[4].Value.ToUpper();
                return true;
            }
            return false;
        }

     
        private void InsertSpoolRecordIfNeeded(int queryId, string filePath, string fileName)
        {
            using (OracleConnection connection = new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
            {
                connection.Open();

                string checkQuery = "SELECT COUNT(*) FROM spool_Records WHERE Q_ID = :Q_ID";
                using (OracleCommand checkCmd = new OracleCommand(checkQuery, connection))
                {
                    checkCmd.Parameters.Add("Q_ID", OracleDbType.Int32).Value = queryId;
                    int recordCount = Convert.ToInt32(checkCmd.ExecuteScalar());

                    if (recordCount == 0)
                    {
                        string insertQuery = "INSERT INTO spool_Records (Q_ID, SPOOL_FILEPATH, SPOOL_FILENAME) VALUES (:Q_ID, :SPOOL_FILEPATH, :SPOOL_FILENAME)";
                        using (OracleCommand insertCmd = new OracleCommand(insertQuery, connection))
                        {
                            insertCmd.Parameters.Add("Q_ID", OracleDbType.Int32).Value = queryId;
                            insertCmd.Parameters.Add("SPOOL_FILEPATH", OracleDbType.Varchar2).Value = filePath;
                            insertCmd.Parameters.Add("SPOOL_FILENAME", OracleDbType.Varchar2).Value = fileName;
                            insertCmd.ExecuteNonQuery();
                        }
                    }
                }
                connection.Close();
            }
        }

        private string FormatQuery(string query)
        {
            query = query.Trim();

            if (Regex.IsMatch(query, @"^\s*(CREATE(\s+OR\s+REPLACE)?\s+(FUNCTION|PROCEDURE|PACKAGE|PACKAGE\s+BODY|TRIGGER|TYPE))", RegexOptions.IgnoreCase) ||
                Regex.IsMatch(query, @"^\s*(DECLARE|BEGIN|EXCEPTION)", RegexOptions.IgnoreCase))
            {
                return query;
            }

            if (Regex.IsMatch(query, @"^\s*(CREATE|ALTER|DROP|TRUNCATE|COMMENT|GRANT|REVOKE|RENAME|ANALYZE|FLASHBACK|PURGE|INDEX|SEQUENCE|TABLE|VIEW|INSERT|UPDATE|DELETE|MERGE|SELECT)", RegexOptions.IgnoreCase))
            {
                return query.TrimEnd(';');
            }

            return query;
        }


        public int QueryAllocationOracle(string status, int queryId)
        {
            int result = 0;

            using (OracleConnection oracleCon = new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
            {
                try
                {
                    oracleCon.Open();
                    using (OracleCommand cmd = new OracleCommand("query_Submite_Executed", oracleCon))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        // Add parameters to the command
                        cmd.Parameters.Add("p_QueryId", OracleDbType.Int32).Value = queryId;
                        cmd.Parameters.Add("p_status", OracleDbType.Varchar2).Value = status;

                        result = cmd.ExecuteNonQuery();
                    }
                    return result;
                }
                catch (Exception ex)
                {
                    string controllerName = this.GetType().Name;
                    string methodName = MethodBase.GetCurrentMethod().Name;

                    Logger.LogErrorForModel(controllerName, methodName, ex);

                    throw new ApplicationException("Error in QueryAllocationOracle stored procedure execution.", ex);
                }
                //  ConnectionEnd
                finally
                {
                    if (oracleCon.State == ConnectionState.Open)
                    {
                        oracleCon.Close();
                    }
                }

            }
        }

        //public int QueryAllocationOracle(string status, int queryId, string errorMessage)
        //{
        //    int result = 0;
        //    string controllerName = this.GetType().Name;
        //    string methodName = MethodBase.GetCurrentMethod().Name;

        //    using (OracleConnection oracleCon = new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
        //    {
        //        try
        //        {
        //            using (OracleCommand cmd = new OracleCommand("ErrorMessage", oracleCon))
        //            {
        //                cmd.CommandType = CommandType.StoredProcedure;

        //                // Add parameters to the command
        //                cmd.Parameters.Add(new OracleParameter("p_Queryid", OracleDbType.Int32)).Value = queryId;
        //                // Uncomment this line if the status parameter is needed
        //                // cmd.Parameters.Add(new OracleParameter("p_status", OracleDbType.Varchar2, 50)).Value = status;
        //                cmd.Parameters.Add(new OracleParameter("p_ErrorMessage", OracleDbType.Clob)).Value = errorMessage;

        //                oracleCon.Open();
        //                result = cmd.ExecuteNonQuery();
        //            }
        //        }
        //        catch (Exception ex)
        //        {
        //            // Log the error
        //            Logger.LogErrorForModel(controllerName, methodName, ex);
        //            throw;
        //        }
        //        finally
        //        {
        //            if (oracleCon.State == ConnectionState.Open)
        //            {
        //                oracleCon.Close();
        //            }
        //        }
        //    }

        //        return result;
        //}

        public int QueryAllocationOracle(string status, int queryId, string errorMessage)
        {
            string controllerName = GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            using (OracleConnection oracleCon = new OracleConnection(
                ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
            {
                try
                {
                    using (OracleCommand cmd = new OracleCommand("ERRORMESSAGE", oracleCon))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.Add("p_Queryid", OracleDbType.Int32).Value = queryId;
                        cmd.Parameters.Add("p_Status", OracleDbType.Varchar2).Value = status;
                        cmd.Parameters.Add("p_ErrorMessage", OracleDbType.Clob).Value = errorMessage ?? "";

                        oracleCon.Open();

                        return cmd.ExecuteNonQuery();
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogErrorForModel(controllerName, methodName, ex);
                    throw;
                }
            }
        }

        public int QueryAllocationRemark(string status, int queryId, string errorMessage, string Remark)
        {
            string controllerName = GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            using (OracleConnection oracleCon = new OracleConnection(
                ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
            {
                try
                {
                    using (OracleCommand cmd = new OracleCommand("ERRORMESSAGEWITHREMARK", oracleCon))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.Add("p_Queryid", OracleDbType.Int32).Value = queryId;
                        cmd.Parameters.Add("p_Status", OracleDbType.Varchar2).Value = status;
                        cmd.Parameters.Add("p_ErrorMessage", OracleDbType.Clob).Value = errorMessage ?? "";
                        cmd.Parameters.Add("p_Remark", OracleDbType.Varchar2).Value = Remark;


                        oracleCon.Open();

                        return cmd.ExecuteNonQuery();
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogErrorForModel(controllerName, methodName, ex);
                    throw;
                }
            }
        }


        public int deleteRowData(string Status, int queryId, string reason, string Employeecode)
        {
            string connectionString =
                ConfigurationManager
                .ConnectionStrings["OracleCnnString"]
                .ConnectionString;

            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            int result = 0;

            using (OracleConnection oracleCon = new OracleConnection(connectionString))
            {
                try
                {
                    using (OracleCommand cmd =
                           new OracleCommand("DeleteRowData_Query", oracleCon))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.Add("P_EmployeeCode", OracleDbType.Varchar2, 100).Value = Employeecode;

                        cmd.Parameters.Add("P_Status", OracleDbType.Varchar2, 50).Value = Status;

                        cmd.Parameters.Add("P_QueryId", OracleDbType.Int32).Value = queryId;

                        cmd.Parameters.Add("P_Reason", OracleDbType.Varchar2, 500).Value = reason;

                        oracleCon.Open();

                        result = cmd.ExecuteNonQuery();
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogErrorForModel(
                        controllerName,
                        methodName,
                        ex
                    );

                    throw;
                }
                finally
                {
                    if (oracleCon.State == ConnectionState.Open)
                    {
                        oracleCon.Close();
                    }
                }
            }

            return result;
        }




        //public int InsertQueryOracle(
        //    string IPAddressId,
        //    string DatabaseName,
        //    string EmployeeCode,
        //    string DB_LANGUAGE_ID,
        //    string Status,
        //    string QueryText,
        //    string Command_Type,
        //    string queryreason,
        //    string TicketInput,
        //    string SID)
        //{
        //    string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;
        //    int latestRecordId = 0;

        //    string controllerName = this.GetType().Name;
        //    string methodName = MethodBase.GetCurrentMethod().Name;

        //    using (OracleConnection oracleCon = new OracleConnection(connectionString))
        //    {
        //        try
        //        {
        //            using (OracleCommand cmd = new OracleCommand("INSERT_QUERY_WITH_APPROVAL_2", oracleCon))
        //            {
        //                cmd.CommandType = CommandType.StoredProcedure;

        //                // Input Parameters
        //                cmd.Parameters.Add("P_EmployeeCode", OracleDbType.Varchar2).Value = EmployeeCode;
        //                cmd.Parameters.Add("P_Query", OracleDbType.Clob).Value = QueryText;
        //                cmd.Parameters.Add("P_Status", OracleDbType.Varchar2).Value = Status;
        //                cmd.Parameters.Add("P_IpAddress", OracleDbType.Varchar2).Value = IPAddressId;
        //                cmd.Parameters.Add("P_DatabaseName", OracleDbType.Varchar2).Value = DatabaseName;
        //                cmd.Parameters.Add("P_CreatedBy", OracleDbType.Varchar2).Value = EmployeeCode;
        //                cmd.Parameters.Add("P_CommandType", OracleDbType.Varchar2).Value = Command_Type;
        //                cmd.Parameters.Add("P_queryreason", OracleDbType.Varchar2).Value = queryreason;
        //                cmd.Parameters.Add("P_TicketInput", OracleDbType.Varchar2).Value = TicketInput;

        //                // Database Language
        //                cmd.Parameters.Add("P_DB_LANGUAGE_ID", OracleDbType.Varchar2).Value = DB_LANGUAGE_ID;

        //                // SID (Only for Oracle)
        //                cmd.Parameters.Add("P_SID", OracleDbType.Varchar2).Value =
        //                    string.IsNullOrWhiteSpace(SID)
        //                        ? (object)DBNull.Value
        //                        : SID;

        //                // Output Parameter
        //                OracleParameter outputParam = new OracleParameter("P_LatestRecordId", OracleDbType.Int32)
        //                {
        //                    Direction = ParameterDirection.Output
        //                };

        //                cmd.Parameters.Add(outputParam);

        //                oracleCon.Open();
        //                cmd.ExecuteNonQuery();

        //                if (outputParam.Value != DBNull.Value)
        //                {
        //                    latestRecordId = Convert.ToInt32(outputParam.Value.ToString());
        //                }
        //            }
        //        }
        //        catch (Exception ex)
        //        {
        //            Logger.LogErrorForModel(controllerName, methodName, ex);
        //            throw;
        //        }
        //    }

        //    return latestRecordId;
        //}




        public int InsertQueryOracle( string IPAddressId,string DatabaseName, string EmployeeCode,string DB_LANGUAGE_ID, string Status, List<Oracle_QueryAllocation> queryList, string Command_Type,string TicketInput, string SID)
        {
            string connectionString = ConfigurationManager .ConnectionStrings["OracleCnnString"].ConnectionString;

            int latestRecordId = 0;

            string controllerName = this.GetType().Name;

            string methodName =
                MethodBase.GetCurrentMethod().Name;

            if (queryList == null || queryList.Count == 0)
            {
                throw new ArgumentException(
                    "Query list cannot be empty."
                );
            }

            try
            {
                // ==========================================
                // STEP 1: CONVERT QUERY LIST INTO JSON
                // ==========================================

                string queryJson = JsonConvert.SerializeObject(
                    queryList.Select(item => new
                    {
                        QueryText = item.QueryText,
                        QueryReason = item.QueryReason
                    })
                );

                using (OracleConnection oracleCon =
                    new OracleConnection(connectionString))
                {
                    oracleCon.Open();

                    using (OracleTransaction transaction =
                        oracleCon.BeginTransaction())
                    {
                        try
                        {
                            // ======================================
                            // STEP 2: CALL SINGLE STORED PROCEDURE
                            // ======================================

                            using (OracleCommand cmd =
                                new OracleCommand(
                                    "AFZALDB.INSERT_QUERY_WITH_APPROVAL_JSON",
                                    oracleCon))
                            {
                                cmd.CommandType =
                                    CommandType.StoredProcedure;

                                cmd.BindByName = true;

                                cmd.Transaction = transaction;

                                // Employee Code
                                cmd.Parameters.Add(
                                    "P_EmployeeCode",
                                    OracleDbType.Varchar2
                                ).Value = EmployeeCode;

                                // COMPLETE QUERY LIST AS JSON
                                cmd.Parameters.Add(
                                    "P_QueryList",
                                    OracleDbType.Clob
                                ).Value = queryJson;

                                // Status
                                cmd.Parameters.Add(
                                    "P_Status",
                                    OracleDbType.Varchar2
                                ).Value = Status;

                                // IP Address
                                cmd.Parameters.Add(
                                    "P_IpAddress",
                                    OracleDbType.Varchar2
                                ).Value = IPAddressId;

                                // Database Name
                                cmd.Parameters.Add(
                                    "P_DatabaseName",
                                    OracleDbType.Varchar2
                                ).Value = DatabaseName;

                                // Created By
                                cmd.Parameters.Add(
                                    "P_CreatedBy",
                                    OracleDbType.Varchar2
                                ).Value = EmployeeCode;

                                // Command Type
                                cmd.Parameters.Add(
                                    "P_CommandType",
                                    OracleDbType.Varchar2
                                ).Value = Command_Type;

                                // Common Ticket ID
                                cmd.Parameters.Add(
                                    "P_TicketInput",
                                    OracleDbType.Varchar2
                                ).Value = TicketInput;

                                // Database Language
                                cmd.Parameters.Add(
                                    "P_DB_LANGUAGE_ID",
                                    OracleDbType.Varchar2
                                ).Value = DB_LANGUAGE_ID;

                                // Oracle SID
                                cmd.Parameters.Add(
                                    "P_SID",
                                    OracleDbType.Varchar2
                                ).Value =
                                    string.IsNullOrWhiteSpace(SID)
                                        ? (object)DBNull.Value
                                        : SID;

                                // ==================================
                                // OUTPUT PARAMETER: COMMON Q_ID
                                // ==================================

                                OracleParameter outputParam =
                                    new OracleParameter(
                                        "P_LatestRecordId",
                                        OracleDbType.Int32)
                                    {
                                        Direction =
                                            ParameterDirection.Output
                                    };

                                cmd.Parameters.Add(outputParam);

                                // EXECUTE ONLY ONCE
                                cmd.ExecuteNonQuery();

                                // ==================================
                                // STEP 3: GET GENERATED Q_ID
                                // ==================================

                                if (outputParam.Value != null &&
                                    outputParam.Value != DBNull.Value)
                                {
                                    if (outputParam.Value is OracleDecimal)
                                    {
                                        OracleDecimal result =
                                            (OracleDecimal)outputParam.Value;

                                        if (!result.IsNull)
                                        {
                                            latestRecordId =
                                                result.ToInt32();
                                        }
                                    }
                                    else
                                    {
                                        latestRecordId =
                                            Convert.ToInt32(
                                                outputParam.Value.ToString()
                                            );
                                    }
                                }
                            }

                            // ======================================
                            // STEP 4: VALIDATE GENERATED Q_ID
                            // ======================================

                            if (latestRecordId <= 0)
                            {
                                transaction.Rollback();

                                return latestRecordId;
                            }

                            // ======================================
                            // STEP 5: COMMIT ALL RECORDS
                            // ======================================

                            transaction.Commit();

                            return latestRecordId;
                        }
                        catch
                        {
                            try
                            {
                                transaction.Rollback();
                            }
                            catch (Exception rollbackEx)
                            {
                                Logger.LogErrorForModel(
                                    controllerName,
                                    methodName,
                                    rollbackEx
                                );
                            }

                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.LogErrorForModel(
                    controllerName,
                    methodName,
                    ex
                );

                throw;
            }
        }





        public int UploadFileOracle(string employeeCode, string fileName, string filePath, string fileType, string uploadedBy, string reportingManager, string query, string status, string IPAddress, string databaseName, string createdBy,  string queryType, string queryreason ,string SID) 
        {
            int latestRecordId = 0;
            string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

            try
            {
                using (OracleConnection oracleCon = new OracleConnection(connectionString))
                {
                    oracleCon.Open();
                    using (OracleCommand cmd = new OracleCommand("UploadFiles", oracleCon))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.Add(new OracleParameter("p_EmployeeCode", OracleDbType.Varchar2, 50)).Value = employeeCode;
                        cmd.Parameters.Add(new OracleParameter("p_FileName", OracleDbType.Varchar2, 32672)).Value = fileName;
                        cmd.Parameters.Add(new OracleParameter("p_FilePath", OracleDbType.Varchar2, 32672)).Value = filePath;
                        cmd.Parameters.Add(new OracleParameter("p_FileType", OracleDbType.Varchar2, 50)).Value = fileType;
                        cmd.Parameters.Add(new OracleParameter("p_UploadedBy", OracleDbType.Varchar2, 100)).Value = uploadedBy;
                        cmd.Parameters.Add(new OracleParameter("p_ReportingManager", OracleDbType.Varchar2, 50)).Value = reportingManager;
                        cmd.Parameters.Add(new OracleParameter("p_Query", OracleDbType.Clob)).Value = query;
                        cmd.Parameters.Add(new OracleParameter("p_FileQuery", OracleDbType.Varchar2, 32672)).Value = fileName;
                        cmd.Parameters.Add(new OracleParameter("p_Status", OracleDbType.Varchar2, 50)).Value = status;
                        cmd.Parameters.Add(new OracleParameter("p_IPAddress", OracleDbType.Varchar2, 32672)).Value = IPAddress;
                        cmd.Parameters.Add(new OracleParameter("p_DatabaseName", OracleDbType.Varchar2, 32672)).Value = databaseName;
                        cmd.Parameters.Add(new OracleParameter("p_CreatedBy", OracleDbType.Varchar2, 10)).Value = createdBy;
                       // cmd.Parameters.Add(new OracleParameter("p_Ticketid", OracleDbType.Varchar2, 10)).Value = Ticketid;
                        cmd.Parameters.Add(new OracleParameter("p_queryType", OracleDbType.Varchar2, 10)).Value = queryType;
                        cmd.Parameters.Add(new OracleParameter("p_queryreason", OracleDbType.Varchar2, 10)).Value = queryreason;
                        cmd.Parameters.Add(new OracleParameter("p_SID", OracleDbType.Varchar2, 10)).Value = SID;

                        var latestRecordIdParam = new OracleParameter("p_LatestRecordId", OracleDbType.Decimal)
                        {
                            Direction = ParameterDirection.Output
                        };
                        cmd.Parameters.Add(latestRecordIdParam);

                        cmd.ExecuteNonQuery();

                        if (latestRecordIdParam.Value != DBNull.Value)
                        {
                            latestRecordId = Convert.ToInt32(((OracleDecimal)latestRecordIdParam.Value).ToInt32());
                        }
                    }
                }


            }
            catch (OracleException oraEx)
            {
                string controllerName = this.GetType().Name;
                string methodName = MethodBase.GetCurrentMethod().Name;
                Logger.LogErrorForModel(controllerName, methodName, oraEx);
                throw new Exception("An error occurred while uploading the file to Oracle: " + oraEx.Message);
            }
            catch (Exception ex)
            {
                string controllerName = this.GetType().Name;
                string methodName = MethodBase.GetCurrentMethod().Name;
                Logger.LogErrorForModel(controllerName, methodName, ex);
                throw new Exception("An error occurred: " + ex.Message);
            }
          

            return latestRecordId;
        }


        public int RejectUploadFileOracle(string employeeCode, string fileName, string filePath, string fileType, string uploadedBy, string reportingManager, string query, string status, string IPAddress, string databaseName, string createdBy, string queryId, string FILEID , string queryType , string queryreason)
        {
            int result = 0;
            string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

            try
            {
                using (OracleConnection oracleCon = new OracleConnection(connectionString))
                {
                    using (OracleCommand cmd = new OracleCommand("RejectUploadFiles", oracleCon))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.Add(new OracleParameter("p_EmployeeCode", OracleDbType.Varchar2, 50)).Value = employeeCode;
                        cmd.Parameters.Add(new OracleParameter("p_FileName", OracleDbType.Varchar2, 32672)).Value = fileName;
                        cmd.Parameters.Add(new OracleParameter("p_FilePath", OracleDbType.Varchar2, 32672)).Value = filePath;
                        cmd.Parameters.Add(new OracleParameter("p_FileType", OracleDbType.Varchar2, 50)).Value = fileType;
                        cmd.Parameters.Add(new OracleParameter("p_UploadedBy", OracleDbType.Varchar2, 100)).Value = uploadedBy;
                        cmd.Parameters.Add(new OracleParameter("p_ReportingManager", OracleDbType.Varchar2, 50)).Value = reportingManager;
                        cmd.Parameters.Add(new OracleParameter("p_query", OracleDbType.Varchar2, 32672)).Value = query;
                        cmd.Parameters.Add(new OracleParameter("p_FileQuery", OracleDbType.Varchar2, 32672)).Value = fileName;
                        cmd.Parameters.Add(new OracleParameter("p_Status", OracleDbType.Varchar2, 50)).Value = status;
                        cmd.Parameters.Add(new OracleParameter("p_IPAddress", OracleDbType.Varchar2, 32672)).Value = IPAddress;
                        cmd.Parameters.Add(new OracleParameter("p_DatabaseName", OracleDbType.Varchar2, 32672)).Value = databaseName;
                        cmd.Parameters.Add(new OracleParameter("p_CreatedBy", OracleDbType.Varchar2, 10)).Value = createdBy;
                        cmd.Parameters.Add(new OracleParameter("p_Fileid", OracleDbType.Int32)).Value = FILEID;                  
                        cmd.Parameters.Add(new OracleParameter("p_queryId", OracleDbType.Int32)).Value = queryId;
                        cmd.Parameters.Add(new OracleParameter("p_queryType", OracleDbType.Varchar2, 10)).Value = queryType;
                        cmd.Parameters.Add(new OracleParameter("p_queryreason", OracleDbType.Varchar2, 10)).Value = queryreason;

                        oracleCon.Open();
                        result = cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (OracleException oraEx)
            {
                string controllerName = this.GetType().Name;
                string methodName = MethodBase.GetCurrentMethod().Name;
                Logger.LogErrorForModel(controllerName, methodName, oraEx);
                throw new Exception("An error occurred while uploading the file to Oracle: " + oraEx.Message);
            }
            catch (Exception ex)
            {
                string controllerName = this.GetType().Name;
                string methodName = MethodBase.GetCurrentMethod().Name;
                Logger.LogErrorForModel(controllerName, methodName, ex);
                throw new Exception("An error occurred: " + ex.Message);
            }

            return result;
        }



        public string GetFilePathFromFileIdOracle(int fileId)
        {
            string filePath = null;
            string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

            using (OracleConnection oracleCon = new OracleConnection(connectionString))
            {
                try
                {
                    oracleCon.Open();

                    using (OracleCommand cmd = new OracleCommand("SELECT FilePath FROM TableAllocation WHERE FileId = :FileId", oracleCon))
                    {
                        cmd.CommandType = CommandType.Text;
                        cmd.Parameters.Add(new OracleParameter("FileId", OracleDbType.Int32)).Value = fileId;

                        using (OracleDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.HasRows)
                            {
                                while (reader.Read())
                                {
                                    filePath = reader["FilePath"].ToString();
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    string controllerName = this.GetType().Name;
                    string methodName = MethodBase.GetCurrentMethod().Name;
                    Logger.LogErrorForModel(controllerName, methodName, ex);
                    throw; // Re-throw the exception after logging
                }
                finally
                {
                    if (oracleCon.State == System.Data.ConnectionState.Open)
                    {
                        oracleCon.Close();
                    }
                }
            }

            return filePath;
        }


        public int UpdateByQueryOracle(string status, string employeeCode, int queryId)
        {
            // Get the controller and method names for logging
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            using (OracleConnection oracleCon = new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
            {
                try
                {
                    int result = 0;

                    using (OracleCommand cmd = new OracleCommand("Update_Manager", oracleCon))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.Add(new OracleParameter("p_Queryid", OracleDbType.Int32)).Value = queryId;
                        cmd.Parameters.Add(new OracleParameter("p_status", OracleDbType.Varchar2, 50)).Value = status;
                        cmd.Parameters.Add(new OracleParameter("p_EmployeeCode", OracleDbType.Varchar2, 255)).Value = employeeCode;

                        oracleCon.Open();

                        result = cmd.ExecuteNonQuery();
                    }

                    return result;
                }
                catch (OracleException oraEx)
                {
                    // Log Oracle-specific exceptions
                    Logger.LogErrorForModel(controllerName, methodName, oraEx);
                    throw; // Rethrow the exception after logging
                }
                catch (Exception ex)
                {
                    // Log general exceptions
                    Logger.LogErrorForModel(controllerName, methodName, ex);
                    throw; // Rethrow the exception after logging
                }
            }
        }

        public int InsertAuditFileDataOracle(string UserName, string IPAddressId, string DatabaseName, string TableName, string Filename, DateTime Date, string IsExecuted, string ChangedThrough)
        {
            // Get the controller and method names for logging
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            int status = 0;
            using (OracleConnection oracleCon = new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
            {
                try
                {
                    using (OracleCommand cmd = new OracleCommand("INSERT_CLAIMS_AUDIT", oracleCon))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.Add(new OracleParameter("P_UserName", OracleDbType.Varchar2) { Value = UserName });
                        cmd.Parameters.Add(new OracleParameter("P_IPAddress", OracleDbType.Varchar2) { Value = IPAddressId });
                        cmd.Parameters.Add(new OracleParameter("P_DBName", OracleDbType.Varchar2) { Value = DatabaseName });
                        cmd.Parameters.Add(new OracleParameter("P_QueryText", OracleDbType.Varchar2) { Value = Filename });
                        cmd.Parameters.Add(new OracleParameter("P_IsExecuted", OracleDbType.Varchar2) { Value = IsExecuted });
                        cmd.Parameters.Add(new OracleParameter("P_ChangedThrough", OracleDbType.Varchar2) { Value = ChangedThrough });

                        oracleCon.Open();

                        cmd.ExecuteNonQuery();

                        status = 1; // Success
                    }
                }
                catch (Exception ex)
                {
                    // Log general exceptions
                    Logger.LogErrorForModel(controllerName, methodName, ex);
                    throw; // Rethrow the exception after logging
                }
                finally
                {
                    oracleCon.Close();
                }
            }

            return status;
        }

        public int InsertAuditFileDataOracle(string UserName, string IPAddressId, string DatabaseName, string TableName, string ErrorMessage, string Filename, DateTime Date, string IsExecuted, string ChangedThrough)
        {
            // Get the controller and method names for logging
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            int status = 0;
            using (OracleConnection oracleCon = new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
            {
                try
                {
                    using (OracleCommand cmd = new OracleCommand("INSERT_CLAIMS_AUDIT_Error", oracleCon))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.Add("P_UserName", OracleDbType.Varchar2).Value = UserName;
                        cmd.Parameters.Add("P_IPAddress", OracleDbType.Varchar2).Value = IPAddressId;
                        cmd.Parameters.Add("P_ErrorMessage", OracleDbType.Varchar2).Value = ErrorMessage;
                        cmd.Parameters.Add("P_DBName", OracleDbType.Varchar2).Value = DatabaseName;
                        cmd.Parameters.Add("P_QueryText", OracleDbType.Varchar2).Value = Filename;
                        cmd.Parameters.Add("P_IsExecuted", OracleDbType.Varchar2).Value = IsExecuted;
                        cmd.Parameters.Add("P_ChangedThrough", OracleDbType.Varchar2).Value = ChangedThrough;

                        oracleCon.Open();
                        cmd.ExecuteNonQuery();

                        status = 1; // Success
                    }
                }
                catch (Exception ex)
                {
                    // Log general exceptions
                    Logger.LogErrorForModel(controllerName, methodName, ex);
                    throw; // Rethrow the exception after logging
                }
                finally
                {
                    oracleCon.Close();
                }
            }

            return status;
        }

        public int InsertAuditRejectDataOracle(string UserName, string IPAddressId, string DatabaseName, string queryId, string QueryText, DateTime Date, string IsExecuted, string ChangedThrough)
        {
            int status = 0;
            string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

            using (OracleConnection oracleCon = new OracleConnection(connectionString))
            {
                try
                {
                    using (OracleCommand cmd = new OracleCommand())
                    {
                        cmd.Connection = oracleCon;
                        cmd.CommandText = "insert_claims_auditforqid"; // The name of your Oracle stored procedure
                        cmd.CommandType = CommandType.StoredProcedure;

                        // Add parameters
                        cmd.Parameters.Add(new OracleParameter("P_Q_ID", OracleDbType.Int32) { Value = queryId });
                        cmd.Parameters.Add(new OracleParameter("P_UserName", OracleDbType.Varchar2) { Value = UserName });
                        cmd.Parameters.Add(new OracleParameter("P_IPAddress", OracleDbType.Varchar2) { Value = IPAddressId });
                        cmd.Parameters.Add(new OracleParameter("P_DBName", OracleDbType.Varchar2) { Value = DatabaseName });
                        cmd.Parameters.Add(new OracleParameter("P_QueryText", OracleDbType.Clob) { Value = QueryText });
                        cmd.Parameters.Add(new OracleParameter("P_IsExecuted", OracleDbType.Varchar2) { Value = IsExecuted });
                        cmd.Parameters.Add(new OracleParameter("P_ChangedThrough", OracleDbType.Varchar2) { Value = ChangedThrough });

                        // Open connection
                        oracleCon.Open();

                        // Execute the stored procedure
                        cmd.ExecuteNonQuery();

                        status = 1; // Assuming success means setting status to 1
                    }
                }
                catch (OracleException ex)
                {
                    throw; // You can handle logging or re-throwing exceptions as needed
                }
                finally
                {
                    oracleCon.Close();
                }
            }

            return status;
        }

        public int InsertAuditDataOracle(string UserName,string ExecutedBy, string IPAddressId, string DatabaseName, int queryId, string QueryText, DateTime Date, string IsExecuted, string ChangedThrough)
        {
            int status = 0;
            string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

            using (OracleConnection oracleCon = new OracleConnection(connectionString))
            {
                try
                {
                    using (OracleCommand cmd = new OracleCommand())
                    {
                        cmd.Connection = oracleCon;
                        cmd.CommandText = "insert_claims_auditforqid"; // The name of your Oracle stored procedure
                        cmd.CommandType = CommandType.StoredProcedure;

                        // Add parameters
                        cmd.Parameters.Add(new OracleParameter("P_Q_ID", OracleDbType.Int32) { Value = queryId });
                        cmd.Parameters.Add(new OracleParameter("P_UserName", OracleDbType.Varchar2) { Value = UserName });
                        cmd.Parameters.Add(new OracleParameter("P_ExecutedBy", OracleDbType.Varchar2) { Value = UserName });
                        cmd.Parameters.Add(new OracleParameter("P_IPAddress", OracleDbType.Varchar2) { Value = IPAddressId });
                        cmd.Parameters.Add(new OracleParameter("P_DBName", OracleDbType.Varchar2) { Value = DatabaseName });
                        cmd.Parameters.Add(new OracleParameter("P_QueryText", OracleDbType.Clob) { Value = QueryText });
                        cmd.Parameters.Add(new OracleParameter("P_IsExecuted", OracleDbType.Varchar2) { Value = IsExecuted });
                        cmd.Parameters.Add(new OracleParameter("P_ChangedThrough", OracleDbType.Varchar2) { Value = ChangedThrough });
                  
                        // Open connection
                        oracleCon.Open();

                        // Execute the stored procedure
                        cmd.ExecuteNonQuery();

                        status = 1; // Assuming success means setting status to 1
                    }
                }
                catch (OracleException ex)
                {
                    throw; // You can handle logging or re-throwing exceptions as needed
                }
                finally
                {
                    oracleCon.Close();
                }
            }

            return status;
        }
      
        public int InsertAuditDataOracle(string userName, string ipAddressId, string databaseName, int queryId, string errorMessage, string queryText, DateTime date, string isExecuted, string changedThrough)
        {
            int status = 0;

            // Use Oracle connection string from configuration
            using (OracleConnection oracleCon = new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
            {
                try
                {
                    // Create the OracleCommand for the stored procedure
                    using (OracleCommand cmd = new OracleCommand("INSERT_CLAIMS_AUDIT_Error_Qid", oracleCon))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        // Add parameters to the command, ensuring Oracle types are used
                        cmd.Parameters.Add("P_queryId", OracleDbType.Int32).Value = queryId;
                        cmd.Parameters.Add("P_UserName", OracleDbType.Varchar2).Value = userName;
                        cmd.Parameters.Add("P_IPAddress", OracleDbType.Varchar2).Value = ipAddressId;
                        cmd.Parameters.Add("P_ErrorMessage", OracleDbType.Varchar2).Value = errorMessage;
                        cmd.Parameters.Add("P_DBName", OracleDbType.Varchar2).Value = databaseName;
                        cmd.Parameters.Add("P_QueryText", OracleDbType.Clob).Value = queryText;
                        //cmd.Parameters.Add("P_Date", OracleDbType.Date).Value = date; // Uncomment if needed
                        cmd.Parameters.Add("P_IsExecuted", OracleDbType.Varchar2).Value = isExecuted;
                        cmd.Parameters.Add("P_ChangedThrough", OracleDbType.Varchar2).Value = changedThrough;

                        // Open the Oracle connection
                        oracleCon.Open();

                        // Execute the stored procedure
                        cmd.ExecuteNonQuery();

                        status = 1; // Success
                    }
                }
                catch (OracleException ex)
                {
                    throw ex; // Consider logging the exception instead of re-throwing
                }
                finally
                {
                    // Ensure the connection is closed
                    oracleCon.Close();
                }
            }

            return status;
        }

        //error audit part
        public int InsertAudit_errorDataOracle(string userName, string ExecutedBy, string ipAddressId, string databaseName, int queryId, string errorMessage, string queryText, DateTime date, string isExecuted, string changedThrough)
        {
            int status = 0;

            // Use Oracle connection string from configuration
            using (OracleConnection oracleCon = new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
            {
                try
                {
                    // Create the OracleCommand for the stored procedure
                    using (OracleCommand cmd = new OracleCommand("INSERT_CLAIMS_AUDIT_Error_Qid", oracleCon))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        // Add parameters to the command, ensuring Oracle types are used
                        cmd.Parameters.Add("P_queryId", OracleDbType.Int32).Value = queryId;
                        cmd.Parameters.Add("P_UserName", OracleDbType.Varchar2).Value = userName;
                        cmd.Parameters.Add("P_ExecutedBy", OracleDbType.Varchar2).Value = ExecutedBy;
                        cmd.Parameters.Add("P_IPAddress", OracleDbType.Varchar2).Value = ipAddressId;
                        cmd.Parameters.Add("P_ErrorMessage", OracleDbType.Varchar2).Value = errorMessage;
                        cmd.Parameters.Add("P_DBName", OracleDbType.Varchar2).Value = databaseName;
                        cmd.Parameters.Add("P_QueryText", OracleDbType.Clob).Value = queryText;
                        //cmd.Parameters.Add("P_Date", OracleDbType.Date).Value = date; // Uncomment if needed
                        cmd.Parameters.Add("P_IsExecuted", OracleDbType.Varchar2).Value = isExecuted;
                        cmd.Parameters.Add("P_ChangedThrough", OracleDbType.Varchar2).Value = changedThrough;

                        // Open the Oracle connection
                        oracleCon.Open();

                        // Execute the stored procedure
                        cmd.ExecuteNonQuery();

                        status = 1; // Success
                    }
                }
                catch (OracleException ex)
                {
                    throw ex; // Consider logging the exception instead of re-throwing
                }
                finally
                {
                    // Ensure the connection is closed
                    oracleCon.Close();
                }
            }

            return status;
        }

        public int SaveEmailAuditData(string userId, string ipAddressId, string databaseName, string tableName, string queryText, DateTime actionDate, string actionType, string additionalInfo, string errorMessage, int q_id)
        {
            string oracleConnectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

            try
            {
                using (OracleConnection oracleCon = new OracleConnection(oracleConnectionString))
                {
                    oracleCon.Open();

                    using (OracleCommand cmd = new OracleCommand("SaveEmailAuditData", oracleCon))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        // Add parameters
                        cmd.Parameters.Add(new OracleParameter("userId", OracleDbType.Varchar2)).Value = userId;
                        cmd.Parameters.Add(new OracleParameter("ipAddressId", OracleDbType.Varchar2)).Value = ipAddressId;
                        cmd.Parameters.Add(new OracleParameter("databaseName", OracleDbType.Varchar2)).Value = databaseName;

                        // Use DBNull for NULL values
                        cmd.Parameters.Add(new OracleParameter("queryText", OracleDbType.Clob)).Value = string.IsNullOrEmpty(queryText) ? DBNull.Value : (object)queryText;
                        cmd.Parameters.Add(new OracleParameter("actionDate", OracleDbType.TimeStamp)).Value = actionDate;
                        cmd.Parameters.Add(new OracleParameter("actionType", OracleDbType.Varchar2)).Value = actionType;
                        cmd.Parameters.Add(new OracleParameter("additionalInfo", OracleDbType.Clob)).Value = string.IsNullOrEmpty(additionalInfo) ? DBNull.Value : (object)additionalInfo;
                        cmd.Parameters.Add(new OracleParameter("errorMessage", OracleDbType.Clob)).Value = string.IsNullOrEmpty(errorMessage) ? DBNull.Value : (object)errorMessage;
                        cmd.Parameters.Add(new OracleParameter("q_id", OracleDbType.Int32)).Value = q_id;

                        return cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                // Log the error with controller and method name
                string controllerName = this.GetType().Name;
                string methodName = MethodBase.GetCurrentMethod().Name;
                Logger.LogErrorForModel(controllerName, methodName, ex);

                // Handle the error (e.g., log the exception)
                Console.WriteLine("Error inserting audit data: " + ex.Message);
                return -1; // Return an error indicator
            }
        }


        public string DownloadFileOracle_ForSpool(int fileId)
        {
            string filePath = null;
            string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

            using (OracleConnection oracleCon = new OracleConnection(connectionString))
            {
                try
                {
                    oracleCon.Open(); // Ensure the connection is opened before executing the command

                    using (OracleCommand cmd = new OracleCommand("SELECT * FROM spool_records WHERE Q_ID = :Q_ID", oracleCon))
                    {
                        cmd.CommandType = CommandType.Text; // Use CommandType.Text for SQL queries
                        cmd.Parameters.Add(new OracleParameter("Q_ID", OracleDbType.Int32)).Value = fileId; // Corrected parameter type

                        using (OracleDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.HasRows) // Check if there are any rows in the result set
                            {
                                while (reader.Read())
                                {
                                    filePath = reader["SPOOL_FILEPATH"].ToString();
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    // Log the exception details here
                    string controllerName = this.GetType().Name;
                    string methodName = MethodBase.GetCurrentMethod().Name;
                    Logger.LogErrorForModel(controllerName, methodName, ex);

                    // Re-throw the exception after logging
                    throw;
                }
                finally
                {
                    if (oracleCon.State == System.Data.ConnectionState.Open)
                    {
                        oracleCon.Close(); // Ensure the connection is closed
                    }
                }
            }

            return filePath;
        }

        public string QUERY_BACKUPOracle_ForSpool(int fileId)
        {
            string filePath = null;
            string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

            using (OracleConnection oracleCon = new OracleConnection(connectionString))
            {
                try
                {
                    oracleCon.Open(); // Ensure the connection is opened before executing the command

                    using (OracleCommand cmd = new OracleCommand("SELECT * FROM QUERY_BACKUP WHERE Q_ID = :Q_ID", oracleCon))
                    {
                        cmd.CommandType = CommandType.Text; // Use CommandType.Text for SQL queries
                        cmd.Parameters.Add(new OracleParameter("Q_ID", OracleDbType.Int32)).Value = fileId; // Corrected parameter type

                        using (OracleDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.HasRows) // Check if there are any rows in the result set
                            {
                                while (reader.Read())
                                {
                                    filePath = reader["FILE_PATH"].ToString();
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    // Log the exception details here
                    string controllerName = this.GetType().Name;
                    string methodName = MethodBase.GetCurrentMethod().Name;
                    Logger.LogErrorForModel(controllerName, methodName, ex);

                    // Re-throw the exception after logging
                    throw;
                }
                finally
                {
                    if (oracleCon.State == System.Data.ConnectionState.Open)
                    {
                        oracleCon.Close(); // Ensure the connection is closed
                    }
                }
            }

            return filePath;
        }

        public int DataBackupOracle(int queryId, string TICKETID, string IPAddressId, string DatabaseName, string query, string oldDataString, string Command_Type)
        {
            int status = 0;
            string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

            using (OracleConnection oracleCon = new OracleConnection(connectionString))
            {
                try
                {
                    using (OracleCommand cmd = new OracleCommand("Insert_backupdataoracle", oracleCon))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.Add("P_queryId", OracleDbType.Int32).Value = queryId;
                        cmd.Parameters.Add("P_TICKETID", OracleDbType.Varchar2).Value = TICKETID;
                        cmd.Parameters.Add("P_IPAddressId", OracleDbType.Varchar2).Value = IPAddressId;
                        cmd.Parameters.Add("P_DatabaseName", OracleDbType.Varchar2).Value = DatabaseName;
                        cmd.Parameters.Add("P_QueryText", OracleDbType.Clob).Value = query;
                        cmd.Parameters.Add("P_oldDataString", OracleDbType.Clob).Value = oldDataString;
                        cmd.Parameters.Add("P_Command_Type", OracleDbType.Varchar2).Value = Command_Type;

                        oracleCon.Open();
                        cmd.ExecuteNonQuery();

                        status = 1; // Success
                    }
                }
                catch (Exception ex)
                {
                    throw;
                }
            }

            return status;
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
                cmd.CommandText = "BEGIN DBMS_SESSION.SET_IDENTIFIER(:qid); END;";
                cmd.Parameters.Add("qid", OracleDbType.Varchar2).Value = $"QID_{qId}";
                cmd.ExecuteNonQuery();
            }
        }


        //        ALTER TABLE Queryallocation
        //ADD SESSION_ID VARCHAR2(1000) DEFAULT 'NA';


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



        public int InsertQueryOracleAPI(string ipAddress, string databaseName, string sid, string port, string EmployeeCode, string Updated_By, string Status, string queryText, string FileName, string queryType, string queryreason, string ticketId, string Role)
        {

            string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;
            int latestRecordId = 0;
            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            using (OracleConnection oracleCon = new OracleConnection(connectionString))
            {
                try
                {
                    using (OracleCommand cmd = new OracleCommand("INSERT_QUERYAPI", oracleCon))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.Add("P_EmployeeCode", OracleDbType.Varchar2, 50).Value = EmployeeCode;
                        cmd.Parameters.Add("P_IpAddress", OracleDbType.Varchar2, 32672).Value = ipAddress.ToString();
                        cmd.Parameters.Add("P_DatabaseName", OracleDbType.Varchar2, 32672).Value = databaseName;
                        cmd.Parameters.Add("P_SID", OracleDbType.Varchar2, 32672).Value = sid;
                        cmd.Parameters.Add("P_Port", OracleDbType.Varchar2, 50).Value = port;
                        cmd.Parameters.Add("P_ExecutedBy", OracleDbType.Varchar2, 10).Value = Updated_By;
                        cmd.Parameters.Add("P_Status", OracleDbType.Varchar2, 50).Value = Status;
                        cmd.Parameters.Add("P_Query", OracleDbType.Clob).Value = queryText;
                        cmd.Parameters.Add("P_FileName", OracleDbType.Varchar2, 255).Value = FileName;
                        cmd.Parameters.Add("P_CommandType", OracleDbType.Varchar2, 10).Value = queryType;
                        cmd.Parameters.Add("P_queryreason", OracleDbType.Varchar2, 32672).Value = queryreason;
                        cmd.Parameters.Add("P_TicketInput", OracleDbType.Varchar2, 50).Value = ticketId;
                        cmd.Parameters.Add("P_Role", OracleDbType.Varchar2, 50).Value = Role;

                        OracleParameter outputParam = new OracleParameter("P_LatestRecordId", OracleDbType.Int32)
                        {
                            Direction = ParameterDirection.Output
                        };
                        cmd.Parameters.Add(outputParam);

                        oracleCon.Open();
                        cmd.ExecuteNonQuery();

                        OracleDecimal oracleDecimal = (OracleDecimal)outputParam.Value;
                        latestRecordId = oracleDecimal.ToInt32();
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogErrorForModel(controllerName, methodName, ex);
                    throw;
                }
                finally
                {
                    if (oracleCon.State == ConnectionState.Open)
                    {
                        oracleCon.Close();
                    }
                }
            }

            return latestRecordId;
        }



        public bool IsTicketExists(string ticketId)
        {

            using (OracleConnection con = new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
            {
                string query = @"SELECT COUNT(1)
                         FROM QUERYALLOCATION
                         WHERE TICKETID = :ticketId";

                OracleCommand cmd = new OracleCommand(query, con);
                cmd.Parameters.Add(":ticketId", ticketId);

                con.Open();

                int count = Convert.ToInt32(cmd.ExecuteScalar());

                return count > 0;
            }
        }




        public TicketDetailsModel GetTicketStatus(string ticketId)
        {
            using (OracleConnection con = new OracleConnection(
                ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
            {
                string query = @"
                           SELECT COUNT(*) AS CNT,
                                  MAX(STATUS) AS STATUS
                           FROM QUERYALLOCATION
                           WHERE TICKETID = :ticketId";

                using (OracleCommand cmd = new OracleCommand(query, con))
                {
                    cmd.Parameters.Add(":ticketId", OracleDbType.Varchar2).Value = ticketId;

                    con.Open();

                    using (OracleDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new TicketDetailsModel
                            {
                                Count = Convert.ToInt32(reader["CNT"]),
                                APIStatus = reader["STATUS"] == DBNull.Value
                                    ? null
                                    : reader["STATUS"].ToString()
                            };
                        }
                    }
                }
            }

            return new TicketDetailsModel
            {
                Count = 0,
                APIStatus = null
            };
        }


        public int UpdateTicketStatus(string ticketId, string status, string rejectReason)
        {
            string conStr =
                ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

            using (OracleConnection con = new OracleConnection(conStr))
            {
                con.Open();

                string query =
                    @"UPDATE QueryAllocation
                    SET Status = :status, RejectReason = :rejectReason
                    WHERE TicketId = :ticketId";

                using (OracleCommand cmd =
                    new OracleCommand(query, con))
                {
                    cmd.Parameters.Add("status", OracleDbType.Varchar2).Value = status;

                    cmd.Parameters.Add("rejectReason", OracleDbType.Varchar2).Value = rejectReason;

                    cmd.Parameters.Add("ticketId", OracleDbType.Varchar2).Value = ticketId;

                    return cmd.ExecuteNonQuery();
                }
            }
        }



        public int UpdateTicketQuery(string ticketId, string queryText, string fileName, string updatedBy)
        {
            string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

            int qid = 0;

            using (OracleConnection con = new OracleConnection(connectionString))
            {
                using (OracleCommand cmd = new OracleCommand("UPDATE_QUERYAPI", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("P_TicketId", OracleDbType.Varchar2).Value = ticketId;
                    cmd.Parameters.Add("P_Query", OracleDbType.Clob).Value = queryText;
                    cmd.Parameters.Add("P_FileName", OracleDbType.Varchar2).Value = fileName;
                    cmd.Parameters.Add("P_UpdatedBy", OracleDbType.Varchar2).Value = updatedBy;

                    OracleParameter outParam =
                        new OracleParameter("P_QID", OracleDbType.Int32)
                        {
                            Direction = ParameterDirection.Output
                        };

                    cmd.Parameters.Add(outParam);

                    con.Open();
                    cmd.ExecuteNonQuery();

                    qid = Convert.ToInt32(outParam.Value.ToString());
                }
            }

            return qid;
        }




 

    }

}



