using System.Buffers.Binary;
using System.Reflection;
using System.Text;
using Lumina.Excel;
using Lumina.Excel.Sheets;

namespace InventorySearchBar.Tests;

/// <summary>
/// Builds a real Lumina <see cref="Item"/> over a hand-made page, so the filters run their shipped code against it
/// without game data. Field positions are not hard-coded: each one is found by probing (write a marker byte, read the
/// property back), so a Lumina schema update that moves a column is followed automatically, and one that removes or
/// renames a field fails here with a clear message instead of somewhere inside a filter.
/// Only fields read straight from the page are supported (Name, LevelEquip, IsUntradable). ClassJobCategory and
/// ItemUICategory resolve through the ExcelModule (game data), so the Job and Type filters' Execute is not covered.
/// </summary>
internal static class FakeItem
{
    private const int PageSize = 4096;
    private const int ProbeRange = 1024; // the Item row is a few hundred bytes; strings live past this
    private const int StringArea = 2048;

    private static readonly ConstructorInfo PageCtor =
        typeof(ExcelPage).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public,
            null,
            [typeof(RawExcelSheet), typeof(byte[]), typeof(ushort)],
            null)
        ?? throw new InvalidOperationException("Lumina changed: ExcelPage(RawExcelSheet, byte[], ushort) not found");

    private static readonly int LevelOffset = ProbeLevel();
    private static readonly (int Offset, int Bit) UntradableFlag = ProbeUntradable();
    private static readonly int NameFieldOffset = ProbeName();

    public static Item Create(string name = "", byte level = 1, bool tradable = true)
    {
        var data = new byte[PageSize];
        data[LevelOffset] = level;
        if (!tradable)
        {
            data[UntradableFlag.Offset] |= (byte)(1 << UntradableFlag.Bit);
        }
        WriteString(data, NameFieldOffset, name);
        return Wrap(data);
    }

    private static Item Wrap(byte[] data)
    {
        var page = (ExcelPage)PageCtor.Invoke([null, data, (ushort)0]);
        return new Item(page, 0, 1);
    }

    private static void WriteString(byte[] data, int fieldOffset, string text)
    {
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(fieldOffset, 4), StringArea);
        var bytes = Encoding.UTF8.GetBytes(text);
        bytes.CopyTo(data, StringArea);
        data[StringArea + bytes.Length] = 0;
    }

    private static int ProbeLevel()
    {
        var hits = new List<int>();
        for (int k = 0; k < ProbeRange; k++)
        {
            var data = new byte[PageSize];
            data[k] = 0xA7;
            if (Wrap(data).LevelEquip == 0xA7) { hits.Add(k); }
        }
        return Single(hits, "Item.LevelEquip");
    }

    private static (int, int) ProbeUntradable()
    {
        var hits = new List<(int, int)>();
        for (int k = 0; k < ProbeRange; k++)
        {
            for (int bit = 0; bit < 8; bit++)
            {
                var data = new byte[PageSize];
                data[k] = (byte)(1 << bit);
                if (Wrap(data).IsUntradable) { hits.Add((k, bit)); }
            }
        }
        if (hits.Count != 1)
        {
            throw new InvalidOperationException($"Lumina changed: Item.IsUntradable matched {hits.Count} positions, expected 1");
        }
        return hits[0];
    }

    private static int ProbeName()
    {
        var hits = new List<int>();
        for (int k = 0; k < ProbeRange - 4; k++)
        {
            var data = new byte[PageSize];
            WriteString(data, k, "PROBE");
            try
            {
                if (Wrap(data).Name.ToString() == "PROBE") { hits.Add(k); }
            }
            catch (ArgumentOutOfRangeException)
            {
                // a misaligned read produced a string offset past the page: not this position
            }
        }
        return Single(hits, "Item.Name");
    }

    private static int Single(List<int> hits, string field) =>
        hits.Count == 1
            ? hits[0]
            : throw new InvalidOperationException($"Lumina changed: {field} matched {hits.Count} positions, expected 1");
}
