subscription_id                = "00000000-0000-0000-0000-000000000000"
image                          = "craplicationsstaging.azurecr.io/applications-api:latest"
servicebus_namespace_name      = "sb-workpac-platform"
servicebus_resource_group_name = "rg-workpac-platform"
entra_authority                = "https://login.microsoftonline.com/<tenant-id>/v2.0"
entra_audience                 = "api://workpac-applications"

sql_sku_name = "S1"
min_replicas = 1
max_replicas = 5
