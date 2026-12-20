using ApriTweaker.Core.Models;

namespace ApriTweaker.Core.Interfaces;

public interface ISystemInfoService
{
    Task<FullSystemHardwareReport> CollectFullReportAsync(CancellationToken ct = default);
    Task<LiveSensorSnapshot> ReadLiveSensorsAsync(CancellationToken ct = default);
    string BuildTextReport(FullSystemHardwareReport report);
    string BuildJsonReport(FullSystemHardwareReport report);
}
