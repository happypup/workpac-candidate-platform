subscription_id                = "00000000-0000-0000-0000-000000000000"
image                          = "craplicationsdev.azurecr.io/applications-api:latest"
servicebus_namespace_name      = "sb-workpac-platform"
servicebus_resource_group_name = "rg-workpac-platform"
entra_authority                = "https://login.microsoftonline.com/<tenant-id>/v2.0"
entra_audience                 = "api://workpac-applications"

sql_sku_name = "S0"
min_replicas = 0
max_replicas = 3
