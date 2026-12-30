using Concrete;
using Interfaces;
using System;
using System.IO; 
using System.Web;
using System.Web.Http;
using System.Web.Services.Description;
using System.Security.Cryptography;
using System.Text;
using System.Net;
using System.Configuration;
using Models;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.RegularExpressions;
using Oracle.ManagedDataAccess.Client;
//using System.Web.Mvc;



namespace ClaimsLive.Controllers
{
    [RoutePrefix("api/dbupdate")]
    public class TicketsApiController : ApiController
    {
        private IDBConfiguration _IDBConfig = new DBConfigurationConcrete();







        //08-06-2026

        //[HttpPost]
        //[Route("createJSON")]
        //public IHttpActionResult CreateTicket(TicketDetailsModel model)
        //{
        //    try
        //    {


        //        var request = HttpContext.Current.Request;

        //        string apiKey = request.Headers["x-api-key"];

        //        string encryptedStoredKey = ConfigurationManager.AppSettings["ApiDBKey"];

        //        if (apiKey != encryptedStoredKey)
        //        {
        //            return Content(
        //                HttpStatusCode.Unauthorized,
        //                new
        //                {
        //                    Status = "Failed",
        //                    StatusCode = 401,
        //                    errorMessage = "Invalid API Key"
        //                });
        //        }

        //        if (model == null)
        //        {
        //            return Content(
        //                HttpStatusCode.BadRequest,
        //                new
        //                {
        //                    Status = "Failed",
        //                    StatusCode = 400,
        //                    errorMessage = "Request body required"
        //                });
        //        }

        //        if (string.IsNullOrEmpty(model.TicketId))
        //        {
        //            return Content(
        //                HttpStatusCode.BadRequest,
        //                new
        //                {
        //                    Status = "Failed",
        //                    StatusCode = 400,
        //                    errorMessage = "Ticket ID required"
        //                });
        //        }

        //        if (string.IsNullOrEmpty(model.EmployeeCode))
        //        {
        //            return Content(
        //                HttpStatusCode.BadRequest,
        //                new
        //                {
        //                    Status = "Failed",
        //                    StatusCode = 400,
        //                    errorMessage = "Employee Code required"
        //                });
        //        }

        //        if (string.IsNullOrEmpty(model.IPAddress))
        //        {
        //            return Content(
        //                HttpStatusCode.BadRequest,
        //                new
        //                {
        //                    Status = "Failed",
        //                    StatusCode = 400,
        //                    errorMessage = "IP Address required"
        //                });
        //        }

        //        if (string.IsNullOrEmpty(model.DatabaseName))
        //        {
        //            return Content(
        //                HttpStatusCode.BadRequest,
        //                new
        //                {
        //                    Status = "Failed",
        //                    StatusCode = 400,
        //                    errorMessage = "Database Name required"
        //                });
        //        }
        //        if (string.IsNullOrEmpty(model.updated_by))
        //        {
        //            return Content(
        //                HttpStatusCode.BadRequest,
        //                new
        //                {
        //                    Status = "Failed",
        //                    StatusCode = 400,
        //                    errorMessage = "Executed Name required"
        //                });
        //        }

        //        string updated_by = model.updated_by;

        //        string IPAddress = "";
        //        string SID = "";
        //        string PORT = "";

        //        if (!string.IsNullOrEmpty(model.IPAddress))
        //        {
        //            string[] dbParts = model.IPAddress.Split('|');

        //            if (dbParts.Length == 3)
        //            {
        //                IPAddress = dbParts[0].Trim();
        //                PORT = dbParts[1].Trim();

        //                SID = dbParts[2].Trim();
        //            }
        //            else
        //            {
        //                return Content(
        //                    HttpStatusCode.BadRequest,
        //                    new
        //                    {
        //                        Status = "Failed",
        //                        StatusCode = 400,
        //                        ErrorMessage = "IPAddress format should be IPAddress,SID,PORT"
        //                    });
        //            }
        //        }


