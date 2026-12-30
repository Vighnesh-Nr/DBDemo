using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Models
{
    public  class DBAddress
    {
        

        public int? DBAddressId { get; set; }
        public int dbusernameId { get; set; }
        public string DBAddressName { get; set; }
        public string SID { get; set; }
        public Nullable<int> IPAddressId { get; set; }


        public string InstanceName { get; set; }

        public string AuthenticationDatabase { get; set; }

        public int id { get; set; }
        public int sid { get; set; }
        public string port { get; set; }
        public string Database { get; set; }


        public string IPaddress { get; set; }

        public string ReportingManager { get; set; }



    }
}
