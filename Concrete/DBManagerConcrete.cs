using Interfaces;
using Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

using System.Web;
using System.Net;
using Oracle.ManagedDataAccess.Client;
using System.Reflection;

namespace Concrete
{
    public class DBManagerConcrete : IDBManager
    {



              



        //public DataTable GetManagerDataOracle(string employeeCode)
        //{
        //    DataTable dt = new DataTable();
        //    string controllerName = this.GetType().Name;
        //    string methodName = MethodBase.GetCurrentMethod().Name;

        //    // Use OracleConnection from Oracle.ManagedDataAccess.Client namespace
        //    using (OracleConnection oracleCon = new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
        //    {
        //        oracleCon.Open();
        //        try
        //        {
        //            using (OracleCommand cmd = new OracleCommand("select_GetManager", oracleCon))
        //            {
        //                cmd.CommandType = CommandType.StoredProcedure;

        //                // Add input parameter for employeeCode
        //                cmd.Parameters.Add(new OracleParameter("P_EmployeeCode", OracleDbType.Varchar2, 50)).Value = employeeCode;

        //                // Add an output parameter for the cursor
        //                cmd.Parameters.Add("result_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

        //                // Execute the command
        //                using (OracleDataReader dr = cmd.ExecuteReader())
        //                {
        //                    dt.Load(dr); // Load the data from the cursor into DataTable
        //                }
        //            }
        //        }
        //        catch (OracleException oracleEx)
        //        {
        //            Logger.LogErrorForModel(controllerName, methodName, oracleEx); // Log error
        //            Console.WriteLine($"Oracle Error: {oracleEx.Message}");
        //            throw;
        //        }
        //        catch (Exception ex)
        //        {
        //            Logger.LogErrorForModel(controllerName, methodName, ex); // Log error
        //            Console.WriteLine($"Error: {ex.Message}");
        //            throw;
        //        }
        //    }

        //    return dt;
        //}

        //public DataTable GetManagerAuditOracle(string employeeCode)
        //{
        //    DataTable dt = new DataTable();
        //    string controllerName = this.GetType().Name;
        //    string methodName = MethodBase.GetCurrentMethod().Name;

        //    using (OracleConnection oracleCon = new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
        //    {
        //        try
        //        {
        //            using (OracleCommand cmd = new OracleCommand("Get_ManagerAudit", oracleCon))
        //            {
        //                cmd.CommandType = CommandType.StoredProcedure;
        //                cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor).Direction = ParameterDirection.Output;
        //                cmd.Parameters.Add(new OracleParameter("P_EmployeeCode", OracleDbType.Varchar2)).Value = employeeCode;

        //                oracleCon.Open();

        //                using (OracleDataReader dr = cmd.ExecuteReader())
        //                {
        //                    dt.Load(dr);
        //                }
        //            }
        //        }
        //        catch (OracleException oracleEx)
        //        {
        //            Logger.LogErrorForModel(controllerName, methodName, oracleEx); // Log error
        //            Console.WriteLine($"Oracle Error: {oracleEx.Message}");
        //            Console.WriteLine($"Oracle Error Code: {oracleEx.ErrorCode}");
        //            throw;
        //        }
        //        catch (Exception ex)
        //        {
        //            Logger.LogErrorForModel(controllerName, methodName, ex); // Log error
        //            Console.WriteLine($"Error: {ex.Message}");
        //            throw;
        //        }
        //    }

        //    return dt;
        //}






