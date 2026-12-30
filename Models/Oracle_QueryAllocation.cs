using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Models
{

    public partial class Oracle_QueryAllocation
    {
        public int Q_ID { get; set; }
        public string EmployeeCode { get; set; }
        public string ReportingManager { get; set; }
        public string Query { get; set; }
        public string Status { get; set; }
        public string IpAddress { get; set; }
        public string DatabaseName { get; set; }
        public string CreatedBy { get; set; }
        public Nullable<System.DateTime> CreatedDate { get; set; }
        public string ApprovedBy { get; set; }
        public Nullable<System.DateTime> ApprovedDate { get; set; }
        public string Remark { get; set; }
        public string Command_Type { get; set; }
        public string TICKETID { get; set; }
        public string SID { get; set; }
        public string PORT { get; set; }
        public string QUERY_REASON { get; set; }
        public string ROLE { get; set; }
        public string DB_LANGUAGE_ID { get; set; }


        public int QueryNo { get; set; }

        public string QueryText { get; set; }

        public string QueryReason { get; set; }

    }
}
