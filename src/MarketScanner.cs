using System;
using System.Collections.Generic;
using cAlgo.API;
using cAlgo.API.Indicators;
using cAlgo.API.Internals;

namespace cAlgo.Robots
{
    public class SymbolContext
    {
        public string Name; public Symbol Symbol;
        public Bars M1, M5, M15, H1;
        public ExponentialMovingAverage E9, E21, E50, E200, M5E21, M5E50, M15E21, M15E50, H1E50, H1E200;
        public RelativeStrengthIndex Rsi; public MacdCrossOver Macd;
        public AverageTrueRange Atr; public DirectionalMovementSystem Dms;
        public DateTime LastBarSeen = DateTime.MinValue;
        public DateTime LastTradeAttempt = DateTime.MinValue;
        public bool Ready { get { return M1.Count > 260 && M5.Count > 60 && M15.Count > 60 && H1.Count > 210; } }
    }

    /// <summary>Charge les symboles, séries multi-timeframes et indicateurs.</summary>
    public class MarketScanner
    {
        public readonly List<SymbolContext> Contexts = new List<SymbolContext>();

        public MarketScanner(Robot r, Settings s, Log log)
        {
            foreach (var raw in s.Symbols.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string n = raw.Trim();
                if (!r.Symbols.Exists(n)) { log.Info("Symbole introuvable chez ce broker, ignoré : " + n); continue; }
                var c = new SymbolContext { Name = n, Symbol = r.Symbols.GetSymbol(n) };
                c.M1 = Load(r, TimeFrame.Minute, n, 300);
                c.M5 = Load(r, TimeFrame.Minute5, n, 80);
                c.M15 = Load(r, TimeFrame.Minute15, n, 80);
                c.H1 = Load(r, TimeFrame.Hour, n, 220);
                var ind = r.Indicators;
                c.E9 = ind.ExponentialMovingAverage(c.M1.ClosePrices, 9);
                c.E21 = ind.ExponentialMovingAverage(c.M1.ClosePrices, 21);
                c.E50 = ind.ExponentialMovingAverage(c.M1.ClosePrices, 50);
                c.E200 = ind.ExponentialMovingAverage(c.M1.ClosePrices, 200);
                c.M5E21 = ind.ExponentialMovingAverage(c.M5.ClosePrices, 21);
                c.M5E50 = ind.ExponentialMovingAverage(c.M5.ClosePrices, 50);
                c.M15E21 = ind.ExponentialMovingAverage(c.M15.ClosePrices, 21);
                c.M15E50 = ind.ExponentialMovingAverage(c.M15.ClosePrices, 50);
                c.H1E50 = ind.ExponentialMovingAverage(c.H1.ClosePrices, 50);
                c.H1E200 = ind.ExponentialMovingAverage(c.H1.ClosePrices, 200);
                c.Rsi = ind.RelativeStrengthIndex(c.M1.ClosePrices, 14);
                c.Macd = ind.MacdCrossOver(c.M1.ClosePrices, 26, 12, 9);
                c.Atr = ind.AverageTrueRange(c.M1, 14, MovingAverageType.Exponential);
                c.Dms = ind.DirectionalMovementSystem(c.M1, 14);
                Contexts.Add(c);
                log.Info("Symbole chargé : " + n);
            }
        }

        private static Bars Load(Robot r, TimeFrame tf, string sym, int need)
        {
            var b = r.MarketData.GetBars(tf, sym);
            for (int i = 0; i < 6 && b.Count < need; i++) { if (b.LoadMoreHistory() <= 0) break; }
            return b;
        }

        public SymbolContext Find(string name)
        {
            foreach (var c in Contexts) if (c.Name == name) return c;
            return null;
        }

        /// <summary>Vrai une seule fois par nouvelle bougie M1 (donc la précédente vient de se clôturer).</summary>
        public bool IsNewBar(SymbolContext c)
        {
            var t = c.M1.OpenTimes.LastValue;
            if (t == c.LastBarSeen) return false;
            c.LastBarSeen = t; return true;
        }
    }
}
