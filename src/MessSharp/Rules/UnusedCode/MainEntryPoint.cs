using MessSharp.Model;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace MessSharp.Rules.UnusedCode;

/// <summary>
/// Recognises the static <c>Main</c> entry point that the runtime calls.
/// Only compiler-accepted shapes match: static, named <c>Main</c>,
/// non-generic method and type, a return of <c>void</c>, <c>int</c>,
/// <c>Task</c> or <c>Task&lt;int&gt;</c>, and no parameter or a single
/// <c>string[]</c> parameter. An async <c>void</c> or <c>int</c> entry
/// point does not match, as the compiler rejects it.
/// </summary>
internal static class MainEntryPoint
{
    public static bool Matches(MethodModel method) =>
        method.Name == "Main"
        && method.Node is MethodDeclarationSyntax declaration
        && declaration.ExplicitInterfaceSpecifier is null
        && declaration.Modifiers.Any(SyntaxKind.StaticKeyword)
        && !IsGeneric(declaration)
        && !InGenericType(method)
        && HasEntryReturn(declaration)
        && HasEntryParameters(method);

    private static bool IsGeneric(MethodDeclarationSyntax declaration) =>
        declaration.TypeParameterList is { Parameters.Count: > 0 };

    private static bool InGenericType(MethodModel method)
    {
        foreach (var ancestor in method.Node.Ancestors())
            if (ancestor is TypeDeclarationSyntax type && type.TypeParameterList is { Parameters.Count: > 0 })
                return true;
        return false;
    }

    private static bool HasEntryReturn(MethodDeclarationSyntax declaration)
    {
        var returnType = declaration.ReturnType;
        if (declaration.Modifiers.Any(SyntaxKind.AsyncKeyword))
            return TypeShapes.IsTask(returnType) || TypeShapes.IsTaskWithIntResult(returnType);
        return TypeShapes.IsVoid(returnType) || TypeShapes.IsInt(returnType)
            || TypeShapes.IsTask(returnType) || TypeShapes.IsTaskWithIntResult(returnType);
    }

    private static bool HasEntryParameters(MethodModel method)
    {
        var parameters = method.Parameters;
        if (parameters.Count == 0) return true;
        if (parameters.Count != 1) return false;
        var parameter = parameters[0];
        if (!TypeShapes.IsStringArray(parameter.TypeSyntax)) return false;
        if (parameter.Node is ParameterSyntax syntax && HasRefModifier(syntax))
            return false;
        return true;
    }

    private static bool HasRefModifier(ParameterSyntax parameter) =>
        parameter.Modifiers.Any(modifier =>
            modifier.IsKind(SyntaxKind.RefKeyword)
            || modifier.IsKind(SyntaxKind.OutKeyword)
            || modifier.IsKind(SyntaxKind.InKeyword)
            || modifier.IsKind(SyntaxKind.ThisKeyword));
}
