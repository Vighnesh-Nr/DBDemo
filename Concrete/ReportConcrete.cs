using Interfaces;

using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Concrete
{
    public class ReportConcrete : IReport
    {


        public DataSet BindGrid( string searchText,string sortColumn, string sortDirection,int start,int pageSize, DateTime? fromDate,DateTime? toDate)
        {
            DataSet ds = new DataSet();

            DataTable gridTable = new DataTable("gridTable");
            DataTable totalsTable = new DataTable("totalsTable");

            string connStr = ConfigurationManager
                .ConnectionStrings["OracleCnnString"]
                .ConnectionString;

            using (OracleConnection conn = new OracleConnection(connStr))
            {
                conn.Open();

                using (OracleCommand cmd = new OracleCommand("SP_DB_QUERY_SUMMARY_REPORT", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.BindByName = true;

                    cmd.Parameters.Add("p_searchtext", OracleDbType.Varchar2).Value =
                        string.IsNullOrWhiteSpace(searchText)
                        ? (object)DBNull.Value
                        : searchText;

                    cmd.Parameters.Add("p_sortcolumn", OracleDbType.Varchar2).Value =
                        string.IsNullOrWhiteSpace(sortColumn)
                        ? (object)DBNull.Value
                        : sortColumn;

                    cmd.Parameters.Add("p_sortdirection", OracleDbType.Varchar2).Value =
                        string.IsNullOrWhiteSpace(sortDirection)
                        ? (object)DBNull.Value
                        : sortDirection.ToUpper();

                    cmd.Parameters.Add("p_startrow", OracleDbType.Int32).Value = start;

                    cmd.Parameters.Add("p_pagesize", OracleDbType.Int32).Value = pageSize;

                    cmd.Parameters.Add("p_fromdate", OracleDbType.Date).Value =
                        fromDate.HasValue ? (object)fromDate.Value : DBNull.Value;

                    cmd.Parameters.Add("p_todate", OracleDbType.Date).Value =
                        toDate.HasValue ? (object)toDate.Value : DBNull.Value;

                    cmd.Parameters.Add("p_result_cursor", OracleDbType.RefCursor)
                        .Direction = ParameterDirection.Output;

                    cmd.Parameters.Add("p_total_cursor", OracleDbType.RefCursor)
                        .Direction = ParameterDirection.Output;

                    cmd.ExecuteNonQuery();

                    // First Cursor
                    OracleRefCursor resultCursor =
                        (OracleRefCursor)cmd.Parameters["p_result_cursor"].Value;

                    using (OracleDataReader dr = resultCursor.GetDataReader())
                    {
                        gridTable.Load(dr);
                    }

                    // Second Cursor
                    OracleRefCursor totalCursor =
                        (OracleRefCursor)cmd.Parameters["p_total_cursor"].Value;

                    using (OracleDataReader dr = totalCursor.GetDataReader())
                    {
                        totalsTable.Load(dr);
                    }
                }
            }

            ds.Tables.Add(gridTable);
            ds.Tables.Add(totalsTable);

            return ds;
        }

   


        public DataSet BindGridDB( string searchText,string sortColumn,string sortDirection, int start, int pageSize)
        {
            DataSet ds = new DataSet();

            DataTable gridTable = new DataTable("gridTable");
            DataTable totalsTable = new DataTable("totalsTable");

            string connStr = ConfigurationManager
                .ConnectionStrings["OracleCnnString"]
                .ConnectionString;

            using (OracleConnection conn = new OracleConnection(connStr))
            {
                conn.Open();

                using (OracleCommand cmd =
                    new OracleCommand("SP_DB_QUERY_SUMMARY_REPORT_BY_DATABASE", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.BindByName = true;

                    cmd.Parameters.Add("p_searchtext", OracleDbType.Varchar2).Value =
                        string.IsNullOrWhiteSpace(searchText)
                        ? (object)DBNull.Value
                        : searchText;

                    cmd.Parameters.Add("p_sortcolumn", OracleDbType.Varchar2).Value =
                        string.IsNullOrWhiteSpace(sortColumn)
                        ? (object)DBNull.Value
                        : sortColumn;

                    cmd.Parameters.Add("p_sortdirection", OracleDbType.Varchar2).Value =
                        string.IsNullOrWhiteSpace(sortDirection)
                        ? (object)DBNull.Value
                        : sortDirection.ToUpper();

                    cmd.Parameters.Add("p_startrow", OracleDbType.Int32).Value =
                        start < 0 ? 0 : start;

                    cmd.Parameters.Add("p_pagesize", OracleDbType.Int32).Value =
                        pageSize <= 0 ? 100 : pageSize;

                    /* Cursor 1 */
                    cmd.Parameters.Add("p_daywise_cursor", OracleDbType.RefCursor)
                        .Direction = ParameterDirection.Output;

                    /* Cursor 2 */
                    cmd.Parameters.Add("p_overall_cursor", OracleDbType.RefCursor)
                        .Direction = ParameterDirection.Output;

                    cmd.ExecuteNonQuery();

                    /* Grid Table */
                    OracleRefCursor daywiseCursor =
                        (OracleRefCursor)cmd.Parameters["p_daywise_cursor"].Value;

                    using (OracleDataReader dr = daywiseCursor.GetDataReader())
                    {
                        gridTable.Load(dr);
                    }

                    /* Totals Table */
                    OracleRefCursor overallCursor =
                        (OracleRefCursor)cmd.Parameters["p_overall_cursor"].Value;

                    using (OracleDataReader dr = overallCursor.GetDataReader())
                    {
                        totalsTable.Load(dr);
                    }
                }
            }

            ds.Tables.Add(gridTable);
            ds.Tables.Add(totalsTable);

            return ds;
        }






    }
}
