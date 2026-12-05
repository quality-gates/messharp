using System;
using System.Collections.Generic;
using System.Linq;

namespace Shop.Orders;

public record OrderLine(string Sku, int Quantity, decimal Price);

public sealed class OrderBook(ILogger logger, int unusedCapacity)
{
    private readonly List<OrderLine> _lines = new();
    private int _hits;
    private static int s_total;
    private readonly object _gate = new();
    private string _name = "";

    public string Name { get => _name; set => _name = value; }

    public bool? GetActive() => true;
    public System.Nullable<bool> GetReady() => true;

    public void Add(OrderLine line, bool? urgent)
    {
        lock (_gate)
        {
            _lines.Add(line);
            _hits++;
        }
        logger.Log($"added {line.Sku}");
    }

    public decimal Total()
    {
        var query = from l in _lines
                    let gross = l.Quantity * l.Price
                    where gross > 0
                    select gross;
        decimal sum = 0;
        foreach (var (sku, qty, price) in _lines)
        {
            sum += qty * price;
        }
        s_total = (int)sum;
        return query.Sum();
    }

    public void Parse(string raw)
    {
        if (int.TryParse(raw, out var parsed) && raw is { Length: > 0 } text)
        {
            Console.WriteLine(1);
        }
        try { _name = raw; }
        catch (FormatException ex) { _name = ""; }
        using var stream = new System.IO.MemoryStream();
        var (first, second) = (1, 2);
        Console.WriteLine(first);
        switch (raw.Length)
        {
            case var n when n > 3:
                break;
        }
        int counter = 0;
        counter++;
        int assigned;
        assigned = 5;
        var captured = 3;
        Func<int> f = () => captured;
        int Helper(int unusedArg) => 1;
        Console.WriteLine(f() + Helper(2));
    }

    private static void Swap(ref int a, ref int b) => (a, b) = (b, a);
    private static void Fill(out int a, out int b) => (a, b) = (1, 2);
    private static void Init(int[] data, int index) => data[index] = 0;
    private static void Self(int value) { value = 3; }
    private int Recursive(int depth) => depth <= 0 ? 0 : Recursive(depth - 1);
    private void Orphan() { }
    public int this[int index] => _lines.Count;

    public void Run()
    {
        int x = 1, y = 2;
        Swap(ref x, ref y);
        Fill(out x, out y);
        Init(new[] { x }, y);
        Self(x);
    }
}

public interface ILogger { void Log(string message); }
