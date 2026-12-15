# BTC Lens

**Compare the Bitcoin sensitivity of Strategy, Strive and their preferred shares.**

BTC Lens is a Vue dashboard that translates investment amounts into estimated Bitcoin directional exposure. Change the dollar amount of any supported holding to see how much of each alternative would have similar modeled sensitivity to BTC.

The frontend runs on **Vue 3 and Vite**. The primary backend uses **C# / .NET 10 Azure Functions**, deployed with the frontend to Azure Static Web Apps. A separate AWS Lambda backend and a static snapshot exporter are also included.

> This is a personal research tool. Historical sensitivity is an estimate, not guaranteed leverage, a forecast or investment advice. Market data is best-effort daily history, not real-time quotes.

## Features

- **Linked dollar inputs:** edit one holding and update equivalent amounts across the other securities.
- **BTC sensitivity estimates:** compare 30-, 90- and 180-calendar-day regression betas.
- **Fit statistics:** inspect R², standard error, observation counts and actual sample dates.
- **Dividend-aware preferred regression:** use provider dividend-adjusted returns by default and switch to price-only returns for comparison.
- **Preferred-share coverage:** view Strategy and Strive preferreds alongside common shares.
- **Scenario analysis:** estimate BTC-linked P&L for a hypothetical BTC move.
- **Manual beta overrides:** explore assumptions or supply a beta when history is unavailable.
- **Capital Structure Lab:** estimate common-share NAV amplification using BTC assets, cash, debt and all preferred liquidation claims.
- **Explicit data states:** unavailable estimates stay unavailable; synthetic values appear only when you select **Explore demo**.

## Securities

| Issuer | Common shares | Preferred shares |
| --- | --- | --- |
| Strategy | MSTR | STRF, STRC, STRE, STRK, STRD |
| Strive | ASST | SATA, SATS |

BTC is the reference asset with a beta of **1.00×**. The catalog was checked against issuer disclosures on December 12, 2026; new issuances require a catalog update.

**STRE is euro-denominated.** Its row is included, but this project has no verified automatic history mapping for its Euro MTF listing. A manual beta must represent USD return sensitivity, including currency effects.

## How it works

```mermaid
flowchart LR
    Browser[Vue dashboard] -->|GET /api/market| API[Managed Azure Function]
    API --> Cache[One-hour instance cache]
    Cache --> Provider[Yahoo Finance daily history]
    API -->|Prices, return bases, betas and fit statistics| Browser
    Browser --> Calculator[Linked dollar calculations in browser]
```

The API supplies `windows` for the default return basis, `priceWindows` for each preferred’s price-only comparison, and `returnBasis` to label the calculation. All lookbacks share the same fetched history.

The page requests market data on load and provides a manual reload button. Editing holding amounts recalculates values in the browser without making another API request.

### Exposure calculation

```text
Estimated BTC dollar exposure = holding amount × BTC beta
Equivalent holding amount    = target BTC dollar exposure ÷ security beta
```

For example, **assuming** a security has a beta of 2.00, a $500 holding has approximately the same modeled BTC directional sensitivity as $1,000 held directly in BTC. This example is illustrative, not a current market estimate.

Beta is estimated from simple daily percentage returns using an OLS regression with an intercept. For preferred securities, the default return is `adjustedClose[t] / adjustedClose[t−1] − 1`, using Yahoo’s dividend- and split-adjusted series. Select **Preferred returns → Price only** to compare with `close[t] / close[t−1] − 1`. BTC and common shares continue to use price returns. The calculation requires at least 20 paired returns. Available dates are matched before calculating returns, so a Friday-to-Monday equity return is paired with the same BTC interval. Gaps longer than seven days are omitted.

Dividend adjustments follow the provider’s ex-dividend-date convention. This is a dividend-inclusive total-return proxy, not a payment-date cash ledger or an exact calculation of cash held versus dividends reinvested. No dividend cash is added again to an adjusted return. The latest close displayed in the table remains the unadjusted-for-dividends trading close.

Steady income can change the regression intercept without increasing its BTC slope; dividend yield is not added to beta. If an adjusted observation needed by a preferred regression window is missing or invalid, that window is unavailable. The price-only comparison can still work independently.

