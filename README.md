# Zayro M1 Scalper Pro V3

Validation en cours. Les ordres sur compte réel sont bloqués dans le code même avec AllowLive=true. DryRun=true par défaut : aucun ordre. Les ordres sur démo exigent DryRun=false, CostsVerified=true et ReferenceEquity positive. Aucune rentabilité démontrée.

## iPhone et cTrader Cloud

GitHub Actions > Build ZayroM1ScalperPro.algo > exécution réussie > Artifacts permet de télécharger le .algo depuis l'iPhone et de l'ouvrir avec cTrader Mobile. Démarrer l'instance Cloud sur un compte démo en DryRun=true. Une compilation réussie ne prouve pas le comportement à l'exécution.

## Limites vérifiées

- Cloud efface LocalStorage à chaque redémarrage. Le bot reconstruit le maximum des soldes clôturés disponibles dans History et conserve le pic d'equity durant l'instance. Les pics flottants entre clôtures ne peuvent pas être récupérés. Conserver ReferenceEquity fixe ; compte dédié sans dépôt ni retrait. Aucun trailing drawdown historique exact garanti.
- Cloud n'envoie pas les requêtes HTTP : Telegram direct et calendrier automatique HTTP ne fonctionnent pas. NewsUtc accepte des événements vérifiés au format yyyy-MM-ddTHH:mm:ssZ séparés par ;. Vide = aucun filtre.
- Les petits capitaux peuvent être bloqués par la marge et le volume minimum ; le robot ne dépasse pas le budget de risque pour forcer un trade.
- Le simulateur research/backtest.py est exploratoire et n'a pas la parité avec le robot cTrader. Les données Dukascopy ont été limitées par HTTP 429 dans GitHub Actions.

Une autre source gratuite (HistData) a permis une étude indépendante sur douze mois. Avec les coûts fixes hypothétiques de 0,8 pip et 7 USD/lot aller-retour, le modèle a simulé zéro trade à 20 $, 50 $ et 100 $, et −231,46 USD sur 10 000 $ (46 trades). Sa fenêtre hors échantillon est aussi négative. Voir [le rapport détaillé](reports/PROXY_12MO_2026-12-08.md). Il ne prouve pas la performance du cBot.

Pepperstone Razor indique une commission FX/or à partir de 3,50 USD par lot et par côté, avec arrondi pour petits lots. Vérifier les coûts exacts du compte, sa devise et son spread dans cTrader avant CostsVerified=true. Voir VALIDATION_V3.md.
