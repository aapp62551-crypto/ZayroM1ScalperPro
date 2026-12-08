import concurrent.futures as cf
import datetime as dt
import lzma, struct, urllib.request, time
import pandas as pd

def day(d):
    url=f'https://datafeed.dukascopy.com/datafeed/EURUSD/{d.year}/{d.month-1:02}/{d.day:02}/BID_candles_min_1.bi5'
    for attempt in range(3):
        try:
            with urllib.request.urlopen(url,timeout=30) as f: raw=f.read()
            if not raw: return []
            data=lzma.decompress(raw)
            return [(d+dt.timedelta(seconds=t),o/1e5,h/1e5,l/1e5,c/1e5) for t,o,c,l,h,v in struct.iter_unpack('>5If',data)]
        except Exception:
            if attempt==2: raise
            time.sleep(2**attempt)

start=dt.datetime(2025,11,1,tzinfo=dt.timezone.utc)
end=dt.datetime(2026,12,2,tzinfo=dt.timezone.utc)
days=[start+dt.timedelta(days=i) for i in range((end-start).days) if (start+dt.timedelta(days=i)).weekday()<5]
with cf.ThreadPoolExecutor(max_workers=4) as pool:
    rows=[row for batch in pool.map(day,days) for row in batch]
x=pd.DataFrame(rows,columns=['time','open','high','low','close'])
if len(x)<300000: raise RuntimeError('Insufficient historical coverage')
# Bid candles converted to approximate mid by simulator workflow.
x.to_csv('eurusd_bid.csv',index=False)
print(len(x),x.time.min(),x.time.max())
