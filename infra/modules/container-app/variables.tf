variable "name" { type = string }
variable "resource_group_name" { type = string }
variable "container_app_environment_id" { type = string }
variable "identity_id" { type = string }
variable "acr_login_server" { type = string }
variable "image" { type = string }
variable "target_port" {
  type    = number
  default = 8080
}
variable "cpu" {
  type    = number
  default = 0.5
}
variable "memory" {
  type    = string
  default = "1Gi"
}
variable "min_replicas" {
  type    = number
  default = 1
}
variable "max_replicas" {
  type    = number
  default = 5
}

variable "env" {
  description = "Plain (non-secret) environment variables."
  type        = map(string)
  default     = {}
}
variable "secret_env" {
  description = "Env vars sourced from container-app secrets: { ENV_NAME = secret_name }."
  type        = map(string)
  default     = {}
}
variable "key_vault_secrets" {
  description = "Container-app secrets sourced from Key Vault: { secret_name = key_vault_secret_id }."
  type        = map(string)
  default     = {}
}

variable "servicebus_namespace_name" { type = string }
variable "consumer_topic" { type = string }
variable "consumer_subscription" { type = string }
