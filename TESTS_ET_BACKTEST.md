# Tests : réalisés = AUCUN. Procédure à suivre

À ma connaissance le backtest cTrader se lance depuis cTrader Desktop (Windows/Mac), pas depuis l'iPhone
(à vérifier dans la doc). Sans PC : DryRun en Cloud = forward-test des signaux, sans risque d'ordre.

1. Backtest 12 mois : onglet Backtesting, données Tick (ou M1 si indisponible), spread variable,
   commission réelle du broker. Mettre UN seul symbole dans "Symboles" par run (EURUSD, puis XAUUSD...).
2. Walk-forward : optimiser (MinScore, MinAdx, AtrSlMult) sur 8 mois, valider sans toucher sur les 4 suivants.
3. Hors échantillon : période jamais utilisée pour l'optimisation. Rejeter si Profit Factor < 1,2 net de coûts.
4. Monte-Carlo : exporter la liste des trades (CSV), rééchantillonner 1000 fois l'ordre des trades,
   regarder le drawdown au 95e percentile.
5. Surapprentissage : peu de paramètres optimisés, plateaux de performance stables, résultats cohérents
   sur plusieurs symboles.
6. Forward : 4 à 8 semaines en DryRun ou démo avant tout argent réel.
