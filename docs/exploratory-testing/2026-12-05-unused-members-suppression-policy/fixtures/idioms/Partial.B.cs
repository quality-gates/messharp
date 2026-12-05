namespace Shop;

public partial class Account
{
    public string Describe(int _shadowed)
    {
        Audit();
        Generic<int>();
        Changed?.Invoke();
        var items = new int[Limit];
        return $"{Prefix}{_balance}{_shadowed}{items.Length}";
    }
}
