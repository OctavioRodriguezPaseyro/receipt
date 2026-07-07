using System.Text.Json;
using System.Text.Json.Nodes;

namespace Receipt.AspNetCore;

public static class CanonicalJson
{
    private static readonly JsonSerializerOptions _indented = new() { WriteIndented = false };

    public static byte[] SerializeCanonical(object? value)
    {
        var node = JsonSerializer.SerializeToNode(value);
        var sorted = SortNode(node);
        return JsonSerializer.SerializeToUtf8Bytes(sorted, _indented);
    }

    private static JsonNode? SortNode(JsonNode? node)
    {
        if (node is JsonObject obj)
        {
            var sorted = new JsonObject();
            foreach (var kvp in obj.OrderBy(x => x.Key, StringComparer.Ordinal))
            {
                sorted.Add(kvp.Key, SortNode(kvp.Value));
            }
            return sorted;
        }

        if (node is JsonArray arr)
        {
            var sorted = new JsonArray();
            foreach (var item in arr)
            {
                sorted.Add(SortNode(item));
            }
            return sorted;
        }

        return node?.DeepClone();
    }
}
