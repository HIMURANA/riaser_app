using System.Collections.Concurrent;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace ProBix.Controllers.WebsiteManagement;

/// Binds admin JSON to a website entity through an allowlist.
/// Only plain writable fields are accepted (text, numbers, booleans, dates, GUIDs, enums).
/// Audit fields and the primary key are never taken from the client, and navigation or collection properties
/// are dropped, so a save can't create related rows as a side effect. Unknown keys are ignored.
public static class AdminJsonBinding
{
    private static readonly HashSet<string> ProtectedFields = new(StringComparer.Ordinal)
    {
        "Id", "CreatedBy", "CreatedAt", "UpdatedBy", "UpdatedAt"
    };

    // entity type -> accepted client key (case-insensitive) -> canonical key used for deserialization
    private static readonly ConcurrentDictionary<Type, Dictionary<string, string>> AllowedKeys = new();

    public static T DeserializeAllowed<T>(this JsonElement json, JsonSerializerOptions options)
    {
        if (json.ValueKind != JsonValueKind.Object)
            return json.Deserialize<T>(options)!;

        var allowed = AllowedKeys.GetOrAdd(typeof(T), BuildAllowedKeys);
        var source = JsonNode.Parse(json.GetRawText()) as JsonObject ?? new JsonObject();
        var filtered = new JsonObject();
        foreach (var (key, value) in source)
        {
            if (allowed.TryGetValue(key, out var canonical))
                filtered[canonical] = value?.DeepClone();
        }
        return filtered.Deserialize<T>(options)!;
    }

    private static Dictionary<string, string> BuildAllowedKeys(Type type)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!property.CanWrite || ProtectedFields.Contains(property.Name) || !IsPlainValue(property.PropertyType))
                continue;
            var canonical = property.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? property.Name;
            map[canonical] = canonical;
            map[property.Name] = canonical;
        }
        return map;
    }

    private static bool IsPlainValue(Type type)
    {
        var t = Nullable.GetUnderlyingType(type) ?? type;
        return t.IsPrimitive || t.IsEnum || t == typeof(string) || t == typeof(decimal)
            || t == typeof(DateTime) || t == typeof(DateTimeOffset) || t == typeof(Guid) || t == typeof(TimeSpan);
    }
}
