using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Interfaces
{
    public interface IDBManager
    {

        //DataTable GetManagerDataOracle(string employeeCode);

        //DataTable GetManagerAuditOracle(string employeeCode);


        DataTable BindGridOracle( string empCode, string search, string sortColumn, string sortDirection, int start, int pageSize, out int totalRecords, out int filteredRecords);
        DataTable BindAuditOracle(string empCode, string search, string sortColumn, string sortDirection, int start, int pageSize, out int totalRecords, out int filteredRecords);










        string GetQueryTextByIdOracle(int queryId);

      
        int UpdateByQueryOracle(string status, string employeeCode, int queryId);

   
        int RejectByQueryOracle(string status, string employeeCode, int queryId, string remark);


      
        int InsertAuditDataOracle(string UserName, int IPAddressId, string DatabaseName, string QueryText, int q_id, DateTime Date, string IsExecuted, string ChangedThrough);

        string DownloadFileOracle_ForSpool(int fileId);



        string GetFilePathFromFileIdOracle(int fileId);


        int SaveEmailAuditData(string userId, string ipAddressId, string databaseName, string tableName, string queryText, DateTime actionDate, string actionType, string additionalInfo, string errorMessage, int q_id);

        DataTable GetChildQueryHistory(int qid, string searchText, int start, int pageSize, out int totalRecords, out int filteredRecords);
    }
}
