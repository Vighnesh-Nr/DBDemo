using Models;
using System;
using System.Web.Mvc;


namespace ClaimsLive.Controllers
{


    public class ErrorController : Controller
    {
        public ActionResult Index(int? exceptionId, int errorCode)
        {

            if (ViewBag.ErrorMessage == null)
            {
                var errorDetails = GetErrorDetails(exceptionId);
                var ErrorMessage = ErrorMessagee(errorCode);



                ViewBag.ExceptionId = exceptionId;
                ViewBag.ErrorMessage = ErrorMessage.ErrorMessage;
                ViewBag.ErrorCode = ErrorMessage.ErrorCode;
            }

            return View("~/Views/Shared/Error.cshtml");
        }


        private ErrorViewModel GetErrorDetails(int? exceptionId)
        {

            return new ErrorViewModel
            {
                ExceptionId = exceptionId ?? 123,
                ErrorMessage = "Detailed error message from database.",
                ErrorCode = 500,
                Timestamp = DateTime.UtcNow
            };
        }



        private ErrorViewModel ErrorMessagee(int errorCode)
        {
            var errorDetails = new ErrorViewModel();

            switch (errorCode)
            {
                case 404:
                    errorDetails.ErrorMessage = "Error 404: The page you are looking for does not exist.";
                    errorDetails.ErrorCode = 404;
                    break;
                case 400:
                    errorDetails.ErrorMessage = "Error 400: Bad request. The server could not understand the request.";
                    errorDetails.ErrorCode = 400;
                    break;
                case 401:
                    errorDetails.ErrorMessage = "Error 401: Unauthorized. You need to log in to access this page.";
                    errorDetails.ErrorCode = 401;
                    break;
                case 403:
                    errorDetails.ErrorMessage = "Error 403: Forbidden. You do not have permission to access this page.";
                    errorDetails.ErrorCode = 403;
                    break;
                case 408:
                    errorDetails.ErrorMessage = "Error 408: Request timeout. The server took too long to respond.";
                    errorDetails.ErrorCode = 408;
                    break;
                case 429:
                    errorDetails.ErrorMessage = "Error 429: Too many requests. Please slow down.";
                    errorDetails.ErrorCode = 429;
                    break;
                case 500:
                    errorDetails.ErrorMessage = "Error 500: Internal server error. Something went wrong on the server.";
                    errorDetails.ErrorCode = 500;
                    break;
                case 502:
                    errorDetails.ErrorMessage = "Error 502: Bad gateway. The server received an invalid response from an upstream server.";
                    errorDetails.ErrorCode = 502;
                    break;
                case 503:
                    errorDetails.ErrorMessage = "Error 503: Service unavailable. The server is currently unable to handle the request.";
                    errorDetails.ErrorCode = 503;
                    break;
                case 504:
                    errorDetails.ErrorMessage = "Error 504: Gateway timeout. The server did not get a timely response from an upstream server.";
                    errorDetails.ErrorCode = 504;
                    break;
                default:
                    errorDetails.ErrorMessage = "Unknown error occurred.";
                    errorDetails.ErrorCode = 500;
                    break;
            }

            errorDetails.Timestamp = DateTime.UtcNow;

            return errorDetails;
        }







    }



}