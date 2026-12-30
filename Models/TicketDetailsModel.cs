using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Models
{
    public class TicketDetailsModel
    {
        public int Q_ID { get; set; }
        public string TicketId { get; set; }
        public string EmployeeCode { get; set; }
        public string IPAddress { get; set; }
        public string DatabaseName { get; set; }
        public string Query { get; set; }
        public string CommandType { get; set; }
        public string updated_by { get; set; }
        public string Status { get; set; }
        public string QueryReason { get; set; }
        public string SID { get; set; }
        public string PORT { get; set; }
        public string FileName { get; set; }
        public int Count { get; set; }
        public string APIStatus { get; set; }
        public string Role { get; set; }
        public string DatabaseLanguageName { get; set; }
        public string DB_LANGUAGE_ID { get; set; }

    }
}
