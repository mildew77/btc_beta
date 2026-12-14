using System.Text.Json;
if (args.Length != 1) throw new ArgumentException("Pass the output snapshot JSON path.");
var snapshot = await MarketFunction.GetSnapshot();
var json = JsonSerializer.Serialize(snapshot);
using var parsed = JsonDocument.Parse(json);
var securities = parsed.RootElement.GetProperty("securities");
foreach (var symbol in new[] {"BTC", "MSTR", "ASST"})
{
    var item = securities.EnumerateArray().Single(s => s.GetProperty("symbol").GetString() == symbol);
    if (item.GetProperty("price").ValueKind != JsonValueKind.Number)
        throw new InvalidOperationException($"Required {symbol} history missing. Keep previous deployment; do not publish empty core data.");
}
var path = Path.GetFullPath(args[0]);
Directory.CreateDirectory(Path.GetDirectoryName(path)!);
await File.WriteAllTextAsync(path, json);
Console.WriteLine("Wrote market snapshot using the .NET Functions data service.");
