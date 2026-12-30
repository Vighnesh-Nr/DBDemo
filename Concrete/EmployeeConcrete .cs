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
    public class EmployeeConcrete : IEmployee
    {


        public DataTable BindGrid()
        {
            DataTable dt = new DataTable();

            string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            using (OracleConnection oracleCon = new OracleConnection(connectionString))
            {
                try
                {
                    using (OracleCommand cmd = new OracleCommand("SP_GET_EMPLOYEE_MASTER", oracleCon))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        // ✅ FIX: parameter name same as SP
                        cmd.Parameters.Add("P_CURSOR", OracleDbType.RefCursor).Direction = ParameterDirection.Output;

                        oracleCon.Open();

                        using (OracleDataReader dr = cmd.ExecuteReader())
                        {
                            dt.Load(dr);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogErrorForModel(controllerName, methodName, ex);
                    throw new Exception("Error while fetching password grid data.", ex);
                }
            }

            return dt;
        }

        // 🔐 SAVE PASSWORD



        public string SaveEmployee( string employeeId, string employeeCode, string employeeName,string emailId, string role,string dbLanguageId, string status, string user, string actionType)
        {
            string message = "";

            string conString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

            using (OracleConnection conn = new OracleConnection(conString))
            {
                conn.Open();

                using (OracleCommand cmd = new OracleCommand("SP_SAVE_EMPLOYEE_MASTER", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("P_EMPLOYEEID", OracleDbType.Varchar2).Value =
                        string.IsNullOrWhiteSpace(employeeId) ? (object)DBNull.Value : employeeId;

                    cmd.Parameters.Add("P_EMPLOYEECODE", OracleDbType.Varchar2).Value = employeeCode;

                    cmd.Parameters.Add("P_EMPLOYEENAME", OracleDbType.Varchar2).Value = employeeName;

                    cmd.Parameters.Add("P_EMAILID", OracleDbType.Varchar2).Value = emailId;

                    cmd.Parameters.Add("P_ROLE", OracleDbType.Varchar2).Value = role;

                    cmd.Parameters.Add("P_DB_LANGUAGE_ID", OracleDbType.Varchar2).Value = dbLanguageId;

                    cmd.Parameters.Add("P_STATUS", OracleDbType.Varchar2).Value = status;

                    cmd.Parameters.Add("P_USER", OracleDbType.Varchar2).Value = user;

                    cmd.Parameters.Add("P_ACTION_TYPE", OracleDbType.Varchar2).Value = actionType;

                    cmd.Parameters.Add("P_MESSAGE", OracleDbType.Varchar2, 500)
                       .Direction = ParameterDirection.Output;

                    cmd.ExecuteNonQuery();

                    message = Convert.ToString(cmd.Parameters["P_MESSAGE"].Value);
                }
            }

            return message;
        }




        // 🔴 CHECK SR STATUS
        public string CheckSRStatus()
        {
            string status = "ALLOW";
            string conString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

            using (OracleConnection conn = new OracleConnection(conString))
            {
                conn.Open();

                using (OracleCommand cmd = new OracleCommand("SP_CHECK_SR_STATUS", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("P_STATUS", OracleDbType.Varchar2, 20).Direction = ParameterDirection.Output;

                    cmd.ExecuteNonQuery();

                    status = cmd.Parameters["P_STATUS"].Value.ToString();
                }
            }

            return status;
        }

        // 🔴 CHECK dropdown DatabaseLanguages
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








    }
}
