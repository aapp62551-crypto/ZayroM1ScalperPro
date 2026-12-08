using System;
using System.Collections.Generic;
using cAlgo.API;

namespace cAlgo.Robots
{
    public class StructureInfo
    {
        public int Trend;                       // +1 HH+HL, -1 LH+LL, 0 indéterminé
        public bool BosUp, BosDown, ChochUp, ChochDown, SweepLow, SweepHigh;
        public double LastSwingHigh = double.NaN, LastSwingLow = double.NaN;
    }

    /// <summary>Market structure : swings fractals 2/2 (confirmés par 2 bougies clôturées), BOS, CHoCH, faux breakouts.</summary>
    public static class StructureAnalyzer
    {
        public static StructureInfo Analyze(Bars b, int lookback = 150)
        {
            var info = new StructureInfo();
            int last = b.Count - 2; // dernière bougie clôturée
            var hi = new List<double>(); var lo = new List<double>(); int hiIdx = -1, loIdx = -1;
            for (int i = last - 2; i >= Math.Max(2, last - lookback) && (hi.Count < 2 || lo.Count < 2); i--)
            {
                double h = b.HighPrices[i], l = b.LowPrices[i];
                if (hi.Count < 2 && h > b.HighPrices[i - 1] && h > b.HighPrices[i - 2] && h > b.HighPrices[i + 1] && h > b.HighPrices[i + 2])
                { hi.Add(h); if (hiIdx < 0) hiIdx = i; }
                if (lo.Count < 2 && l < b.LowPrices[i - 1] && l < b.LowPrices[i - 2] && l < b.LowPrices[i + 1] && l < b.LowPrices[i + 2])
                { lo.Add(l); if (loIdx < 0) loIdx = i; }
            }
            if (hi.Count < 2 || lo.Count < 2) return info;
            info.LastSwingHigh = hi[0]; info.LastSwingLow = lo[0];
            bool hh = hi[0] > hi[1], hl = lo[0] > lo[1], lh = hi[0] < hi[1], ll = lo[0] < lo[1];
            info.Trend = (hh && hl) ? 1 : (lh && ll) ? -1 : 0;

            double maxC = double.MinValue, minC = double.MaxValue;
            for (int k = Math.Max(last - 7, 0); k <= last; k++)
            {
                if (k > hiIdx) maxC = Math.Max(maxC, b.ClosePrices[k]);
                if (k > loIdx) minC = Math.Min(minC, b.ClosePrices[k]);
            }
            info.BosUp = maxC > hi[0];
            info.BosDown = minC < lo[0];
            info.ChochUp = info.BosUp && info.Trend == -1;
            info.ChochDown = info.BosDown && info.Trend == 1;

            double lowL = b.LowPrices[last], highL = b.HighPrices[last], closeL = b.ClosePrices[last];
            info.SweepLow = lowL < lo[0] && closeL > lo[0];    // faux breakout baissier (piège vendeurs)
            info.SweepHigh = highL > hi[0] && closeL < hi[0];  // faux breakout haussier (piège acheteurs)
            return info;
        }
    }
}
