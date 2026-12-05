namespace Shop;

public partial class Account
{
    private int _balance;
    private int _shadowed;
    private const int Limit = 10;
    private static readonly string Prefix = "x";
    private void Audit() { }
    private void Generic<T>() { }
    private event System.Action Changed;
    public static Account Create() => new() { _balance = 0 };
}