        //        if (string.IsNullOrEmpty(model.CommandType))
        //        {
        //            return Content(
        //                HttpStatusCode.BadRequest,
        //                new
        //                {
        //                    Status = "Failed",
        //                    StatusCode = 400,
        //                    errorMessage = "Command Type required"
        //                });
        //        }

        //        if (string.IsNullOrEmpty(model.QueryReason))
        //        {
        //            return Content(
        //                HttpStatusCode.BadRequest,
        //                new
        //                {
        //                    Status = "Failed",
        //                    StatusCode = 400,
        //                    errorMessage = "Query Reason required"
        //                });
        //        }

        //        bool ticketExists = _IDBConfig.IsTicketExists(model.TicketId);

        //        if (ticketExists)
        //        {
        //            return Content(
        //                HttpStatusCode.Conflict,
        //                new
        //                {
        //                    Status = "Failed",
        //                    StatusCode = 409,
        //                    errorMessage = "Ticket already exists",
        //                    ticketId = model.TicketId
        //                });
        //        }









        //        int result = _IDBConfig.InsertQueryOracleAPI(
        //           IPAddress,
        //            model.DatabaseName,
        //            SID,
        //            PORT,
        //            model.EmployeeCode,
        //            updated_by,
        //            "P",
        //            Query,
        //            model.CommandType,
        //            model.QueryReason,
        //            model.TicketId);

        //        return Ok(new
        //        {
        //            Status = "Success",
        //            StatusCode = 200,
        //            ticketId = model.TicketId,
        //            message = "Ticket received successfully"
        //        });
        //    }
        //    catch (Exception ex)
        //    {
        //        return Content(
        //            HttpStatusCode.InternalServerError,
        //            new
        //            {
        //                Status = "Error",
        //                StatusCode = 500,
        //                errorMessage = ex.Message
        //            });
        //    }
        //}



        //11-06-2025


        //[HttpPost]
        //[Route("createJSON")]
        //public IHttpActionResult CreateTicket(TicketDetailsModel model)
        //{
        //    try
        //    {


        //        var request = HttpContext.Current.Request;

        //        string apiKey = request.Headers["x-api-key"];

        //        string encryptedStoredKey = ConfigurationManager.AppSettings["ApiDBKey"];

        //        if (apiKey != encryptedStoredKey)
        //        {
        //            return Content(
        //                HttpStatusCode.Unauthorized,
        //                new
        //                {
        //                    Status = "Failed",
        //                    StatusCode = 401,
        //                    errorMessage = "Invalid API Key"
        //                });
        //        }

        //        if (model == null)
        //        {
        //            return Content(
        //                HttpStatusCode.BadRequest,
        //                new
        //                {
        //                    Status = "Failed",
        //                    StatusCode = 400,
        //                    errorMessage = "Request body required"
        //                });
        //        }

        //        if (string.IsNullOrEmpty(model.TicketId))
        //        {
        //            return Content(
        //                HttpStatusCode.BadRequest,
        //                new
        //                {
        //                    Status = "Failed",
        //                    StatusCode = 400,
        //                    errorMessage = "Ticket ID required"
        //                });
        //        }

        //        if (string.IsNullOrEmpty(model.EmployeeCode))
        //        {
        //            return Content(
        //                HttpStatusCode.BadRequest,
        //                new
        //                {
        //                    Status = "Failed",
        //                    StatusCode = 400,
        //                    errorMessage = "Employee Code required"
        //                });
        //        }


        //        if (string.IsNullOrEmpty(model.updated_by))
        //        {
        //            return Content(
        //                HttpStatusCode.BadRequest,
        //                new
        //                {
        //                    Status = "Failed",
        //                    StatusCode = 400,
        //                    errorMessage = "Updated By required"
        //                });
        //        }



        //        if (string.IsNullOrEmpty(model.IPAddress))
        //        {
        //            return Content(
        //                HttpStatusCode.BadRequest,
        //                new
        //                {
        //                    Status = "Failed",
        //                    StatusCode = 400,
        //                    errorMessage = "IP Address required"
        //                });
        //        }



