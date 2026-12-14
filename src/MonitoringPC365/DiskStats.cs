namespace MonitoringPC365;

internal readonly record struct DiskStats(double? Read, double? Written, double? Busy,
    double? Iops, double? LatencyMs)
{
    public const string All = "_Total";
    public const int GapMilliseconds = 3000;

    // The value at each timestamp describes the interval ending there.
    public static DiskStats Average(Sample[] samples, string disk, Sample start, Sample end)
    {
        var read = new WeightedMean();
        var written = new WeightedMean();
        var busy = new WeightedMean();
        var iops = new WeightedMean();
        var latency = new WeightedMean();
        for (int i = 1; i < samples.Length; i++)
        {
            var sample = samples[i];
            if (sample.Tick <= start.Tick || sample.Tick > end.Tick)
                continue;
            long duration = sample.Tick - samples[i - 1].Tick;
            if (duration is <= 0 or > GapMilliseconds)
                continue;

            var stats = sample.Disk(disk);
            read.Add(stats.Read, duration);
            written.Add(stats.Written, duration);
            busy.Add(stats.Busy, duration);
            iops.Add(stats.Iops, duration);
            latency.Add(stats.LatencyMs, duration * (stats.Iops ?? 0));
        }
        return new(read.Value, written.Value, busy.Value, iops.Value, latency.Value);
    }

    private struct WeightedMean
    {
        private double sum;
        private double weight;
        public readonly double? Value => weight > 0 ? sum / weight : null;

        public void Add(double? value, double amount)
        {
            if (value is not double number || amount <= 0)
                return;
            sum += number * amount;
            weight += amount;
        }
    }
}
