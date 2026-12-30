using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Interfaces
{
    public interface IReport
    {
        //DataTable BindGridPostgres(string search, string sortColumn, string sortDirection, int start, int pageSize, DateTime? fromDate, DateTime? toDate, out int totalRecords, out int filteredRecords);




        DataSet BindGrid( string searchText,  string sortColumn, string sortDirection, int start, int pageSize, DateTime? fromDate, DateTime? toDate );


        DataSet BindGridDB(string searchText,string sortColumn,string sortDirection, int start,int pageSize);







    }
}
