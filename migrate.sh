#!/bin/bash
# Migration helpers for WalletApi

API_PROJECT="WalletApi.Api"
INF_PROJECT="WalletApi.Infrastructure"

CMD_ADD_MIGRATION="dotnet ef migrations add"
CMD_UPDATE="dotnet ef database update"
CMD_REMOVE="dotnet ef migrations remove"
CMD_LIST="dotnet ef migrations list"
CMD_SCRIPT="dotnet ef migrations script"

case "$1" in
  add)
    NAME=${2:-"Migration_$(date +%Y%m%d%H%M%S)"}
    echo "Adding migration: $NAME"
    dotnet ef migrations add "$NAME" \
      --project $INF_PROJECT \
      --startup-project $API_PROJECT
    ;;
  update)
    echo "Applying migrations to database..."
    dotnet ef database update \
      --project $INF_PROJECT \
      --startup-project $API_PROJECT
    ;;
  remove)
    echo "Removing last migration..."
    dotnet ef migrations remove \
      --project $INF_PROJECT \
      --startup-project $API_PROJECT
    ;;
  list)
    dotnet ef migrations list \
      --project $INF_PROJECT \
      --startup-project $API_PROJECT
    ;;
  script)
    dotnet ef migrations script \
      --project $INF_PROJECT \
      --startup-project $API_PROJECT \
      --output ./migrations.sql
    ;;
  *)
    echo "Usage: ./migrate.sh [add <MigrationName>|update|remove|list|script]"
    ;;
esac
