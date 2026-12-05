namespace Shop;

public class Pat
{
    public int Run(object raw)
    {
        if (raw is { } recursive) { return 1; }
        if (raw is string { Length: > 0 } text) { return 2; }
        if (raw is int declared) { return 3; }
        if (raw is var anything) { return 4; }
        if (raw is (int first, int second)) { return 5; }
        if (raw is int[] and [var head, ..]) { return 6; }
        return 0;
    }
}
