using System;
using System.ComponentModel.DataAnnotations;

namespace Models
{
    public class MasterDatabase
    {
        public int MasterId { get; set; }

        [Required(ErrorMessage = "Database Language is required.")]
        [StringLength(20)]
        public string DBLanguage { get; set; }

        [Required(ErrorMessage = "IP Address is required.")]
        public string IpAddressId { get; set; }

        [Required(ErrorMessage = "Database Name is required.")]
        [StringLength(100)]
        public string DatabaseName { get; set; }

        [Required(ErrorMessage = "Database Username is required.")]
        [StringLength(100)]
        public string DatabaseUsername { get; set; }

        [Required(ErrorMessage = "Database Password is required.")]
        [DataType(DataType.Password)]
        public string DatabasePassword { get; set; }

        // Oracle Only
        public string SID { get; set; }

        public string ServiceName { get; set; }

        [Required(ErrorMessage = "Port is required.")]
        [StringLength(10)]
        public string Port { get; set; }

        public string Status { get; set; }

        public string InstanceName { get; set; }

        // MongoDB Only
        public string AuthenticationDatabase { get; set; }

        public bool IsActive { get; set; } = true;

        public string CreatedBy { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        public string UpdatedBy { get; set; }

        public DateTime? UpdatedDate { get; set; }

        public string ActionType { get; set; }
        public string Message { get; set; }



    }
}