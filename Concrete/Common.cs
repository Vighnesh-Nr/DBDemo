using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Reflection;
using Models;

namespace Concrete
{
    class Common
    {
        SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["SQLCnnString"].ConnectionString);

        public bool LogExceptionDB(string UserID, string PageName, string MethodName, string exMsg, string exstack)
        {
            int result = 0;
            try
            {
                SqlCommand cmd = new SqlCommand();
                con.Open();
                cmd.Connection = con;
                cmd.CommandText = "dbo.SP_ERRLOGEXCEPTION";
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@p_UserID", SqlDbType.VarChar, 50).Value = UserID;
                cmd.Parameters.Add("@p_Err_PageName", SqlDbType.VarChar, 50).Value = PageName;
                cmd.Parameters.Add("@p_Err_MethodName", SqlDbType.VarChar, 50).Value = MethodName;
                cmd.Parameters.Add("@p_Err_exMsg", SqlDbType.VarChar, 50).Value = exMsg;
                cmd.Parameters.Add("@p_Err_exstack", SqlDbType.VarChar, 50).Value = exstack;

                result = cmd.ExecuteNonQuery();

                if (result > 0)
                {
                    return true;
                }
                else
                {
                    return false;
                }
            }
            catch (SqlException sqlEx)
            {
                // Log SQL exceptions
                string controllerName = this.GetType().Name;
                string methodName = MethodBase.GetCurrentMethod().Name;
                Logger.LogErrorForModel(controllerName, methodName, sqlEx);
                return false;
            }
            catch (Exception ex)
            {
                // Log general exceptions
                string controllerName = this.GetType().Name;
                string methodName = MethodBase.GetCurrentMethod().Name;
                Logger.LogErrorForModel(controllerName, methodName, ex);
                throw ex; // Optionally rethrow the exception if you want to propagate it further
            }
        }
    }
}
