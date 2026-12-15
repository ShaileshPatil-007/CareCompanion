using System;
using System.Collections.Generic;
using System.Text;

namespace CareCompanion.Core
{
    public sealed class FoundrySettings
    {
        public string OpenAIEndpoint { get; set; } = "";
        public string ResourceEndpoint { get; set; } = "";
        public string ChatDeployment { get; set; } = "gpt-5-mini";
        public string EmbeddingDeployment { get; set; } = "text-embedding-3-large";
        public string DataFolder { get; set; } = "../../data";
        public string DataPath => Path.GetFullPath(DataFolder);
    }
}