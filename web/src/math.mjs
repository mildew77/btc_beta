export const usable = beta => Number.isFinite(beta) && beta > 0.05
export function equivalent(exposure, beta) { return usable(beta) && Number.isFinite(exposure) ? exposure / beta : null }
export function navModel(btcValue, cash, other, debt, preferred) {
  if (![btcValue, cash, other, debt, ...preferred].every(x => Number.isFinite(x) && x >= 0) || btcValue <= 0) return null
  const claims = preferred.reduce((a, b) => a + b, 0)
  const nav = btcValue + cash + other - debt - claims
  return { nav, claims, amplification: nav > 0 ? btcValue / nav : null }
}
