using System.Collections.Frozen;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Veyra.Web.Application.Common;
using Veyra.Web.Application.Interfaces;

namespace Veyra.Web.Infrastructure.Localization;

/// <summary>
/// Loads sro-localization.json once into a FrozenDictionary for O(1) lookups
/// plus a reverse array for fast case-insensitive name search (Drop Tracker & Admin Item Search).
/// </summary>
public sealed class SroLocalizationProvider : ISroLocalizationProvider
{
    private readonly FrozenDictionary<string, string> _map;
    private readonly KeyValuePair<string, string>[] _reverseEntries;

    public int Count => _map.Count;

    public SroLocalizationProvider(IOptions<VeyraOptions> options, ILogger<SroLocalizationProvider> logger)
    {
        var configuredPath = options.Value.LocalizationPath;
        var resolvedPath = ResolvePath(configuredPath);

        if (resolvedPath is null || !File.Exists(resolvedPath))
        {
            logger.LogWarning("Localization file not found at '{Path}'. Falling back to raw NameStrID128 keys.", configuredPath);
            _map = FrozenDictionary<string, string>.Empty;
            _reverseEntries = [];
            return;
        }

        try
        {
            using var stream = File.OpenRead(resolvedPath);
            var raw = JsonSerializer.Deserialize<Dictionary<string, string>>(stream) ?? new();
            var clean = new Dictionary<string, string>(raw.Count, StringComparer.OrdinalIgnoreCase);
            foreach (var kv in raw)
            {
                if (!string.IsNullOrWhiteSpace(kv.Key) && !string.IsNullOrWhiteSpace(kv.Value))
                    clean[kv.Key] = kv.Value;
            }

            _map = clean.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
            _reverseEntries = _map.ToArray();
            logger.LogInformation("Loaded {Count} SRO localization strings from {Path}.", _map.Count, resolvedPath);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to load SRO localization file from {Path}.", resolvedPath);
            _map = FrozenDictionary<string, string>.Empty;
            _reverseEntries = [];
        }
    }

    public string Resolve(string? key, string? fallback = null)
    {
        if (!string.IsNullOrWhiteSpace(key) && _map.TryGetValue(key, out var value) && value != "-")
            return value;

        if (!string.IsNullOrWhiteSpace(fallback))
            return fallback;

        return key ?? string.Empty;
    }

    public IReadOnlyList<string> SearchKeysByText(string query, string? keyPrefix = null, int limit = 50)
    {
        if (string.IsNullOrWhiteSpace(query) || _reverseEntries.Length == 0)
            return [];

        var needle = query.Trim();
        var results = new List<string>(Math.Min(limit, 64));

        foreach (var entry in _reverseEntries)
        {
            if (keyPrefix is not null && !entry.Key.StartsWith(keyPrefix, StringComparison.OrdinalIgnoreCase))
                continue;

            if (entry.Value.Contains(needle, StringComparison.OrdinalIgnoreCase))
            {
                results.Add(entry.Key);
                if (results.Count >= limit)
                    break;
            }
        }

        return results;
    }

    private static string? ResolvePath(string configured)
    {
        if (Path.IsPathRooted(configured) && File.Exists(configured))
            return configured;

        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, configured),
            Path.Combine(Directory.GetCurrentDirectory(), configured),
            Path.Combine(AppContext.BaseDirectory, "Data", "sro-localization.json"),
            Path.Combine(Directory.GetCurrentDirectory(), "Data", "sro-localization.json"),
        };

        return candidates.FirstOrDefault(File.Exists);
    }
}
