using System.Globalization;
using System.Text.Json;
using HRM.Integrations.Contracts;

namespace HRM.Integrations.Core;

/// <summary>
/// Allowlisted transformation engine. Never executes arbitrary scripts from mapping configuration.
/// </summary>
public sealed class AllowlistedMappingEngine : IIntegrationMappingService
{
    public Dictionary<string, object?> ApplyMapping(
        IntegrationMappingDto mapping,
        IReadOnlyDictionary<string, object?> sourceRecord,
        out List<string> errors)
    {
        ArgumentNullException.ThrowIfNull(mapping);
        ArgumentNullException.ThrowIfNull(sourceRecord);

        errors = [];
        var target = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

        foreach (var field in mapping.Fields.OrderBy(f => f.Sequence))
        {
            sourceRecord.TryGetValue(field.SourceField, out var rawValue);
            var transformed = TransformValue(field, rawValue, sourceRecord, errors);

            if (transformed is null || (transformed is string s && string.IsNullOrWhiteSpace(s)))
            {
                if (!string.IsNullOrEmpty(field.DefaultValue))
                {
                    transformed = field.DefaultValue;
                }
                else if (field.IsRequired)
                {
                    errors.Add($"Required target field '{field.TargetField}' (from '{field.SourceField}') is missing.");
                }
            }

            target[field.TargetField] = transformed;
        }

        return target;
    }

    private static object? TransformValue(
        IntegrationMappingFieldDto field,
        object? rawValue,
        IReadOnlyDictionary<string, object?> sourceRecord,
        List<string> errors)
    {
        var str = rawValue?.ToString();

        switch (field.TransformationType)
        {
            case MappingTransformationType.Direct:
                return rawValue;

            case MappingTransformationType.Trim:
                return str?.Trim();

            case MappingTransformationType.Uppercase:
                return str?.Trim().ToUpperInvariant();

            case MappingTransformationType.Lowercase:
                return str?.Trim().ToLowerInvariant();

            case MappingTransformationType.StaticDefault:
                return field.DefaultValue;

            case MappingTransformationType.DateFormat:
                if (rawValue is DateTime dt)
                    return dt.ToString(string.IsNullOrWhiteSpace(field.TransformationConfiguration) ? "yyyy-MM-dd" : field.TransformationConfiguration, CultureInfo.InvariantCulture);
                if (DateTime.TryParse(str, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDt))
                    return parsedDt.ToString(string.IsNullOrWhiteSpace(field.TransformationConfiguration) ? "yyyy-MM-dd" : field.TransformationConfiguration, CultureInfo.InvariantCulture);
                return null;

            case MappingTransformationType.NumericRound:
                if (decimal.TryParse(str, NumberStyles.Any, CultureInfo.InvariantCulture, out var dec))
                {
                    var precision = int.TryParse(field.TransformationConfiguration, out var p) ? Math.Clamp(p, 0, 6) : 2;
                    return Math.Round(dec, precision, MidpointRounding.AwayFromZero);
                }
                return null;

            case MappingTransformationType.CodeLookup:
                if (string.IsNullOrWhiteSpace(str) || string.IsNullOrWhiteSpace(field.TransformationConfiguration))
                    return field.DefaultValue;
                try
                {
                    var table = JsonSerializer.Deserialize<Dictionary<string, string>>(field.TransformationConfiguration);
                    if (table is not null && table.TryGetValue(str.Trim(), out var mapped))
                        return mapped;
                }
                catch (JsonException)
                {
                    errors.Add($"Invalid JSON lookup table for field '{field.TargetField}'.");
                }
                return field.DefaultValue;

            case MappingTransformationType.Concatenate:
                if (string.IsNullOrWhiteSpace(field.TransformationConfiguration))
                    return str;
                var parts = field.TransformationConfiguration.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                var values = parts.Select(k => sourceRecord.TryGetValue(k, out var v) ? v?.ToString()?.Trim() : null)
                    .Where(v => !string.IsNullOrWhiteSpace(v));
                return string.Join(" ", values);

            case MappingTransformationType.ConditionalDefault:
                return string.IsNullOrWhiteSpace(str) ? field.DefaultValue : str.Trim();

            default:
                errors.Add($"Unsupported transformation '{field.TransformationType}' for field '{field.TargetField}'.");
                return null;
        }
    }
}
