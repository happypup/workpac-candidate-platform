# Per-environment remote state with locking. Each env is its OWN root module with
# its OWN state file — prod can't be fat-fingered from dev (stack-per-env, not workspaces).
terraform {
  required_version = ">= 1.6.0"
  backend "azurerm" {
    resource_group_name  = "rg-tfstate"
    storage_account_name = "stworkpactfstate"
    container_name       = "tfstate"
    key                  = "applications/dev.tfstate"
  }
}
