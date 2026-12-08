from pathlib import Path
from urllib.error import HTTPError
import email.utils
import datetime as dt
import lzma, struct, urllib.request, time
import pandas as pd

def day(d):
    url=f'https://datafeed.dukascopy.com/datafeed/EURUSD/{d.year}/{d.month-1:02}/{d.day:02}/BID_candles_min_1.bi5'
    cache=Path('research/cache') / (d.strftime('%Y-%m-%d')+'.bi5')
    cache.parent.mkdir(parents=True,exist_ok=True)
    for attempt in range(2):
        try:
            if cache.exists(): raw=cache.read_bytes()
            else:
                time.sleep(2)
                with urllib.request.urlopen(url,timeout=30) as f: raw=f.read()
                if raw: lzma.decompress(raw); cache.write_bytes(raw)
            if not raw: return []
            data=lzma.decompress(raw)
            return [(d+dt.timedelta(seconds=t),o/1e5,h/1e5,l/1e5,c/1e5) for t,o,c,l,h,v in struct.iter_unpack('>5If',data)]
        except HTTPError as e:
            if e.code not in (429,500,502,503,504) or attempt==1: raise
            delay=e.headers.get('Retry-After','')
            if delay.isdigit(): delay=int(delay)
            elif delay:
                delay=max(0,(email.utils.parsedate_to_datetime(delay)-dt.datetime.now(dt.timezone.utc)).total_seconds())
            else: delay=60*(2**attempt)
            print(f'HTTP {e.code}; respecting retry delay {delay}s',flush=True)
            if delay>120: raise RuntimeError('Source throttled; provide licensed history or retry later') from e
            time.sleep(max(60,delay))
        except Exception:
            if attempt==1: raise
            time.sleep(10*(attempt+1))

start=dt.datetime(2025,12,1,tzinfo=dt.timezone.utc)
end=dt.datetime(2026,12,2,tzinfo=dt.timezone.utc)
days=[start+dt.timedelta(days=i) for i in range((end-start).days) if (start+dt.timedelta(days=i)).weekday()!=5]
rows=[]
for date in days:
    rows.extend(day(date))
x=pd.DataFrame(rows,columns=['time','open','high','low','close'])
if x.empty or x.time.duplicated().any() or not ((x.high>=x[['open','close']].max(axis=1)) & (x.low<=x[['open','close']].min(axis=1))).all(): raise RuntimeError('Invalid OHLC records')
if len(x)<300000: raise RuntimeError('Insufficient historical coverage')
# Bid candles converted to approximate mid by simulator workflow.
x.to_csv('eurusd_bid.csv',index=False)
print(len(x),x.time.min(),x.time.max())
