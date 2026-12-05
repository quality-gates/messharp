using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace MessSharp.Model;

/// <summary>
/// Syntax-only questions about the shape of a declared C# type. Rules ask these
/// instead of re-parsing or string-matching the formatted type text; no
/// compiler binding is involved, so aliases from <c>using</c> directives are
/// not resolved.
/// </summary>
public static class TypeShapes
{
    /// <summary>
    /// <c>bool</c>, <c>Boolean</c>, <c>System.Boolean</c> or <c>global::System.Boolean</c>,
    /// optionally wrapped as <c>T?</c> or <c>[System.]Nullable&lt;T&gt;</c>.
    /// </summary>
    public static bool IsBoolean(TypeSyntax? type) => type != null && IsBooleanName(UnwrapNullable(type));

    /// <summary>
    /// The declared return type syntax of <paramref name="method"/>, or null for
    /// constructors, destructors, setters and other members without one.
    /// </summary>
    public static TypeSyntax? ReturnTypeOf(MethodModel method) => method.Node switch
    {
        MethodDeclarationSyntax declaration => declaration.ReturnType,
        OperatorDeclarationSyntax declaration => declaration.ReturnType,
        ConversionOperatorDeclarationSyntax declaration => declaration.Type,
        AccessorDeclarationSyntax { Parent.Parent: PropertyDeclarationSyntax property } accessor
            when accessor.Keyword.IsKind(SyntaxKind.GetKeyword) => property.Type,
        _ => null,
    };

    /// <summary><c>void</c>.</summary>
    public static bool IsVoid(TypeSyntax? type) =>
        type is PredefinedTypeSyntax predefined && predefined.Keyword.IsKind(SyntaxKind.VoidKeyword);

    /// <summary>A non-generic <c>Task</c> or <c>ValueTask</c>, unqualified or qualified.</summary>
    public static bool IsTaskWithoutResult(TypeSyntax? type) => type switch
    {
        IdentifierNameSyntax id => id.Identifier.Text is "Task" or "ValueTask",
        QualifiedNameSyntax q => IsTaskWithoutResult(q.Right),
        _ => false,
    };

    /// <summary><c>int</c>, <c>Int32</c>, <c>System.Int32</c> or <c>global::System.Int32</c>.</summary>
    public static bool IsInt(TypeSyntax? type) => type switch
    {
        PredefinedTypeSyntax predefined => predefined.Keyword.IsKind(SyntaxKind.IntKeyword),
        IdentifierNameSyntax id => id.Identifier.Text == "Int32",
        QualifiedNameSyntax { Left: var left, Right.Identifier.Text: "Int32" } => IsSystemNamespace(left),
        _ => false,
    };

    /// <summary>A non-generic <c>Task</c>, unqualified or qualified, with an optional <c>?</c> annotation.</summary>
    public static bool IsTask(TypeSyntax? type) => IsTaskShape(UnwrapReferenceNullable(type));

    /// <summary><c>Task&lt;int&gt;</c> in any <see cref="IsInt"/> spelling, with an optional <c>?</c> annotation.</summary>
    public static bool IsTaskWithIntResult(TypeSyntax? type) => IsTaskWithIntShape(UnwrapReferenceNullable(type));

    /// <summary>A single-dimension array of <c>string</c> in any spelling, with an optional <c>?</c> annotation.</summary>
    public static bool IsStringArray(TypeSyntax? type)
    {
        if (UnwrapReferenceNullable(type) is not ArrayTypeSyntax array) return false;
        if (array.RankSpecifiers.Count != 1) return false;
        if (array.RankSpecifiers[0].Sizes.Count != 1) return false;
        if (!array.RankSpecifiers[0].Sizes[0].IsKind(SyntaxKind.OmittedArraySizeExpression)) return false;
        return IsStringName(UnwrapReferenceNullable(array.ElementType));
    }

    /// <summary>
    /// The simple name of every named type in <paramref name="type"/>, including
    /// generic type arguments and tuple, array and nullable element types.
    /// Namespace and alias qualifiers are skipped, so
    /// <c>System.Threading.Tasks.Task&lt;Customer&gt;</c> yields Task and Customer.
    /// </summary>
    public static IEnumerable<string> NamedTypes(TypeSyntax? type) => TypeNames.NamedTypes(type);

    private static TypeSyntax UnwrapNullable(TypeSyntax type) => type switch
    {
        NullableTypeSyntax nullable => nullable.ElementType,
        GenericNameSyntax { Identifier.Text: "Nullable", TypeArgumentList.Arguments: [var inner] } => inner,
        QualifiedNameSyntax { Left: IdentifierNameSyntax { Identifier.Text: "System" }, Right: GenericNameSyntax { Identifier.Text: "Nullable", TypeArgumentList.Arguments: [var inner] } } => inner,
        _ => type,
    };

    private static TypeSyntax? UnwrapReferenceNullable(TypeSyntax? type)
    {
        var current = type;
        while (current is NullableTypeSyntax nullable) current = nullable.ElementType;
        return current;
    }

    private static bool IsTaskShape(TypeSyntax? type) => type switch
    {
        IdentifierNameSyntax id => id.Identifier.Text == "Task",
        QualifiedNameSyntax q => IsTaskShape(q.Right),
        _ => false,
    };

    private static bool IsTaskWithIntShape(TypeSyntax? type) => type switch
    {
        GenericNameSyntax { Identifier.Text: "Task", TypeArgumentList.Arguments: [var arg] } => IsInt(arg),
        QualifiedNameSyntax q => IsTaskWithIntShape(q.Right),
        _ => false,
    };

    private static bool IsStringName(TypeSyntax? type) => type switch
    {
        PredefinedTypeSyntax predefined => predefined.Keyword.IsKind(SyntaxKind.StringKeyword),
        IdentifierNameSyntax id => id.Identifier.Text == "String",
        QualifiedNameSyntax { Left: var left, Right.Identifier.Text: "String" } => IsSystemNamespace(left),
        _ => false,
    };

    private static bool IsBooleanName(TypeSyntax type) => type switch
    {
        PredefinedTypeSyntax predefined => predefined.Keyword.IsKind(SyntaxKind.BoolKeyword),
        IdentifierNameSyntax id => id.Identifier.Text == "Boolean",
        QualifiedNameSyntax { Left: var left, Right.Identifier.Text: "Boolean" } => IsSystemNamespace(left),
        _ => false,
    };

    private static bool IsSystemNamespace(NameSyntax name) => name switch
    {
        IdentifierNameSyntax id => id.Identifier.Text == "System",
        AliasQualifiedNameSyntax { Alias.Identifier.Text: "global", Name.Identifier.Text: "System" } => true,
        _ => false,
    };
}
