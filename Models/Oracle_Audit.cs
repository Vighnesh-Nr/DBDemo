using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Models
{
  

    public partial class Oracle_Audit
    {
        public int id { get; set; }
        public string UserName { get; set; }
        public string IPAddress { get; set; }
        public string DBName { get; set; }
        public string TableName { get; set; }
        public string QueryText { get; set; }
        public System.DateTime Date { get; set; }
        public string IsExecuted { get; set; }
        public string ChangedThrough { get; set; }
        public Nullable<int> AffectedRows { get; set; }
    }

}
