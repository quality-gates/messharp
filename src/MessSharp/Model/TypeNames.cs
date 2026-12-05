using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace MessSharp.Model;

/// <summary>
/// Extracts simple names from a declared C# type. Qualifiers are skipped,
/// so namespace prefixes do not count as types.
/// </summary>
public static class TypeNames
{
    /// <summary>
    /// The simple name of every named type in <paramref name="type"/>, including
    /// generic type arguments and tuple, array and nullable element types.
    /// Namespace and alias qualifiers are skipped, so
    /// <c>System.Threading.Tasks.Task&lt;Customer&gt;</c> yields Task and Customer.
    /// </summary>
    public static IEnumerable<string> NamedTypes(TypeSyntax? type) => type == null
        ? []
        : type.DescendantNodesAndSelf()
            .OfType<SimpleNameSyntax>()
            .Where(name => !IsQualifier(name))
            .Select(name => name.Identifier.ValueText)
            .Where(name => name.Length > 0);

    private static bool IsQualifier(SimpleNameSyntax name)
    {
        SyntaxNode current = name;
        while (true)
        {
            switch (current.Parent)
            {
                case AliasQualifiedNameSyntax alias when alias.Alias == current:
                    return true;
                case AliasQualifiedNameSyntax alias:
                    current = alias;
                    break;
                case QualifiedNameSyntax qualified when qualified.Left == current:
                    return true;
                case QualifiedNameSyntax qualified:
                    current = qualified;
                    break;
                default:
                    return false;
            }
        }
    }
}
