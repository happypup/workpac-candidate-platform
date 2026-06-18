terraform {
  required_providers {
    azurerm = { source = "hashicorp/azurerm", version = "~> 4.0" }
  }
}

data "azurerm_client_config" "current" {}

# Shared platform infra — REFERENCED, not created here. This service provisions
# what it owns and reads what the platform owns (Service Bus namespace, Entra).
data "azurerm_servicebus_namespace" "shared" {
  name                = var.servicebus_namespace_name
  resource_group_name = var.servicebus_resource_group_name
}

resource "azurerm_resource_group" "this" {
  name     = "rg-applications-${var.environment}"
  location = var.location
}

# The app's identity — used for ACR pull, Key Vault, Service Bus, and SQL.
resource "azurerm_user_assigned_identity" "app" {
  name                = "id-applications-${var.environment}"
  resource_group_name = azurerm_resource_group.this.name
  location            = azurerm_resource_group.this.location
}

# --- Observability ---
resource "azurerm_log_analytics_workspace" "this" {
  name                = "log-applications-${var.environment}"
  resource_group_name = azurerm_resource_group.this.name
  location            = azurerm_resource_group.this.location
  sku                 = "PerGB2018"
  retention_in_days   = 30
}

resource "azurerm_application_insights" "this" {
  name                = "appi-applications-${var.environment}"
  resource_group_name = azurerm_resource_group.this.name
  location            = azurerm_resource_group.this.location
  workspace_id        = azurerm_log_analytics_workspace.this.id
  application_type    = "web"
}

# --- Container registry ---
resource "azurerm_container_registry" "this" {
  name                = "craplications${var.environment}"
  resource_group_name = azurerm_resource_group.this.name
  location            = azurerm_resource_group.this.location
  sku                 = "Standard"
  admin_enabled       = false # no admin creds — the app pulls via managed identity
}

# --- Secrets ---
resource "azurerm_key_vault" "this" {
  name                      = "kv-apps-${var.environment}"
  resource_group_name       = azurerm_resource_group.this.name
  location                  = azurerm_resource_group.this.location
  tenant_id                 = data.azurerm_client_config.current.tenant_id
  sku_name                  = "standard"
  enable_rbac_authorization = true
}

resource "azurerm_key_vault_secret" "sql_connection" {
  name         = "sql-connection"
  value        = module.sql.connection_string
  key_vault_id = azurerm_key_vault.this.id
}

resource "azurerm_key_vault_secret" "servicebus_connection" {
  name         = "servicebus-connection"
  value        = data.azurerm_servicebus_namespace.shared.default_primary_connection_string
  key_vault_id = azurerm_key_vault.this.id
}

# --- Container Apps environment ---
resource "azurerm_container_app_environment" "this" {
  name                       = "cae-applications-${var.environment}"
  resource_group_name        = azurerm_resource_group.this.name
  location                   = azurerm_resource_group.this.location
  log_analytics_workspace_id = azurerm_log_analytics_workspace.this.id
}

# --- RBAC: the app identity gets least-privilege roles, no shared secrets ---
resource "azurerm_role_assignment" "acr_pull" {
  scope                = azurerm_container_registry.this.id
  role_definition_name = "AcrPull"
  principal_id         = azurerm_user_assigned_identity.app.principal_id
}

resource "azurerm_role_assignment" "kv_secrets" {
  scope                = azurerm_key_vault.this.id
  role_definition_name = "Key Vault Secrets User"
  principal_id         = azurerm_user_assigned_identity.app.principal_id
}

resource "azurerm_role_assignment" "sb_receive" {
  scope                = data.azurerm_servicebus_namespace.shared.id
  role_definition_name = "Azure Service Bus Data Receiver"
  principal_id         = azurerm_user_assigned_identity.app.principal_id
}

resource "azurerm_role_assignment" "sb_send" {
  scope                = data.azurerm_servicebus_namespace.shared.id
  role_definition_name = "Azure Service Bus Data Sender"
  principal_id         = azurerm_user_assigned_identity.app.principal_id
}

# --- Child modules ---
module "sql" {
  source              = "../sql"
  server_name         = "sql-applications-${var.environment}"
  database_name       = "applications"
  resource_group_name = azurerm_resource_group.this.name
  location            = azurerm_resource_group.this.location
  # The app's managed identity is the Entra admin so it can connect with no password.
  entra_admin_login     = azurerm_user_assigned_identity.app.name
  entra_admin_object_id = azurerm_user_assigned_identity.app.principal_id
  sku_name              = var.sql_sku_name
  read_scale            = var.sql_read_scale
}

module "subscriptions" {
  source            = "../servicebus-subscription"
  namespace_id      = data.azurerm_servicebus_namespace.shared.id
  subscription_name = "applications-${var.environment}"
  topics            = ["candidate-updated", "job-updated"]
}

module "container_app" {
  source                       = "../container-app"
  name                         = "ca-applications-${var.environment}"
  resource_group_name          = azurerm_resource_group.this.name
  container_app_environment_id = azurerm_container_app_environment.this.id
  identity_id                  = azurerm_user_assigned_identity.app.id
  acr_login_server             = azurerm_container_registry.this.login_server
  image                        = var.image
  min_replicas                 = var.min_replicas
  max_replicas                 = var.max_replicas

  env = {
    ASPNETCORE_ENVIRONMENT                 = "Production"
    Entra__Authority                       = var.entra_authority
    Entra__Audience                        = var.entra_audience
    APPLICATIONINSIGHTS_CONNECTION_STRING  = azurerm_application_insights.this.connection_string
    AZURE_CLIENT_ID                        = azurerm_user_assigned_identity.app.client_id
  }
  secret_env = {
    "ConnectionStrings__Applications" = "sql-connection"
  }
  key_vault_secrets = {
    "sql-connection"        = azurerm_key_vault_secret.sql_connection.id
    "servicebus-connection" = azurerm_key_vault_secret.servicebus_connection.id
  }

  servicebus_namespace_name = var.servicebus_namespace_name
  consumer_topic            = "candidate-updated"
  consumer_subscription     = "applications-${var.environment}"
}
