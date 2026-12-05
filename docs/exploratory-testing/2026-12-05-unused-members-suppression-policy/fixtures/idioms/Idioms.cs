using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.Serialization;

namespace App;

public partial class Idioms
{
    private const int Limit = 3;
    private const string Tag = "t";
    private int _total;
    private int[] _buffer = new int[4];
    private List<int> _items = new();
    private string _cached;
    private static readonly int Seed = 1;
    private int Width { get; set; }

    private static T Echo<T>(T value) => value;
    private bool Matches(int number) => number == Limit;
    private static int Convert<T>(int number) => number;
    private void OnTick(object sender, EventArgs e) { }

    [Obsolete(Tag)]
    public int Run(List<int> input, int start)
    {
        _total += start;
        _buffer[0] = start;
        _items.Add(start);
        _cached ??= "x";
        Width = 3;
        AppDomain.CurrentDomain.ProcessExit += OnTick;
        var offsets = new[] { 1, 2 };
        var picked = input.Where(Matches).Select(Convert<int>).ToList();
        var count = 0;
        count += Echo<int>(offsets[^1..][0]);
        var index = 0;
        _buffer[index++] = Seed;
        var box = new Box { Value = 1 };
        box.Value = 2;
        var seen = new HashSet<int>();
        seen.Add(1);
        return picked.Count switch { Limit => 1, _ => 0 };
    }

    [OnDeserialized]
    private void AfterLoad(StreamingContext context) { }
}

public class Box { public int Value { get; set; } }
