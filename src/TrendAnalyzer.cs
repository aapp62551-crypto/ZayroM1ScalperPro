using cAlgo.API;
using cAlgo.API.Indicators;

namespace cAlgo.Robots
{
    /// <summary>Tendance par timeframe, uniquement sur bougies clôturées (Last(1)).</summary>
    public static class TrendAnalyzer
    {
        public static int Dir(Bars b, ExponentialMovingAverage fast, ExponentialMovingAverage slow)
        {
            double c = b.ClosePrices.Last(1), f = fast.Result.Last(1), s = slow.Result.Last(1);
            if (c > f && f > s) return 1;
            if (c < f && f < s) return -1;
            return 0;
        }
        public static int M5(SymbolContext c) { return Dir(c.M5, c.M5E21, c.M5E50); }
        public static int M15(SymbolContext c) { return Dir(c.M15, c.M15E21, c.M15E50); }
        public static int H1(SymbolContext c)
        {
            double cl = c.H1.ClosePrices.Last(1), e50 = c.H1E50.Result.Last(1), e200 = c.H1E200.Result.Last(1);
            if (cl > e50 && e50 > e200) return 1;
            if (cl < e50 && e50 < e200) return -1;
            return 0;
        }
    }
}
