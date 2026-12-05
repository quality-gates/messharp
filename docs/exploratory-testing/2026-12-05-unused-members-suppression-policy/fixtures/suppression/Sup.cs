using System;
using System.Diagnostics.CodeAnalysis;

namespace Shop;

public class Fields
{
    [SuppressMessage("PHPMD", "UnusedPrivateField")]
    private int unusedA;
    /** @SuppressWarnings(PHPMD.UnusedPrivateField) */
    private int unusedB, unusedC;
    [SuppressMessage("PHPMD", "CamelCasePropertyName")]
    private int Bad_Field;
    [SuppressMessage("PHPMD", "CamelCasePropertyName")]
    public int bad_prop { get; set; }
    [SuppressMessage("PHPMD", "ConstantNamingConventions")]
    private const int bad_const = 1;
    [SuppressMessage("PHPMD", "ShortVariable")]
    private int q;
    [SuppressMessage("PHPMD", "UnusedPrivateMethod")]
    private void Dead() { }

    public void Params([SuppressMessage("PHPMD", "UnusedFormalParameter")] int deadParam) { }

    public void Locals()
    {
        // @SuppressWarnings(PHPMD.UnusedLocalVariable)
        int quiet = 1;
        int loud = 2;
        [SuppressMessage("PHPMD", "UnusedFormalParameter")]
        void Inner(int inner) { }
        Inner(1);
    }

    [SuppressMessage("PHPMD", "UnusedFormalParameter")]
    public Fields Make(int dead) => null;
}

[SuppressMessage("PHPMD", "UnusedFormalParameter")]
public class Primary(int deadCtor)
{
}

/// <summary>x</summary>
// @SuppressWarnings(PHPMD.ShortClassName)
public enum E { a_b }

[SuppressMessage("PHPMD", "CamelCaseParameterName")]
public record Rec(int Value)
{
    public void M(int Bad_Param) { }
}

public class PrimaryParam([SuppressMessage("PHPMD", "UnusedFormalParameter")] int deadAttr) { }

public interface IThing
{
    [SuppressMessage("PHPMD", "BooleanArgumentFlag")]
    void Flag(bool on);
}

public class Props
{
    [SuppressMessage("PHPMD", "ElseExpression")]
    public int Value
    {
        get { if (DateTime.Now.Ticks > 0) { return 1; } else { return 2; } }
    }

    [SuppressMessage("PHPMD", "ElseExpression")]
    public int this[int index]
    {
        get { if (index > 0) { return 1; } else { return 2; } }
    }

    [SuppressMessage("PHPMD", "ElseExpression")]
    public static Props operator -(Props value) { if (value == null) { return value; } else { return null; } }
}
