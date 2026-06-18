variable "server_name" { type = string }
variable "database_name" { type = string }
variable "resource_group_name" { type = string }
variable "location" { type = string }
variable "entra_admin_login" { type = string }
variable "entra_admin_object_id" { type = string }
variable "sku_name" {
  type    = string
  default = "S0"
}
variable "max_size_gb" {
  type    = number
  default = 10
}
variable "read_scale" {
  type    = bool
  default = false
}
