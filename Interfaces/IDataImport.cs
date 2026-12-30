using Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Interfaces
{

     public interface IDataImport
    {

        DataTable BindGridOracle(string search, string sortColumn, string sortDirection, int start, int pageSize, out int totalRecords, out int filteredRecords);

        int SaveData(MasterDatabase Database);

        int UpdateData(MasterDatabase Database);




        MasterDatabase CheckConnectionData(int masterId);

        int SaveBulkFileHistory(string fileName, string successFilePath, string AdminUsername, int DatabaseId, string dbLanguage);







    }
}
