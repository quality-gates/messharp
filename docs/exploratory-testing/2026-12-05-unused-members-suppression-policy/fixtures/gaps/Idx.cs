public class Idx
{
    public int this[int index]
    {
        get { if (index > 0) { return 1; } else { return 2; } }
    }

    public int Value
    {
        get { if (Value > 0) { return 1; } else { return 2; } }
    }

    public void Run()
    {
        int Helper(int unusedArg) => 1;
        Helper(2);
    }
}
