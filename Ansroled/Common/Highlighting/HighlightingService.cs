using System;
using System.Collections.Generic;
using System.IO;
using Avalonia.Platform;
using TextMateSharp.Grammars;

namespace Ansroled.Common.Highlighting;

/// <summary>
/// Shared TextMate setup, selects the grammar for a file based on its name.
/// </summary>
public static class HighlightingService
{
    private const string TemplateExtension = ".j2";
    private const string FallbackExtension = ".yml";

    private static readonly Uri JinjaGrammarUri = new("avares://Ansroled/Assets/Grammars/jinja.tmLanguage.json");

    /// <summary>
    /// File names and extensions which are unknown to TextMateSharp, mapped to an extension with a fitting grammar
    /// </summary>
    private static readonly Dictionary<string, string> Aliases = new(StringComparer.OrdinalIgnoreCase)
    {
        [".service"] = ".ini",
        [".timer"] = ".ini",
        [".cnf"] = ".ini",
        [".env"] = ".sh",
        ["Makefile"] = ".mk",
        ["Dockerfile"] = ".dockerfile"
    };

    public static AnsibleRegistryOptions RegistryOptions { get; } =
        new(ThemeName.DarkPlus, () => AssetLoader.Open(JinjaGrammarUri));

    /// <summary>
    /// Returns the TextMate scope for a file. Templates use the grammar of the file they generate
    /// (e.g. nginx.conf.j2 is handled as nginx.conf), unknown file types are handled as YAML.
    /// </summary>
    public static string GetScope(string fileName)
    {
        if (fileName.EndsWith(TemplateExtension, StringComparison.OrdinalIgnoreCase))
            fileName = fileName[..^TemplateExtension.Length];

        var extension = Path.GetExtension(fileName);
        if (Aliases.TryGetValue(fileName, out var alias) || Aliases.TryGetValue(extension, out alias))
            extension = alias;

        return RegistryOptions.GetScopeByExtension(extension)
               ?? RegistryOptions.GetScopeByExtension(FallbackExtension)!;
    }
}
