using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Models
{



    public partial class Oracle_Employee
    {
        public int EmployeeId { get; set; }
        public string EmployeeCode { get; set; }
        public string EmployeeName { get; set; }
        public string Designation { get; set; }
        public string EmailAddress { get; set; }
        public string Role { get; set; }
        public string ReportingManager { get; set; }
        public string ReportingManagerId { get; set; }
        public string ClientName { get; set; }
        public string Status { get; set; }
        public string DB_LANGUAGE_ID { get; set; }

        public string CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string UpdatedBy { get; set; }
        public DateTime? UpdatedDate { get; set; }

        public string UserName { get; set; }
        public int IsPasswordChanged { get; set; }
    }
}
