terraform {
  required_providers {
    azurerm = { source = "hashicorp/azurerm", version = "~> 4.0" }
  }
}

# Azure SQL for the write store. The transactional load is tiny (~170 writes/hr),
# so this scales UP a tier (or to Hyperscale) long before sharding is ever needed.
# Entra-only auth — no SQL logins/passwords to manage or leak.
resource "azurerm_mssql_server" "this" {
  name                          = var.server_name
  resource_group_name           = var.resource_group_name
  location                      = var.location
  version                       = "12.0"
  minimum_tls_version           = "1.2"
  public_network_access_enabled = false

  azuread_administrator {
    login_username              = var.entra_admin_login
    object_id                   = var.entra_admin_object_id
    azuread_authentication_only = true
  }
}

resource "azurerm_mssql_database" "this" {
  name        = var.database_name
  server_id   = azurerm_mssql_server.this.id
  sku_name    = var.sku_name
  max_size_gb = var.max_size_gb
  collation   = "SQL_Latin1_General_CP1_CI_AS"

  # Replicas absorb query fan-out off the primary as readers grow.
  read_scale = var.read_scale

  short_term_retention_policy {
    retention_days = 7
  }
}
