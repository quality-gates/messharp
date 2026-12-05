using MessSharp.Model;
using MessSharp.Rule;
using MessSharp.Rules.UnusedCode;
using Xunit;
using RuleSetType = MessSharp.Rule.RuleSet;

namespace MessSharp.Tests;

/// <summary>
/// Behavioral tests for the UnusedCode ruleset.
/// Pattern: MustHave / MustNotHave helpers over crafted fixture sources.
/// </summary>
public class UnusedCodeRulesTests
{
    // ─── helpers ────────────────────────────────────────────────────────────

    private static List<Violation> Analyze(string source) =>
        Engine.Analyze(source, MakeSet().Rules);

    private static List<Violation> AnalyzeFiles(params (string Path, string Source)[] files)
    {
        var parsed = files.Select(f => ModelBuilder.Parse(f.Path, f.Source)).ToList();
        return Engine.AnalyzeAll(parsed, new[] { MakeSet() });
    }

    private static RuleSetType MakeSet()
    {
        var rules = new List<BaseRule>
        {
            MakeRule<UnusedPrivateFieldRule>(
                "UnusedPrivateField",
                "Avoid unused private fields such as '{0}'."),
            MakeRule<UnusedLocalVariableRule>(
                "UnusedLocalVariable",
                "Avoid unused local variables such as '{0}'."),
            MakeRule<UnusedPrivateMethodRule>(
                "UnusedPrivateMethod",
                "Avoid unused private methods such as '{0}'."),
            MakeRule<UnusedFormalParameterRule>(
                "UnusedFormalParameter",
                "Avoid unused parameters such as '{0}'."),
        };
        var set = new RuleSetType { Name = "unusedcode" };
        foreach (var r in rules) set.Rules.Add(r);
        return set;
    }

    private static T MakeRule<T>(string name, string message,
        Dictionary<string, string>? props = null) where T : BaseRule, new()
    {
        return new T
        {
            Name = name,
            Message = message,
            Priority = 3,
            SetName = "unusedcode",
            ExternalUrl = "",
            Description = "",
            Since = "0.2",
            RuleProps = props is null ? Properties.Empty : new Properties(props),
        };
    }

    private static void MustHave(List<Violation> violations, params string[] ruleNames)
    {
        foreach (var name in ruleNames)
        {
            Assert.True(
                violations.Any(v => v.Rule.Name == name),
                $"Expected violation '{name}' not found. Found: {string.Join(", ", violations.Select(v => v.Rule.Name))}");
        }
    }

    private static void MustNotHave(List<Violation> violations, params string[] ruleNames)
    {
        foreach (var name in ruleNames)
        {
            Assert.False(
                violations.Any(v => v.Rule.Name == name),
                $"Unexpected violation '{name}' was reported.");
        }
    }

    // ─── UnusedPrivateField ─────────────────────────────────────────────────

    [Fact]
    public void UnusedPrivateField_UnusedField_Fires()
    {
        var src = @"
public class Foo
{
    private int _unused;
    private int _used;
    public int GetUsed() { return _used; }
}";
        var vs = Analyze(src);
        MustHave(vs, "UnusedPrivateField");
        Assert.Contains(vs, v => v.Rule.Name == "UnusedPrivateField"
            && v.Description.Contains("_unused"));
    }

