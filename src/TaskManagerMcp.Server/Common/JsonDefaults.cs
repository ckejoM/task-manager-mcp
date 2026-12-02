using System.Text.Json;
using System.Text.Json.Serialization;

namespace TaskManagerMcp.Server.Common
{
    public static class JsonDefaults
    {
        public static readonly JsonSerializerOptions Options = new()
        {
            Converters = { new JsonStringEnumConverter() },
            WriteIndented = true
        };
    }
}