        //        string IP = "";
        //        string SID = "";
        //        string PORT = "";

        //        if (!string.IsNullOrEmpty(model.IPAddress))
        //        {
        //            string[] dbParts = model.IPAddress.Split('|');

        //            if (dbParts.Length == 3)
        //            {
        //                IP = dbParts[0].Trim();
        //                PORT = dbParts[1].Trim();
        //                SID = dbParts[2].Trim();

        //            }
        //            else
        //            {
        //                return Content(
        //                    HttpStatusCode.BadRequest,
        //                    new
        //                    {
        //                        Status = "Failed",
        //                        StatusCode = 400,
        //                        ErrorMessage = "IPAddress format should be IPAddress|PORTNO|SID"
        //                    });
        //            }
        //        }

        //        if (string.IsNullOrEmpty(model.DatabaseName))
        //        {
        //            return Content(
        //                HttpStatusCode.BadRequest,
        //                new
        //                {
        //                    Status = "Failed",
        //                    StatusCode = 400,
        //                    errorMessage = "Database Name required"
        //                });
        //        }


        //        if (string.IsNullOrEmpty(model.CommandType))
        //        {
        //            return Content(
        //                HttpStatusCode.BadRequest,
        //                new
        //                {
        //                    Status = "Failed",
        //                    StatusCode = 400,
        //                    errorMessage = "Command Type required"
        //                });
        //        }

        //        if (string.IsNullOrEmpty(model.QueryReason))
        //        {
        //            return Content(
        //                HttpStatusCode.BadRequest,
        //                new
        //                {
        //                    Status = "Failed",
        //                    StatusCode = 400,
        //                    errorMessage = "Query Reason required"
        //                });
        //        }


        //        if (string.IsNullOrEmpty(model.Role) || string.IsNullOrWhiteSpace(model.Role))
        //        //  if(string.IsNullOrWhiteSpace(model.Role) || model.Role.Trim().Equals("null", StringComparison.OrdinalIgnoreCase))
        //        {
        //            return Content(
        //                HttpStatusCode.BadRequest,
        //                new
        //                {
        //                    Status = "Failed",
        //                    StatusCode = 400,
        //                    errorMessage = "Role required"
        //                });
        //        }



        //        var ticketInfo = _IDBConfig.GetTicketStatus(model.TicketId);

        //        if (ticketInfo.Count > 0)
        //        {
        //            if (ticketInfo.APIStatus == "P")
        //            {
        //                return Ok(new
        //                {
        //                    Status = "Success",
        //                    StatusCode = 200,
        //                    ticketId = model.TicketId,
        //                    message = "Ticket already exists and is pending execution."
        //                });
        //            }

        //            return Content(
        //                HttpStatusCode.Conflict,
        //                new
        //                {
        //                    Status = "Failed",
        //                    StatusCode = 409,
        //                    ticketId = model.TicketId,
        //                    errorMessage = "Ticket already processed",

        //                });
        //        }



        //        //string queryText = "INSERT INTO AXUPHUBUSR.customers VALUES (1, 'Rahul Sharma', 'rahul@gmail.com', '9876543210', SYSDATE);" +
        //        //    "INSERT INTO AXUPHUBUSR.customers VALUES (2, 'Anita Verma', 'anita@gmail.com', '9876543211', SYSDATE);" +
        //        //    "INSERT INTO AXUPHUBUSR.products VALUES (1, 'Laptop', 50000, 10, SYSDATE);" +
        //        //    "INSERT INTO AXUPHUBUSR.products VALUES (2, 'Mobile', 20000, 20, SYSDATE);" +
        //        //    "INSERT INTO AXUPHUBUSR.orders VALUES (101, 1, SYSDATE, 70000);" +
        //        //    "INSERT INTO AXUPHUBUSR.orders VALUES (102, 2, SYSDATE, 20000);" +
        //        //    "INSERT INTO AXUPHUBUSR.order_items VALUES (1, 101, 1, 1, 50000);" +
        //        //    "INSERT INTO AXUPHUBUSR.order_items VALUES (2, 101, 2, 1, 20000);" +
        //        //    "INSERT INTO AXUPHUBUSR.order_items VALUES (3, 102, 2, 1, 20000);";


