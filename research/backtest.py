"""Preliminary research proxy, NOT an equivalent cTrader backtest.
Input CSV: time,open,high,low,close (UTC minute opening times, mid prices).
"""
import argparse, json
import numpy as np
import pandas as pd

def run(x, balance, spread, commission, min_score=60, max_minutes=3, trade_from=None):
    x=x.copy()
    c=x.close
    for n in (9,21,50): x[f'e{n}']=c.ewm(span=n,adjust=False).mean()
    tr=pd.concat([x.high-x.low,(x.high-c.shift()).abs(),(x.low-c.shift()).abs()],axis=1).max(axis=1)
    x['atr']=tr.ewm(span=14,adjust=False).mean()
    x['base']=x.atr.shift().rolling(30).mean()
    delta=c.diff()
    gain=delta.clip(lower=0).ewm(alpha=1/14,adjust=False).mean()
    loss=(-delta.clip(upper=0)).ewm(alpha=1/14,adjust=False).mean()
    x['rsi']=100-100/(1+gain/loss.replace(0,np.nan))
    macd=c.ewm(span=12,adjust=False).mean()-c.ewm(span=26,adjust=False).mean()
    x['hist']=macd-macd.ewm(span=9,adjust=False).mean()
    x['hist_prev']=x['hist'].shift()
    up=x.high.diff(); down=-x.low.diff()
    smooth=tr.ewm(alpha=1/14,adjust=False).mean()
    plus=100*up.where((up>down)&(up>0),0).ewm(alpha=1/14,adjust=False).mean()/smooth
    minus=100*down.where((down>up)&(down>0),0).ewm(alpha=1/14,adjust=False).mean()/smooth
    x['adx']=(100*(plus-minus).abs()/(plus+minus).replace(0,np.nan)).ewm(alpha=1/14,adjust=False).mean()
    for freq,a,b in [('5min',21,50),('15min',21,50),('1h',50,200)]:
        h=c.resample(freq,label='right',closed='left').last().dropna()
        f=h.ewm(span=a,adjust=False).mean(); s=h.ewm(span=b,adjust=False).mean()
        d=pd.Series(np.select([(h>f)&(f>s),(h<f)&(f<s)],[1,-1],default=0),index=h.index)
        x[freq]=d.reindex(x.index,method='ffill')
    # Fractals become visible only after two subsequent bars close.
    for col,op in [('high','gt'),('low','lt')]:
        v=x[col]; mask=np.logical_and.reduce([getattr(v,op)(v.shift(k)) for k in (-2,-1,1,2)])
        confirmed=v.where(mask).shift(2)
        x[col+'_swing']=confirmed.ffill(limit=148)
        x[col+'_prev']=confirmed.ffill().shift().where(confirmed.notna()).ffill(limit=148)
    cash=peak=balance; dd=0.; trades=[]; pos=None
    day=None; week=None; day_cash=week_cash=balance; count=0
    for i in range(12000,len(x)):
        t=x.index[i]
        if trade_from is not None and t < trade_from: continue
        if pos is None and not 7<=t.hour<20: continue
        z=x.iloc[i]; q=x.iloc[i-1]
        if t.date()!=day: day=t.date(); day_cash=cash; count=0
        w=(t.isocalendar().year,t.isocalendar().week)
        if w!=week: week=w; week_cash=cash
        if pos:
            d,entry,sl,tp,units,start,initial_sl=pos
            # Adjust protection using only previous closed bar, never current high/low.
            mark=q.close-d*spread/2
            progress=d*(mark-entry)/initial_sl
            if progress>=1: sl=min(sl,-spread)
            if progress>=1.5: sl=min(sl,d*(entry-mark)+q.atr)
            # Conservative stop first if both touched; bid/ask approximation.
            low=z.low-spread/2 if d==1 else z.low+spread/2
            high=z.high-spread/2 if d==1 else z.high+spread/2
            stop=low<=entry-sl if d==1 else high>=entry+sl
            target=high>=entry+tp if d==1 else low<=entry-tp
            expired=(t-start).total_seconds()>=60*max_minutes
            if expired or stop or target:
                exitprice=(min(entry-sl,z.open-spread/2) if d==1 else max(entry+sl,z.open+spread/2)) if stop else entry+d*tp if target else z.open-d*spread/2
                pnl=d*(exitprice-entry)*units-commission*units/100000
                cash+=pnl; trades.append(float(pnl)); pos=None
                peak=max(peak,cash); dd=max(dd,(peak-cash)/peak)
            else: pos=(d,entry,sl,tp,units,start,initial_sl)
            continue
        if cash<=balance*.95 or dd>=.05 or cash<=day_cash*.98 or cash<=week_cash*.96 or count>=20 or not 7<=t.hour<20: continue
        atr=q.atr
        if not np.isfinite(atr) or not .4*q.base<=atr<=2.5*q.base or spread>.15*atr: continue
        if not np.isfinite(q.adx) or q.adx<15 or abs(q.e21-q.e50)<.15*atr: continue
        d=1 if q.e9>q.e21>q.e50 else -1 if q.e9<q.e21<q.e50 else 0
        if not d or z['15min']==-d: continue
        score=15+sum(10 for tf in ('5min','15min','1h') if z[tf]==d)
        recent=x.iloc[i-6:i]
        if ((recent.low<=recent.e21+.25*atr).any() if d==1 else (recent.high>=recent.e21-.25*atr).any()): score+=15
        if (50<=q.rsi<=72 if d==1 else 28<=q.rsi<=50): score+=5
        if d*q['hist']>0 and d*(q['hist']-q.hist_prev)>0: score+=5
        score+=10 if q.adx>=23 else 5
        sh,slw=q.high_swing,q.low_swing
        trend=1 if sh>q.high_prev and slw>q.low_prev else -1 if sh<q.high_prev and slw<q.low_prev else 0
        bosup=recent.close.max()>sh; bosdown=recent.close.min()<slw
        if (d==1 and trend==1 and bosdown) or (d==-1 and trend==-1 and bosup): continue
        if trend==d: score+=15
        elif (d==1 and bosup) or (d==-1 and bosdown): score+=9.9
        if (d==1 and q.low<slw<q.close) or (d==-1 and q.high>sh>q.close): score+=5
        if score<min_score: continue
        if q.high<=q.low or d*(q.close-q.open)<.4*(q.high-q.low) or d*(q.close-q.e9)<=0: continue
        if d*(z.open-q.e9)<=0 or d*(z.open-q.close)>.5*atr: continue
        sl=max(1.2*atr,3*spread)
        entry=z.open+d*spread/2
        if d==1 and np.isfinite(slw) and slw<entry: sl=max(sl,entry-slw+.2*atr)
        if d==-1 and np.isfinite(sh) and sh>entry: sl=max(sl,sh-entry+.2*atr)
        if sl>2.5*atr: continue
        cost=spread+commission/100000; tp=2*(sl+cost)+cost
        if tp>6*atr or cost>.2*tp: continue
        units=min(100000,int(cash*.0025/(sl+cost)/1000)*1000)
        if units<1000: continue
        pos=(d,z.open+d*spread/2,sl,tp,units,t,sl)
        count+=1
        # Entry bar can hit protection too; stop-first conservative ordering.
        entry=pos[1]; low=z.low-spread/2 if d==1 else z.low+spread/2; high=z.high-spread/2 if d==1 else z.high+spread/2
        stop=low<=entry-sl if d==1 else high>=entry+sl
        target=high>=entry+tp if d==1 else low<=entry-tp
        if stop or target:
            pnl=(-sl if stop else tp)*units-commission*units/100000
            cash+=pnl; trades.append(float(pnl)); pos=None
            peak=max(peak,cash); dd=max(dd,(peak-cash)/peak)
    # Mark any remaining position at final available close.
    if pos:
        d,entry,sl,tp,units,start,initial_sl=pos
        pnl=d*(x.close.iloc[-1]-d*spread/2-entry)*units-commission*units/100000
        cash+=pnl; trades.append(float(pnl)); dd=max(dd,(max(peak,cash)-cash)/max(peak,cash))
    wins=sum(v for v in trades if v>0); losses=-sum(v for v in trades if v<0)
    return dict(initial=balance,final=cash,net=cash-balance,expectancy=float(np.mean(trades)) if trades else None,min_score=min_score,max_minutes=max_minutes,trades=len(trades),win_rate=sum(v>0 for v in trades)/len(trades) if trades else None,profit_factor=wins/losses if losses else None,closed_equity_drawdown=dd)

