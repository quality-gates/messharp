namespace Shop;

public class Prop
{
    private string _name = "";
    public string Name { get => _name; set => _name = value; }
    public int Size { get { return 1; } }
    public string Title { get => _name; init { _name = value; } }
    public int this[int index] { get => index; }
    public event System.Action Fired { add { _name = "a"; } remove { _name = "b"; } }
    public static Prop operator +(Prop left, Prop right) => left;
}
