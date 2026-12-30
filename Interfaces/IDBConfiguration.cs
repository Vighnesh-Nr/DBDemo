using Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Interfaces
{
    public interface IDBConfiguration
    {


        DataTable BindGridOracle(string ipAddress,string dbName,string empCode, string databaseLanguage, string search,string sortColumn,string sortDirection,int start,int pageSize,out int totalRecords,out int filteredRecords);
        DataTable BindAuditOracle(string ipAddress,string dbName,string empCode, string databaseLanguage, string search,string sortColumn,string sortDirection,int start,int pageSize,out int totalRecords,out int filteredRecords);

        DataTable BindQuery_History(string empCode,string search,string sortColumn,string sortDirection,int start,int pageSize,out int totalRecords,out int filteredRecords);


        DataTable GetChildQueryHistory( int qid, string searchText,int start, int pageSize, out int totalRecords,out int filteredRecords);

        DataTable BindQuery_History_admin(string search, string searchType, string searchValue, string sortColumn, string sortDirection, int start, int pageSize, DateTime? fromDate, DateTime? toDate, out int totalRecords, out int filteredRecords);
     
        //int InsertQueryOracle(
        //    string IPAddressId,
        //    string DatabaseName,
        //    string EmployeeCode,
        //    string DB_LANGUAGE_ID,
        //    string Status,
        //    string QueryText,
        //    string Command_Type,
        //    string queryreason,
        //    string TicketInput,
        //    string SID);



        int InsertQueryOracle( string IPAddressId,string DatabaseName, string EmployeeCode, string DB_LANGUAGE_ID, string Status, List<Oracle_QueryAllocation> queryList, string Command_Type, string TicketInput, string SID);


        DataTable Bindexpoert(DateTime? fromDate, DateTime? toDate);

        DataTable GetLogFiles(DateTime? fromDate, DateTime? toDate);




        //  DataTable BindGridOracle(string IPAddressId, string DatabaseName, string EmployeeCode);

        // DataTable BindAuditOracle(string IPAddressId, string DatabaseName, string EmployeeCode);

        //  DataTable BindQuery_History(string EmployeeCode);

        Oracle_Employee GetEmployee(string employeeCode);

        List<DatabaseLanguage> GetDatabaseLanguages();
        TicketDetailsModel GetTicketDetailsByTicketId(string ticketId);


        DataTable GetDataByQueryOracle(string IPAddressId, string DatabaseName , string SID ,int queryId, string QueryText);

       
        int InsertUpdateByQueryOracle(string IPAddressId, string DatabaseName, string SID,string QueryText,  int queryId,string TICKETID);

     
        int QueryAllocationOracle(string status, int queryId);
        int QueryAllocationOracle(string status, int queryId,string ErrorMessage);
        int QueryAllocationRemark(string status, int queryId,string ErrorMessage , string Remark);




        int deleteRowData(string Status, int queryId, string reason, string Employeecode);

        int InsertAuditDataOracle(string UserName , string ExecutedBy, string IPAddressId, string DatabaseName, int q_id, string QueryText, DateTime Date, string IsExecuted, string ChangedThrough);

     

        int InsertAuditRejectDataOracle(string UserName, string IPAddressId, string DatabaseName, string queryId, string QueryText, DateTime Date, string IsExecuted, string ChangedThrough);

      //  int InsertAuditDataOracle(string UserName, string IPAddressId, string DatabaseName, int queryId, string ErrorMessage, string QueryText, DateTime Date, string IsExecuted, string ChangedThrough);


        int InsertAudit_errorDataOracle(string UserName, string ExecutedBy, string IPAddressId, string DatabaseName, int queryId, string ErrorMessage, string QueryText, DateTime Date, string IsExecuted, string ChangedThrough);


        int InsertAuditFileDataOracle(string UserName, string IPAddressId, string DatabaseName, string TableName, string QueryText, DateTime Date, string IsExecuted, string ChangedThrough);
       
       
      //int InsertAuditDataOracle(string UserName, int IPAddressId, string DatabaseName, string TableName, string ErrorMessage,string QueryText, DateTime Date, string IsExecuted, string ChangedThrough);
      int InsertAuditFileDataOracle(string UserName, string IPAddressId, string DatabaseName, string TableName, string ErrorMessage, string filename, DateTime Date, string IsExecuted, string ChangedThrough);


        int UploadFileOracle(string employeeCode, string fileName, string filePath, string fileType, string uploadedBy, string reportingManager, string query, string status, string IPAddress,
                string databaseName, string createdBy, string queryType, string queryreason,string SID);

        int RejectUploadFileOracle(string employeeCode, string fileName, string filePath, string fileType, string uploadedBy, string reportingManager, string query, string status, string IPAddress,
           string databaseName, string createdBy, string queryId, string FILEID, string queryType,string queryreason);


     
        string GetFilePathFromFileIdOracle(int fileId);
      
        string DownloadFileOracle_ForSpool(int fileId);
        string QUERY_BACKUPOracle_ForSpool(int fileId);


        int SaveEmailAuditData(string userId, string ipAddressId, string databaseName, string tableName, string queryText, DateTime actionDate, string actionType, string additionalInfo, string errorMessage, int q_id);



        int DataBackupOracle(int queryId, string TICKETID, string IPAddressId, string DatabaseName, string query, string oldDataString, string Command_Type);


        int InsertQueryOracleAPI(string ipAddress, string databaseName, string sid, string port, string EmployeeCode, string Updated_By, string Status, string queryText, string FileName, string queryType, string queryreason, string ticketId, string Role);




        bool IsTicketExists(string ticketId);


        TicketDetailsModel GetTicketStatus(string ticketId);


        int UpdateTicketStatus(string ticketId, string status, string rejectReason);

        int UpdateTicketQuery(string ticketId, string queryText, string fileName, string updatedBy);


        //New for Query History
        //DataTable GetQueryDetailsOracle(long queryId,string employeeCode);

    }
}
