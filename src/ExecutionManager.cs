using System;
using System.Globalization;
using System.Linq;
using cAlgo.API;

namespace cAlgo.Robots
{
    public class ExecutionManager
    {
        private readonly Robot _r; private readonly Settings _s; private readonly Log _log;
        public ExecutionManager(Robot r, Settings s, Log log) { _r = r; _s = s; _log = log; }

        public int OwnPositionCount() { return _r.Positions.Count(p => p.Label == _s.Label); }
        public bool HasPosition(string sym) { return _r.Positions.Any(p => p.Label == _s.Label && p.SymbolName == sym); }

        public bool Open(Signal sg, double volume, double riskMoney)
        {
            // V3 validation: a live account never receives an order, even if
            // someone changes AllowLiveTrading after startup.
            if (_r.Account.IsLive) return false;
            var c = sg.Ctx; var sym = c.Symbol;
            c.LastTradeAttempt = _r.Server.Time;
            if (HasPosition(sym.Name)) return false;                      // pas de doublon

            double slPips = sg.SlDist / sym.PipSize, tpPips = sg.TpDist / sym.PipSize;
            string comment = "S" + sg.Score.ToString("0") + "|R" + sg.SlDist.ToString("R", CultureInfo.InvariantCulture);

            if (_s.DryRun)
            {
                _log.Info(string.Format("[DRYRUN] {0} vol={1} risque~{2:0.00} SLpips={3:0.0} TPpips={4:0.0}", sg, volume, riskMoney, slPips, tpPips));
                return true;
            }

            var res = _r.ExecuteMarketOrder(sg.Type, sym.Name, volume, _s.Label, slPips, tpPips, comment);
            if (!res.IsSuccessful) { _log.Error("Ordre refusé " + sym.Name + " : " + res.Error); return false; }

            var pos = res.Position;
            double slip = sg.Type == TradeType.Buy ? pos.EntryPrice - sg.Entry : sg.Entry - pos.EntryPrice;
            if (!pos.StopLoss.HasValue || !pos.TakeProfit.HasValue)
            {
                _log.Error("SL/TP absents après exécution -> fermeture de sécurité");
                _r.ClosePosition(pos); return false;
            }
            if (slip > _s.MaxSlippagePips * sym.PipSize)
            {
                _log.Error(string.Format("Slippage excessif ({0:0.0} pips) -> fermeture", slip / sym.PipSize));
                _r.ClosePosition(pos); return false;
            }
            _log.Info(string.Format("OUVERT {0} vol={1} entrée={2} SL={3} TP={4} slip={5:0.0}p", sg, volume, pos.EntryPrice, pos.StopLoss, pos.TakeProfit, slip / sym.PipSize));
            return true;
        }
    }
}
