using System;
using System.Collections.Generic;
using System.Linq;

namespace Models
{
    //public static class DatabaseLanguage
    //{

    //    public string DBID { get; set; }
    //    public string DBLANGUAGE { get; set; }




    //    public const string Oracle = "1";
    //    public const string MSSQL = "2";
    //    public const string PostgreSQL = "3";
    //    public const string MySQL = "4";
    //    public const string MongoDB = "5";

    //    private static readonly Dictionary<string, string> _languages =
    //        new Dictionary<string, string>
    //        {
    //            { Oracle, "Oracle" },
    //            { MSSQL, "Microsoft SQL Server" },
    //            { PostgreSQL, "PostgreSQL" },
    //            { MySQL, "MySQL" },
    //            { MongoDB, "MongoDB" }
    //        };

    //    public static string GetName(string id)
    //    {
    //        return _languages.ContainsKey(id)
    //            ? _languages[id]
    //            : "Unknown";
    //    }

    //    public static bool IsValid(string id)
    //    {
    //        return _languages.ContainsKey(id);
    //    }

    //    public static List<string> GetDatabaseLanguageIds(object sessionValue)
    //    {
    //        if (sessionValue == null || string.IsNullOrWhiteSpace(sessionValue.ToString()))
    //            return new List<string>();

    //        return sessionValue.ToString()
    //            .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
    //            .Select(x => x.Trim())
    //            .Distinct()
    //            .ToList();
    //    }

    //    public static bool HasAccess(object sessionValue, string databaseLanguageId)
    //    {
    //        return GetDatabaseLanguageIds(sessionValue)
    //            .Contains(databaseLanguageId);
    //    }

    //    public static List<string> GetDatabaseLanguageNames(object sessionValue)
    //    {
    //        return GetDatabaseLanguageIds(sessionValue)
    //            .Select(GetName)
    //            .ToList();
    //    }
    //}

    public class DatabaseLanguage
    {
        public string DBID { get; set; }
        public string DBLANGUAGE { get; set; }

        public string Status { get; set; }

        public string ActionType { get; set; }
    }




}