using System;
using System.Linq;
using cAlgo.API;

namespace cAlgo.Robots
{
    /// <summary>
    /// Calcul du volume et budgets de risque. Le maximum des soldes clôturés
    /// est reconstruit depuis l'historique au redémarrage Cloud.
    /// </summary>
    public class RiskManager
    {
        private readonly Robot _r; private readonly Settings _s; private readonly Log _log;
        private double _peak;

        public RiskManager(Robot r, Settings s, Log log)
        {
            _r = r; _s = s; _log = log;
            _peak = Math.Max(s.ReferenceEquity, r.Account.Equity);
            // Remonter les clôtures depuis le solde présent. Les pics flottants
            // entre clôtures ne sont pas récupérables après un redémarrage Cloud.
            double balance = r.Account.Balance;
            foreach (var trade in r.History.OrderByDescending(t => t.ClosingTime))
            {
                if (double.IsFinite(balance)) _peak = Math.Max(_peak, balance);
                balance -= trade.NetProfit;
            }
            if (double.IsFinite(balance)) _peak = Math.Max(_peak, balance);
        }

        public void UpdatePeak()
        {
            if (double.IsFinite(_r.Account.Equity)) _peak = Math.Max(_peak, _r.Account.Equity);
        }

        public double DayClosedPnL()
        {
            DateTime day = _r.Server.Time.Date; double sum = 0;
            foreach (var t in _r.History) if (t.ClosingTime.Date == day) sum += t.NetProfit;
            return sum;
        }
        public double Floating() { double f = 0; foreach (var p in _r.Positions) f += p.NetProfit; return f; }
        public double DailyPnL() { return DayClosedPnL() + Floating(); }
        public double DayStartBalance() { return _r.Account.Balance - DayClosedPnL(); }

        /// <summary>Marge restante avant la perte journalière max (pertes flottantes incluses).</summary>
        public double DailyLossRemaining()
        {
            return DayStartBalance() * _s.MaxDailyLossPct / 100.0 + Math.Min(0, DailyPnL());
        }
        public double DrawdownRemaining()
        {
            double trailing = _peak * _s.MaxDrawdownPct / 100.0 - (_peak - _r.Account.Equity);
            double reference = _s.ReferenceEquity > 0 ? _s.ReferenceEquity : _peak;
            return Math.Min(trailing, _r.Account.Equity - reference * (1 - _s.MaxDrawdownPct / 100.0));
        }

        public int ConsecLossesToday()
        {
            DateTime day = _r.Server.Time.Date;
            var trades = _r.History.Where(t => t.Label == _s.Label && t.ClosingTime.Date == day)
                                   .OrderByDescending(t => t.ClosingTime);
            int n = 0;
            foreach (var t in trades) { if (t.NetProfit < 0) n++; else break; }
            return n;
        }

        public double OpenRisk()
        {
            double risk = 0;
            foreach (var p in _r.Positions.Where(x => x.Label == _s.Label))
            {
                var sym = _r.Symbols.GetSymbol(p.SymbolName);
                if (!p.StopLoss.HasValue) return double.PositiveInfinity;
                double lossDist = p.TradeType == TradeType.Buy ? p.EntryPrice - p.StopLoss.Value : p.StopLoss.Value - p.EntryPrice;
                if (lossDist > 0) risk += lossDist * p.VolumeInUnits * (sym.PipValue / sym.PipSize);
            }
            return risk;
        }

        public bool CorrelationOk(string symbol)
        {
            foreach (var grp in _s.CorrelationGroups.Split(';'))
            {
                var names = grp.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
                if (!names.Contains(symbol)) continue;
                foreach (var p in _r.Positions.Where(x => x.Label == _s.Label))
                    if (names.Contains(p.SymbolName)) return false;
            }
            return true;
        }

        /// <summary>Retourne le volume en unités (0 = refus). Ne dépasse jamais le risque autorisé.</summary>
        public double ComputeVolume(Signal sg, out double riskMoney, out string reason)
        {
            reason = ""; double eq = _r.Account.Equity;
            riskMoney = eq * _s.RiskPct / 100.0;
            double rem = Math.Min(DailyLossRemaining(), DrawdownRemaining());
            if (!double.IsFinite(rem) || !double.IsFinite(eq) || eq <= 0 || riskMoney > rem) { reason = "budget perte jour/drawdown insuffisant"; return 0; }
            if (OpenRisk() + riskMoney > eq * _s.MaxTotalRiskPct / 100.0) { reason = "risque total ouvert dépassé"; return 0; }

            var sym = sg.Ctx.Symbol;
            double valuePerUnitPerPrice = sym.PipValue / sym.PipSize;
            double lossPerUnit = (sg.SlDist + sg.CostPrice) * valuePerUnitPerPrice;
            if (!double.IsFinite(lossPerUnit) || lossPerUnit <= 0 || !double.IsFinite(riskMoney) || riskMoney <= 0) { reason = "perte unitaire invalide"; return 0; }

            double units = sym.NormalizeVolumeInUnits(riskMoney / lossPerUnit, RoundingMode.Down);
            if (!double.IsFinite(units) || units < sym.VolumeInUnitsMin) { reason = "volume minimum du broker > risque autorisé (aucun dépassement toléré)"; return 0; }
            if (units > sym.VolumeInUnitsMax) units = sym.NormalizeVolumeInUnits(sym.VolumeInUnitsMax, RoundingMode.Down);
            if (units < sym.VolumeInUnitsMin || units * lossPerUnit > riskMoney * (1 + 1e-9)) { reason = "volume hors budget"; return 0; }

            double margin = sym.GetEstimatedMargin(sg.Type, units);
            if (!double.IsFinite(margin) || margin < 0 || margin * _s.MarginBuffer > _r.Account.FreeMargin) { reason = "marge libre insuffisante"; return 0; }
            return units;
        }
    }
}
