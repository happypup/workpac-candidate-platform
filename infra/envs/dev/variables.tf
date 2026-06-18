variable "subscription_id" { type = string }
variable "image" { type = string }
variable "servicebus_namespace_name" { type = string }
variable "servicebus_resource_group_name" { type = string }
variable "entra_authority" { type = string }
variable "entra_audience" { type = string }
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
  default = 3
}
