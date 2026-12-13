using System.Globalization;
using System.Xml.Linq;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;

namespace ApriTweaker.Engine.Services;

/// <summary>
/// Parses locale-independent XML output from powercfg /batteryreport /xml to report battery wear & cycle count.
/// </summary>
public sealed class BatteryHealthService : IBatteryHealthService
{
    private readonly ICommandRunner _runner;

    public BatteryHealthService(ICommandRunner runner)
    {
        _runner = runner;
    }

    public async Task<BatteryHealthReport> GetBatteryHealthAsync(CancellationToken ct = default)
    {
        var tempXml = Path.Combine(Path.GetTempPath(), $"apri-battery-{Guid.NewGuid():N}.xml");
        try
        {
            var (code, _, _) = await _runner.RunExecutableAsync(
                "powercfg.exe",
                ["/batteryreport", "/xml", "/output", tempXml],
                ct: ct).ConfigureAwait(false);

            if (code != 0 || !File.Exists(tempXml))
            {
                return new BatteryHealthReport(false, string.Empty, 0, 0, 0, 0);
            }

            var xml = await File.ReadAllTextAsync(tempXml, ct).ConfigureAwait(false);
            return ParseBatteryReportXml(xml);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            return new BatteryHealthReport(false, string.Empty, 0, 0, 0, 0);
        }
        finally
        {
            try { if (File.Exists(tempXml)) File.Delete(tempXml); } catch { }
        }
    }

    public static BatteryHealthReport ParseBatteryReportXml(string? xml)
    {
        if (string.IsNullOrWhiteSpace(xml))
            return new BatteryHealthReport(false, string.Empty, 0, 0, 0, 0);

        try
        {
            var doc = XDocument.Parse(xml);
            var battery = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "Battery");
            if (battery is null)
                return new BatteryHealthReport(false, string.Empty, 0, 0, 0, 0);

            string ReadStr(string localName) =>
                battery.Elements().FirstOrDefault(e => e.Name.LocalName == localName)?.Value.Trim() ?? string.Empty;

            int ReadInt(string localName) =>
                int.TryParse(ReadStr(localName), NumberStyles.Integer, CultureInfo.InvariantCulture, out var val) ? Math.Max(0, val) : 0;

            var manufacturer = ReadStr("Manufacturer");
            var id = ReadStr("Id");
            var name = string.Join(" ", new[] { manufacturer, id }.Where(s => !string.IsNullOrWhiteSpace(s)));
            var design = ReadInt("DesignCapacity");
            var full = ReadInt("FullChargeCapacity");
            var cycles = ReadInt("CycleCount");

            if (design <= 0 && full <= 0)
                return new BatteryHealthReport(false, string.Empty, 0, 0, 0, 0);

            var wear = design > 0
                ? Math.Round(Math.Clamp((1d - (double)full / design) * 100d, 0d, 100d), 1)
                : 0d;

            return new BatteryHealthReport(true, string.IsNullOrWhiteSpace(name) ? "Battery" : name, design, full, wear, cycles);
        }
        catch
        {
            return new BatteryHealthReport(false, string.Empty, 0, 0, 0, 0);
        }
    }
}
