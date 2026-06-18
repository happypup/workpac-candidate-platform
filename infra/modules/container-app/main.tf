terraform {
  required_providers {
    azurerm = { source = "hashicorp/azurerm", version = "~> 4.0" }
  }
}

# The Applications service: a containerised ASP.NET Core Web API. Scales on BOTH
# HTTP load and Service Bus queue depth (KEDA) — the two faces of the service in
# one app. Pulls its image from ACR and its secrets from Key Vault via a
# user-assigned managed identity (no stored credentials).
resource "azurerm_container_app" "this" {
  name                         = var.name
  resource_group_name          = var.resource_group_name
  container_app_environment_id = var.container_app_environment_id
  revision_mode                = "Multiple" # enables blue/green traffic-splitting

  identity {
    type         = "UserAssigned"
    identity_ids = [var.identity_id]
  }

  registry {
    server   = var.acr_login_server
    identity = var.identity_id
  }

  dynamic "secret" {
    for_each = var.key_vault_secrets
    content {
      name                = secret.key
      key_vault_secret_id = secret.value
      identity            = var.identity_id
    }
  }

  ingress {
    external_enabled = true
    target_port      = var.target_port
    transport        = "auto"
    traffic_weight {
      latest_revision = true
      percentage      = 100
    }
  }

  template {
    min_replicas = var.min_replicas
    max_replicas = var.max_replicas

    container {
      name   = "applications-api"
      image  = var.image
      cpu    = var.cpu
      memory = var.memory

      dynamic "env" {
        for_each = var.env
        content {
          name  = env.key
          value = env.value
        }
      }

      dynamic "env" {
        for_each = var.secret_env
        content {
          name        = env.key
          secret_name = env.value
        }
      }

      liveness_probe {
        transport = "HTTP"
        port      = var.target_port
        path      = "/health/live"
      }
      readiness_probe {
        transport = "HTTP"
        port      = var.target_port
        path      = "/health/ready"
      }
    }

    # Scale out on HTTP concurrency...
    http_scale_rule {
      name                = "http"
      concurrent_requests = 50
    }

    # ...and on Service Bus depth for the CandidateUpdated/JobUpdated consumer.
    custom_scale_rule {
      name             = "servicebus-candidate-updated"
      custom_rule_type = "azure-servicebus"
      metadata = {
        topicName        = var.consumer_topic
        subscriptionName = var.consumer_subscription
        messageCount     = "20"
        namespace        = var.servicebus_namespace_name
      }
      authentication {
        secret_name       = "servicebus-connection"
        trigger_parameter = "connection"
      }
    }
  }
}
