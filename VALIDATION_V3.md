# V3 validation — demo only
Build #13 succeeded before optional exit changes. Subsequent commits require a new build.
## Drawdown
ReferenceEquity must be manually preserved across restarts. The intrarun equity peak is not persisted; do not claim trailing drawdown compliance.
## News
NewsUtc accepts semicolon-separated UTC timestamps yyyy-MM-ddTHH:mm:ssZ. Enter verified high-impact events manually. Empty calendar means no news protection. Automatic feed not implemented.
## Costs
Obtain actual account commission schedule and round-trip cost per lot in account currency from broker. Set CommissionPerLotRT and CostsVerified only after verification. Spread is observed; slippage and swaps require separate validation.
## Telegram
No working cloud relay verified. Never commit token. Local logs remain available.
## Backtest
Use cTrader desktop/compatible CLI with actual tick data, EURUSD first, at least 12 months. Record broker, dates, spread, commissions, latency assumptions and version SHA. Use chronological 60/20/20 train/validation/test split. Compare baseline Turbo and V3, quick profit off vs percentage, reversal off/on, time exit 1/3/5/10 min. Keep risk constant. Report net profit, profit factor, expectancy, drawdown, trade count, win rate, average win/loss, costs, duration, Sharpe/Sortino with sampling convention. Stress costs and resample trade sequences. Do not select parameters using final test set.
## Results
No backtest executed. No verified profitability. Live orders blocked. No funded compliance claim.
