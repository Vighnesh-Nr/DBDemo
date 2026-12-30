using Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Interfaces
{
    public interface IDatabaseConcrete
    {
        MasterDatabase GetIPAddress(string ip);

    
        List<string> GetDatabaseNames(string ip);
        List<string> GetInstances(string ip, string db);

        //string TestConnection(...);

        //string CreateConnection(...);
    }
}
