"""Download HistData EURUSD bid M1 bars. Research proxy only, never cTrader broker ticks."""
import argparse
import io
import re
import zipfile
from pathlib import Path

import pandas as pd
import requests
from bs4 import BeautifulSoup

BASE = 'https://www.histdata.com'
REFERER = BASE + '/download-free-forex-historical-data/?/ascii/1-minute-bar-quotes/eurusd/{year}'


def get_archive(session, year, month=None):
    referer = REFERER.format(year=year) + (f'/{month}' if month else '')
    page = session.get(referer, timeout=40)
    page.raise_for_status()
    node = BeautifulSoup(page.text, 'html.parser').find('input', id='tk')
    if node is None or not node.get('value'):
        raise RuntimeError(f'No verified download token for {year}-{month}; stop without data')
    data = dict(tk=node['value'], date=str(year),
                datemonth=f'{year}{month:02d}' if month else str(year),
                platform='ASCII', timeframe='M1', fxpair='EURUSD')
    response = session.post(BASE + '/get.php', data=data,
                            headers={'Referer': referer, 'Origin': BASE}, timeout=120)
    response.raise_for_status()
    if not zipfile.is_zipfile(io.BytesIO(response.content)):
        raise RuntimeError(f'No ZIP received for {year}-{month}: {response.status_code}')
    return response.content


def parse_archive(data):
    with zipfile.ZipFile(io.BytesIO(data)) as z:
        names = [n for n in z.namelist() if re.search(r'\.csv$', n, re.I)]
        if len(names) != 1:
            raise RuntimeError(f'Expected one CSV, got {names!r}')
        x = pd.read_csv(z.open(names[0]), sep=';', header=None,
                        names=['time', 'open', 'high', 'low', 'close', 'volume'])
    # Provider explicitly specifies EST without summer time: UTC = EST + 5 hours.
    x['time'] = pd.to_datetime(x['time'], format='%Y%m%d %H%M%S', utc=True) + pd.Timedelta(hours=5)
    return x


def validate(x, start, end):
    x = x[(x.time >= start) & (x.time < end)].sort_values('time')
    duplicates = x[x.time.duplicated(keep=False)]
    if not duplicates.empty:
        # Remove ALL contradictory minutes, without guessing which quote is
        # genuine. The research report must disclose these excluded minutes.
        conflicting = duplicates.groupby('time')[['open', 'high', 'low', 'close']].nunique().max(axis=1)
        bad = conflicting[conflicting > 1].index
        if len(bad):
            print(f'EXCLUDED {len(bad)} conflicting provider minutes: {list(bad)}', flush=True)
            x = x[~x.time.isin(bad)]
        print(f'Removing {int(x.time.duplicated().sum())} identical timestamp/price rows', flush=True)
        x = x.drop_duplicates('time')
    valid = ((x.high >= x[['open', 'close']].max(axis=1)) &
             (x.low <= x[['open', 'close']].min(axis=1)) &
             (x[['open', 'high', 'low', 'close']] > 0).all(axis=1))
    print(f'Quality: bars={len(x)} duplicate={x.time.duplicated().sum()} invalid={int((~valid).sum())}', flush=True)
    if (~valid).any(): print(x.loc[~valid].head(3).to_string(index=False), flush=True)
    if (x.empty or x.time.duplicated().any() or
        not valid.all()):
        raise RuntimeError('Missing, duplicate or invalid OHLC records')
    if (end - start).days >= 365 and (len(x) < 300000 or
        x.time.min() > start + pd.Timedelta(days=4) or
        x.time.max() < end - pd.Timedelta(days=4)):
        raise RuntimeError('Insufficient 12-month coverage')
    return x


def main():
    p = argparse.ArgumentParser()
    p.add_argument('--sample-month', type=int, default=0)
    a = p.parse_args()
    start = pd.Timestamp('2025-11-01', tz='UTC')
    end = pd.Timestamp('2026-11-01', tz='UTC')
    session = requests.Session()
    session.headers['User-Agent'] = 'Zayro-research/1.0 (historical research, non-commercial)'
    periods = [(2026, a.sample_month)] if a.sample_month else [(2025, None)] + [(2026, m) for m in range(1, 11)]
    frames = []
    for year, month in periods:
        cache = Path('research/cache/histdata') / f'{year}-{month or 0:02}.zip'
        cache.parent.mkdir(parents=True, exist_ok=True)
        if not cache.exists():
            content = get_archive(session, year, month)
            cache.write_bytes(content)
        frames.append(parse_archive(cache.read_bytes()))
        print(f'Validated archive {year}-{month}: {len(frames[-1])} bars', flush=True)
    if a.sample_month:
        start = pd.Timestamp(year=2026, month=a.sample_month, day=1, tz='UTC')
        end = start + pd.offsets.MonthBegin(1)
    x = validate(pd.concat(frames, ignore_index=True), start, end)
    x[['time', 'open', 'high', 'low', 'close']].to_csv('eurusd_bid.csv', index=False)
    print(f'Validated {len(x)} UTC bars: {x.time.min()} to {x.time.max()}', flush=True)


if __name__ == '__main__':
    main()
