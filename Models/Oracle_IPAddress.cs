using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Models
{
 
   public partial class Oracle_IPAddress
    {
  
        public string IPAddressNo { get; set; }
        public Nullable<int> Status { get; set; }

        public string CreatedBy { get; set; }
        public System.DateTime CreatedDate { get; set; }
        public string UpdatedBy { get; set; }
        public System.DateTime UpdatedDate { get; set; }


        public string PRIMARY_IP { get;  set; }
        public string RM_NAME { get;  set; }


    }
}
