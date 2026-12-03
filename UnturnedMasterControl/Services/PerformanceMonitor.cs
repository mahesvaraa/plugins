using System;
using System.Diagnostics;
using OpenMod.API.Ioc;

namespace UnturnedMasterControl.Services
{
    [Service]
    public interface IPerformanceMonitor
    {
        void StartTracking(string operation);
        void StopTracking(string operation);
        double GetAverageTime(string operation);
    }

    public class PerformanceMonitor : IPerformanceMonitor
    {
        private readonly System.Collections.Generic.Dictionary<string, Stopwatch> _stopwatches = new();
        private readonly System.Collections.Generic.Dictionary<string, long> _counts = new();
        private readonly System.Collections.Generic.Dictionary<string, double> _totalTime = new();

        public void StartTracking(string operation)
        {
            if (!_stopwatches.TryGetValue(operation, out var sw))
            {
                sw = new Stopwatch();
                _stopwatches[operation] = sw;
            }
            sw.Restart();
        }

        public void StopTracking(string operation)
        {
            if (_stopwatches.TryGetValue(operation, out var sw))
            {
                sw.Stop();
                if (!_counts.ContainsKey(operation))
                {
                    _counts[operation] = 0;
                    _totalTime[operation] = 0;
                }
                _counts[operation]++;
                _totalTime[operation] += sw.Elapsed.TotalMilliseconds;
            }
        }

        public double GetAverageTime(string operation)
        {
            if (_counts.TryGetValue(operation, out var count) && count > 0)
            {
                return _totalTime[operation] / count;
            }
            return 0;
        }
    }
}
