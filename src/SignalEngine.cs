using System;
using cAlgo.API;

namespace cAlgo.Robots
{
    public class Signal
    {
        public SymbolContext Ctx; public TradeType Type; public double Score;
        public double Entry, SlDist, TpDist, Atr, CostPrice;
        public override string ToString()
        {
            return string.Format("{0} {1} score={2:0} SL={3} TP={4} ATR={5}", Ctx.Name, Type, Score, SlDist, TpDist, Atr);
        }
    }

    /// <summary>
    /// Score /100 configurable (somme des poids). C'est un indice de qualité de configuration,
    /// PAS une probabilité de gain. Seuil à valider par backtest.
    /// </summary>
    public class SignalEngine
    {
        private readonly Settings _s; private readonly Log _log;
        public SignalEngine(Settings s, Log log) { _s = s; _log = log; }

        public Signal Evaluate(SymbolContext c)
        {
            double atr = c.Atr.Result.Last(1);
            if (!double.IsFinite(atr) || atr <= 0) return null;
            double baseline = 0;
            for (int k = 2; k <= 31; k++) baseline += c.Atr.Result.Last(k) / 30.0;
            if (!double.IsFinite(baseline) || baseline <= 0 || atr > 2.5 * baseline || atr < 0.4 * baseline) { _log.Debug(c.Name + " rejet: volatilité extrême ou faible"); return null; }
            double adx = c.Dms.ADX.Last(1);
            double e9 = c.E9.Result.Last(1), e21 = c.E21.Result.Last(1), e50 = c.E50.Result.Last(1);

            if (!double.IsFinite(adx) || !double.IsFinite(e9) || !double.IsFinite(e21) || !double.IsFinite(e50)) return null;
            // Filtre marché en consolidation
            if (adx < _s.MinAdx) { _log.Debug(c.Name + " rejet: consolidation (ADX " + adx.ToString("0.0") + ")"); return null; }
            if (Math.Abs(e21 - e50) < 0.15 * atr) { _log.Debug(c.Name + " rejet: EMA21/50 compressées"); return null; }

            var st = StructureAnalyzer.Analyze(c.M1);
            Signal best = null;
            foreach (int d in new[] { 1, -1 })
            {
                var sg = Build(c, st, d, atr, adx, e9, e21, e50);
                if (sg != null && (best == null || sg.Score > best.Score)) best = sg;
            }
            return best;
        }

        private Signal Build(SymbolContext c, StructureInfo st, int d, double atr, double adx, double e9, double e21, double e50)
        {
            int m5 = TrendAnalyzer.M5(c), m15 = TrendAnalyzer.M15(c), h1 = TrendAnalyzer.H1(c);
            if (m15 == -d) return null;                                             // veto : M15 opposé
            if ((d == 1 && st.ChochDown) || (d == -1 && st.ChochUp)) return null;  // veto : CHoCH contre nous

            var b = c.M1; int i = b.Count - 2;
            double o = b.OpenPrices[i], cl = b.ClosePrices[i], hi = b.HighPrices[i], lo = b.LowPrices[i];
            double range = hi - lo, body = d * (cl - o);
            bool confirm = range > 0 && body > 0 && body / range >= 0.4 && d * (cl - e9) > 0; // chandelier de confirmation
            if (!confirm) return null;

            double score = 0;
            if (m5 == d) score += _s.WHtf;
            if (m15 == d) score += _s.WHtf;
            if (h1 == d) score += _s.WHtf;

            double s1 = d * (e9 - e21), s2 = d * (e21 - e50);
            if (s1 > 0 && s2 > 0) score += _s.WStack; else if (s2 > 0) score += _s.WStack * 0.5;

            if (st.Trend == d) score += _s.WStruct;
            else if ((d == 1 && st.BosUp) || (d == -1 && st.BosDown)) score += _s.WStruct * 0.66;

            bool pulled = false;
            for (int k = 0; k < 6; k++)
            {
                int j = i - k; double e21j = c.E21.Result[j];
                if (d == 1) pulled |= b.LowPrices[j] <= e21j + 0.25 * atr;
                else pulled |= b.HighPrices[j] >= e21j - 0.25 * atr;
            }
            if (pulled) score += _s.WPull;

            if ((d == 1 && st.SweepLow) || (d == -1 && st.SweepHigh)) score += _s.WSweep;

            double rsi = c.Rsi.Result.Last(1), mh = c.Macd.Histogram.Last(1), mh2 = c.Macd.Histogram.Last(2);
            bool rsiOk = d == 1 ? (rsi >= 50 && rsi <= 72) : (rsi <= 50 && rsi >= 28);
            bool macdOk = d * mh > 0 && d * (mh - mh2) > 0;
            score += _s.WMom * 0.5 * (rsiOk ? 1 : 0) + _s.WMom * 0.5 * (macdOk ? 1 : 0);
            score += adx >= _s.MinAdx + 8 ? _s.WAdx : _s.WAdx * 0.5;

            double maxScore = 3 * _s.WHtf + _s.WStack + _s.WStruct + _s.WPull + _s.WSweep + _s.WMom + _s.WAdx;
            if (!double.IsFinite(maxScore) || maxScore <= 0) return null;
            score = 100 * score / maxScore;
            if (score < _s.MinScore) { _log.Debug(c.Name + " d=" + d + " score " + score.ToString("0") + " < seuil"); return null; }

            // ---- Niveaux SL / TP (prix) ----
            var sym = c.Symbol; double ask = sym.Ask, bid = sym.Bid, spread = ask - bid;
            double entry = d == 1 ? ask : bid;
            double mid = (ask + bid) / 2;
            if (d * (mid - e9) <= 0 || d * (mid - cl) > 0.5 * atr) { _log.Debug(c.Name + " rejet: prix live invalide ou entrée tardive"); return null; }
            double comm = _s.CommissionPerLotRT > 0 ? (_s.CommissionPerLotRT / sym.LotSize) / (sym.PipValue / sym.PipSize) : 0;
            double cost = spread + comm;
            if (!double.IsFinite(cost) || !double.IsFinite(entry) || spread < 0 || entry <= 0 || cost < 0) return null;

            if (spread > _s.MaxSpreadAtrPct / 100.0 * atr) { _log.Debug(c.Name + " rejet: spread trop large"); return null; }

            double sl = _s.AtrSlMult * atr;
            if (d == 1 && !double.IsNaN(st.LastSwingLow) && st.LastSwingLow < entry)
                sl = Math.Max(sl, entry - (st.LastSwingLow - 0.2 * atr));
            if (d == -1 && !double.IsNaN(st.LastSwingHigh) && st.LastSwingHigh > entry)
                sl = Math.Max(sl, (st.LastSwingHigh + 0.2 * atr) - entry);
            sl = Math.Max(sl, 3 * spread);
            if (sl > _s.MaxSlAtr * atr) { _log.Debug(c.Name + " rejet: SL structurel trop large"); return null; }

            // RR net >= MinRR : (tp - cost) / (sl + cost) = MinRR
            double tp = _s.MinRR * (sl + cost) + cost;
            if (tp > _s.MaxTpAtr * atr) { _log.Debug(c.Name + " rejet: TP trop lointain"); return null; }
            if (cost > _s.MaxCostTpPct / 100.0 * tp) { _log.Debug(c.Name + " rejet: coûts trop élevés vs TP"); return null; }

            return new Signal { Ctx = c, Type = d == 1 ? TradeType.Buy : TradeType.Sell, Score = score, Entry = entry, SlDist = sl, TpDist = tp, Atr = atr, CostPrice = cost };
        }
    }
}
