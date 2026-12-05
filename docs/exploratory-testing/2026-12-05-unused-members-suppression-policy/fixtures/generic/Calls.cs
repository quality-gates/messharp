namespace App;

public class Calls
{
    private static int Echo<T>(int value) => value;
    private void Reset<T>() { }

    public int Run(Calls other)
    {
        other?.Reset<int>();
        return Echo<string>(1);
    }
}
