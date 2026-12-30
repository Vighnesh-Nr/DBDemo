using System.Web.Mvc;
using Newtonsoft.Json;

public class JsonNetResult : JsonResult
{
    public JsonNetResult(object data)
    {
        Data = data;
        JsonRequestBehavior = JsonRequestBehavior.AllowGet;
    }

    public override void ExecuteResult(ControllerContext context)
    {
        var response = context.HttpContext.Response;
        response.ContentType = "application/json";

        if (Data != null)
        {
            var settings = new JsonSerializerSettings
            {
                ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
                MaxDepth = null
            };

            response.Write(JsonConvert.SerializeObject(Data, Formatting.None, settings));
        }
    }
}