if __name__=='__main__':
    p=argparse.ArgumentParser(); p.add_argument('csv'); p.add_argument('--spread-pips',type=float,required=True); p.add_argument('--commission-rt',type=float,required=True); p.add_argument('--optimize',action='store_true'); a=p.parse_args()
    x=pd.read_csv(a.csv); x.index=pd.to_datetime(x.pop('time'),utc=True); x=x.sort_index()
    if x.index.has_duplicates or len(x)<12001 or (x.index[-1]-x.index[0]).days<355: raise ValueError('Require unique minute bars covering roughly 12 calendar months')
    if not np.isfinite(x[['open','high','low','close']]).all().all() or a.spread_pips<0 or a.commission_rt<0: raise ValueError('Invalid data or costs')
    spread=a.spread_pips*.0001
    result={'model':'preliminary OHLC proxy, not V3 parity','results':[run(x,b,spread,a.commission_rt) for b in (20,50,100,10000)]}
    if a.optimize:
        cut1=x.index[int(len(x)*.6)]; cut2=x.index[int(len(x)*.8)]
        train=x.loc[x.index<cut1]; val=x.loc[x.index<cut2]
        candidates=[run(train,10000,spread,a.commission_rt,score,minutes) for score in (60,70) for minutes in (3,5)]
        viable=[v for v in candidates if v['trades']>=30]
        result['train']=candidates
        if viable:
            best=max(viable,key=lambda v:v['net'])
            args=(best['min_score'],best['max_minutes'])
            result['validation']=run(val,10000,spread,a.commission_rt,*args,trade_from=cut1)
            result['holdout']=run(x,10000,spread,a.commission_rt,*args,trade_from=cut2)
        else: result['selection']='insufficient training trades'
    print(json.dumps(result,indent=2,allow_nan=False))
