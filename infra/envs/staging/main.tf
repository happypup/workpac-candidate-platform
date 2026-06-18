module "applications" {
  source = "../../modules/stack"

  environment = "staging"
  image       = var.image

  servicebus_namespace_name      = var.servicebus_namespace_name
  servicebus_resource_group_name = var.servicebus_resource_group_name
  entra_authority                = var.entra_authority
  entra_audience                 = var.entra_audience

  sql_sku_name   = var.sql_sku_name
  sql_read_scale = var.sql_read_scale
  min_replicas   = var.min_replicas
  max_replicas   = var.max_replicas
}

output "api_fqdn" {
  value = module.applications.api_fqdn
}
output "acr_login_server" {
  value = module.applications.acr_login_server
}