        //        //string FileName = "DEMO.txt";




        //        string queryText = "";


        //        string FileName = "";







        //        using (HttpClient client = new HttpClient())
        //        {
        //            client.DefaultRequestHeaders.Add("client-channel-name", "db-update-client");

        //            client.DefaultRequestHeaders.Add("secret-PSK-key", "secret-key");

        //            client.DefaultRequestHeaders.Add("user-channel", "UNIDESK.UNIDESK");

        //            client.DefaultRequestHeaders.Add("requestID", "101");

        //            client.DefaultRequestHeaders.Add("module-name", "Flow");

        //            string url = "http://unideskuat4.axisb.com:8180/UnideskAPI/unidesk-flow/wenc/user/GetAttachment/" + model.TicketId;


        //            HttpResponseMessage response = client.GetAsync(url).Result;

        //            if (!response.IsSuccessStatusCode)
        //            {
        //                return Content(
        //                    HttpStatusCode.BadRequest,
        //                    new
        //                    {
        //                        Status = "Failed",
        //                        StatusCode = 400,
        //                        ErrorMessage = "Unable to fetch attachment from UniDesk"
        //                    });


        //                //return Content(
        //                //        HttpStatusCode.InternalServerError,
        //                //        new
        //                //        {
        //                //            Status = "Failed",
        //                //            StatusCode = 500,
        //                //            ErrorMessage = "Unable to fetch attachment from UniDesk"
        //                //        });
        //            }

        //            string json = response.Content.ReadAsStringAsync().Result;

        //            AttachmentResponse attachmentResponse = JsonConvert.DeserializeObject<AttachmentResponse>(json);


        //            if (attachmentResponse == null ||
        //                attachmentResponse.Attachments == null ||
        //                attachmentResponse.Attachments.Count == 0)
        //            {
        //                return Content(
        //                    HttpStatusCode.BadRequest,
        //                    new
        //                    {
        //                        Status = "Failed",
        //                        StatusCode = 400,
        //                        ErrorMessage = "No attachment found for ticket"
        //                    });
        //            }

        //            string base64Content = attachmentResponse.Attachments[0].byte_content;


        //            try
        //            {
        //                byte[] fileBytes = Convert.FromBase64String(base64Content);

        //                queryText = Encoding.UTF8.GetString(fileBytes);
        //            }
        //            catch (Exception ex)
        //            {
        //                return Content(
        //                   HttpStatusCode.BadRequest,
        //                   new
        //                   {
        //                       Status = "Failed",
        //                       StatusCode = 400,
        //                       ErrorMessage = "Invalid attachment content",
        //                       Error = ex.Message

        //                   });
        //            }


        //            if (string.IsNullOrWhiteSpace(queryText))
        //            {
        //                return Content(
        //                    HttpStatusCode.BadRequest,
        //                    new
        //                    {
        //                        Status = "Failed",
        //                        StatusCode = 400,
        //                        ErrorMessage = "Attachment file is empty"
        //                    });
        //            }

        //            FileName = attachmentResponse.Attachments[0].attachment_name;

        //            if (!FileName.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
        //            {
        //                return Content(
        //                    HttpStatusCode.BadRequest,
        //                    new
        //                    {
        //                        Status = "Failed",
        //                        StatusCode = 400,
        //                        ErrorMessage = "Only .txt files are allowed"
        //                    });
        //            }

        //        }



        //        int result = _IDBConfig.InsertQueryOracleAPI(
        //            IP,
        //            model.DatabaseName,
        //            SID,
        //            PORT,
        //            model.EmployeeCode,
        //            model.updated_by,
        //            "P",
        //            queryText,
        //            FileName,
        //            model.CommandType,
        //            model.QueryReason,
        //            model.TicketId,
        //            model.Role);

