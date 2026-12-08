# Validation V3 — état constaté

| Fonction | Statut |
| --- | --- |
| Compilation | Workflow GitHub Actions ; chaque nouveau commit doit avoir son propre build vert. Projet .NET 8 pour le CLI actuel. |
| Sécurité | DryRun activé par défaut ; ordres réels interdits par OnStart, SafetyManager et ExecutionManager. |
| Drawdown | Référence fixe, maximum des soldes clôturés reconstruit de l'historique disponible et pic d'equity en mémoire. Pics flottants, historique incomplet, dépôts/retraits empêchent une persistance Cloud exacte. |
| News | Filtre UTC manuel ; aucun flux automatique vérifié sur Cloud. |
| Telegram | HTTP non envoyé depuis Cloud ; aucun token dans le dépôt. |
| Commissions | Pepperstone Razor annonce à partir de 3,50 USD/lot/côté ; montant réel du compte non confirmé. |
| Historique | Dukascopy a répondu HTTP 429 aux téléchargements en CI ; workflow de recherche manuel. |
| Backtest | Aucun backtest cTrader natif sur 12 mois établi. Pas de bénéfice net ou hors échantillon validé. |

## Mesures nécessaires

Un compte **démo cTrader** doit être configuré avec identifiants en secrets GitHub Actions et coûts réels vérifiés pour permettre un backtest natif de son historique en ticks. Vérifier la compatibilité .NET 8, la taille minimum, la marge, le spread, le swap et les données disponibles du broker. Tester séparément 20 $, 50 $, 100 $ et 10 000 $ ; réserver une fenêtre chronologique finale hors échantillon et fixer les paramètres avant de la mesurer. Rapporter les rejets d'ordres, le nombre de trades, les coûts, le résultat net, le profit factor et le drawdown. Les chiffres du simulateur OHLC ne remplacent pas ces mesures.

Telegram et le calendrier automatique en temps réel exigeraient un relais externe compatible et vérifié ; son hébergement gratuit fiable sans infrastructure supplémentaire n'est pas établi. Les logs Cloud et les événements UTC saisis manuellement restent utilisables.

Sources officielles : https://help.ctrader.com/ctrader-algo/documentation/cbots/cloud-requirements/ ; https://help.ctrader.com/ctrader-cli/faq/ ; https://pepperstone.com/en/trading/trading-accounts