        public DataTable BindGridOracle( string employeeCode, string searchText, string sortColumn, string sortDirection, int start, int pageSize, out int totalRecords, out int filteredRecords)
        {
            DataTable dt = new DataTable();
            string controllerName = GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            totalRecords = 0;
            filteredRecords = 0;

            try
            {
                string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

                using (OracleConnection conn = new OracleConnection(connectionString))
                using (OracleCommand cmd = new OracleCommand("SELECT_GETMANAGER_PAGED", conn))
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


                    conn.Open();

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

            return dt;
        }




        public DataTable BindAuditOracle( string employeeCode, string searchText, string sortColumn, string sortDirection, int start, int pageSize, out int totalRecords, out int filteredRecords)
        {
                DataTable dt = new DataTable();
            string controllerName = GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            totalRecords = 0;
            filteredRecords = 0;

            try
            {
                string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

                using (OracleConnection conn = new OracleConnection(connectionString))
                using (OracleCommand cmd = new OracleCommand("GET_MANAGERAUDIT_PAGED", conn))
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


                    conn.Open();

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

            return dt;
        }










        public static string GetConStringOracle(int IPAddressId, string DatabaseName)
        {
            string IPAddressName = null;
            string InstanceName = null;
            string controllerName = MethodBase.GetCurrentMethod().DeclaringType.Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            using (OracleConnection oracleConnection = new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
            {
                try
                {
                    oracleConnection.Open();

                    // Define the SQL query to fetch IPAddressName and InstanceName based on IPAddressId
                    string sqlQuery = "SELECT IPAddressNo, InstanceName FROM IPAddresses WHERE IPAddressId = :IPAddressId";

                    using (OracleCommand cmd = new OracleCommand(sqlQuery, oracleConnection))
                    {
                        // Add parameter for IPAddressId
                        cmd.Parameters.Add(new OracleParameter("IPAddressId", OracleDbType.Int32)).Value = IPAddressId;

                        using (OracleDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                IPAddressName = reader["IPAddressNo"].ToString();
                                InstanceName = reader["InstanceName"] != DBNull.Value ? reader["InstanceName"].ToString() : null;
                            }
                        }
                    }
                }
                catch (OracleException oracleEx)
                {
                    Logger.LogErrorForModel(controllerName, methodName, oracleEx); // Log error
                    Console.WriteLine($"Oracle Error: {oracleEx.Message}");
                    Console.WriteLine($"Oracle Error Code: {oracleEx.ErrorCode}");
                    throw;
                }
                catch (Exception ex)
                {
                    Logger.LogErrorForModel(controllerName, methodName, ex); // Log error
                    Console.WriteLine($"Error: {ex.Message}");
                    throw;
                }
                finally
                {
                    oracleConnection.Close();
                }
            }

            string UserName = ConfigurationManager.AppSettings["UserName"];
            string OracalePassword = ConfigurationManager.AppSettings["OracalePassword"];

            // Build the Oracle connection string
            string ipstring = $"Data Source=(DESCRIPTION=(ADDRESS_LIST=(PROTOCOL=TCP)(HOST={IPAddressName})(PORT=1521))(CONNECT_DATA=(SERVICE_NAME={DatabaseName})));User Id={UserName};Password={OracalePassword};";

            return ipstring;
        }




        // upadte and reject
        public int UpdateByQueryOracle(string status, string employeeCode, int queryId)
        {
            using (OracleConnection oracleCon = new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
            {
                try
                {
                    int result = 0;

                    using (OracleCommand cmd = new OracleCommand("Update_Manager", oracleCon))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.Add("p_Queryid", OracleDbType.Int32).Value = queryId;
                        cmd.Parameters.Add("p_status", OracleDbType.Varchar2, 50).Value = status;
                        cmd.Parameters.Add("p_EmployeeCode", OracleDbType.Varchar2, 255).Value = employeeCode;

                        oracleCon.Open();
                        result = cmd.ExecuteNonQuery();
                    }

                    return result;
                }
                catch (OracleException oracleEx)
                {
                    Logger.LogErrorForModel(this.GetType().Name, MethodBase.GetCurrentMethod().Name, oracleEx);
                    throw;
                }
                catch (Exception ex)
                {
                    Logger.LogErrorForModel(this.GetType().Name, MethodBase.GetCurrentMethod().Name, ex);
                    throw;
                }
                finally
                {
                    oracleCon.Close();
                }
            }
        }

        // upadte and reject
        public int RejectByQueryOracle(string status, string employeeCode, int queryId, string remark)
        {
            int result = 0;

            // Use OracleConnection from Oracle.ManagedDataAccess.Client namespace
            using (OracleConnection oracleCon = new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
            {
                try
                {
                    // Use OracleCommand instead of OracleCommand
                    using (OracleCommand cmd = new OracleCommand("Reject_Manager", oracleCon))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        // Add parameters using OracleParameter
                        cmd.Parameters.Add(new OracleParameter("p_Queryid", OracleDbType.Int32)).Value = queryId;
                        cmd.Parameters.Add(new OracleParameter("p_status", OracleDbType.Varchar2, 50)).Value = status;
                        cmd.Parameters.Add(new OracleParameter("p_Remark", OracleDbType.Clob)).Value = remark; // Use OracleDbType.Clob for large text
                        cmd.Parameters.Add(new OracleParameter("p_EmployeeCode", OracleDbType.Varchar2, 255)).Value = employeeCode;

                        oracleCon.Open(); // Open the Oracle connection

                        result = cmd.ExecuteNonQuery(); // Execute the command and get the number of affected rows
                    }
                    return result; // Return the number of affected rows
                }
                catch (OracleException oracleEx)
                {
                    // Log Oracle-specific exceptions
                    string controllerName = this.GetType().Name;
                    string methodName = MethodBase.GetCurrentMethod().Name;
                    Logger.LogErrorForModel(controllerName, methodName, oracleEx);
                    throw;
                }
                catch (Exception ex)
                {
                    // Log general exceptions
                    string controllerName = this.GetType().Name;
                    string methodName = MethodBase.GetCurrentMethod().Name;
                    Logger.LogErrorForModel(controllerName, methodName, ex);
                    throw;
                }
                finally
                {
                    oracleCon.Close(); // Ensure the connection is closed
                }
            }
        }

        public int InsertAuditDataOracle(string userName, int ipAddressId, string databaseName, string queryText, int q_id, DateTime date, string isExecuted, string changedThrough)
        {
            int status = 0;

            // Use OracleConnection from Oracle.ManagedDataAccess.Client namespace
            using (OracleConnection oracleCon = new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
            {
                try
                {
                    // Use OracleCommand instead of OracleCommand
                    using (OracleCommand cmd = new OracleCommand("insert_claims_auditforqid", oracleCon))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.Add(new OracleParameter("P_Q_ID", OracleDbType.Int32) { Value = q_id });
                        cmd.Parameters.Add(new OracleParameter("P_UserName", OracleDbType.Varchar2, 50)).Value = userName;
                        cmd.Parameters.Add(new OracleParameter("P_IPAddress", OracleDbType.Int32)).Value = ipAddressId;
                        cmd.Parameters.Add(new OracleParameter("P_DBName", OracleDbType.Varchar2, 50)).Value = databaseName;
                        cmd.Parameters.Add(new OracleParameter("P_QueryText", OracleDbType.Varchar2, 1000)).Value = queryText;
                        cmd.Parameters.Add(new OracleParameter("P_IsExecuted", OracleDbType.Varchar2, 10)).Value = isExecuted;
                        cmd.Parameters.Add(new OracleParameter("P_ChangedThrough", OracleDbType.Varchar2, 10)).Value = changedThrough;

                        oracleCon.Open(); // Open the Oracle connection
                        status = cmd.ExecuteNonQuery(); // Execute the command
                    }
                }
                catch (OracleException oracleEx)
                {
                    // Log Oracle-specific exceptions
                    string controllerName = this.GetType().Name;
                    string methodName = MethodBase.GetCurrentMethod().Name;
                    Logger.LogErrorForModel(controllerName, methodName, oracleEx);
                    throw;
                }
                catch (Exception ex)
                {
                    // Log general exceptions
                    string controllerName = this.GetType().Name;
                    string methodName = MethodBase.GetCurrentMethod().Name;
                    Logger.LogErrorForModel(controllerName, methodName, ex);
                    throw;
                }
                finally
                {
                    oracleCon.Close(); // Ensure the connection is closed
                }
            }

            return status; // Return the status of the operation
        }

        public string GetQueryTextByIdOracle(int queryId)
        {
            string queryDetails = null;
            string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

            using (OracleConnection oracleCon = new OracleConnection(connectionString))
            {
                try
                {
                    string sqlQuery = "SELECT Query FROM QueryAllocation WHERE Q_ID = :QueryId";

                    using (OracleCommand cmd = new OracleCommand(sqlQuery, oracleCon))
                    {
                        // Add parameter using OracleParameter
                        cmd.Parameters.Add(new OracleParameter("QueryId", OracleDbType.Int32)).Value = queryId;

                        oracleCon.Open();

                        using (OracleDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                queryDetails = reader["Query"].ToString();
                            }
                        }
                    }
                }
                catch (OracleException oracleEx)
                {
                    // Log Oracle-specific exceptions
                    string controllerName = this.GetType().Name;
                    string methodName = MethodBase.GetCurrentMethod().Name;
                    Logger.LogErrorForModel(controllerName, methodName, oracleEx);

                    // Optional: Re-throw or handle the exception as needed
                    throw;
                }
                catch (Exception ex)
                {
                    // Log general exceptions
                    string controllerName = this.GetType().Name;
                    string methodName = MethodBase.GetCurrentMethod().Name;
                    Logger.LogErrorForModel(controllerName, methodName, ex);

                    // Optional: Re-throw or handle the exception as needed
                    throw;
                }
                finally
                {
                    oracleCon.Close(); // Ensure the connection is closed
                }
            }

            return queryDetails;
        }

        public string GetFilePathFromFileIdOracle(int fileId)
        {
            string filePath = null;
            string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

            using (OracleConnection oracleCon = new OracleConnection(connectionString))
            {
                try
                {
                    oracleCon.Open(); // Ensure the connection is opened before executing the command

                    using (OracleCommand cmd = new OracleCommand("SELECT FilePath FROM TableAllocation WHERE FileId = :FileId", oracleCon))
                    {
                        cmd.CommandType = CommandType.Text; // Use CommandType.Text for SQL queries
                        cmd.Parameters.Add(new OracleParameter("FileId", OracleDbType.Int32)).Value = fileId; // Corrected parameter type

                        using (OracleDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.HasRows) // Check if there are any rows in the result set
                            {
                                while (reader.Read())
                                {
                                    filePath = reader["FilePath"].ToString();
                                }
                            }
                        }
                    }
                }
                catch (OracleException oracleEx)
                {
                    // Log Oracle-specific exceptions
                    string controllerName = this.GetType().Name;
                    string methodName = MethodBase.GetCurrentMethod().Name;
                    Logger.LogErrorForModel(controllerName, methodName, oracleEx);

                    // Optional: Re-throw or handle the exception as needed
                    throw;
                }
                catch (Exception ex)
                {
                    // Log general exceptions
                    string controllerName = this.GetType().Name;
                    string methodName = MethodBase.GetCurrentMethod().Name;
                    Logger.LogErrorForModel(controllerName, methodName, ex);

                    // Optional: Re-throw or handle the exception as needed
                    throw;
                }
                finally
                {
                    oracleCon.Close(); // Ensure the connection is closed
                }
            }

            return filePath;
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



        public int InsertAuditDataOracle(string userName, int ipAddressId, string databaseName, int queryId, string errorMessage, string queryText, DateTime date, string isExecuted, string changedThrough)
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
                        cmd.Parameters.Add("P_IPAddress", OracleDbType.Int32).Value = ipAddressId;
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
                        cmd.Parameters.Add(new OracleParameter("ipAddressId", OracleDbType.Varchar2)).Value = ipAddressId.ToString(); // Convert to string if necessary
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
                // Handle the error (e.g., log the exception)
                Console.WriteLine("Error inserting audit data: " + ex.Message);
                return -1; // Return an error indicator
            }
        }

        public DataTable GetChildQueryHistory(int qid, string searchText, int start, int pageSize, out int totalRecords, out int filteredRecords)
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

    }
}