        //        if (result <= 0)
        //        {
        //            return Content(
        //                HttpStatusCode.InternalServerError,
        //                new
        //                {
        //                    Status = "Failed",
        //                    StatusCode = 500,
        //                    ErrorMessage = "Failed to create ticket in DBUpdatePortal"
        //                });
        //        }

        //        return Ok(new
        //        {
        //            Status = "Success",
        //            StatusCode = 200,
        //            ticketId = model.TicketId,
        //            message = "Ticket received successfully"
        //        });
        //    }
        //    catch (Exception ex)
        //    {
        //        return Content(
        //            HttpStatusCode.InternalServerError,
        //            new
        //            {
        //                Status = "Error",
        //                StatusCode = 500,
        //                errorMessage = ex.Message
        //            });
        //    }
        //}

        //17-06-2026


        [HttpPost]
        [Route("createJSON")]
        public IHttpActionResult CreateTicket(TicketDetailsModel model)
        {
            try
            {


                var request = HttpContext.Current.Request;

                string apiKey = request.Headers["x-api-key"];

                string encryptedStoredKey = ConfigurationManager.AppSettings["ApiDBKey"];

                if (apiKey != encryptedStoredKey)
                {
                    return Content(
                        HttpStatusCode.Unauthorized,
                        new
                        {
                            Status = "Failed",
                            StatusCode = 401,
                            errorMessage = "Invalid API Key"
                        });
                }

                if (model == null)
                {
                    return Content(
                        HttpStatusCode.BadRequest,
                        new
                        {
                            Status = "Failed",
                            StatusCode = 400,
                            errorMessage = "Request body required"
                        });
                }

                if (string.IsNullOrEmpty(model.TicketId))
                {
                    return Content(
                        HttpStatusCode.BadRequest,
                        new
                        {
                            Status = "Failed",
                            StatusCode = 400,
                            errorMessage = "Ticket ID required"
                        });
                }

                if (string.IsNullOrEmpty(model.EmployeeCode))
                {
                    return Content(
                        HttpStatusCode.BadRequest,
                        new
                        {
                            Status = "Failed",
                            StatusCode = 400,
                            errorMessage = "Employee Code required"
                        });
                }


                if (string.IsNullOrEmpty(model.updated_by))
                {
                    return Content(
                        HttpStatusCode.BadRequest,
                        new
                        {
                            Status = "Failed",
                            StatusCode = 400,
                            errorMessage = "Updated By required"
                        });
                }



                if (string.IsNullOrEmpty(model.IPAddress))
                {
                    return Content(
                        HttpStatusCode.BadRequest,
                        new
                        {
                            Status = "Failed",
                            StatusCode = 400,
                            errorMessage = "IP Address required"
                        });
                }



                string IP = "";
                string SID = "";
                string PORT = "";

                if (!string.IsNullOrEmpty(model.IPAddress))
                {
                    string[] dbParts = model.IPAddress.Split('|');

                    if (dbParts.Length == 3)
                    {
                        IP = dbParts[0].Trim();
                        PORT = dbParts[1].Trim();
                        SID = dbParts[2].Trim();

                    }
                    else
                    {
                        return Content(
                            HttpStatusCode.BadRequest,
                            new
                            {
                                Status = "Failed",
                                StatusCode = 400,
                                ErrorMessage = "IPAddress format should be IPAddress|PORTNO|SID"
                            });
                    }
                }

                if (string.IsNullOrEmpty(model.DatabaseName))
                {
                    return Content(
                        HttpStatusCode.BadRequest,
                        new
                        {
                            Status = "Failed",
                            StatusCode = 400,
                            errorMessage = "Database Name required"
                        });
                }


                if (string.IsNullOrEmpty(model.CommandType))
                {
                    return Content(
                        HttpStatusCode.BadRequest,
                        new
                        {
                            Status = "Failed",
                            StatusCode = 400,
                            errorMessage = "Command Type required"
                        });
                }

                if (string.IsNullOrEmpty(model.QueryReason))
                {
                    return Content(
                        HttpStatusCode.BadRequest,
                        new
                        {
                            Status = "Failed",
                            StatusCode = 400,
                            errorMessage = "Query Reason required"
                        });
                }


                if (string.IsNullOrEmpty(model.Role) || string.IsNullOrWhiteSpace(model.Role))
                {
                    return Content(
                        HttpStatusCode.BadRequest,
                        new
                        {
                            Status = "Failed",
                            StatusCode = 400,
                            errorMessage = "Role required"
                        });
                }


                string queryText = "";

                string FileName = "";


                using (HttpClient client = new HttpClient())
                {
                    client.DefaultRequestHeaders.Add("client-channel-name", "db-update-client");

                    client.DefaultRequestHeaders.Add("secret-PSK-key", "secret-key");

                    client.DefaultRequestHeaders.Add("user-channel", "UNIDESK.UNIDESK");

                    client.DefaultRequestHeaders.Add("requestID", "101");

                    client.DefaultRequestHeaders.Add("module-name", "Flow");

                    //string url = "***" + model.TicketId;



                   // string url = "http://unideskuat4.axisb.com:8180/UnideskAPI/unidesk-flow/wenc/user/GetAttachment/" + model.TicketId;


                    string url = "https://unideskuat8.axisb.com/UnideskAPI/unidesk-flow/wenc/user/get-attachment/" + model.TicketId;





                    HttpResponseMessage response = client.GetAsync(url).Result;

                    if (!response.IsSuccessStatusCode)
                    {
                        return Content(
                            HttpStatusCode.BadRequest,
                            new
                            {
                                Status = "Failed",
                                StatusCode = 400,
                                ErrorMessage = "Unable to fetch attachment from UniDesk"
                            });
                    }

                    string json = response.Content.ReadAsStringAsync().Result;

                    AttachmentResponse attachmentResponse = JsonConvert.DeserializeObject<AttachmentResponse>(json);

                    if (attachmentResponse == null || attachmentResponse.Attachments == null || attachmentResponse.Attachments.Count == 0)
                    {
                        return Content(
                            HttpStatusCode.BadRequest,
                            new
                            {
                                Status = "Failed",
                                StatusCode = 400,
                                ErrorMessage = "No attachment found for ticket"
                            });
                    }


                    List<AttachmentDetails> txtFiles = new List<AttachmentDetails>();

                    foreach (var file in attachmentResponse.Attachments)
                    {
                        if (!string.IsNullOrWhiteSpace(file.attachment_name) &&
                            file.attachment_name.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
                        {
                            txtFiles.Add(file);
                        }
                    }

                    if (txtFiles.Count == 0)
                    {
                        return Content(
                            HttpStatusCode.BadRequest,
                            new
                            {
                                Status = "Failed",
                                StatusCode = 400,
                                ErrorMessage = "No .txt file found in attachments"
                            });
                    }

                    if (txtFiles.Count > 1)
                    {
                        return Content(
                            HttpStatusCode.BadRequest,
                            new
                            {
                                Status = "Failed",
                                StatusCode = 400,
                                ErrorMessage = "Multiple .txt files found. Only one .txt file is allowed"
                            });
                    }

                    AttachmentDetails txtFile = txtFiles[0];


                    string base64Content = txtFile.byte_content;
                    FileName = txtFile.attachment_name;

                    try
                    {
                        byte[] fileBytes = Convert.FromBase64String(base64Content);

                        queryText = Encoding.UTF8.GetString(fileBytes);
                    }
                    catch (Exception ex)
                    {
                        return Content(
                           HttpStatusCode.BadRequest,
                           new
                           {
                               Status = "Failed",
                               StatusCode = 400,
                               ErrorMessage = "Invalid attachment content",
                               Error = ex.Message

                           });
                    }


                    if (string.IsNullOrWhiteSpace(queryText))
                    {
                        return Content(
                            HttpStatusCode.BadRequest,
                            new
                            {
                                Status = "Failed",
                                StatusCode = 400,
                                ErrorMessage = "Attachment file is empty"
                            });
                    }
                }
           



                var ticketInfo = _IDBConfig.GetTicketStatus(model.TicketId);

                if (ticketInfo.Count > 0)
                {
                    if (ticketInfo.APIStatus == "P")
                    {


                        if (ContainsMaliciousInput(model.TicketId) ||
                              ContainsMaliciousInput(queryText) ||
                              ContainsMaliciousInput(FileName) ||
                              ContainsMaliciousInput(model.updated_by))
                        {
                            return Content(
                                        HttpStatusCode.BadRequest,
                                        new
                                        {
                                            Status = "Failed",
                                            StatusCode = 400,
                                            ErrorMessage = "Potentially dangerous input detected"
                                        });
                        }


                        int updateResult = _IDBConfig.UpdateTicketQuery(model.TicketId?.Trim(), queryText?.Trim(), FileName?.Trim(), model.updated_by?.Trim() );

                        if (updateResult <= 0)
                        {
                            return Content(
                                HttpStatusCode.InternalServerError,
                                new
                                {
                                    Status = "Failed",
                                    StatusCode = 500,
                                    ErrorMessage = "Failed to update existing ticket"
                                });
                        }
                        else
                        {
                            return Ok(new
                            {
                                Status = "Success",
                                StatusCode = 200,
                                ticketId = model.TicketId,
                                message = "Existing ticket updated successfully."
                            });
                        }

                    }
                    else
                    {
                        return Content(
                            HttpStatusCode.Conflict,
                            new
                            {
                                Status = "Failed",
                                StatusCode = 409,
                                ticketId = model.TicketId,
                                errorMessage = "Ticket already processed",

                            });
                    }
                }



                if (ContainsMaliciousInput(IP) ||
             ContainsMaliciousInput(model.DatabaseName) ||
             ContainsMaliciousInput(SID) ||
             ContainsMaliciousInput(PORT) ||
             ContainsMaliciousInput(model.EmployeeCode) ||
             ContainsMaliciousInput(model.updated_by) ||
             ContainsMaliciousInput(queryText) ||
             ContainsMaliciousInput(FileName) ||
             ContainsMaliciousInput(model.CommandType) ||
             ContainsMaliciousInput(model.QueryReason) ||
             ContainsMaliciousInput(model.QueryReason) ||
             ContainsMaliciousInput(model.TicketId) ||
             ContainsMaliciousInput(model.Role))
                {
                    return Content(
                                HttpStatusCode.BadRequest,
                                new
                                {
                                    Status = "Failed",
                                    StatusCode = 400,
                                    ErrorMessage = "Potentially dangerous input detected"
                                });
                }



                int result = _IDBConfig.InsertQueryOracleAPI(
                    IP?.Trim(),
                    model.DatabaseName?.Trim(),
                    SID?.Trim(),
                    PORT?.Trim(),
                    model.EmployeeCode?.Trim(),
                    model.updated_by?.Trim(),
                    "P",
                    queryText?.Trim(),
                    FileName?.Trim(),
                    model.CommandType?.Trim(),
                    model.QueryReason?.Trim(),
                    model.TicketId?.Trim(),
                    model.Role?.Trim());

                if (result <= 0)
                {
                    return Content(
                        HttpStatusCode.InternalServerError,
                        new
                        {
                            Status = "Failed",
                            StatusCode = 500,
                            ErrorMessage = "Failed to create ticket in DBUpdatePortal"
                        });
                }

                return Ok(new
                {
                    Status = "Success",
                    StatusCode = 200,
                    ticketId = model.TicketId,
                    message = "Ticket received successfully"
                });
            }
            //catch (Exception ex)
            //{
            //    return Content(
            //        HttpStatusCode.InternalServerError,
            //        new
            //        {
            //            Status = "Error",
            //            StatusCode = 500,
            //            errorMessage = ex.Message,
            //          //  error = ex.InnerException,
            //        });
            //}


            catch (Exception ex)
            {
                string actualError = GetActualExceptionMessage(ex);

                try
                {
                    SaveExceptionLog(
                        "DBUpdatePortal",
                        "CreateTicket",
                        actualError,
                        ex.ToString(),
                        Convert.ToString(model.EmployeeCode)
                    );
                }
                catch (Exception logEx)
                {

                    Logger.LogErrorForModel(nameof(CreateTicket), "SaveExceptionLog",
                        logEx
                    );
                }

                return Content(
                    HttpStatusCode.InternalServerError,
                    new
                    {
                        Status = "Error",
                        StatusCode = 500,
                        errorMessage = actualError
                    });
            }







        }


        public class AttachmentResponse
        {
            public string Status { get; set; }
            public string Message { get; set; }
            public List<AttachmentDetails> Attachments { get; set; }
        }

        public class AttachmentDetails
        {
            public string attachment_name { get; set; }
            public long size { get; set; }
            public string byte_content { get; set; }
            public string uploaded_by { get; set; }
            public string created_on { get; set; }
        }










        private string GetActualExceptionMessage(Exception ex)
        {
            List<string> messages = new List<string>();

            Exception current = ex;

            while (current != null)
            {
                if (!string.IsNullOrWhiteSpace(current.Message))
                {
                    messages.Add(current.Message);
                }

                current = current.InnerException;
            }

            return string.Join(" --> ", messages);
        }

        private void SaveExceptionLog(string pageName, string methodName, string exceptionMessage, string exceptionStack, string userId)
        {
            string connectionString = ConfigurationManager.ConnectionStrings["OracleCnnString"].ConnectionString;

            using (OracleConnection con = new OracleConnection(connectionString))
            {
                con.Open();

                using (OracleCommand cmd = new OracleCommand(@"
                INSERT INTO EXCEPTIONLOG
                (
                    ERR_PAGENAME,
                    ERR_METHODNAME,
                    ERR_EXMSG,
                    ERR_EXSTACK,
                    USERID,
                    TIMESTAMP
                )
                VALUES
                (
                    :p_PageName,
                    :p_MethodName,
                    :p_ExMsg,
                    :p_ExStack,
                    :p_UserId,
                    SYSTIMESTAMP
                )", con))
                {
                    cmd.BindByName = true;

                    cmd.Parameters.Add("p_PageName", OracleDbType.Varchar2).Value = pageName;

                    cmd.Parameters.Add("p_MethodName", OracleDbType.Varchar2).Value = methodName;

                    cmd.Parameters.Add("p_ExMsg", OracleDbType.Varchar2).Value = exceptionMessage;


                    cmd.Parameters.Add("p_ExStack", OracleDbType.Clob).Value = exceptionStack ?? "";

                    cmd.Parameters.Add("p_UserId", OracleDbType.Varchar2).Value = userId;

                    cmd.ExecuteNonQuery();
                }
            }
        }





        private bool ContainsMaliciousInput(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return false;

            string decodedInput = HttpUtility.UrlDecode(input);
            decodedInput = decodedInput.ToLower();

            //    string[] blockedPatterns =
            //    {
            //"<script", "</script>",  "<img",    "<iframe",   "javascript:",  "onerror=",   "onload=",  "onclick=", "alert(",    "document.cookie",    "eval("
            //     };


            string[] blockedPatterns =
    {
   "<script",    "</script>",   "<img", "<iframe",  "javascript:", "onerror=", "onload=", "onclick=", "alert(",  "document.cookie", "eval(", "http://", "https://",  "www."
   };

            foreach (var pattern in blockedPatterns)
            {
                if (decodedInput.Contains(pattern))
                    return true;
            }

            return false;
        }




    }
}