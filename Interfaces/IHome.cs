using Models;
using Org.BouncyCastle.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.Helpers;

namespace Interfaces
{
    public interface IHome
    {
        

        Oracle_IPAddress GetIPAddress(string ipAddress, string databaseLanguageId);
     
     
        List<string> GetListOfDatabaseNames(string ipAddressId,string databaseLanguageId, out List<string> errorMessages);
       

        List<string> GetListOfSID(string IPAddressId, string DatabaseName, out List<string> errorMessages);


        string TestAPIConnection(string IPAddressId, string DatabaseName, string SID, string port, string dbLanguage);


        string CheckConnection(string IPAddressId, string DatabaseName, string SID, string dbLanguage);

        List<DatabaseLanguage> GetDatabaseLanguages();



    }
}
