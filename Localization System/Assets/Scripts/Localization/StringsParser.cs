using System;
using System.Collections.Generic;
using Newtonsoft.Json;

public static class StringsParser
{
    public static Dictionary<string, string> Parse(string json)
    {
        var strings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        JsonConvert.PopulateObject(json, strings);
        return strings;
    }
}
