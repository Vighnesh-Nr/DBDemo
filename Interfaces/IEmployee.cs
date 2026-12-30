using Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Interfaces
{
    public interface IEmployee
    {




        DataTable BindGrid();

        string SaveEmployee( string employeeId,string employeeCode,string employeeName,string emailId,string role, string dbLanguageId,  string status, string user,string actionType);

        List<DatabaseLanguage> GetDatabaseLanguages();


    }
}
