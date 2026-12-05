using System.Threading.Tasks;

namespace App;

public static class Entry
{
    private static async Task<int> Main(string[] args)
    {
        await Task.Delay(args.Length);
        return 0;
    }
}
