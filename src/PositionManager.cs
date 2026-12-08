using System;
using System.Globalization;
using System.Linq;
using cAlgo.API;

namespace cAlgo.Robots
{
    /// <summary>Break-even et trailing ATR. R (risque initial en prix) est lu dans le commentaire de la position.</summary>
    public class PositionManager
    {
        private readonly Robot _r; private readonly Settings _s; private readonly Log _log; private readonly MarketScanner _sc;
        public PositionManager(Robot r, Settings s, Log log, MarketScanner sc) { _r = r; _s = s; _log = log; _sc = sc; }

        private static double ParseR(Position p, double fallback)
        {
            try
            {
                if (!string.IsNullOrEmpty(p.Comment))
                {
                    var parts = p.Comment.Split('|');
                    if (parts.Length > 1 && parts[1].StartsWith("R"))
                        return double.Parse(parts[1].Substring(1), CultureInfo.InvariantCulture);
                }
            }
            catch { }
            return fallback;
        }

        public void Manage()
        {
            if (_s.DryRun || _r.Account.IsLive) return;
            foreach (var p in _r.Positions.Where(x => x.Label == _s.Label).ToList())
            {
                var c = _sc.Find(p.SymbolName); if (c == null || !c.Ready) continue;
                if (!p.StopLoss.HasValue) { _log.Error("Position sans SL -> fermeture " + p.SymbolName); _r.ClosePosition(p); continue; }

                var sym = c.Symbol; double atr = c.Atr.Result.Last(1);
                if (!double.IsFinite(atr) || atr <= 0) continue;
                double R = ParseR(p, atr);
                if (!double.IsFinite(R) || R <= 0) R = atr;
                bool buy = p.TradeType == TradeType.Buy;
                double price = buy ? sym.Bid : sym.Ask;
                double profit = buy ? price - p.EntryPrice : p.EntryPrice - price;
                double cur = p.StopLoss.Value, target = cur;
                double minStep = Math.Max(0.1 * atr, sym.TickSize);

                if (profit >= _s.BeAtRR * R)
                {
                    // Offset the round-trip commission estimate as well as the
                    // current spread; this is only a price estimate, not a fill guarantee.
                    double commissionPrice = _s.CommissionPerLotRT > 0 && sym.PipValue > 0 && sym.LotSize > 0
                        ? (_s.CommissionPerLotRT / sym.LotSize) / (sym.PipValue / sym.PipSize) : 0;
                    double off = sym.Ask - sym.Bid + commissionPrice;
                    double be = buy ? p.EntryPrice + off : p.EntryPrice - off;
                    if (buy ? be > target : be < target) target = be;
                }
                if (profit >= _s.TrailStartRR * R)
                {
                    double tr = buy ? price - _s.TrailAtrMult * atr : price + _s.TrailAtrMult * atr;
                    if (buy ? tr > target : tr < target) target = tr;
                }
                bool better = buy ? target >= cur + minStep : target <= cur - minStep;
                if (!better) continue;

                target = Math.Round(target, sym.Digits);
                if (!double.IsFinite(target) || (buy ? target >= sym.Bid : target <= sym.Ask)) continue;
                var res = p.ModifyStopLossPrice(target);
                if (!res.IsSuccessful) _log.Debug("Modif SL refusée " + p.SymbolName + " : " + res.Error);
                else _log.Info("SL " + p.SymbolName + " -> " + Math.Round(target, sym.Digits));
            }
        }
    }
}
