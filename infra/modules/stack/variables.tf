variable "environment" {
  description = "dev | staging | prod"
  type        = string
}
variable "location" {
  type    = string
  default = "australiaeast"
}
variable "image" {
  description = "Container image tag (set per deploy, e.g. <acr>/applications-api:<git-sha>)."
  type        = string
}

# Shared platform infra (referenced via data sources, not created here).
variable "servicebus_namespace_name" { type = string }
variable "servicebus_resource_group_name" { type = string }

# Entra (Identity & Access — platform-owned).
variable "entra_authority" { type = string }
variable "entra_audience" { type = string }

# Per-environment sizing.
variable "sql_sku_name" {
  type    = string
  default = "S0"
}
variable "sql_read_scale" {
  type    = bool
  default = false
}
variable "min_replicas" {
  type    = number
  default = 1
}
variable "max_replicas" {
  type    = number
  default = 5
}