Missing, negative and small betas (≤0.05) do not produce an enabled positive-dollar equivalent. Amounts are displayed to the nearest cent, so rounding can slightly change exposure when a value is re-entered.

### Capital Structure Lab

This separate, manual model estimates:

```text
Residual common NAV = BTC asset value + cash + other net assets
                      − debt and senior liabilities − preferred liquidation claims

Common NAV amplification = BTC asset value ÷ residual common NAV
```

Enter a consistent dated snapshot, including every preferred series. STRE claims are entered in EUR millions and converted using the supplied USD-per-euro rate. A nonpositive residual NAV produces no amplification estimate.

These inputs are saved in browser localStorage. They are not populated from filings and do not change the observed-beta converter.

## Quick start

### Prerequisites

- Node.js 22 LTS and npm
- .NET 10 SDK
- Azure Functions Core Tools v4 for the local Azure API

On macOS, install Core Tools with Homebrew:

```sh
brew tap azure/functions
brew install azure/functions/azure-functions-core-tools@4
func --version
```

If Homebrew stops at a tap-trust error, follow its trust instructions and rerun the installation. Trusting the tap alone does not install `func`.

### Start the backend

From the repository root:

```sh
npm ci --prefix web
cp api/local.settings.example.json api/local.settings.json
cd api
func start --port 7071
```

Leave that terminal running. The endpoint is available at:

```text
http://localhost:7071/api/market
```

### Request market data with POST

The separate Azure Function `MarketPost` accepts `POST /api/market` and calls `MarketDataService.GetSnapshot()`. No request body is required. It returns the same JSON snapshot as `GET /api/market`, including preferred dividend-adjusted regressions and their price-only comparisons.

With the local Functions host running:

```sh
curl --request POST http://localhost:7071/api/market
```

In JavaScript:

```js
const response = await fetch('/api/market', { method: 'POST' })
if (!response.ok) throw new Error(`Market request failed: ${response.status}`)
const snapshot = await response.json()
```

The POST response uses `Cache-Control: no-store`. The shared service still uses its one-hour cache; POST does not force a new provider fetch or change stored data. This endpoint is part of the Azure backend; the AWS Lambda handler continues to accept GET only. For a deployed request, replace the local hostname with your Static Web App hostname after deploying this function.

### Start the frontend

In a second terminal, from the repository root:

```sh
cd web
npm run dev
```

Open the URL printed by Vite. Its development proxy forwards `/api` requests to the local backend on port 7071.

No market-data API key is required. `api/local.settings.json` is ignored by Git; keep local settings and credentials out of commits.

## Deploy to Azure

The current [GitHub Actions workflow](.github/workflows/azure-static-web-apps-calm-dune-0b822d80f.yml) builds and deploys the Vue frontend and managed .NET Functions API together. Deployment runs on pushes to `main` or a manual workflow run.

1. Push the repository to GitHub with a `main` branch.
2. Sign in to Azure and create the Free Static Web App using [infra/main.bicep](infra/main.bicep).
3. Copy the app's deployment token directly into the GitHub Actions repository secret `AZURE_STATIC_WEB_APPS_API_TOKEN_CALM_DUNE_0B822D80F`.
4. Run **Verify and deploy Azure frontend and managed Functions** in GitHub Actions.
5. Open the Azure hostname and verify both the homepage and `/api/market`.

See the **[Azure deployment guide](infra/DEPLOY-AZURE.md)** for the commands, configuration and verification steps.

The deployment builds Vue with `VITE_MARKET_URL=/api/market`. Frontend and API share a hostname, so no separate CORS configuration is needed. The workflow does not deploy the AWS backend or run scheduled snapshot updates.

### Free-tier limits

The infrastructure template fixes the Static Web App SKU to **Free** and creates no separate Function App, storage account, database, Application Insights or paid CDN resource.

**A Free hosting plan does not guarantee an unconditional $0 bill for a live API.** Azure lists integrated Functions at Consumption rates with a free allowance. Eligibility and shared subscription usage matter. The cache reduces provider requests; it does not eliminate Function executions. GitHub Actions billing is separate, and an Azure budget is an alert rather than a hard spending cap.

