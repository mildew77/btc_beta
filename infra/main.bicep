targetScope = 'resourceGroup'

@description('Globally unique Static Web App name.')
param name string

@allowed(['eastus2', 'centralus', 'westus2', 'westeurope', 'eastasia'])
param location string = 'eastus2'

// Intentionally fixed. No standalone Function App, storage, logs, database, or paid CDN.
resource site 'Microsoft.Web/staticSites@2024-04-01' = {
  name: name
  location: location
  sku: {
    name: 'Free'
    tier: 'Free'
  }
  properties: {
    allowConfigFileUpdates: true
    stagingEnvironmentPolicy: 'Disabled'
  }
}
output hostname string = site.properties.defaultHostname
