namespace Shop;

public class Gen
{
    private void Generic<T>() { }
    private void Plain() { }
    private void Qualified<T>() { }
    private static void Grouped<T>() { }

    public void Run()
    {
        Generic<int>();
        Plain();
        this.Qualified<int>();
        System.Action action = Grouped<string>;
        action();
    }
}
