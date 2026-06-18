# Infrastructure (Terraform)

Infrastructure-as-code for the **Applications service** on Azure. Provisions only
what this service owns; shared platform infra (the Service Bus **namespace**,
Entra) is **referenced** via `data` sources, never re-created.

## Layout

```
infra/
├─ modules/
│  ├─ container-app/          # ACA app: HTTP + Service Bus (KEDA) scaling, KV secrets, MI
│  ├─ sql/                    # Azure SQL (Entra-only auth, read-scale option)
│  ├─ servicebus-subscription/# subscriptions on the SHARED topics (referenced)
│  └─ stack/                  # composes the above + ACR, Key Vault, Log Analytics,
│                             #   App Insights, the ACA environment, and all RBAC
└─ envs/
   ├─ dev/      ├─ staging/   └─ prod/     # stack-per-environment, OWN state each
```

## Stack-per-environment

Each env under `envs/` is its **own root module with its own remote state**
(`backend.tf` → a distinct `key`), sharing the modules in `modules/`. Prod is a
separate state file, so it can't be fat-fingered from dev — chosen over Terraform
workspaces for blast-radius isolation.

## What it provisions

Container Apps app + environment, ACR, Key Vault, Log Analytics + Application
Insights, Azure SQL, the service's Service Bus **subscriptions**, a user-assigned
managed identity, and all **RBAC** (AcrPull, Key Vault Secrets User, Service Bus
Data Receiver/Sender). Secrets stay out of state: Terraform creates Key Vault and
the secrets; the app reads their **values at runtime** via managed identity.

## Usage

```bash
cd infra/envs/dev          # or staging / prod
terraform init             # uses the azurerm remote-state backend
terraform plan  -out tfplan
terraform apply tfplan
```

State lives in an Azure Storage backend (`rg-tfstate / stworkpactfstate`). The
CI/CD pipeline authenticates to Azure via **OIDC / workload-identity federation**
— no stored service-principal secrets. `terraform.tfvars` placeholders
(`subscription_id`, tenant, namespace) must be set per environment.
