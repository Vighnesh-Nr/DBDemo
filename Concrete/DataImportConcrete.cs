using Interfaces;
using Models;
using NPOI.Util;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Concrete
{


    public class DatabaseImportConcrete : IDataImport
    {


        public DataTable BindGridOracle(string searchText, string sortColumn, string sortDirection, int start, int pageSize, out int totalRecords, out int filteredRecords)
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

                    using (OracleCommand cmd = new OracleCommand("DBDATADISPLAY", oracleCon))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.BindByName = true;   // <-- Add this

                        cmd.Parameters.Add("p_searchText", OracleDbType.Varchar2).Value = searchText ?? "";
                        cmd.Parameters.Add("p_sortColumn", OracleDbType.Varchar2).Value = sortColumn ?? "MASTERID";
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



        public int SaveData(MasterDatabase dbConnection)
        {
            int result = 0;
            string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

            using (OracleConnection con = new OracleConnection(connectionString))
            {
                try
                {
                    con.Open();

                    string DBlanguage = dbConnection.DBLanguage?.Trim();
                    string IPaddress = dbConnection.IpAddressId?.Trim();
                    string dbName = dbConnection.DatabaseName?.Trim();
                    string sid = dbConnection.SID?.Trim();
                    string port = dbConnection.Port?.Trim();
                    string DBUsername = dbConnection.DatabaseUsername?.Trim();
                    string DBPassword = dbConnection.DatabasePassword?.Trim();


                    using (OracleCommand cmd = new OracleCommand("sp_SaveDatabaseConnection", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add("p_DBLanguage", OracleDbType.Varchar2).Value = DBlanguage;
                        cmd.Parameters.Add("p_IPAddress", OracleDbType.Varchar2).Value = IPaddress;
                        cmd.Parameters.Add("p_DatabaseName", OracleDbType.Varchar2).Value = dbName;
                        cmd.Parameters.Add("p_Port", OracleDbType.Int32).Value = Convert.ToInt32(port);
                        cmd.Parameters.Add("p_Sid", OracleDbType.Varchar2).Value = (object)sid ?? DBNull.Value;
                        cmd.Parameters.Add("p_Status", OracleDbType.Varchar2).Value = dbConnection.Status;
                        cmd.Parameters.Add("p_DBUsername", OracleDbType.Varchar2).Value = DBUsername;
                        cmd.Parameters.Add("p_DBPassword", OracleDbType.Varchar2).Value = DBPassword;
                        cmd.Parameters.Add("p_CreatedBy", OracleDbType.Varchar2).Value = dbConnection.CreatedBy;

                        cmd.ExecuteNonQuery();
                        return 1;
                    }
                }
                catch (OracleException ex)
                {
                    if (ex.Number == 20001)
                        return 5;
                    //return 0;


                    throw new Exception("Oracle Error " + ex.Number + "\nMessage: " + ex.Message);
                }
            }
        }



        public int UpdateData(MasterDatabase dbConnection)
        {
            string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

            using (OracleConnection con = new OracleConnection(connectionString))
            {
                try
                {
                    con.Open();

                    MasterDatabase existing = null;

                    using (OracleCommand cmd = new OracleCommand(
                        @"SELECT DATABASENAME,    IP,   PORT, SID,  DBLANGUAGE,   STATUS , DB_USERNAME,   DB_PASSWORD    FROM MASTERDATABASE  WHERE MASTERID = :id", con))
                    {
                        cmd.Parameters.Add(":id", OracleDbType.Int32).Value =
                            Convert.ToInt32(dbConnection.MasterId);

                        using (OracleDataReader dr = cmd.ExecuteReader())
                        {
                            if (dr.Read())
                            {
                                existing = new MasterDatabase
                                {
                                    DatabaseName = dr["DATABASENAME"].ToString(),
                                    IpAddressId = dr["IP"].ToString(),
                                    Port = dr["PORT"].ToString(),
                                    SID = dr["SID"] == DBNull.Value ? "" : dr["SID"].ToString(),
                                    DBLanguage = dr["DBLANGUAGE"].ToString(), // 1,2,3,4,5
                                    Status = dr["STATUS"].ToString(),
                                    DatabaseUsername = dr["DB_USERNAME"] == DBNull.Value ? "" : dr["DB_USERNAME"].ToString(),
                                    DatabasePassword = dr["DB_PASSWORD"] == DBNull.Value ? "" : dr["DB_PASSWORD"].ToString()
                                };
                            }
                        }
                    }

                    if (existing == null)
                        return 0;

                    string ipAddress = dbConnection.IpAddressId?.Trim();
                    string dbName = dbConnection.DatabaseName?.Trim();
                    string sid = dbConnection.SID?.Trim();
                    string port = dbConnection.Port?.Trim();

                    string dbLanguageDatabase = existing.DBLanguage;
                    string DBUsername = dbConnection.DatabaseUsername?.Trim();





                    // ==========================================
                    // PASSWORD HANDLING
                    // ==========================================

                    string givenPassword = dbConnection.DatabasePassword;

                    string storedEncryptedPassword = existing.DatabasePassword?.Trim();

                    string passwordToSave;

                    if (string.IsNullOrWhiteSpace(givenPassword))
                    {
                        passwordToSave = storedEncryptedPassword;
                    }
                    else if (givenPassword == storedEncryptedPassword)
                    {
                        passwordToSave = storedEncryptedPassword;
                    }

                    else
                    {
                        string storedDecryptedPassword = null;

                        try
                        {
                            storedDecryptedPassword = SecurityHelper.Decrypt(storedEncryptedPassword);
                        }
                        catch
                        {
                            throw new Exception(
                                "Existing database password could not be decrypted.");
                        }
                        if (storedDecryptedPassword == givenPassword)
                        {

                            passwordToSave = storedEncryptedPassword;
                        }
                        else
                        {
                            if(givenPassword.Length < 8 || givenPassword.Length > 15)
                            
                            {
                                throw new Exception("Password must be between 8 and 15 characters");

                            }

                            if (!Regex.IsMatch(givenPassword, @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*#?&])[A-Za-z\d@$!%*#?&]{8,15}$"))
                            {
                                throw new Exception("Password must contain at least one uppercase letter, one lowercase letter, one number and one special character.");
                            }

                            passwordToSave = SecurityHelper.Encrypt(givenPassword);

                        }
                    }


                    using (OracleCommand cmd = new OracleCommand("Update_DatabaseConnection", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add("p_MasterId", OracleDbType.Int32).Value = Convert.ToInt32(dbConnection.MasterId);
                        cmd.Parameters.Add("p_Ip", OracleDbType.Varchar2).Value = ipAddress;
                        cmd.Parameters.Add("p_DatabaseName", OracleDbType.Varchar2).Value = dbName;
                        cmd.Parameters.Add("p_Port", OracleDbType.Int32).Value = Convert.ToInt32(port);
                        cmd.Parameters.Add("p_Sid", OracleDbType.Varchar2).Value =
                            string.IsNullOrWhiteSpace(sid)
                                ? (object)DBNull.Value
                                : sid;

                        cmd.Parameters.Add("p_Status", OracleDbType.Varchar2).Value = dbConnection.Status;
                        cmd.Parameters.Add("p_UpdatedBy", OracleDbType.Varchar2).Value = dbConnection.UpdatedBy;
                        cmd.Parameters.Add("p_DBLanguage", OracleDbType.Varchar2).Value = dbLanguageDatabase;
                        cmd.Parameters.Add("p_DBUsername", OracleDbType.Varchar2).Value = DBUsername;
                        cmd.Parameters.Add("p_DBPassword", OracleDbType.Varchar2).Value = passwordToSave;

                        cmd.ExecuteNonQuery();
                    }

                    return 1;
                }
                catch (OracleException ex)
                {
                    if (ex.Number == 20002)
                        return 5; // Duplicate

                    //if (ex.Number == 20001)
                    //    return 3; // Validation

                    //return 0;

                    //throw new Exception(
                    //     "Oracle Error " + ex.Number +
                    //     "\nMessage: " + ex.Message);



                    throw new Exception(
                         "Oracle Error " + ex.Message);
                }
            }
        }


        //public string CheckConnectionData(MasterDatabase masterId)
        //{
        //    string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

        //    using (OracleConnection con = new OracleConnection(connectionString))
        //    {
        //        con.Open();

        //        using (OracleCommand cmd = new OracleCommand(@"
        //    SELECT
        //        DBLANGUAGE,
        //        IP,
        //        PORT,
        //        DATABASENAME,
        //        SID
        //    FROM MASTERDATABASE
        //    WHERE MASTERID = :MASTERID", con))
        //        {
        //            cmd.Parameters.Add(":MASTERID", OracleDbType.Int32).Value = masterId;

        //            using (OracleDataReader dr = cmd.ExecuteReader())
        //            {
        //                if (!dr.Read())
        //                    return "Database configuration not found.";

        //                string dbLanguage = dr["DBLANGUAGE"].ToString();
        //                string ip = dr["IP"].ToString();
        //                string port = dr["PORT"].ToString();
        //                string database = dr["DATABASENAME"].ToString();
        //                string sid = dr["SID"] == DBNull.Value ? "" : dr["SID"].ToString();



        //                return result;
        //            }
        //        }
        //    }
        //}





        public MasterDatabase CheckConnectionData(int masterId)
        {
            string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

            using (OracleConnection con = new OracleConnection(connectionString))
            {
                con.Open();

                using (OracleCommand cmd = new OracleCommand(@"
            SELECT
                DBLANGUAGE,
                IP,
                PORT,
                DATABASENAME,
                SID,
                DB_USERNAME,
                DB_PASSWORD
            FROM MASTERDATABASE
            WHERE MASTERID = :MASTERID", con))
                {
                    cmd.Parameters.Add(":MASTERID", OracleDbType.Int32).Value = masterId;

                    using (OracleDataReader dr = cmd.ExecuteReader())
                    {
                        if (!dr.Read())
                            return null;

                        return new MasterDatabase
                        {
                            DBLanguage = dr["DBLANGUAGE"].ToString(),
                            IpAddressId = dr["IP"].ToString(),
                            Port = dr["PORT"].ToString(),
                            DatabaseName = dr["DATABASENAME"].ToString(),
                            SID = dr["SID"] == DBNull.Value ? "" : dr["SID"].ToString(),
                            DatabaseUsername = dr["DB_USERNAME"] == DBNull.Value ? "" : dr["DB_USERNAME"].ToString(),
                            DatabasePassword = dr["DB_PASSWORD"] == DBNull.Value ? "" : dr["DB_PASSWORD"].ToString()
                        };
                    }
                }
            }
        }





        public int SaveBulkFileHistory(string fileName, string successFilePath, string adminUsername, int databaseId, string dbLanguage)
        {
            string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

            fileName = fileName?.Trim();
            successFilePath = successFilePath?.Trim();
            adminUsername = adminUsername?.Trim();
            dbLanguage = dbLanguage?.Trim();

            using (OracleConnection con = new OracleConnection(connectionString))
            {
                try
                {
                    con.Open();

                    string query = @"
                INSERT INTO BULKFILEHISTORY
                (
                    FILE_NAME,
                    FILE_PATH,
                    CREATED_BY,
                    CREATED_DATE,
                    DBLANGUAGE,
                    DATABASE_ID
                )
                VALUES
                (
                    :FILE_NAME,
                    :FILE_PATH,
                    :CREATED_BY,
                    SYSTIMESTAMP,
                    :DBLANGUAGE,
                    :DATABASE_ID
                )
                RETURNING FILE_ID INTO :FILE_ID";

                    using (OracleCommand cmd = new OracleCommand(query, con))
                    {
                        cmd.Parameters.Add("FILE_NAME", OracleDbType.Varchar2, 500).Value = (object)fileName ?? DBNull.Value;

                        cmd.Parameters.Add("FILE_PATH", OracleDbType.Varchar2, 1000).Value = (object)successFilePath ?? DBNull.Value;

                        cmd.Parameters.Add("CREATED_BY", OracleDbType.Varchar2, 200).Value = (object)adminUsername ?? DBNull.Value;

                        cmd.Parameters.Add("DBLANGUAGE", OracleDbType.Varchar2, 100).Value = (object)dbLanguage ?? DBNull.Value;

                        cmd.Parameters.Add("DATABASE_ID", OracleDbType.Int32).Value = databaseId;

                        OracleParameter fileIdParam = new OracleParameter("FILE_ID", OracleDbType.Decimal);

                        fileIdParam.Direction = ParameterDirection.Output;

                        cmd.Parameters.Add(fileIdParam);

                        cmd.ExecuteNonQuery();

                        return Convert.ToInt32(fileIdParam.Value.ToString()
                        );
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogErrorForModel(
                        nameof(IDataImport),
                        "SaveBulkFileHistory",
                        ex
                    );

                    return 0;
                }
            }
        }




    }

}


























