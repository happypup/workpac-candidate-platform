terraform {
  required_providers {
    azurerm = { source = "hashicorp/azurerm", version = "~> 4.0" }
  }
}

# Subscriptions this service owns on the SHARED Service Bus topics (the namespace
# and topics are platform infra, referenced — not created here). One subscription
# per topic the consumer reads. At-least-once delivery, so consumers are
# idempotent; failures dead-letter for replay rather than silent loss.
resource "azurerm_servicebus_subscription" "this" {
  for_each = toset(var.topics)

  name               = var.subscription_name
  topic_id           = "${var.namespace_id}/topics/${each.value}"
  max_delivery_count = 10

  dead_lettering_on_message_expiration = true
}
