<script setup>
import { ref, computed, onMounted } from 'vue'
import { catalog, demoData } from './catalog.mjs'
import { usable, equivalent, navModel } from './math.mjs'
const securities = ref(catalog.map(s=>({...s}))), windowDays = ref('90'), exposure = ref(1000), includeDividends = ref(true)
const loading = ref(false), demo = ref(false), message = ref(''), fetched = ref(null), provider = ref('No market data loaded')
const shock = ref(10), filter = ref('All'), anchor = ref('BTC'), manual = ref({}), manualEnabled = ref({}), invalidAmount = ref('')
const capital = ref({Strategy:{btc:'',cash:'',other:'',debt:'',fx:'',claims:{}},Strive:{btc:'',cash:'',other:'',debt:'',fx:'',claims:{}}})
const money = (n,currency='USD') => Number.isFinite(n) ? new Intl.NumberFormat('en-US',{style:'currency',currency,maximumFractionDigits:2}).format(n) : '—'
const decimal = n => Number.isFinite(n) ? n.toFixed(2) : '—'
function fit(s) {
 const windows = s.kind === 'Preferred' && !includeDividends.value ? s.priceWindows : s.windows
 return windows?.[windowDays.value]
}
function basis(s) {
 if (s.kind !== 'Preferred') return 'Price returns'
 if (demo.value) return includeDividends.value ? 'Synthetic dividend-adjusted returns' : 'Synthetic price returns'
 return includeDividends.value && s.returnBasis === 'dividend-adjusted' ? 'Dividend-adjusted returns' : 'Price returns'
}
function beta(s) { if(s.symbol==='BTC') return 1; return manualEnabled.value[s.symbol] ? (manual.value[s.symbol] === '' ? null : Number(manual.value[s.symbol])) : fit(s)?.beta ?? null }
const visible = computed(()=>securities.value.filter(s=>filter.value==='All'||s.issuer===filter.value||s.kind===filter.value))
const common = computed(()=>securities.value.filter(s=>s.kind==='Common'))
function setAmount(s,event) {
 const value = event.target.value === '' ? NaN : Number(event.target.value)
 if(!Number.isFinite(value)||value<0) { invalidAmount.value='Enter a nonnegative, finite dollar amount.'; return }
 if(!usable(beta(s))) return
 const next=value*beta(s)
 if(!Number.isFinite(next)){invalidAmount.value='This amount is too large.';return}
 exposure.value=next;anchor.value=s.symbol;invalidAmount.value=''
}
function amount(s) { const value = equivalent(exposure.value,beta(s)); return value===null?'':Math.round(value*100)/100 }
async function load() {
 loading.value=true;message.value='';demo.value=false
 securities.value=catalog.map(s=>({...s}));fetched.value=null;provider.value='No market data loaded'
 try {
  const r=await fetch(import.meta.env.VITE_MARKET_URL || '/api/market',{signal:AbortSignal.timeout(45000)});if(!r.ok)throw new Error(`API returned ${r.status}`)
  const data=await r.json();if(!Array.isArray(data.securities))throw new Error('Unexpected API response')
  securities.value=data.securities;fetched.value=data.fetchedAt;provider.value=data.provider
  if(!data.securities.some(s=>s.price!==null)) message.value='The provider returned no usable prices. Try again later or explore with the clearly labeled demo.'
 } catch {message.value='Market data unavailable. Locally, start the .NET Functions backend. On Azure, check the managed API deployment. No sample values have been substituted.'}
 finally {loading.value=false}
}
function startDemo() {demo.value=true;securities.value=demoData();message.value='';provider.value='Synthetic demonstration · not market data';fetched.value=null;manualEnabled.value={}}
function pref(issuer) {return catalog.filter(s=>s.issuer===issuer&&s.kind==='Preferred')}
function model(issuer) {
 const c=capital.value[issuer], fields=[c.btc,c.cash,c.other,c.debt,...pref(issuer).map(s=>c.claims[s.symbol])]
 if(fields.some(x=>x===undefined||x===''))return null
 const euro=issuer==='Strategy' ? Number(c.claims.STRE) : 0
 if(euro>0&&(c.fx===''||!Number.isFinite(Number(c.fx))||Number(c.fx)<=0))return null
 const claims=pref(issuer).map(s=>Number(c.claims[s.symbol])*(s.currency==='EUR'&&euro>0?Number(c.fx):1))
 return navModel(...[c.btc,c.cash,c.other,c.debt].map(Number),claims)
}
function saveCapital() {try{localStorage.setItem('btc-lens-capital',JSON.stringify(capital.value))}catch{message.value='Browser storage is unavailable; your inputs remain active for this session.'}}
onMounted(()=>{try{const saved=JSON.parse(localStorage.getItem('btc-lens-capital'));if(saved?.Strategy&&saved?.Strive)capital.value=saved}catch{};load()})
</script>

