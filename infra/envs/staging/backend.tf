terraform {
  required_version = ">= 1.6.0"
  backend "azurerm" {
    resource_group_name  = "rg-tfstate"
    storage_account_name = "stworkpactfstate"
    container_name       = "tfstate"
    key                  = "applications/staging.tfstate"
  }
}
