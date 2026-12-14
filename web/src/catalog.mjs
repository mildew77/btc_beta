export const catalog = [
 ['BTC','Bitcoin','Bitcoin','Benchmark','USD'], ['MSTR','Strategy','Strategy','Common','USD'],
 ['ASST','Strive','Strive','Common','USD'], ['STRF','Strife','Strategy','Preferred','USD'],
 ['STRC','Stretch','Strategy','Preferred','USD'], ['STRE','Stream','Strategy','Preferred','EUR'],
 ['STRK','Strike','Strategy','Preferred','USD'], ['STRD','Stride','Strategy','Preferred','USD'],
 ['SATA','Strive variable rate','Strive','Preferred','USD'], ['SATS','Strive 15% preferred','Strive','Preferred','USD']
].map(([symbol,name,issuer,kind,currency])=>({symbol,name,issuer,kind,currency,price:null,windows:{},priceWindows:{},returnBasis:kind==='Preferred'?'dividend-adjusted':'price'}))
// Explicitly synthetic interaction fixture. Never used as a fallback for real market data.
export function demoData() {
 const betas = [1,1.8,2.35,.12,.08,.1,.65,.25,.16,.23]
 return catalog.map((s,i)=>({...s, price: [80000,170,22,97,100,85,86,78,99,88][i], asOf:'Synthetic',
 ...Object.fromEntries(['windows','priceWindows'].map(key=>[key,Object.fromEntries(['30','90','180'].map(w=>[w,{beta:betas[i],rSquared:i<3?.71:.09,standardError:.1,observations:61,start:'Synthetic',end:'Synthetic'}]))]))}))
}
