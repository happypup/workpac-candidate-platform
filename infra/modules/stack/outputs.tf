output "api_fqdn" {
  value = module.container_app.fqdn
}

output "acr_login_server" {
  value = azurerm_container_registry.this.login_server
}

output "app_identity_client_id" {
  value = azurerm_user_assigned_identity.app.client_id
}

output "sql_server_fqdn" {
  value = module.sql.server_fqdn
}
