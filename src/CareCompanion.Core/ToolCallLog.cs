using System;
using System.Collections.Generic;
using System.Text;

namespace CareCompanion.Core
{
    //collects the tool calls for each request, so the API can return them
    public static class ToolCallLog
    {
        private static readonly AsyncLocal<List<string>?> Calls = new();
        public static List<string> Begin() => Calls.Value = [];
        public static void Add(string call) => Calls.Value?.Add(call);
    }
}
