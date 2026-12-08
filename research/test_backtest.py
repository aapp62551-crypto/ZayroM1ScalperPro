import unittest
import numpy as np
import pandas as pd
from backtest import run

class Smoke(unittest.TestCase):
    def test_flat_market_no_trades(self):
        x=pd.DataFrame({k:np.full(12100,1.1) for k in ('open','high','low','close')},index=pd.date_range('2025-01-01',periods=12100,freq='min',tz='UTC'))
        v=run(x,20,.00008,7)
        self.assertEqual(v['trades'],0)
        self.assertEqual(v['net'],0)
        self.assertIsNone(v['profit_factor'])

if __name__=='__main__': unittest.main()
