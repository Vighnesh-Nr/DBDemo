using Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Interfaces
{

    public interface IDatabase
    {


        DataTable BindDBDatabaseGridOracle();

        string SaveDBDatabase(int dbId, string dbLanguage, string status, string user, string actionType);

        //-------------------------------------ChnagePassword----------------------------------------


        DataTable BindGrid();

        string SavePassword(string id ,string dbLanguageId, string encodedPassword, string status, string user, string actionType);
        string CheckSRStatus();

        List<DatabaseLanguage> GetDatabaseLanguages();



    }
}
