
using Interfaces;
using Models;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Common;
using System.Data.SqlClient;
using System.DirectoryServices;
using System.Linq;
using System.Net.Mail;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.UI.WebControls;
using System.Reflection;
using System.Data.Odbc;
using System.Diagnostics;
using System.IdentityModel.Services;

namespace Concrete
{
    public class LoginConcrete : ILogin
    {


        public Oracle_LoginModel ValidateUserOracle(Oracle_LoginModel Oracle_LoginModel)
        {
            var get_user = new Oracle_LoginModel();

            try
            {
                string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

                using (var conn = new OracleConnection(connectionString))
                {
                    conn.Open();

                    using (var cmd = new OracleCommand("GetUserRole_login", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        // IN Parameter
                        cmd.Parameters.Add("p_employeeid", OracleDbType.Varchar2).Value =
                            Oracle_LoginModel.UserName.Trim();

                        // OUT Cursor
                        cmd.Parameters.Add("o_cursor", OracleDbType.RefCursor)
                            .Direction = ParameterDirection.Output;

                        // OUT Message
                        cmd.Parameters.Add("p_message", OracleDbType.Varchar2, 500)
                            .Direction = ParameterDirection.Output;

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                get_user.DatabaseLanguage = reader["DB_LANGUAGE_ID"].ToString();
                                get_user.EmployeeCode = reader["EMPLOYEECODE"].ToString();
                                get_user.EmployeeName = reader["EMPLOYEENAME"].ToString();
                                get_user.EmailID = reader["EMAILID"].ToString();
                                get_user.Role = reader["ROLE"].ToString();
                                get_user.Status = reader["STATUS"].ToString();
                            }
                        }

                        // Read Output Message
                      
                        string message = Convert.ToString(cmd.Parameters["p_message"].Value);

                        if (!string.Equals(message, "SUCCESS", StringComparison.OrdinalIgnoreCase))
                        {
                            get_user.ErrorMessage = message;
                        }
                        else
                        {
                            get_user.ErrorMessage = message;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                get_user.ErrorMessage = ex.Message;
            }

            return get_user;
        }


    }
}
