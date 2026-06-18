variable "namespace_id" {
  description = "Resource id of the shared Service Bus namespace (referenced, not created here)."
  type        = string
}
variable "subscription_name" { type = string }
variable "topics" {
  description = "Topics this service subscribes to (e.g. candidate-updated, job-updated)."
  type        = list(string)
}