<template>
 <div class="shell">
  <header><a class="brand" href="#"><span class="brand-icon">₿</span> BTC<span class="muted">LENS</span></a><span class="hosting">Azure Static Web Apps <b>FREE PLAN</b></span></header>
  <main>
   <div class="eyebrow">BITCOIN TREASURY INTELLIGENCE</div>
   <section class="hero"><div><h1>One benchmark.<br><span>Every exposure.</span></h1><p>Compare Bitcoin, Strategy and Strive. Translate dollars into estimated BTC directional exposure across common and preferred shares.</p></div><div class="hero-note"><span class="small-label">THE QUESTION</span><p>“How much of each security gives me the same sensitivity as $1 of Bitcoin?”</p><a href="#method">Understand the calculation ↗</a></div></section>
   <div class="data-toolbar"><div><span :class="['status',demo?'demo':'']">{{demo?'DEMO DATA':loading?'LOADING':'DAILY CLOSES'}}</span><span>{{provider}}</span><small v-if="fetched">Fetched {{new Date(fetched).toLocaleString()}}</small></div><div class="actions"><button @click="startDemo" :disabled="loading">Explore demo</button><button @click="load" :disabled="loading">{{loading?'Loading…':'Load market data'}}</button></div></div>
   <div v-if="demo" class="notice demo-notice" role="status">DEMONSTRATION · All prices and betas below are invented to illustrate the calculator. Switch to market data before using the results.</div>
   <div v-if="message" class="notice" role="status">{{message}}</div>
   <section class="summary-grid" aria-label="Common share amplification"><div class="benchmark-card"><div class="small-label">TARGET BTC EXPOSURE</div><div class="big-number">{{money(exposure)}}</div><p>Estimated dollar sensitivity · {{anchor}} input</p></div><div v-for="s in common" :key="s.symbol" class="summary-card"><div class="small-label">{{s.symbol}} / BTC <span>{{s.issuer}}</span></div><div class="big-number">{{decimal(beta(s))}}<small>×</small></div><p>{{manualEnabled[s.symbol]?'Manual scenario':`${windowDays}-day ${demo?'synthetic':'observed'} beta`}} <span v-if="fit(s)">· R² {{decimal(fit(s).rSquared)}}</span></p></div></section>
   <section class="panel" id="calculator"><div class="panel-heading"><div><div class="eyebrow">EXPOSURE CONVERTER</div><h2>Change any amount. Compare the rest.</h2><p>Each row is an alternative holding with the same modeled BTC sensitivity. These amounts are not a portfolio allocation.</p></div><div class="regression-controls"><label class="select-label">Preferred returns<select v-model="includeDividends"><option :value="true">Include dividends</option><option :value="false">Price only</option></select></label><label class="select-label">Lookback<select v-model="windowDays"><option value="30">30 calendar days</option><option value="90">90 calendar days</option><option value="180">180 calendar days</option></select></label></div></div>
    <div class="table-controls"><div class="tabs" aria-label="Filter securities"><button v-for="f in ['All','Strategy','Strive','Preferred']" :class="{active:filter===f}" @click="filter=f">{{f}}</button></div><label>BTC scenario <input class="shock" type="number" min="-100" max="100" v-model.number="shock"> %</label></div>
    <div v-if="invalidAmount" class="notice" role="alert">{{invalidAmount}}</div>
    <div class="table-scroll"><table><thead><tr><th>Security</th><th>Latest close</th><th>BTC beta / $1</th><th>Equal-exposure amount (USD)</th><th>BTC-linked P&amp;L</th></tr></thead><tbody><tr v-for="s in visible" :key="s.symbol" :class="{benchmark:s.symbol==='BTC'}"><td><div class="security"><span :class="['security-icon',s.issuer.toLowerCase()]">{{s.symbol==='BTC'?'₿':s.issuer==='Strategy'?'M':'S'}}</span><div><strong>{{s.symbol}}</strong><span>{{s.name}} · {{s.kind}}</span></div></div></td><td><strong>{{money(s.price,s.currency)}}</strong><small>{{s.asOf||'No price available'}}{{s.currency==='EUR'?' · EUR':''}}</small></td><td><strong :class="{negative:beta(s)<0}">{{decimal(beta(s))}}<span v-if="beta(s)!==null">×</span></strong><small v-if="s.symbol==='BTC'">Reference asset</small><small v-else-if="manualEnabled[s.symbol]">Manual assumption</small><small v-else-if="fit(s)">R² {{decimal(fit(s).rSquared)}} · n={{fit(s).observations}} · SE {{decimal(fit(s).standardError)}}</small><small v-else>Insufficient history</small><small v-if="s.symbol!=='BTC'&&!manualEnabled[s.symbol]">{{basis(s)}}</small><small v-if="s.error" class="data-error">{{s.error}}</small><small v-if="fit(s)&&fit(s).rSquared<0.2&&!manualEnabled[s.symbol]" class="warning">Weak BTC fit</small></td><td><label class="amount-field"><span>$</span><input type="number" min="0" step="0.01" :aria-label="`${s.symbol} equal-exposure amount in USD`" :value="amount(s)" :disabled="!usable(beta(s))" @input="setAmount(s,$event)" placeholder="Unavailable"></label><small v-if="!usable(beta(s))">{{beta(s)!==null?'No stable long-only equivalent':'No estimate available'}}</small><small v-else>{{money(equivalent(1,beta(s)))}} per $1 BTC exposure</small></td><td><strong>{{usable(beta(s))&&Number.isFinite(shock)&&shock>=-100&&shock<=100?money(exposure*shock/100):'—'}}</strong><small v-if="fit(s)&&!manualEnabled[s.symbol]">{{fit(s).start}} – {{fit(s).end}}</small></td></tr></tbody></table></div>
    <p class="table-footnote">Dollar sensitivity = holding value × beta. A beta of 2 means $1 held has historically had about $2 of BTC directional sensitivity. P&amp;L uses a linear BTC-only scenario. Preferred betas include dividend adjustments when selected; no separate dividend payment is added. This is not a forecast. Large moves can behave very differently.</p>
   </section>
   <div class="lower-grid"><section class="panel assumptions"><div class="eyebrow">YOUR ASSUMPTIONS</div><h2>Test a different beta</h2><p>Override an estimate to explore a scenario, including STRE when feed history is unavailable. Dollar amounts stay in USD; a manual STRE beta must include EUR/USD effects.</p><div v-for="s in securities.filter(s=>s.symbol!=='BTC')" class="override-row"><label><input type="checkbox" v-model="manualEnabled[s.symbol]"> {{s.symbol}}</label><input type="number" step="0.01" :disabled="!manualEnabled[s.symbol]" v-model="manual[s.symbol]" :aria-label="`${s.symbol} manual beta`" placeholder="Beta"><span>{{manualEnabled[s.symbol]?'Manual':'Observed'}}</span></div></section>
   <section class="panel methodology" id="method"><div class="eyebrow">READ THE SIGNAL</div><h2>Amplification, with context.</h2><h3>Market sensitivity</h3><p>Beta = covariance(security returns, BTC returns) ÷ variance(BTC returns), using an OLS regression with an intercept. Preferred returns use provider dividend-adjusted closes by default, with a price-only comparison above. BTC and common shares use price returns. We require at least 20 paired returns, use the same start/end dates for both assets and include weekend BTC moves in the next equity-session return.</p><h3>Preferred shares have their own behavior</h3><p>Every preferred series is measured separately. Dividend income does not automatically increase BTC beta: steady income can affect the intercept without changing BTC sensitivity. A preferred’s dividend yield or BTC asset coverage is not its BTC beta. Rates, issuer credit, liquidity and STRK’s conversion option can dominate its price.</p><h3>Know the limitations</h3><p>Daily provider closes are not synchronized: equities close in their exchange’s timezone and BTC trades continuously. This can bias beta. Preferred dividend-adjusted returns use Yahoo’s adjusted-close ratios, accounting for distributions under its ex-dividend-date convention. This is a provider-adjusted total-return proxy, not a payment-date cash ledger or a personalized cash/reinvestment calculation. The displayed latest close remains the trading close. Missing adjusted history is never replaced with price history. Provider adjustments, corporate actions and ASST’s business changes can distort the results.</p><p>R² shows how much return variation the regression explains. SE is the beta’s conventional standard error, not a robust confidence guarantee. Small, negative or missing betas cannot give a stable positive-dollar equivalent. Recent listings may have short histories; the actual sample dates are shown.</p><p>Quotes are delayed daily closes, never live. Current-day bars are excluded. The live API caches data for one hour per backend instance; reloading does not force a provider refresh. Static snapshot deployments reload their published snapshot instead.</p></section></div>
   <section class="panel capital"><div class="eyebrow">CAPITAL STRUCTURE LAB</div><h2>What sits ahead of the common shares?</h2><p>Enter a consistent dated balance-sheet snapshot. Include every preferred series at its USD liquidation claim, not its trading price. STRE is entered in EUR millions and converted below. Blank fields are unknown; enter 0 only when confirmed zero. Values stay in this browser.</p><div class="issuer-grid"><article v-for="issuer in ['Strategy','Strive']"><label class="snapshot-date">Snapshot date<input type="date" v-model="capital[issuer].asOf" @change="saveCapital"></label><h3>{{issuer}} <span>{{issuer==='Strategy'?'MSTR':'ASST'}}</span></h3><div class="capital-fields"><label v-for="[key,label] in [['btc','BTC holdings market value'],['cash','Cash'],['other','Other net assets / business value'],['debt','Debt & other senior liabilities']]">{{label}} (USD m)<input type="number" min="0" step="any" v-model="capital[issuer][key]" @change="saveCapital"></label><label v-for="s in pref(issuer)">{{s.symbol}} liquidation claim ({{s.currency}} m)<input type="number" min="0" step="any" v-model="capital[issuer].claims[s.symbol]" @change="saveCapital"></label><label v-if="issuer==='Strategy'">EUR/USD (USD per €1)<input type="number" min="0" step="any" v-model="capital[issuer].fx" @change="saveCapital"></label></div><div class="model-result"><span>Common NAV amplification</span><strong>{{decimal(model(issuer)?.amplification)}}×</strong><small v-if="model(issuer)">Residual NAV: {{money(model(issuer).nav)}} million · preferred claims: {{money(model(issuer).claims)}} million</small><small v-else>Complete the snapshot to calculate.</small><small v-if="model(issuer)&&model(issuer).nav<=0">Residual NAV is nonpositive; amplification is undefined.</small></div></article></div><p class="table-footnote">NAV amplification = BTC asset value ÷ (BTC asset value + cash + other net assets − debt − all preferred liquidation claims). This simplified static model holds claims and other assets constant and ignores dilution, taxes, conversion, unpaid dividend accruals unless included in claims, and market premiums. It is separate from observed beta and does not set the converter.</p></section>
   <footer><div class="brand">₿ BTC<span class="muted">LENS</span></div><p>Personal research tool · Estimated sensitivity, not guaranteed exposure or investment advice.</p><nav><a href="https://www.strategy.com/" target="_blank" rel="noreferrer">Strategy disclosures</a><a href="https://strive.com/treasury" target="_blank" rel="noreferrer">Strive disclosures</a><a href="https://finance.yahoo.com/" target="_blank" rel="noreferrer">Yahoo Finance</a></nav></footer>
  </main>
 </div>
</template>
