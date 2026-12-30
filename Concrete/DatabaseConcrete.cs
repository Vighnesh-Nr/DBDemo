using Interfaces;
using Models;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Common;
using System.Data.Entity;
using System.Data.Odbc;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace Concrete
{
    public class DatabaseConcrete : IDatabase
    {





        public DataTable BindDBDatabaseGridOracle()
        {
            DataTable dt = new DataTable();

            string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            using (OracleConnection oracleCon = new OracleConnection(connectionString))
            {
                try
                {
                    using (OracleCommand cmd = new OracleCommand("SP_GET_DATABASELANGUAGES", oracleCon))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.Add("P_RESULT", OracleDbType.RefCursor)
                                      .Direction = ParameterDirection.Output;

                        oracleCon.Open();

                        using (OracleDataAdapter da = new OracleDataAdapter(cmd))
                        {
                            da.Fill(dt);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogErrorForModel(controllerName, methodName, ex);
                    throw new Exception("An error occurred while fetching database list.", ex);
                }
            }

            return dt;
        }




        public string SaveDBDatabase(int dbId, string dbLanguage, string status, string user, string actionType)
        {
            string message = string.Empty;

            string connectionString = ConfigurationManager
                                        .ConnectionStrings["OracleCnnString"]
                                        .ConnectionString;

            string controllerName = this.GetType().Name;
            string methodName = MethodBase.GetCurrentMethod().Name;

            using (OracleConnection oracleCon = new OracleConnection(connectionString))
            {
                try
                {
                    using (OracleCommand cmd = new OracleCommand("SP_SAVE_DATABASELANGUAGES", oracleCon))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        // IMPORTANT
                        cmd.BindByName = true;

                        cmd.Parameters.Add("P_DBID", OracleDbType.Int32).Value =
                            dbId == 0 ? (object)DBNull.Value : dbId;

                        cmd.Parameters.Add("P_DBLANGUAGE", OracleDbType.Varchar2).Value = dbLanguage;

                        cmd.Parameters.Add("P_STATUS", OracleDbType.Varchar2).Value = status;

                        cmd.Parameters.Add("P_USER", OracleDbType.Varchar2).Value = user;

                        cmd.Parameters.Add("P_ACTIONTYPE", OracleDbType.Varchar2).Value = actionType;

                        cmd.Parameters.Add("P_MESSAGE", OracleDbType.Varchar2, 500)
                            .Direction = ParameterDirection.Output;

                        oracleCon.Open();

                        cmd.ExecuteNonQuery();

                        message = cmd.Parameters["P_MESSAGE"].Value == DBNull.Value
                            ? ""
                            : cmd.Parameters["P_MESSAGE"].Value.ToString();
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogErrorForModel(controllerName, methodName, ex);
                    throw;
                }
            }

            return message;
        }






























        //-------------------------------------ChnagePassword----------------------------------------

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
                    using (OracleCommand cmd = new OracleCommand("SP_GET_DB_PASSWORD", oracleCon))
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
        public string SavePassword(string ID, string dbLanguageId, string encodedPassword, string status, string user, string actionType)
        {
            string message = "";

            string conString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

            using (OracleConnection conn = new OracleConnection(conString))
            {
                conn.Open();

                using (OracleCommand cmd = new OracleCommand("SP_SAVE_DB_PASSWORD", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.Add("P_ID", OracleDbType.Int32).Value =
                        string.IsNullOrEmpty(ID) ? (object)DBNull.Value : Convert.ToInt32(ID);
                    cmd.Parameters.Add("P_DB_LANGUAGE_ID", OracleDbType.Varchar2).Value = dbLanguageId;
                    cmd.Parameters.Add("P_PASSWORD_VALUE", OracleDbType.Varchar2).Value = encodedPassword;
                    cmd.Parameters.Add("P_STATUS", OracleDbType.Varchar2).Value = status;
                    cmd.Parameters.Add("P_USER", OracleDbType.Varchar2).Value = user;
                    cmd.Parameters.Add("P_ACTION_TYPE", OracleDbType.Varchar2).Value = actionType;

                    cmd.Parameters.Add("P_MESSAGE", OracleDbType.Varchar2, 200).Direction = ParameterDirection.Output;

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
