namespace KkOR.Service;

internal static class ServiceIdGenerator
{
    public static string Next<T>(IReadOnlyDictionary<string, T> items, string prefix)
    {
        var number = 1;
        string id;
        do
        {
            id = $"{prefix}{number:D3}";
            number++;
        }
        while (items.ContainsKey(id));

        return id;
    }
}