    [Fact]
    public void UnusedPrivateField_UsedField_NoFire()
    {
        var src = @"
public class Foo
{
    private int _x;
    public int Get() { return _x; }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedPrivateField");
    }

    [Fact]
    public void UnusedPrivateField_WriteOnlyAssignment_Fires()
    {
        var src = @"
class C
{
    private int x;
    public void Set() { x = 1; }
}";
        var vs = Analyze(src);
        MustHave(vs, "UnusedPrivateField");
    }

    [Fact]
    public void UnusedPrivateField_WriteOnlyMemberAssignment_Fires()
    {
        var src = @"
class C
{
    private int x;
    public void Set() { this.x = 1; }
}";
        var vs = Analyze(src);
        MustHave(vs, "UnusedPrivateField");
    }

    [Fact]
    public void UnusedPrivateField_CompoundAssignmentReadsField_NoFire()
    {
        var src = @"
class C
{
    private int x;
    public void Increment() { x += 1; }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedPrivateField");
    }

    [Fact]
    public void UnusedPrivateField_ObjectInitializerKeyCountsAsUse_NoFire()
    {
        var src = @"
class C
{
    private int x;
    public C Create() { return new C { x = 1 }; }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedPrivateField");
    }

    [Fact]
    public void UnusedPrivateField_UsedViaMemberAccess_NoFire()
    {
        // this._x counts as a use
        var src = @"
public class Foo
{
    private int _x;
    public int Get() { return this._x; }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedPrivateField");
    }

    [Fact]
    public void UnusedPrivateField_UsedViaNameof_NoFire()
    {
        var src = @"
public class Foo
{
    private int _x;
    public string Name() { return nameof(_x); }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedPrivateField");
    }

    [Fact]
    public void UnusedPrivateField_PublicField_NotChecked()
    {
        // Public fields are not private → should not fire UnusedPrivateField
        var src = @"
public class Foo
{
    public int Unused;
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedPrivateField");
    }

    [Fact]
    public void UnusedPrivateField_ExactMessage()
    {
        var src = @"
public class Foo
{
    private int _dead;
}";
        var vs = Analyze(src);
        var v = Assert.Single(vs.Where(v => v.Rule.Name == "UnusedPrivateField"));
        Assert.Equal("Avoid unused private fields such as '_dead'.", v.Description);
    }

    [Fact]
    public void UnusedPrivateField_ReportsFieldLine_NotClassLine()
    {
        var src = @"
public class Foo
{
    private int _dead;
}";
        var vs = Analyze(src);
        var v = Assert.Single(vs.Where(v => v.Rule.Name == "UnusedPrivateField"));
        Assert.Equal(4, v.BeginLine);
    }

    [Fact]
    public void UnusedPrivateField_NestedClass_Fires()
    {
        var src = @"
public class Outer
{
    public class Inner
    {
        private int _dead;
    }
}";
        var vs = Analyze(src);
        MustHave(vs, "UnusedPrivateField");
        var v = Assert.Single(vs.Where(v => v.Rule.Name == "UnusedPrivateField"));
        Assert.Contains("_dead", v.Description);
        Assert.Equal(6, v.BeginLine);
        Assert.Equal("Inner", v.Class);
    }

    // ─── private protected (issue #139) ────────────────────────────────────

    [Fact]
    public void UnusedPrivateField_PrivateProtectedField_NotChecked()
    {
        // private protected escapes the containing file to derived types in
        // the same assembly, so it must not be treated as private.
        var src = @"
public class Foo
{
    private protected int _protectedField;
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedPrivateField");
    }

    [Fact]
    public void UnusedPrivateMethod_PrivateProtectedMethod_NotChecked()
    {
        var src = @"
public class Foo
{
    private protected void ProtectedMethod() {}
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedPrivateMethod");
    }

    [Fact]
    public void UnusedPrivateField_ProtectedPrivateField_NotChecked()
    {
        // Modifier order is not significant; "protected private" is the
        // same accessibility as "private protected".
        var src = @"
public class Foo
{
    protected private int _protectedField;
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedPrivateField");
    }

    // ─── shadowing (issue #90) ───────────────────────────────────────────────

    [Fact]
    public void UnusedPrivateField_ParameterShadowing_Fires()
    {
        var src = @"
public class FieldShadowing
{
    private int value;
    public void Use(int value)
    {
        System.Console.WriteLine(value);
    }
}";
        var vs = Analyze(src);
        var v = Assert.Single(vs.Where(v => v.Rule.Name == "UnusedPrivateField"));
        Assert.Contains("value", v.Description);
    }

    [Fact]
    public void UnusedPrivateField_LocalShadowing_Fires()
    {
        var src = @"
public class FieldShadowing
{
    private int value;
    public void Use()
    {
        int value = 5;
        System.Console.WriteLine(value);
    }
}";
        var vs = Analyze(src);
        var v = Assert.Single(vs.Where(v => v.Rule.Name == "UnusedPrivateField"));
        Assert.Contains("value", v.Description);
    }

    [Fact]
    public void UnusedPrivateField_OtherInstanceAccess_NoFire()
    {
        // Reading a private field through another instance of the same class
        // is legal C# and must still count as a use.
        var src = @"
public class FieldShadowing
{
    private int value;
    public int ReadOther(FieldShadowing other)
    {
        return other.value;
    }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedPrivateField");
    }

    [Fact]
    public void UnusedPrivateMethod_ParameterShadowing_Fires()
    {
        var src = @"
public class MethodShadowing
{
    private void Helper() {}
    public void Use(int Helper)
    {
        System.Console.WriteLine(Helper);
    }
}";
        var vs = Analyze(src);
        var v = Assert.Single(vs.Where(v => v.Rule.Name == "UnusedPrivateMethod"));
        Assert.Contains("Helper", v.Description);
    }

    [Fact]
    public void UnusedPrivateField_CatchVariableShadowing_NoFalsePositive()
    {
        // Issue #130: a catch variable must shadow members only within its
        // catch clause, not across the entire enclosing method body.
        var src = @"
public class CatchRepro
{
    private object ex;

    public void HandleError()
    {
        Log(ex);

        try
        {
            DoWork();
        }
        catch (System.Exception ex)
        {
            Handle(ex);
        }
    }

    private void Log(object o) { }
    private void DoWork() { }
    private void Handle(object o) { }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedPrivateField");
        MustNotHave(vs, "UnusedPrivateMethod");
    }

    [Fact]
    public void UnusedPrivateMethod_CatchVariableShadowing_NoFalsePositive()
    {
        // Issue #130: `ex()` called before the try block is a real method
        // use; the catch variable `ex` must not shadow it method-wide.
        var src = @"
public class CatchRepro
{
    public void HandleError()
    {
        ex();

        try
        {
            DoWork();
        }
        catch (System.Exception ex)
        {
            Handle(ex);
        }
    }

    private void ex() { }
    private void DoWork() { }
    private void Handle(object o) { }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedPrivateMethod");
    }

    [Fact]
    public void UnusedLocalVariable_CatchVariableUsedInClause_NoFire()
    {
        // A catch variable used inside its clause is not an unused local.
        var src = @"
public class Foo
{
    public void Bar()
    {
        try
        {
        }
        catch (System.Exception ex)
        {
            _ = ex;
        }
    }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedLocalVariable");
    }

    [Fact]
    public void UnusedPrivateField_ForeachVariableShadowing_NoFalsePositive()
    {
        // Issue #130 (companion): a foreach iteration variable shadows only
        // within the foreach statement, not the entire enclosing block.
        var src = @"
public class ForeachRepro
{
    private int item;

    public void Process()
    {
        System.Console.WriteLine(item);

        foreach (var item in new[] { 1, 2 })
        {
            System.Console.WriteLine(item);
        }
    }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedPrivateField");
    }

    [Fact]
    public void UnusedLocalVariable_ForeachVariableUsedInLoop_NoFire()
    {
        var src = @"
public class Foo
{
    public void Bar()
    {
        foreach (var x in new[] { 1, 2 })
        {
            _ = x;
        }
    }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedLocalVariable");
    }

    // ─── UnusedLocalVariable ────────────────────────────────────────────────

    [Fact]
    public void UnusedLocalVariable_UnusedLocal_Fires()
    {
        var src = @"
public class Foo
{
    public void Bar()
    {
        int unused = 5;
    }
}";
        var vs = Analyze(src);
        MustHave(vs, "UnusedLocalVariable");
        Assert.Contains(vs, v => v.Rule.Name == "UnusedLocalVariable"
            && v.Description.Contains("unused"));
    }

    [Fact]
    public void UnusedLocalVariable_DeclarationPattern_Fires()
    {
        var src = @"
class C
{
    public void M()
    {
        if (new object() is int unused) { }
    }
}";
        var vs = Analyze(src);
        Assert.Contains(vs, v => v.Rule.Name == "UnusedLocalVariable"
            && v.BeginLine == 6
            && v.Description.Contains("unused"));
    }

    [Fact]
    public void UnusedLocalVariable_DeconstructionLocals_FiresIncludingNestedNames()
    {
        var src = @"
public class C
{
    public void M()
    {
        var (x, (y, _)) = (1, (2, 3));
    }
}";
        var violations = Analyze(src)
            .Where(v => v.Rule.Name == "UnusedLocalVariable")
            .ToList();

        Assert.Equal(2, violations.Count);
        Assert.Contains(violations, v => v.Description.Contains("x") && v.BeginLine == 6);
        Assert.Contains(violations, v => v.Description.Contains("y") && v.BeginLine == 6);
    }

    [Fact]
    public void UnusedLocalVariable_ReadDeclarationPattern_NoFire()
    {
        var src = @"
class C
{
    public void M()
    {
        if (new object() is int value) { _ = value; }
    }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedLocalVariable");
    }

    [Fact]
    public void UnusedLocalVariable_DeclarationPatternDiscard_NoFire()
    {
        var src = @"
class C
{
    public void M()
    {
        if (new object() is int _) { }
    }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedLocalVariable");
    }

    [Fact]
    public void UnusedLocalVariable_SwitchAndCatchLocals_FiresOnlyForUnread()
    {
        // Issue #198: case-label patterns, switch-expression arms, and catch
        // declarations declare locals just like `is` patterns do.
        var src = @"
class C
{
    void M(object o)
    {
        if (o is string deadIs) { }

        switch (o)
        {
            case string deadCase:
                break;
        }

        _ = o switch
        {
            string deadArm => 1,
            _ => 0,
        };

        try { }
        catch (System.Exception deadCatch) { }
    }

    int Used(object o)
    {
        switch (o)
        {
            case string usedCase:
                return usedCase.Length;
            default:
                return 0;
        }
    }
}";
        var reported = Analyze(src)
            .Where(v => v.Rule.Name == "UnusedLocalVariable")
            .Select(v => (v.Description, v.BeginLine))
            .ToList();

        Assert.Equal(4, reported.Count);
        Assert.Contains(reported, r => r.Description.Contains("'deadIs'") && r.BeginLine == 6);
        Assert.Contains(reported, r => r.Description.Contains("'deadCase'") && r.BeginLine == 10);
        Assert.Contains(reported, r => r.Description.Contains("'deadArm'") && r.BeginLine == 16);
        Assert.Contains(reported, r => r.Description.Contains("'deadCatch'") && r.BeginLine == 21);
    }

    [Fact]
    public void UnusedLocalVariable_SwitchPatternReadInWhenClause_NoFire()
    {
        var src = @"
class C
{
    void M(object o)
    {
        switch (o)
        {
            case string s when s.Length > 0:
                break;
        }

        _ = o switch
        {
            int n when n > 0 => 1,
            _ => 0,
        };
    }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedLocalVariable");
    }

    [Fact]
    public void UnusedLocalVariable_SwitchArmReadInExpression_NoFire()
    {
        var src = @"
class C
{
    int M(object o) => o switch
    {
        string s => s.Length,
        _ => 0,
    };
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedLocalVariable");
    }

    [Fact]
    public void UnusedLocalVariable_TypeOnlyAndReadCatch_NoFire()
    {
        var src = @"
class C
{
    void Log(object o) { }

    void M()
    {
        try { }
        catch (System.InvalidOperationException ex) { Log(ex); }
        catch (System.Exception) { }
    }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedLocalVariable");
    }

    [Fact]
    public void UnusedLocalVariable_UsedLocal_NoFire()
    {
        var src = @"
public class Foo
{
    public int Bar()
    {
        int x = 5;
        return x;
    }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedLocalVariable");
    }

    [Fact]
    public void UnusedLocalVariable_Discard_NoFire()
    {
        // `_` is an explicit discard; should never be reported
        var src = @"
public class Foo
{
    public void Bar(int x)
    {
        _ = x;
    }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedLocalVariable");
    }

    [Fact]
    public void UnusedLocalVariable_WriteOnlyLocal_Fires()
    {
        // assigned but never read
        var src = @"
public class Foo
{
    public void Bar()
    {
        int writeOnly = 0;
        writeOnly = 5;
    }
}";
        var vs = Analyze(src);
        MustHave(vs, "UnusedLocalVariable");
    }

    [Fact]
    public void UnusedLocalVariable_TupleDeconstructionAssignment_WriteOnly_Fires()
    {
        // Issue #140: (x, y) = (1, 2); writes into existing locals x and y;
        // never reading them should still fire UnusedLocalVariable.
        var src = @"
public class Foo
{
    public void Bar()
    {
        int x;
        int y;
        (x, y) = (1, 2);
    }
}";
        var vs = Analyze(src);
        var names = vs.Where(v => v.Rule.Name == "UnusedLocalVariable")
            .Select(v => v.Description)
            .ToList();
        Assert.Contains(names, d => d.Contains("x"));
        Assert.Contains(names, d => d.Contains("y"));
    }

    [Fact]
    public void UnusedPrivateField_TupleDeconstructionAssignment_WriteOnly_Fires()
    {
        // Issue #140: (_a, _b) = (1, 2); writes into private fields _a/_b via
        // tuple deconstruction; never reading them should still fire.
        var src = @"
public class Foo
{
    private int _a;
    private int _b;

    public void Bar()
    {
        (_a, _b) = (1, 2);
    }
}";
        var vs = Analyze(src);
        MustHave(vs, "UnusedPrivateField");
        var names = vs.Where(v => v.Rule.Name == "UnusedPrivateField")
            .Select(v => v.Description)
            .ToList();
        Assert.Contains(names, d => d.Contains("_a"));
        Assert.Contains(names, d => d.Contains("_b"));
    }

    [Fact]
    public void UnusedFormalParameter_TupleDeconstructionAssignment_WriteOnly_Fires()
    {
        // Issue #140: (x, y) = (1, 2); should not count as a read of the
        // parameters x/y that are only ever assigned via deconstruction.
        var src = @"
public class Foo
{
    public void Bar(int x, int y)
    {
        (x, y) = (1, 2);
    }
}";
        var vs = Analyze(src);
        var names = vs.Where(v => v.Rule.Name == "UnusedFormalParameter")
            .Select(v => v.Description)
            .ToList();
        Assert.Contains(names, d => d.Contains("x"));
        Assert.Contains(names, d => d.Contains("y"));
    }

    [Fact]
    public void UnusedLocalVariable_OutArgument_WriteOnly_Fires()
    {
        // Issue #196: an out argument is a pure write, not a read of the local.
        var src = @"
public class Foo
{
    public void Bar() { int dead; Helper(out dead); }
    private static void Helper(out int x) => x = 1;
}";
        var vs = Analyze(src);
        Assert.Contains(vs, v => v.Rule.Name == "UnusedLocalVariable"
            && v.Description.Contains("'dead'"));
    }

    [Fact]
    public void UnusedLocalVariable_OutArgumentThenRead_NoFire()
    {
        var src = @"
public class Foo
{
    public int Bar() { int dead; Helper(out dead); return dead; }
    private static void Helper(out int x) => x = 1;
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedLocalVariable");
    }

    [Fact]
    public void UnusedLocalVariable_RefArgument_NoFire()
    {
        // A ref argument reads the caller's value, so it counts as a use.
        var src = @"
public class Foo
{
    public void Bar() { int live = 0; Helper(ref live); }
    private static void Helper(ref int x) => x++;
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedLocalVariable");
    }

    [Fact]
    public void UnusedPrivateField_OutArgument_WriteOnly_Fires()
    {
        // Issue #196: out _f and out this._f are pure writes to the field.
        var src = @"
public class Foo
{
    private int _deadOut;

    public void Bar() { Helper(out _deadOut); Helper(out this._deadOut); }
    private static void Helper(out int x) => x = 1;
}";
        var vs = Analyze(src);
        Assert.Contains(vs, v => v.Rule.Name == "UnusedPrivateField"
            && v.Description.Contains("'_deadOut'"));
    }

    [Fact]
    public void UnusedPrivateField_OutArgumentThenRead_NoFire()
    {
        var src = @"
public class Foo
{
    private int _f;

    public int Bar() { Helper(out _f); return _f; }
    private static void Helper(out int x) => x = 1;
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedPrivateField");
    }

    [Fact]
    public void UnusedPrivateField_QualifiedTupleDeconstructionTarget_WriteOnly_Fires()
    {
        var src = @"
public class Foo
{
    private int _a;
    private int _b;

    public void Bar() { (_a, this._b) = (1, 2); }
}";
        var vs = Analyze(src);
        Assert.Contains(vs, v => v.Rule.Name == "UnusedPrivateField"
            && v.Description.Contains("'_b'"));
    }

    [Fact]
    public void UnusedFormalParameter_OverwrittenByOutArgument_Fires()
    {
        // The caller's value of p is never read, same as `p = 1`.
        var src = @"
public class Foo
{
    public void Bar(int p) { Helper(out p); }
    private static void Helper(out int x) => x = 1;
}";
        var vs = Analyze(src);
        Assert.Contains(vs, v => v.Rule.Name == "UnusedFormalParameter"
            && v.Description.Contains("'p'"));
    }

    [Fact]
    public void UnusedFormalParameter_OutParameterForwardedAsOutArgument_NoFire()
    {
        var src = @"
public class Foo
{
    public void Bar(out int p) { Helper(out p); }
    private static void Helper(out int x) => x = 1;
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedFormalParameter");
    }

    [Fact]
    public void UnusedFormalParameter_RefParameterWritten_NoFire()
    {
        // Issue #223: writing a ref parameter passes state back to the caller,
        // whether by assignment, tuple deconstruction or an out argument.
        var src = @"
public class Foo
{
    public void WriteRef(ref int counter) { counter = 1; }
    public void TupleRef(ref int a, ref int b) { (a, b) = (1, 2); }
    public void OutArgRef(ref int forwarded) { Helper(out forwarded); }
    private static void Helper(out int x) => x = 1;
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedFormalParameter");
    }

    [Fact]
    public void UnusedFormalParameter_RefParameterNeverTouched_Fires()
    {
        var src = @"
public class Foo
{
    public void Bar(ref int counter) { }
}";
        var vs = Analyze(src);
        Assert.Contains(vs, v => v.Rule.Name == "UnusedFormalParameter"
            && v.Description.Contains("'counter'"));
    }

    [Fact]
    public void UnusedPrivateField_RefArgument_NoFire()
    {
        var src = @"
public class Foo
{
    private int _a;
    private int _b;

    public void Bar() { Helper(ref _a); Helper(ref this._b); }
    private static void Helper(ref int x) => x++;
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedPrivateField");
    }

    [Fact]
    public void UnusedLocalVariable_ExceptionsProperty_Suppresses()
    {
        var src = @"
public class Foo
{
    public void Bar()
    {
        int ignored = 5;
    }
}";
        var sf = ModelBuilder.Parse("fixture.cs", src);
        var rule = MakeRule<UnusedLocalVariableRule>(
            "UnusedLocalVariable",
            "Avoid unused local variables such as '{0}'.",
            new Dictionary<string, string> { ["exceptions"] = "ignored" });
        var set = new RuleSetType { Name = "unusedcode" };
        set.Rules.Add(rule);
        var vs = Engine.Analyze(sf, new[] { set });
        MustNotHave(vs, "UnusedLocalVariable");
    }

    [Fact]
    public void UnusedLocalVariable_OutVar_Used_NoFire()
    {
        var src = @"
public class Foo
{
    public void Bar()
    {
        if (int.TryParse(""1"", out var n))
        {
            _ = n;
        }
    }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedLocalVariable");
    }

    [Fact]
    public void UnusedLocalVariable_ExactMessage()
    {
        var src = @"
public class Foo
{
    public void Bar()
    {
        int deadVar = 0;
    }
}";
        var vs = Analyze(src);
        var v = Assert.Single(vs.Where(v => v.Rule.Name == "UnusedLocalVariable"));
        Assert.Equal("Avoid unused local variables such as 'deadVar'.", v.Description);
    }

    [Fact]
    public void UnusedLocalVariable_ForLoopUnusedVar_Fires()
    {
        var src = @"
public class Foo
{
    public void Bar()
    {
        for (int unused = 0, i = 0; i < 10; i++)
        {
        }
    }
}";
        var vs = Analyze(src);
        MustHave(vs, "UnusedLocalVariable");
        Assert.Contains(vs, v => v.Rule.Name == "UnusedLocalVariable"
            && v.Description.Contains("unused"));
    }

    [Fact]
    public void UnusedLocalVariable_UsingStatementDisposedOnly_NoFire()
    {
        var src = @"
public class Foo
{
    public void Bar()
    {
        using (var deadClassic = new System.IO.MemoryStream())
        {
        }
    }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedLocalVariable");
    }

    [Fact]
    public void UnusedLocalVariable_UsingDeclarationDisposedOnly_NoFire()
    {
        var src = @"
public class Foo
{
    public void Bar()
    {
        using var deadUsing = new System.IO.MemoryStream();
    }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedLocalVariable");
    }

    [Fact]
    public void UnusedLocalVariable_AwaitUsingDeclarationDisposedOnly_NoFire()
    {
        var src = @"
public class Foo
{
    public async System.Threading.Tasks.Task Bar()
    {
        await using var deadAwait = new System.IO.MemoryStream();
    }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedLocalVariable");
    }

    [Fact]
    public void UnusedLocalVariable_UndisposedResource_Fires()
    {
        var src = @"
public class Foo
{
    public void Bar()
    {
        var dead = new System.IO.MemoryStream();
    }
}";
        var vs = Analyze(src);
        Assert.Contains(vs, v => v.Rule.Name == "UnusedLocalVariable"
            && v.Description.Contains("'dead'"));
    }

    [Fact]
    public void UnusedLocalVariable_FixedStatementUnusedVar_Fires()
    {
        var src = @"
public class Foo
{
    public unsafe void Bar()
    {
        int[] arr = new int[5];
        fixed (int* unused = arr)
        {
        }
    }
}";
        var vs = Analyze(src);
        MustHave(vs, "UnusedLocalVariable");
        Assert.Contains(vs, v => v.Rule.Name == "UnusedLocalVariable"
            && v.Description.Contains("unused"));
    }

    // ─── UnusedPrivateMethod ─────────────────────────────────────────────────

    [Fact]
    public void UnusedPrivateMethod_ExplicitInterfaceImplementation_NotChecked()
    {
        var src = @"
public interface IWorker
{
    void Run(bool flag);
}

public class Worker : IWorker
{
    void IWorker.Run(bool flag) {}
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedPrivateMethod");
    }

    [Fact]
    public void UnusedPrivateMethod_QualifiedExplicitInterfaceImplementation_NotChecked()
    {
        var src = @"
namespace Contracts
{
    public interface IWorker
    {
        void Run();
    }
}

public class Worker : Contracts.IWorker
{
    void Contracts.IWorker.Run() {}
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedPrivateMethod");
    }

    [Fact]
    public void UnusedPrivateMethod_GenericExplicitInterfaceImplementation_NotChecked()
    {
        var src = @"
public interface IWorker<T>
{
    void Run();
}

public class Worker : IWorker<string>
{
    void IWorker<string>.Run() {}
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedPrivateMethod");
    }

    [Fact]
    public void UnusedPrivateMethod_UnusedMethod_Fires()
    {
        var src = @"
public class Foo
{
    private void Dead() {}
}";
        var vs = Analyze(src);
        MustHave(vs, "UnusedPrivateMethod");
        Assert.Contains(vs, v => v.Rule.Name == "UnusedPrivateMethod"
            && v.Description.Contains("Dead"));
    }

    [Fact]
    public void UnusedPrivateMethod_UsedMethod_NoFire()
    {
        var src = @"
public class Foo
{
    private int Helper() { return 1; }
    public int Run() { return Helper(); }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedPrivateMethod");
    }

    [Fact]
    public void UnusedPrivateMethod_UsedAsMethodGroup_NoFire()
    {
        var src = @"
using System;
public class Foo
{
    private int Compute() { return 1; }
    public Func<int> Get() { return Compute; }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedPrivateMethod");
    }

    [Fact]
    public void UnusedPrivateMethod_GenericBareCall_NoFire()
    {
        // Issue #294: an unqualified call with explicit type arguments
        // (GenericNameSyntax) is a use of the method.
        var src = @"
public class Foo
{
    private static int Echo<T>(int value) => value;
    public int Run() { return Echo<string>(1); }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedPrivateMethod");
    }

    [Fact]
    public void UnusedPrivateMethod_GenericMethodGroup_NoFire()
    {
        // Issue #294: a bare generic method group is a use of the method.
        var src = @"
using System;
public class Foo
{
    private static void Grouped<T>() { }
    public void Run() { Action action = Grouped<string>; action(); }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedPrivateMethod");
    }

    [Fact]
    public void UnusedPrivateMethod_ConditionalGenericCall_NoFire()
    {
        // Issue #294: a conditional-access generic call is a use of the method.
        var src = @"
public class Foo
{
    private void Reset<T>() { }
    public void Run(Foo other) { other?.Reset<int>(); }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedPrivateMethod");
    }

    [Fact]
    public void UnusedPrivateMethod_GenericCallParameterShadowing_Fires()
    {
        // A GenericName shadowed by a parameter is not a member use.
        var src = @"
public class Foo
{
    private void Helper<T>() { }
    public void Use(int Helper) { Helper<string>(); }
}";
        var vs = Analyze(src);
        MustHave(vs, "UnusedPrivateMethod");
        Assert.Contains(vs, v => v.Rule.Name == "UnusedPrivateMethod"
            && v.Description.Contains("Helper"));
    }

    [Fact]
    public void UnusedPrivateMethod_GenericCallLocalShadowing_Fires()
    {
        // A GenericName shadowed by a local variable is not a member use.
        var src = @"
public class Foo
{
    private void Helper<T>() { }
    public void Use() { int Helper = 0; Helper<string>(); }
}";
        var vs = Analyze(src);
        MustHave(vs, "UnusedPrivateMethod");
        Assert.Contains(vs, v => v.Rule.Name == "UnusedPrivateMethod"
            && v.Description.Contains("Helper"));
    }

    [Fact]
    public void UnusedPrivateMethod_PublicMethod_NotChecked()
    {
        var src = @"
public class Foo
{
    public void Dead() {}
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedPrivateMethod");
    }

    [Fact]
    public void UnusedPrivateMethod_Constructor_NotChecked()
    {
        // Private constructors should not be flagged as unused methods
        var src = @"
public class Foo
{
    private Foo() {}
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedPrivateMethod");
    }

    [Fact]
    public void UnusedPrivateMethod_EntryPoint_ImplicitPrivateStaticVoid_NotChecked()
    {
        // Issue #295: the runtime calls Main; it needs no source reference.
        var src = @"
using System;

namespace App;

internal class Program
{
    static void Main(string[] args)
    {
        Console.Write(1);
    }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedPrivateMethod");
    }

    [Fact]
    public void UnusedPrivateMethod_EntryPoint_PrivateAsyncTaskInt_NotChecked()
    {
        // Issue #295: private static async Task<int> Main in a static class.
        var src = @"
using System.Threading.Tasks;

static class Program
{
    private static async Task<int> Main(string[] args)
    {
        await Task.Delay(0);
        return 0;
    }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedPrivateMethod");
    }

    [Theory]
    [InlineData("class P { static void Main(string[] a) { } }")]
    [InlineData("class P { private static void Main(string[] a) { } }")]
    [InlineData("class P { static void Main() { } }")]
    [InlineData("class P { static int Main(string[] a) { } }")]
    [InlineData("class P { static System.Int32 Main(string[] a) { } }")]
    [InlineData("class P { static global::System.Int32 Main(string[] a) { } }")]
    [InlineData("class P { static System.Threading.Tasks.Task Main(string[] a) { } }")]
    [InlineData("class P { static System.Threading.Tasks.Task<int> Main(string[] a) { } }")]
    [InlineData("class P { static global::System.Threading.Tasks.Task<int> Main(string[] a) { } }")]
    [InlineData("class P { private static async System.Threading.Tasks.Task<int> Main(string[] a) { } }")]
    [InlineData("class P { static void Main(params string[] a) { } }")]
    [InlineData("class P { static void Main(string[] a = null) { } }")]
    [InlineData("class P { static unsafe void Main(string[] a) { } }")]
    [InlineData("class P { static void Main(String[] a) { } }")]
    [InlineData("class P { static void Main(System.String[] a) { } }")]
    [InlineData("class P { static void Main(global::System.String[] a) { } }")]
    [InlineData("class P { static void Main(string?[] a) { } }")]
    [InlineData("class P { static void Main(string[]? a) { } }")]
    [InlineData("class P { static System.Threading.Tasks.Task<int>? Main(string[] a) { } }")]
    [InlineData("struct P { static void Main(string[] a) { } }")]
    public void UnusedPrivateMethod_EntryPointShapes_NotChecked(string src)
    {
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedPrivateMethod");
    }

    [Theory]
    [InlineData("class P { void Main(string[] a) { } }")]
    [InlineData("class P { static string Main(string[] a) { } }")]
    [InlineData("class P { static void Main(int x) { } }")]
    [InlineData("class P { static void Main(string[] a, string[] b) { } }")]
    [InlineData("class P { static void Main<T>(string[] a) { } }")]
    [InlineData("class P<T> { static void Main(string[] a) { } }")]
    [InlineData("class P { static async void Main(string[] a) { } }")]
    [InlineData("class P { static async int Main(string[] a) { } }")]
    [InlineData("class P { static System.Threading.Tasks.ValueTask<int> Main(string[] a) { } }")]
    [InlineData("class P { static void Main(string[,] a) { } }")]
    [InlineData("class P { static void Main(string[][] a) { } }")]
    [InlineData("class P { static void Main(ref string[] a) { } }")]
    [InlineData("class P { static int? Main(string[] a) { } }")]
    [InlineData("class P { static System.Threading.Tasks.Task<int?> Main(string[] a) { } }")]
    [InlineData("class P { static void NotMain(string[] a) { } }")]
    [InlineData("class P { static void main(string[] a) { } }")]
    [InlineData("class P { static void Main(string a) { } }")]
    [InlineData("class P { static void Main(object[] a) { } }")]
    public void UnusedPrivateMethod_NonEntryPointMainShapes_Fire(string src)
    {
        var vs = Analyze(src);
        MustHave(vs, "UnusedPrivateMethod");
    }

    [Fact]
    public void UnusedPrivateMethod_NestedClass_Fires()
    {
        var src = @"
public class Outer
{
    public class Inner
    {
        private void Dead() {}
    }
}";
        var vs = Analyze(src);
        MustHave(vs, "UnusedPrivateMethod");
        var v = Assert.Single(vs.Where(v => v.Rule.Name == "UnusedPrivateMethod"));
        Assert.Contains("Dead", v.Description);
        Assert.Equal(6, v.BeginLine);
        Assert.Equal("Inner", v.Class);
    }

    // ─── UnusedFormalParameter ───────────────────────────────────────────────

    [Fact]
    public void UnusedFormalParameter_UnusedParam_Fires()
    {
        var src = @"
public class Foo
{
    private void Bar(int unused)
    {
    }
}";
        var vs = Analyze(src);
        MustHave(vs, "UnusedFormalParameter");
        Assert.Contains(vs, v => v.Rule.Name == "UnusedFormalParameter"
            && v.Description.Contains("unused"));
    }

    [Fact]
    public void UnusedFormalParameter_UsedParam_NoFire()
    {
        var src = @"
public class Foo
{
    private int Add(int a, int b) { return a + b; }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedFormalParameter");
    }

    [Fact]
    public void UnusedFormalParameter_CompoundAssignmentReadsParam_NoFire()
    {
        var src = @"
public class Worker
{
    public void Accumulate(int count)
    {
        count += 1;
    }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedFormalParameter");
    }

    [Fact]
    public void UnusedFormalParameter_DiscardParam_NoFire()
    {
        // `_` is an explicit discard parameter
        var src = @"
public class Foo
{
    private void Bar(int _) { }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedFormalParameter");
    }

    [Fact]
    public void UnusedFormalParameter_UsedInExpressionBody_NoFire()
    {
        var src = @"
public class Foo
{
    private int Double(int x) => x * 2;
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedFormalParameter");
    }

    [Fact]
    public void UnusedFormalParameter_AbstractMethod_NoFire()
    {
        // Abstract methods have no body — should not fire
        var src = @"
public abstract class Foo
{
    public abstract void Bar(int x);
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedFormalParameter");
    }

    [Fact]
    public void UnusedFormalParameter_OutParameterAssigned_NoFire()
    {
        var src = @"
public class Foo
{
    public bool TryParse(string s, out int val)
    {
        val = 1;
        return s.Length > 0;
    }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedFormalParameter");
    }

    [Fact]
    public void UnusedFormalParameter_OutParameterUnassigned_Fires()
    {
        var src = @"
public class Foo
{
    public bool TryParse(string s, out int val)
    {
        return s.Length > 0;
    }
}";
        var vs = Analyze(src);
        MustHave(vs, "UnusedFormalParameter");
    }

    [Fact]
    public void UnusedFormalParameter_OutParametersAssignedByTupleDeconstruction_NoFire()
    {
        // Issue #188: (x, y) = (1, 2); assigns both out parameters.
        var src = @"
public class Foo
{
    public void Bar(out int x, out int y)
    {
        (x, y) = (1, 2);
    }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedFormalParameter");
    }

    [Fact]
    public void UnusedFormalParameter_OutParameterAssignedByNestedTupleDeconstruction_NoFire()
    {
        var src = @"
public class Foo
{
    public void Bar(out int x, out int y)
    {
        (x, (y, _)) = (1, (2, 3));
    }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedFormalParameter");
    }

    // ─── combined fixture ────────────────────────────────────────────────────

    [Fact]
    public void AllFourRules_FireOnCombinedFixture()
    {
        var src = @"
public class Widget
{
    private int _dead;
    private int _used;

    public int GetUsed() { return _used; }

    private void DeadMethod() {}

    private void Live(int spare)
    {
        int writeOnly = 0;
        writeOnly = 5;
    }
}";
        var vs = Analyze(src);
        MustHave(vs,
            "UnusedPrivateField",
            "UnusedPrivateMethod",
            "UnusedFormalParameter",
            "UnusedLocalVariable");
    }

    [Fact]
    public void UnusedFormalParameter_MemberAccessWithSameNameDoesNotCountAsRead_Fires()
    {
        var src = @"
public class Person
{
    public int id { get; set; }
}

public class Repro
{
    public void TestParam(int id, Person p)
    {
        System.Console.WriteLine(p.id);
    }
}";
        var vs = Analyze(src);
        MustHave(vs, "UnusedFormalParameter");
        Assert.Contains(vs, v => v.Rule.Name == "UnusedFormalParameter"
            && v.Description.Contains("id"));
    }

    [Fact]
    public void UnusedLocalVariable_MemberAccessWithSameNameDoesNotCountAsRead_Fires()
    {
        var src = @"
public class Person
{
    public int id { get; set; }
}

public class Repro
{
    public void TestLocal(Person p)
    {
        int id = 42;
        System.Console.WriteLine(p.id);
    }
}";
        var vs = Analyze(src);
        MustHave(vs, "UnusedLocalVariable");
        Assert.Contains(vs, v => v.Rule.Name == "UnusedLocalVariable"
            && v.Description.Contains("id"));
    }

    [Fact]
    public void UnusedFormalParameter_ConditionalMemberAccessWithSameNameDoesNotCountAsRead_Fires()
    {
        var src = @"
public class Person
{
    public int id { get; set; }
}

public class Repro
{
    public void TestParam(int id, Person? p)
    {
        System.Console.WriteLine(p?.id);
    }
}";
        var vs = Analyze(src);
        MustHave(vs, "UnusedFormalParameter");
        Assert.Contains(vs, v => v.Rule.Name == "UnusedFormalParameter"
            && v.Description.Contains("id"));
    }

    [Fact]
    public void UnusedFormalParameter_NameofMemberAccessDoesNotCountAsRead_Fires()
    {
        var src = @"
public class Person
{
    public int id { get; set; }
}

public class Repro
{
    public void TestParam(int id)
    {
        System.Console.WriteLine(nameof(Person.id));
    }
}";
        var vs = Analyze(src);
        MustHave(vs, "UnusedFormalParameter");
        Assert.Contains(vs, v => v.Rule.Name == "UnusedFormalParameter"
            && v.Description.Contains("id"));
    }

    [Fact]
    public void UnusedFormalParameter_NameofBareIdentifier_CountsAsRead_NoFire()
    {
        var src = @"
public class Repro
{
    public void TestParam(int id)
    {
        System.Console.WriteLine(nameof(id));
    }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedFormalParameter");
    }

    [Fact]
    public void UnusedFormalParameter_NamedArgumentLabelDoesNotCountAsRead_Fires()
    {
        var src = @"
public class Repro
{
    private void Other(int id) {}
    public void TestParam(int id)
    {
        Other(id: 42);
    }
}";
        var vs = Analyze(src);
        MustHave(vs, "UnusedFormalParameter");
        Assert.Contains(vs, v => v.Rule.Name == "UnusedFormalParameter"
            && v.Description.Contains("id"));
    }

    [Fact]
    public void UnusedFormalParameter_MemberAccessTarget_CountsAsRead_NoFire()
    {
        var src = @"
public class Person
{
    public int id { get; set; }
}

public class Repro
{
    public void TestParam(Person p)
    {
        System.Console.WriteLine(p.id);
    }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedFormalParameter");
    }

    [Fact]
    public void UnusedFormalParameter_ThisAssignmentSourceCountsAsRead_NoFire()
    {
        var src = @"
public class Person
{
    private int id;
    public Person(int id)
    {
        this.id = id;
    }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedFormalParameter");
    }

    [Fact]
    public void UnusedFormalParameter_ThisAssignmentTargetDoesNotCountAsRead_Fires()
    {
        var src = @"
public class Person
{
    private int id;
    public Person(int id)
    {
        this.id = 0;
    }
}";
        var vs = Analyze(src);
        MustHave(vs, "UnusedFormalParameter");
        Assert.Contains(vs, v => v.Rule.Name == "UnusedFormalParameter"
            && v.Description.Contains("id"));
    }

    [Fact]
    public void UnusedFormalParameter_BaseInitializerReadsParam_NoFire()
    {
        var src = @"
public class BaseClass
{
    public BaseClass(int x) { _ = x; }
}

public class DerivedClass : BaseClass
{
    public DerivedClass(int x) : base(x)
    {
    }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedFormalParameter");
    }

    [Fact]
    public void UnusedFormalParameter_ThisInitializerReadsParam_NoFire()
    {
        var src = @"
public class DerivedClass
{
    public DerivedClass(int x) { _ = x; }

    public DerivedClass(int x, int y) : this(x + y)
    {
    }
}";
        var vs = Analyze(src);
        MustNotHave(vs, "UnusedFormalParameter");
    }

    // ─── partial types split across files (#149) ────────────────────────────

    [Fact]
    public void UnusedPrivateField_ReadInOtherFileOfPartialClass_NoFire()
    {
        var vs = AnalyzeFiles(
            ("Gauge.Part1.cs", @"
namespace Shop.Gauges;
public partial class Gauge
{
    private int reading;
}"),
            ("Gauge.Part2.cs", @"
namespace Shop.Gauges;
public partial class Gauge
{
    public int Read() => reading;
}"));
        MustNotHave(vs, "UnusedPrivateField");
    }

    [Fact]
    public void UnusedPrivateMethod_CalledFromOtherFileOfPartialClass_NoFire()
    {
        var vs = AnalyzeFiles(
            ("Widget.Part1.cs", @"
namespace Shop.Widgets;
public partial class Widget
{
    public int Size(int value) => Scale(value);
}"),
            ("Widget.Part2.cs", @"
namespace Shop.Widgets;
public partial class Widget
{
    private int Scale(int value) => value * 2;
}"));
        MustNotHave(vs, "UnusedPrivateMethod");
    }

    [Fact]
    public void UnusedPrivateField_OnlyWrittenInOtherFileOfPartialClass_Fires()
    {
        var vs = AnalyzeFiles(
            ("Gauge.Part1.cs", @"
namespace Shop.Gauges;
public partial class Gauge
{
    private int reading;
}"),
            ("Gauge.Part2.cs", @"
namespace Shop.Gauges;
public partial class Gauge
{
    public void Set(int value) => reading = value;
}"));
        MustHave(vs, "UnusedPrivateField");
    }

    [Fact]
    public void UnusedPrivateField_SameNamedNonPartialClassInOtherFile_Fires()
    {
        var vs = AnalyzeFiles(
            ("A/Gauge.cs", @"
namespace Shop.Gauges;
public class Gauge
{
    private int reading;
}"),
            ("B/Gauge.cs", @"
namespace Shop.Gauges;
public class Gauge
{
    public int Read() => reading;
}"));
        MustHave(vs, "UnusedPrivateField");
    }

    [Theory]
    [InlineData("namespace Shop.Other;\npublic partial class Gauge", "different namespace")]
    [InlineData("namespace Shop.Gauges;\npublic partial class Gauge<T>", "different arity")]
    [InlineData("namespace Shop.Gauges;\npublic partial class Other { public partial class Gauge { public int Read() => reading; } }\npublic partial class Unused", "different containing type")]
    public void UnusedPrivateField_UsedOnlyInDifferentPartialType_Fires(string otherType, string reason)
    {
        var vs = AnalyzeFiles(
            ("Gauge.cs", @"
namespace Shop.Gauges;
public partial class Outer
{
    public partial class Gauge
    {
        private int reading;
    }
}
public partial class Gauge
{
    private int reading;
}"),
            ("Other.cs", otherType + " { public int Read() => reading; }"));
        Assert.True(
            vs.Count(v => v.Rule.Name == "UnusedPrivateField") == 2,
            $"Expected both 'reading' fields reported ({reason}).");
    }


    // ─── UnusedFormalParameter: primary constructors (issue #199) ─────────────

    [Theory]
    [InlineData("public class Foo(int unused) { public int Value => 1; }", "class")]
    [InlineData("public struct Foo(int unused) { public int Value => 1; }", "struct")]
    [InlineData("public class Foo(int unused) { public int M(int unused) => unused; }", "shadowed by a method parameter")]
    [InlineData("public class Foo(int unused) { public System.Func<int, int> F => unused => unused; }", "shadowed by a lambda parameter")]
    [InlineData("public class Foo(int unused) { public int M() { var unused = 1; return unused; } }", "shadowed by a local")]
    [InlineData("public class Foo(int unused) { public class Inner { public int unused; public int M() => unused; } }", "read only in a nested type")]
    public void UnusedFormalParameter_UnusedPrimaryConstructorParameter_Fires(string src, string reason)
    {
        var vs = Analyze(src);
        Assert.True(
            vs.Any(v => v.Rule.Name == "UnusedFormalParameter" && v.Description.Contains("'unused'")),
            $"Expected 'unused' reported ({reason}).");
    }

    [Theory]
    [InlineData("public class Foo(int used) { private readonly int _v = used; public int Value => _v; }", "field initializer")]
    [InlineData("public class Foo(int used) { public int Value => used; }", "property")]
    [InlineData("public class Foo(int used) { public int M() { return used + 1; } }", "method body")]
    [InlineData("public class Base(int x) { public int X => x; } public class Foo(int used) : Base(used);", "base constructor argument")]
    [InlineData("public class Foo(int used) { public Foo() : this(0) { } public int M() => nameof(used).Length; }", "nameof")]
    [InlineData("public record Foo(int Unused);", "positional record")]
    [InlineData("public record struct Foo(int Unused);", "positional record struct")]
    [InlineData("public partial class Foo(int unused);", "partial type")]
    [InlineData("public class Foo(int _) { }", "discard")]
    public void UnusedFormalParameter_PrimaryConstructorParameter_NoFire(string src, string reason)
    {
        var vs = Analyze(src);
        Assert.False(
            vs.Any(v => v.Rule.Name == "UnusedFormalParameter"),
            $"Unexpected UnusedFormalParameter ({reason}): {string.Join(", ", vs.Select(v => v.Description))}");
    }

    [Fact]
    public void UnusedPrivateMembers_ManyClassesSharingAParameterName_StaysLinearish()
    {
        var source = string.Join('\n', Enumerable.Range(0, 1500)
            .Select(i => $"public class C{i} {{ private int _f{i}; public int F(int value) => value; }}"));

        var watch = System.Diagnostics.Stopwatch.StartNew();
        var violations = Analyze(source);
        watch.Stop();

        Assert.Equal(1500, violations.Count(v => v.Rule.Name == "UnusedPrivateField"));
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(20), $"took {watch.Elapsed}");
    }

    [Fact]
    public void UnusedPrivateField_UsedInAnotherClassOfTheSameFile_IsStillReportedPerClass()
    {
        var violations = Analyze("""
            public class A { private int _a; public int F(int value) => value; }
            public class B { private int _b; public int G() => _b; }
            """);

        Assert.Single(violations, v => v.Rule.Name == "UnusedPrivateField");
        Assert.Contains(violations, v => v.Rule.Name == "UnusedPrivateField" && v.Description.Contains("_a"));
    }
}
