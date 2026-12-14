# Deploy Vue and .NET Functions together on Azure

The current `.github/workflows/azure-static-web-apps-calm-dune-0b822d80f.yml` builds Vue, publishes `api/Exposure.Api.csproj`, and deploys both to **one Azure Static Web App**, using its managed Functions integration. The browser calls `/api/market` on the same hostname. This repository uses the Azure-generated site-specific deployment secret and a GitHub identity token. No separate Function App is needed. The AWS backend is not used by this deployment.

## Cost boundary

The resource template fixes the Static Web App SKU to Free. Azure lists 100 GB/month bandwidth with no Free-plan bandwidth overage and stops serving at that quota. Managed Functions are supported on Free, but Azure's pricing page lists integrated APIs at Functions Consumption rates with a free allowance. A live API is therefore **not an unconditional $0 guarantee**. Allowances can be shared across your subscription and depend on the offer. Caching reduces provider requests, not function invocations. Budgets alert rather than enforce a spending cap.

No separate storage, database, Application Insights, paid CDN or Function App is created by this template. GitHub Actions billing is separate: use an eligible public repository or enforce a $0 Actions spending limit. Keep your subscription's spending limit enabled if your offer supports one. For a strict no-runtime-overage approach, retain the static snapshot alternative instead of deploying the live API.

## Deploy

1. Put this project in a GitHub repository on branch `main`, including `.github/workflows/azure-static-web-apps-calm-dune-0b822d80f.yml`. Never commit `api/local.settings.json` or deployment tokens. It is fine if the initial workflow fails before its deployment secret exists.
2. Install Azure CLI if needed (`brew install azure-cli`), sign in (`az login`), and select the intended subscription (`az account set --subscription <subscription-id>`).
3. Run from the repository root, replacing `<unique-app-name>` with your chosen app name:

```sh
az group create --name btc-lens-free --location eastus2
az deployment group what-if --resource-group btc-lens-free --template-file infra/main.bicep --parameters name=<unique-app-name>
az deployment group create --resource-group btc-lens-free --template-file infra/main.bicep --parameters name=<unique-app-name>
```

Review the what-if before creation. The only app resource should be a Free Static Web App. Azure CLI may install Bicep or ask to install a service extension.

4. In Azure Portal, open the created Static Web App. Use **Manage deployment token** to copy the token. In GitHub, open the repository's **Settings → Secrets and variables → Actions**, and create a repository secret named `AZURE_STATIC_WEB_APPS_API_TOKEN_CALM_DUNE_0B822D80F`. Paste the token there directly; do not commit it or send it in chat.
5. In GitHub Actions, run **Verify and deploy Azure frontend and managed Functions** using **Run workflow**, or push a commit to `main`.
6. Once the job succeeds, open the default hostname shown on the Azure resource's Overview page. Check `/api/market` directly: it should return JSON with `fetchedAt` and `securities`. Open the homepage and edit a holding amount to verify linked calculations. Confirm the resource's Hosting plan still says Free.

The build includes the `dotnet-isolated:10.0` runtime configuration from `web/public/staticwebapp.config.json`. Frontend and backend have the same origin, so no separate CORS configuration or endpoint URL is needed. The existing CSP's `connect-src 'self'` permits that request.

The GitHub workflow publishes to the existing site when its deployment credentials are configured. Publishing the API does not make Yahoo reliable: it is a best-effort personal-research feed, and STRE still requires a manual beta or a verified separate history provider.

References: [SWA plans](https://learn.microsoft.com/en-us/azure/static-web-apps/plans), [SWA pricing](https://azure.microsoft.com/en-us/pricing/details/app-service/static/), [SWA quotas](https://learn.microsoft.com/en-us/azure/static-web-apps/quotas), [managed Functions](https://learn.microsoft.com/en-us/azure/static-web-apps/apis-functions).
