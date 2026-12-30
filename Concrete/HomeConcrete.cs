using Interfaces;
using Models;
using NPOI.OpenXmlFormats.Dml.Diagram;
using NPOI.SS.Formula.Functions;
using Oracle.ManagedDataAccess.Client;
using Org.BouncyCastle.Utilities.Collections;
using Sustainsys.Saml2.Metadata;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Configuration.Provider;
using System.Data;
using System.Data.Common;
using System.Data.Entity;
using System.Data.Odbc;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Net.PeerToPeer;
using System.Reflection;
using System.Security.Policy;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;
using System.Web.Helpers;
using System.Web.Mvc;
using System.Xml.Linq;
using Npgsql;
using MySql.Data.MySqlClient;
using MongoDB.Driver;


namespace Concrete
{
    public class HomeConcrete : IHome
    {
        



        string Username = ConfigurationManager.AppSettings.Get("DBUsername");




        public Oracle_IPAddress GetIPAddress(string ipAddress, string databaseLanguageId)
        {
            try
            {
                using (OracleConnection conn = new OracleConnection(
                    ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
                {
                    conn.Open();

                    string query = @"
                SELECT IP
                FROM MASTERDATABASE
                WHERE TRIM(LOWER(IP)) = TRIM(LOWER(:IP))
                  AND DBLANGUAGE = :DBLANGUAGE
                  AND STATUS = 1";





                    using (OracleCommand cmd = new OracleCommand(query, conn))
                    {
                        cmd.Parameters.Add(":IP", OracleDbType.Varchar2).Value =
                            Normalize(ipAddress)?.Trim();

                        cmd.Parameters.Add(":DBLANGUAGE", OracleDbType.Varchar2).Value =
                            Normalize(databaseLanguageId)?.Trim();


                        using (OracleDataReader dr = cmd.ExecuteReader())
                        {
                            if (dr.Read())
                            {
                                return new Oracle_IPAddress
                                {
                                    IPAddressNo = dr["IP"]?.ToString().Trim()
                                };
                            }
                        }
                    }
                }

                return null;
            }
            catch (Exception ex)
            {
                Logger.LogErrorForModel( nameof(GetIPAddress), nameof(GetIPAddress),ex);

                throw;
            }
        }




        public List<string> GetListOfDatabaseNames( string ipAddressId, string databaseLanguageId, out List<string> errorMessages)
        {
            List<string> databaseList = new List<string>();
            errorMessages = new List<string>();

            try
            {
                using (OracleConnection conn = new OracleConnection(
                    ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
                {
                    conn.Open();

                    string query = @"
                SELECT DISTINCT DATABASENAME
                FROM MASTERDATABASE
                WHERE LOWER(TRIM(IP)) = LOWER(TRIM(:IP))
                  AND DBLANGUAGE = :DATABASELANGUAGE
                ORDER BY DATABASENAME";

                    using (OracleCommand cmd = new OracleCommand(query, conn))
                    {
                        cmd.Parameters.Add("IP", OracleDbType.Varchar2).Value = Normalize(ipAddressId);
                        cmd.Parameters.Add("DATABASELANGUAGE", OracleDbType.Varchar2).Value = databaseLanguageId;

                        using (OracleDataReader dr = cmd.ExecuteReader())
                        {
                            while (dr.Read())
                            {
                                databaseList.Add(dr["DATABASENAME"].ToString());
                            }
                        }
                    }
                }

                if (!databaseList.Any())
                {
                    errorMessages.Add("No database found.");
                }
            }
            catch (Exception ex)
            {
                Logger.LogErrorForModel(
                    nameof(GetListOfDatabaseNames),
                    "Repository",
                    ex);

                errorMessages.Add(ex.Message);
            }

            return databaseList;
        }
   
        
        
        public List<string> GetListOfSID(string IPAddressId, string DatabaseName, out List<string> errorMessages)
        {
            List<string> SIDList = new List<string>();
            errorMessages = new List<string>();

            try
            {
                using (var conn = new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
                {
                    conn.Open();

                    string query = @"
                SELECT SID 
                FROM MasterDatabase 
                WHERE LOWER(TRIM(IP)) = LOWER(TRIM(:IPADDRESSID)) 
                AND LOWER(TRIM(DATABASENAME)) = LOWER(TRIM(:DatabaseName))";

                    using (var cmd = new OracleCommand(query, conn))
                    {
                        cmd.Parameters.Add("IPADDRESSID", OracleDbType.Varchar2).Value = Normalize(IPAddressId);
                        cmd.Parameters.Add("DatabaseName", OracleDbType.Varchar2).Value = Normalize(DatabaseName);

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string sid = SafeTrim(reader["SID"]);
                                if (!string.IsNullOrEmpty(sid))
                                    SIDList.Add(sid);
                            }

                            if (SIDList.Count == 0)
                                errorMessages.Add("No SID found.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.LogErrorForModel(nameof(GetListOfSID), "Method", ex);
                errorMessages.Add(ex.Message);
            }

            return SIDList;
        }





        public string CheckConnection(string IPAddressId, string DatabaseName, string SID, string dbLanguage)
        {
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
                            string port = SafeTrim(reader["PORT"]);
                            string dbSid = SafeTrim(reader["SID"]);
                            string username = SafeTrim(reader["DB_USERNAME"]);
                            string encryptedPassword = SafeTrim(reader["DB_PASSWORD"]);

                            if (string.IsNullOrWhiteSpace(ip))
                                return "Error|Database Host/IP Address is missing.";

                            if (string.IsNullOrWhiteSpace(port))
                                return "Error|Database Port is missing.";

                            if (string.IsNullOrWhiteSpace(username))
                                return "Error|Database Username is missing.";

                            if (string.IsNullOrWhiteSpace(encryptedPassword))
                                return "Error|Database Password is missing.";

                            string password = SecurityHelper.SafeDecrypt(encryptedPassword);

                            if (string.IsNullOrWhiteSpace(password))
                                return "Error|Database Password is invalid.";

                            string connectionString;

                            //switch (dbLanguage)
                            //{
                            //    case "1":

                            //        if (string.IsNullOrWhiteSpace(dbSid))
                            //            return "Error|Database SID/Service Name is missing.";

                            //        connectionString =
                            //            $"Data Source=(DESCRIPTION=" +
                            //            $"(ADDRESS=(PROTOCOL=TCP)(HOST={ip})(PORT={port}))" +
                            //            $"(CONNECT_DATA=(SID={dbSid})));" +
                            //            $"User Id={username};" +
                            //            $"Password={password};" +
                            //            $"Connection Timeout=10;";

                            //        using (OracleConnection testConn = new OracleConnection(connectionString))
                            //        {
                            //            testConn.Open();

                            //            using (OracleCommand testCmd = new OracleCommand("SELECT 1 FROM DUAL", testConn))
                            //            {
                            //                testCmd.ExecuteScalar();
                            //            }
                            //        }

                            //        return "Success|Oracle connection successful.";

                            //    case "2":

                            //        connectionString =
                            //            $"Server={ip},{port};" +
                            //            $"Database={DatabaseName};" +
                            //            $"User Id={username};" +
                            //            $"Password={password};" +
                            //            $"TrustServerCertificate=True;" +
                            //            $"Connect Timeout=10;";

                            //        using (SqlConnection testConn = new SqlConnection(connectionString))
                            //        {
                            //            testConn.Open();
                            //        }

                            //        return "Success|SQL Server connection successful.";


                            //    case "3":

                            //        connectionString =
                            //            $"Server={ip};{port};" +
                            //            $"Database={DatabaseName};" +
                            //            $"User Id={username};" +
                            //            $"Password={password};" +
                            //            $"Connect Timeout=10;";

                            //        using (SqlConnection testConn = new SqlConnection(connectionString))
                            //        {
                            //            testConn.Open();
                            //        }

                            //        return "Success|PostgreSQL Server connection successful.";

                            //    default:
                            //        return "Error|Unsupported Database Language.";
                            //}


                            switch (dbLanguage)
                            {
                                // =================================================
                                // 1 = ORACLE
                                // =================================================

                                case "1":
                                    {
                                        if (string.IsNullOrWhiteSpace(dbSid))
                                        {
                                            return
                                                "Error|Oracle SID/Service Name is missing.";
                                        }

                                        string oracleConnectionString =
                                            $"Data Source=(DESCRIPTION=" +
                                            $"(ADDRESS=(PROTOCOL=TCP)" +
                                            $"(HOST={ip})(PORT={port}))" +
                                            $"(CONNECT_DATA=(SERVICE_NAME={dbSid})));" +
                                            $"User Id={username};" +
                                            $"Password={password};" +
                                            $"Connection Timeout=10;";

                                        using (OracleConnection testConn = new OracleConnection(oracleConnectionString))
                                        {
                                            testConn.Open();

                                            using (OracleCommand testCmd = new OracleCommand( "SELECT 1 FROM DUAL",testConn))
                                            {
                                                testCmd.ExecuteScalar();
                                            }
                                        }

                                        return "Success|Oracle connection successful.";
                                    }


                                // =================================================
                                // 2 = SQL SERVER
                                // =================================================

                                case "2":
                                    {
                                        string sqlConnectionString =
                                            $"Server={ip},{port};" +
                                            $"Database={DatabaseName};" +
                                            $"User Id={username};" +
                                            $"Password={password};" +
                                            $"TrustServerCertificate=True;" +
                                            $"Connect Timeout=10;";

                                        using (SqlConnection testConn =new SqlConnection(sqlConnectionString))
                                        {
                                            testConn.Open();

                                            using (SqlCommand testCmd =new SqlCommand("SELECT 1",testConn))
                                            {
                                                testCmd.ExecuteScalar();
                                            }
                                        }

                                        return "Success|SQL Server connection successful.";
                                    }


                                // =================================================
                                // 3 = POSTGRESQL
                                // =================================================

                                case "3":
                                    {
                                        string postgresConnectionString =
                                            $"Host={ip};" +
                                            $"Port={port};" +
                                            $"Database={DatabaseName};" +
                                            $"Username={username};" +
                                            $"Password={password};" +
                                            $"Command Timeout=10;";

                                        using (Npgsql.NpgsqlConnection testConn =new Npgsql.NpgsqlConnection(postgresConnectionString))
                                        {
                                            testConn.Open();

                                            using (Npgsql.NpgsqlCommand testCmd = new Npgsql.NpgsqlCommand("SELECT 1",testConn))
                                            {
                                                testCmd.ExecuteScalar();
                                            }
                                        }

                                        return "Success|PostgreSQL connection successful.";
                                    }


                                // =================================================
                                // 4 = MYSQL
                                // =================================================

                                case "4":
                                    {
                                        string mysqlConnectionString =
                                            $"Server={ip};" +
                                            $"Port={port};" +
                                            $"Database={DatabaseName};" +
                                            $"Uid={username};" +
                                            $"Pwd={password};" +
                                            $"Connection Timeout=10;" +
                                            $"Default Command Timeout=10;";

                                        using (MySql.Data.MySqlClient.MySqlConnection testConn =new MySql.Data.MySqlClient.MySqlConnection(mysqlConnectionString))
                                        {
                                            testConn.Open();

                                            using (MySql.Data.MySqlClient.MySqlCommand testCmd =new MySql.Data.MySqlClient.MySqlCommand("SELECT 1",testConn))
                                            {
                                                testCmd.ExecuteScalar();
                                            }
                                        }

                                        return "Success|MySQL connection successful.";
                                    }


                                // =================================================
                                // 5 = MONGODB
                                // =================================================

                                // =================================================
                                // 5 = MONGODB
                                // =================================================

                                case "5":
                                    {
                                        if (string.IsNullOrWhiteSpace(ip))
                                            return "Error|MongoDB Host/IP Address is missing.";

                                        if (string.IsNullOrWhiteSpace(port))
                                            return "Error|MongoDB Port is missing.";

                                        if (string.IsNullOrWhiteSpace(DatabaseName))
                                            return "Error|MongoDB Database Name is missing.";

                                        if (string.IsNullOrWhiteSpace(username))
                                            return "Error|MongoDB Username is missing.";

                                        if (string.IsNullOrWhiteSpace(password))
                                            return "Error|MongoDB Password is missing.";

                                        // Encode username/password because they may contain
                                        // special characters such as @, :, /, ?, # etc.
                                        string encodedUsername = Uri.EscapeDataString(username);
                                        string encodedPassword = Uri.EscapeDataString(password);

                                        string mongoConnectionString =
                                            $"mongodb://{encodedUsername}:{encodedPassword}" +
                                            $"@{ip}:{port}/{DatabaseName}" +
                                            $"?connectTimeoutMS=10000" +
                                            $"&serverSelectionTimeoutMS=10000";

                                        var mongoSettings =
                                            MongoDB.Driver.MongoClientSettings
                                                .FromConnectionString(mongoConnectionString);

                                        mongoSettings.ServerSelectionTimeout =
                                            TimeSpan.FromSeconds(10);

                                        mongoSettings.ConnectTimeout =
                                            TimeSpan.FromSeconds(10);

                                        var mongoClient =
                                            new MongoDB.Driver.MongoClient(mongoSettings);

                                        // Force actual connection to MongoDB server
                                        mongoClient
                                            .GetDatabase(DatabaseName)
                                            .RunCommandAsync(
                                                new MongoDB.Driver.BsonDocumentCommand<MongoDB.Bson.BsonDocument>(
                                                    new MongoDB.Bson.BsonDocument
                                                    {
                    { "ping", 1 }
                                                    }))
                                            .GetAwaiter()
                                            .GetResult();

                                        return "Success|MongoDB connection successful.";
                                    }   

                                default:
                                    return
                                        "Error|Unsupported Database Language.";
                            }



                        }
                    }
                }
            }
            catch (OracleException ex)
            {
                Logger.LogErrorForModel(nameof(CheckConnection), nameof(CheckConnection), ex);

                string message = ex.Message;

                if (ex.InnerException != null)
                    message += " | Inner Exception: " + ex.InnerException.Message;

                return "Error|" + message;
            }
            catch (SqlException ex)
            {
                Logger.LogErrorForModel(nameof(CheckConnection), nameof(CheckConnection), ex);

                string message = ex.Message;

                if (ex.InnerException != null)
                    message += " | Inner Exception: " + ex.InnerException.Message;

                return "Error|" + message;
            }
            catch (NpgsqlException ex)
            {
                Logger.LogErrorForModel(nameof(CheckConnection),nameof(CheckConnection),ex);


                string message = ex.Message;

                if (ex.InnerException != null)
                    message += " | Inner Exception: " + ex.InnerException.Message;

                return "Error|" + message;
            }
            catch (MySqlException ex)
            {
                Logger.LogErrorForModel(nameof(CheckConnection),nameof(CheckConnection),ex);

                string message = ex.Message;

                if (ex.InnerException != null)
                    message += " | Inner Exception: " + ex.InnerException.Message;

                return "Error|" + message;
            }
            catch (MongoException ex)
            {
                Logger.LogErrorForModel(nameof(CheckConnection),nameof(CheckConnection),ex);

                string message = ex.Message;

                if (ex.InnerException != null)
                    message += " | Inner Exception: " + ex.InnerException.Message;

                return "Error|" + message;
            }

            catch (Exception ex)
            {
                Logger.LogErrorForModel(nameof(CheckConnection), nameof(CheckConnection), ex);

                string message = ex.Message;

                if (ex.InnerException != null)
                    message += " | Inner Exception: " + ex.InnerException.Message;

                return "Error|" + message;
            }
        }




        public string TestAPIConnection(string IPAddressId, string DatabaseName, string SID, string port, string dbLanguage)
        {
            try
            {
                using (OracleConnection conn = new OracleConnection(ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString))
                {
                    conn.Open();

                    using (OracleCommand langCmd = new OracleCommand(@"SELECT COUNT(*) FROM DatabaseLanguages WHERE DBID = :DBID AND STATUS = '1'", conn))
                    {
                        langCmd.Parameters.Add("DBID", OracleDbType.Varchar2).Value = Normalize(dbLanguage);

                        if (Convert.ToInt32(langCmd.ExecuteScalar()) == 0)
                            return "Error|Invalid Database Language.";
                    }

                    string query = @"SELECT DB_USERNAME, DB_PASSWORD FROM MASTERDATABASE WHERE LOWER(TRIM(IP)) = LOWER(TRIM(:IP)) AND LOWER(TRIM(PORT)) = LOWER(TRIM(:PORT)) AND LOWER(TRIM(DATABASENAME)) = LOWER(TRIM(:DATABASENAME)) AND LOWER(TRIM(DBLANGUAGE)) = LOWER(TRIM(:DBLANGUAGE)) AND STATUS = '1'";

                    if (dbLanguage == "1")
                        query += @" AND LOWER(TRIM(SID)) = LOWER(TRIM(:SID))";

                    string username;
                    string encryptedPassword;

                    using (OracleCommand cmd = new OracleCommand(query, conn))
                    {
                        cmd.Parameters.Add("IP", OracleDbType.Varchar2).Value = Normalize(IPAddressId);
                        cmd.Parameters.Add("PORT", OracleDbType.Varchar2).Value = Normalize(port);
                        cmd.Parameters.Add("DATABASENAME", OracleDbType.Varchar2).Value = Normalize(DatabaseName);
                        cmd.Parameters.Add("DBLANGUAGE", OracleDbType.Varchar2).Value = Normalize(dbLanguage);

                        if (dbLanguage == "1")
                            cmd.Parameters.Add("SID", OracleDbType.Varchar2).Value = Normalize(SID);

                        using (OracleDataReader reader = cmd.ExecuteReader())
                        {
                            if (!reader.Read())
                                return "Error|Database configuration not found.";

                            username = reader["DB_USERNAME"] == DBNull.Value ? string.Empty : reader["DB_USERNAME"].ToString();
                            encryptedPassword = reader["DB_PASSWORD"] == DBNull.Value ? string.Empty : reader["DB_PASSWORD"].ToString();
                        }
                    }

                    if (string.IsNullOrWhiteSpace(username))
                        return "Error|Database Username is missing.";

                    if (string.IsNullOrWhiteSpace(encryptedPassword))
                        return "Error|Database Password is missing.";

                    string password = SecurityHelper.SafeDecrypt(encryptedPassword);

                    if (string.IsNullOrWhiteSpace(password))
                        return "Error|Database Password is missing.";

                    if (string.IsNullOrWhiteSpace(IPAddressId))
                        return "Error|Database Host/IP Address is missing.";

                    if (string.IsNullOrWhiteSpace(port))
                        return "Error|Database Port is missing.";

                    //switch (dbLanguage)
                    //{
                    //    case "1":

                    //        if (string.IsNullOrWhiteSpace(SID))
                    //            return "Error|Database SID/Service Name is missing.";

                    //        string oracleConnectionString = $"Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST={IPAddressId})(PORT={port}))(CONNECT_DATA=(SID={SID})));User Id={username};Password={password};Connection Timeout=10;";

                    //        using (OracleConnection con = new OracleConnection(oracleConnectionString))
                    //        {
                    //            con.Open();

                    //            using (OracleCommand test = new OracleCommand("SELECT 1 FROM DUAL", con))
                    //            {
                    //                test.ExecuteScalar();
                    //            }
                    //            con.Close();
                    //        }

                    //        return "Success|Oracle connection successful.";

                    //    case "2":

                    //        string sqlConnectionString = $"Server={IPAddressId},{port};Database={DatabaseName};User Id={username};Password={password};TrustServerCertificate=True;Connect Timeout=10;";

                    //        using (SqlConnection con = new SqlConnection(sqlConnectionString))
                    //        {
                    //            con.Open();
                    //            con.Close();
                    //        }

                    //        return "Success|SQL Server connection successful.";

                    //    default:
                    //        return "Error|Unsupported Database Language.";
                    //}




                    switch (dbLanguage)
                    {
                        // =================================================
                        // 1 = ORACLE
                        // =================================================

                        case "1":
                            {
                                if (string.IsNullOrWhiteSpace(SID))
                                {
                                    return
                                        "Error|Oracle SID/Service Name is missing.";
                                }

                                string oracleConnectionString =
                                    $"Data Source=(DESCRIPTION=" +
                                    $"(ADDRESS=(PROTOCOL=TCP)" +
                                    $"(HOST={IPAddressId})(PORT={port}))" +
                                    $"(CONNECT_DATA=(SERVICE_NAME={SID})));" +
                                    $"User Id={username};" +
                                    $"Password={password};" +
                                    $"Connection Timeout=10;";

                                using (OracleConnection testConn = new OracleConnection(oracleConnectionString))
                                {
                                    testConn.Open();

                                    using (OracleCommand testCmd = new OracleCommand("SELECT 1 FROM DUAL", testConn))
                                    {
                                        testCmd.ExecuteScalar();
                                    }
                                }

                                return "Success|Oracle connection successful.";
                            }


                        // =================================================
                        // 2 = SQL SERVER
                        // =================================================

                        case "2":
                            {
                                string sqlConnectionString =
                                    $"Server={IPAddressId},{port};" +
                                    $"Database={DatabaseName};" +
                                    $"User Id={username};" +
                                    $"Password={password};" +
                                    $"TrustServerCertificate=True;" +
                                    $"Connect Timeout=10;";

                                using (SqlConnection testConn = new SqlConnection(sqlConnectionString))
                                {
                                    testConn.Open();

                                    using (SqlCommand testCmd = new SqlCommand("SELECT 1", testConn))
                                    {
                                        testCmd.ExecuteScalar();
                                    }
                                }

                                return "Success|SQL Server connection successful.";
                            }


                        // =================================================
                        // 3 = POSTGRESQL
                        // =================================================

                        case "3":
                            {
                                string postgresConnectionString =
                                    $"Host={IPAddressId};" +
                                    $"Port={port};" +
                                    $"Database={DatabaseName};" +
                                    $"Username={username};" +
                                    $"Password={password};" +
                                    $"Command Timeout=10;";

                                using (Npgsql.NpgsqlConnection testConn = new Npgsql.NpgsqlConnection(postgresConnectionString))
                                {
                                    testConn.Open();

                                    using (Npgsql.NpgsqlCommand testCmd = new Npgsql.NpgsqlCommand("SELECT 1", testConn))
                                    {
                                        testCmd.ExecuteScalar();
                                    }
                                }

                                return "Success|PostgreSQL connection successful.";
                            }


                        // =================================================
                        // 4 = MYSQL
                        // =================================================

                        case "4":
                            {
                                string mysqlConnectionString =
                                    $"Server={IPAddressId};" +
                                    $"Port={port};" +
                                    $"Database={DatabaseName};" +
                                    $"Uid={username};" +
                                    $"Pwd={password};" +
                                    $"Connection Timeout=10;" +
                                    $"Default Command Timeout=10;";

                                using (MySql.Data.MySqlClient.MySqlConnection testConn = new MySql.Data.MySqlClient.MySqlConnection(mysqlConnectionString))
                                {
                                    testConn.Open();

                                    using (MySql.Data.MySqlClient.MySqlCommand testCmd = new MySql.Data.MySqlClient.MySqlCommand("SELECT 1", testConn))
                                    {
                                        testCmd.ExecuteScalar();
                                    }
                                }

                                return "Success|MySQL connection successful.";
                            }


                        // =================================================
                        // 5 = MONGODB
                        // =================================================

                        case "5":
                            {

                                string encodedUsername = Uri.EscapeDataString(username);

                                string encodedPassword = Uri.EscapeDataString(password);

                                string mongoConnectionString =
                                    $"mongodb://{encodedUsername}:" +
                                    $"{encodedPassword}@" +
                                    $"{IPAddressId}:{port}/" +
                                    $"{DatabaseName}" +
                                    "?connectTimeoutMS=10000" +
                                    "&serverSelectionTimeoutMS=10000";

                                var mongoSettings = MongoDB.Driver.MongoClientSettings.FromConnectionString(mongoConnectionString);

                                mongoSettings.ServerSelectionTimeout = TimeSpan.FromSeconds(10);

                                mongoSettings.ConnectTimeout = TimeSpan.FromSeconds(10);

                                var mongoClient = new MongoDB.Driver.MongoClient(mongoSettings);

                                mongoClient
                                    .GetDatabase(DatabaseName)
                                    .RunCommandAsync(
                                        new MongoDB.Driver.BsonDocumentCommand<
                                            MongoDB.Bson.BsonDocument>(
                                            new MongoDB.Bson.BsonDocument
                                            {
                                            {
                                                "ping",
                                                1
                                            }
                                            }))
                                    .GetAwaiter()
                                    .GetResult();

                                return "Success|MongoDB connection successful.";
                            }

                        default:
                            return
                                "Error|Unsupported Database Language.";
                    }
                }
            }
            catch (OracleException ex)
            {
                Logger.LogErrorForModel(nameof(TestAPIConnection), nameof(TestAPIConnection), ex);

                string message = ex.Message;

                if (ex.InnerException != null)
                    message += " | Inner Exception: " + ex.InnerException.Message;

                return "Error|" + message;
            }
            catch (SqlException ex)
            {
                Logger.LogErrorForModel(nameof(TestAPIConnection), nameof(TestAPIConnection), ex);

                string message = ex.Message;

                if (ex.InnerException != null)
                    message += " | Inner Exception: " + ex.InnerException.Message;

                return "Error|" + message;
            }

            catch (NpgsqlException ex)
            {
                Logger.LogErrorForModel(nameof(CheckConnection), nameof(CheckConnection), ex);


                string message = ex.Message;

                if (ex.InnerException != null)
                    message += " | Inner Exception: " + ex.InnerException.Message;

                return "Error|" + message;
            }
            catch (MySqlException ex)
            {
                Logger.LogErrorForModel(nameof(CheckConnection), nameof(CheckConnection), ex);

                string message = ex.Message;

                if (ex.InnerException != null)
                    message += " | Inner Exception: " + ex.InnerException.Message;

                return "Error|" + message;
            }
            catch (MongoException ex)
            {
                Logger.LogErrorForModel(nameof(CheckConnection), nameof(CheckConnection), ex);

                string message = ex.Message;

                if (ex.InnerException != null)
                    message += " | Inner Exception: " + ex.InnerException.Message;

                return "Error|" + message;
            }
            catch (Exception ex)
            {
                Logger.LogErrorForModel(nameof(TestAPIConnection), nameof(TestAPIConnection), ex);

                string message = ex.Message;

                if (ex.InnerException != null)
                    message += " | Inner Exception: " + ex.InnerException.Message;

                return "Error|" + message;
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

