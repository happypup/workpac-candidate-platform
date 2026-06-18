subscription_id                = "00000000-0000-0000-0000-000000000000"
image                          = "craplicationsprod.azurecr.io/applications-api:latest"
servicebus_namespace_name      = "sb-workpac-platform"
servicebus_resource_group_name = "rg-workpac-platform"
entra_authority                = "https://login.microsoftonline.com/<tenant-id>/v2.0"
entra_audience                 = "api://workpac-applications"

# The write load is tiny, but prod keeps headroom + read replicas for query fan-out.
sql_sku_name   = "S3"
sql_read_scale = true
min_replicas   = 2
max_replicas   = 10