Review [Static Web Apps pricing](https://azure.microsoft.com/en-us/pricing/details/app-service/static/), [Functions pricing](https://azure.microsoft.com/en-us/pricing/details/functions/) and [hosting quotas](https://learn.microsoft.com/en-us/azure/static-web-apps/quotas) before deploying. For deployment without visitor-triggered backend runtime usage, use the static snapshot alternative below.

## Build and verify

Run from the repository root:

```sh
npm test --prefix web
npm run build --prefix web
dotnet run --project tests/Analytics.Tests.csproj
dotnet build api/Exposure.Api.csproj
```

The checks cover linked dollar equivalence, unsupported betas, preferred claims, weekend alignment, known price/dividend-adjusted regression slopes, constant-income intercepts, missing adjusted history, provider parsing, fit statistics and JSON field naming. First-time package restore requires access to npm and NuGet.

The frontend build writes static assets to `web/dist/`. The deployment workflow separately publishes the .NET API and uploads both outputs to Azure.

## Alternative backends

### Static market snapshot

Generate market JSON with the same .NET data service, then build Vue to read it:

```sh
dotnet run --project snapshot/Exposure.Snapshot.csproj -- web/public/market.json
cd web
VITE_MARKET_URL=/market.json npm run build
```

Deploy only `web/dist/` with an empty `api_location` in the deployment workflow. Regenerate and redeploy the snapshot to refresh data; the current live-API workflow does not do this automatically. Build-service charges remain separate.

### AWS Lambda

The [AWS Lambda guide](aws-lambda/README.md) covers the .NET 10 handler, ZIP packaging, API Gateway HTTP API / Function URL integration and sample events.

```sh
dotnet build aws-lambda/Exposure.Lambda.csproj
dotnet run --project aws-lambda/tests/Exposure.Lambda.Tests.csproj
```

Lambda shares the provider and calculations at compile time without depending on the Azure Functions runtime. These commands do not create AWS resources.

## Repository layout

```text
.
├── web/                         Vue frontend and static hosting configuration
├── api/                         Azure Function, shared provider and analytics
├── aws-lambda/                  AWS Lambda handler, packaging settings and tests
├── snapshot/                    Static market-data exporter
├── tests/                       Frontend math and .NET analytics checks
├── infra/                       Azure Bicep template and deployment guide
└── .github/workflows/azure-static-web-apps-calm-dune-0b822d80f.yml  Azure build and deployment workflow
```

## Data and model limitations

- The unofficial Yahoo Finance chart endpoint can rate-limit, block requests or omit listings. It provides no availability or redistribution guarantee; public or commercial use requires reviewing data rights and choosing an appropriately licensed provider.
- The backend requests one year of completed daily history for a fixed symbol allowlist. Current-day bars are excluded, and currency, issuer identity and price checks reject unsuitable data.
- Each backend instance has its own one-hour cache. Cold starts and additional instances fetch their own batches. The browser does not poll automatically.
- Preferred regressions use provider dividend-adjusted closes by default; their price-only comparison and BTC/common-share regressions exclude cash dividends. Missing preferred adjustment history is explicit. See [Yahoo’s adjustment methodology](https://help.yahoo.com/kb/SLN28256.html). Dividend yield and BTC asset coverage are different from BTC regression sensitivity.
- Equity and BTC daily closes are not synchronized. Corporate actions, ASST's business changes, short trading histories and illiquidity can distort estimates. Check the displayed dates and sample sizes.
- R² and conventional standard error describe the historical fit; they do not establish future performance or a robust confidence guarantee.
- Scenario P&L is a linear BTC-only estimate using the selected beta. Preferred beta incorporates dividend adjustments when selected, but the scenario does not project future dividend cash or add another dividend payment. It excludes the regression intercept, residual returns, fees, taxes and slippage. The capital-structure model also omits changing claims, dilution, conversion and market premiums.

## References

- [Strategy preferred-share disclosures](https://www.sec.gov/Archives/edgar/data/1050446/000105044626000020/ex42descriptionofregistere.htm)
- [Strive treasury](https://strive.com/treasury)
- [Strive SATS filing](https://www.sec.gov/Archives/edgar/data/1920406/000162828026066608/asst-20261021.htm)
- [Azure managed Functions](https://learn.microsoft.com/en-us/azure/static-web-apps/apis-functions)
- [Azure runtime configuration](https://learn.microsoft.com/en-us/azure/static-web-apps/configuration)
