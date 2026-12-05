using MessSharp.Model;
using MessSharp.Rule;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace MessSharp.Rules.UnusedCode;

/// <summary>
/// Collects the member names read by a type's code, for the unused private
/// member rules. Scans the current file plus the parts of the same partial
/// type declared in other files.
/// </summary>
internal static class UsedMemberNames
{
    /// <summary>
    /// Collects every identifier that appears as: a member-access selector
    /// (this.Name or x.Name), a conditional-access selector (x?.Name),
    /// an object-initializer key, or a nameof() argument — all of which
    /// count as "read" for field-usage purposes.
    /// Also collects bare name reads, including generic names with explicit
    /// type arguments (Echo&lt;string&gt;, Grouped&lt;string&gt;), which cover
    /// access without `this.`, except when the name is only a
    /// plain-assignment target or is lexically bound to a local variable
    /// or parameter that shadows the member name.
    /// </summary>
    public static IReadOnlyList<IReadOnlySet<string>> Collect(RuleContext ctx, ClassModel cls)
    {
        var sets = new List<IReadOnlySet<string>> { UsedIn(ctx.File.Root) };
        foreach (var part in ctx.Partials.PartsInOtherFiles(cls))
            sets.Add(UsedIn(part.Node));
        return sets;
    }

    /// <summary>True when any collected set contains <paramref name="name"/>.</summary>
    public static bool Contains(this IReadOnlyList<IReadOnlySet<string>> used, string name)
    {
        foreach (var set in used)
            if (set.Contains(name)) return true;
        return false;
    }

    // Names read by a syntax tree never change, so every class and both rules share one scan per root.
    // Keyed by node identity, so nothing carries over between files or analyses.
    private static readonly ConditionalWeakTable<SyntaxNode, HashSet<string>> Scans = new();

    private static HashSet<string> UsedIn(SyntaxNode root) => Scans.GetValue(root, Scan);

    private static HashSet<string> Scan(SyntaxNode root)
    {
        var used = new HashSet<string>(StringComparer.Ordinal);
        foreach (var node in root.DescendantNodes())
            CollectUsedNode(node, used);
        return used;
    }

    private static void CollectUsedNode(SyntaxNode node, HashSet<string> used)
    {
        if (TryCollectMemberAccess(node, used)) return;
        if (TryCollectMemberBinding(node, used)) return;
        if (TryCollectInitializerAssignment(node, used)) return;
        if (TryCollectNameof(node, used)) return;
        CollectBareName(node, used);
    }

    private static bool TryCollectMemberAccess(SyntaxNode node, HashSet<string> used)
    {
        var mae = node as MemberAccessExpressionSyntax;
        if (mae is null) return false;

        if (!WriteOnlyTarget.Matches(mae))
            used.Add(mae.Name.Identifier.Text);
        return true;
    }

    private static bool TryCollectMemberBinding(SyntaxNode node, HashSet<string> used)
    {
        var binding = node as MemberBindingExpressionSyntax;
        if (binding is null) return false;

        if (!WriteOnlyTarget.Matches(binding))
            used.Add(binding.Name.Identifier.Text);
        return true;
    }

    private static bool TryCollectInitializerAssignment(SyntaxNode node, HashSet<string> used)
    {
        var aes = node as AssignmentExpressionSyntax;
        if (aes is null) return false;

        var initializer = aes.Parent as InitializerExpressionSyntax;
        if (initializer is null) return false;

        if (aes.Left is IdentifierNameSyntax lhs)
            used.Add(lhs.Identifier.Text);
        return true;
    }

    private static void CollectBareName(SyntaxNode node, HashSet<string> used)
    {
        var name = node as SimpleNameSyntax;
        if (name is null) return;
        if (IsDeclarationContext(name)) return;
        if (WriteOnlyTarget.Matches(name)) return;
        if (LexicalScopes.IsShadowed(name, name.Identifier.Text)) return;
        used.Add(name.Identifier.Text);
    }

    private static bool TryCollectNameof(SyntaxNode node, HashSet<string> used)
    {
        var inv = node as InvocationExpressionSyntax;
        if (inv is null) return false;

        var id2 = inv.Expression as IdentifierNameSyntax;
        if (id2 is null) return false;
        if (id2.Identifier.Text != "nameof") return false;
        if (inv.ArgumentList.Arguments.Count != 1) return false;

        var arg = inv.ArgumentList.Arguments[0].Expression;
        if (arg is IdentifierNameSyntax nameofArg)
            used.Add(nameofArg.Identifier.Text);
        else if (arg is MemberAccessExpressionSyntax nameofMae)
            used.Add(nameofMae.Name.Identifier.Text);
        return true;
    }

    private static bool IsDeclarationContext(SimpleNameSyntax name)
    {
        // variable declarator, field declarator, parameter — these are
        // definitions not reads; exclude them from the "used" set.
        var parent = name.Parent;
        if (parent is VariableDeclaratorSyntax vd && vd.Identifier.Text == name.Identifier.Text)
            return true;
        return false;
    }
}
