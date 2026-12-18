using System;
using System.Collections.Generic;
using System.IO;
using TextMateSharp.Grammars;
using TextMateSharp.Internal.Grammars.Reader;
using TextMateSharp.Internal.Types;
using TextMateSharp.Registry;
using TextMateSharp.Themes;

namespace Ansroled.Common.Highlighting;

/// <summary>
/// Extends the bundled TextMate grammars with a Jinja grammar, which is injected into every other language.
/// </summary>
public class AnsibleRegistryOptions(ThemeName theme, Func<Stream> openJinjaGrammar) : IRegistryOptions
{
    private const string JinjaScope = "source.jinja.injection";

    private readonly RegistryOptions _bundled = new(theme);

    public string? GetScopeByExtension(string extension) => _bundled.GetScopeByExtension(extension);

    public IRawTheme GetTheme(string scopeName) => _bundled.GetTheme(scopeName);

    public IRawTheme GetDefaultTheme() => _bundled.GetDefaultTheme();

    public IRawGrammar GetGrammar(string scopeName)
    {
        if (scopeName != JinjaScope) return _bundled.GetGrammar(scopeName);

        using var reader = new StreamReader(openJinjaGrammar());
        return GrammarReader.ReadGrammarSync(reader);
    }

    public ICollection<string> GetInjections(string scopeName)
    {
        var injections = new List<string>(_bundled.GetInjections(scopeName) ?? []);
        if (scopeName != JinjaScope) injections.Add(JinjaScope);
        return injections;
    }
}
