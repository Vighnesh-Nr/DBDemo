using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Models
{
    public partial class Oracle_LoginModel
    {
        public string UserName { get; set; }
        public string Password { get; set; }
        public string EmployeeCode { get; set; }
        public bool IsAuthenticated { get; set; }
        public string Message { get; set; }
        public string UserID { get; set; }
        public string PasswordUpdatedOn { get; set; }

        public string ErrorMessage { get; set; }
        public string Email { get; set; }
        public string CreatedBy { get; set; }         // CREATEDBY
        public DateTime CreatedOn { get; set; }       // CREATEDON
        public string EmailID { get; set; }           // EMAILID
        public int EmployeeID { get; set; }           // EMPLOYEEID
        public int ID { get; set; }                   // ID

        public string OldPassword { get; set; }       // OLDPASSWORD
        public string OTP { get; set; }                // OTP
        public DateTime OTPTime { get; set; }         // OTPTIME

        public string RoleID { get; set; }            // ROLEID
        public string Status { get; set; }              // STATUS
        public string UpdatedBy { get; set; }         // UPDATEDBY
        public DateTime UpdatedOn { get; set; }

      

        [Required(ErrorMessage = "New Password is required.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters long.")]
        [RegularExpression(@"^(?=.*\d)(?=.*[!@#$%^&*])(?=.*[a-z])(?=.*[A-Z]).{8,}$", ErrorMessage = "Password must contain at least one symbol, one uppercase letter, one lowercase letter, and one number.")]
        public string NewPassword { get; set; }

        [Required(ErrorMessage = "Confirm Password is required.")]
        [Compare("NewPassword", ErrorMessage = "New Password and Confirm Password do not match.")]
        public string ConfirmPassword { get; set; }
        public string ReportingManager { get; set; }
        public string EmployeeName { get; set; }
        public string IsPasswordChanged { get; set; }
        public string Role { get; set; }
        public string DatabaseLanguage { get; set; }
    }
}
