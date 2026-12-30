using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Models
{

    public class UniDeskUpdateRequest
    {
        public string id { get; set; }

        public string updated_by { get; set; }

        public string status { get; set; }

        public string assignee { get; set; }

        public string solution { get; set; }

        public string consumer_name { get; set; }
    }

}
