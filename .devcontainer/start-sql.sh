#!/usr/bin/env bash
# Starts SQL Server in a container. Safe to run again at any time:
#   bash .devcontainer/start-sql.sh
set -euo pipefail

NAME=sqlserver
IMAGE=mcr.microsoft.com/mssql/server:2025-latest

# The password comes from the connection string secret, so it is stored in only one place.
PASSWORD=$(sed -nE 's/^(.*;)?[[:space:]]*[Pp]assword[[:space:]]*=[[:space:]]*([^;]*).*$/\2/p' <<< "${CONNECTIONSTRINGS__DEFAULT:-}")
if [ -z "$PASSWORD" ]; then
  echo "SQL Server was not started: the CONNECTIONSTRINGS__DEFAULT secret is missing or has no Password."
  echo "Add it (see README.md), then stop and restart the Codespace."
  exit 0
fi

# Docker itself can take a few seconds to start.
for _ in {1..30}; do
  docker info > /dev/null 2>&1 && break
  sleep 1
done

if docker container inspect "$NAME" > /dev/null 2>&1; then
  docker start "$NAME" > /dev/null
else
  echo "Creating the SQL Server container. The first time takes a few minutes."
  # 127.0.0.1 means only this Codespace can connect. The volume keeps the data between restarts.
  MSSQL_SA_PASSWORD="$PASSWORD" docker run -d --name "$NAME" \
    -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD \
    -p 127.0.0.1:1433:1433 \
    -v sqlserver-data:/var/opt/mssql \
    "$IMAGE" > /dev/null
fi

# Wait until SQL Server answers a tiny query.
for _ in {1..45}; do
  if SQLCMDPASSWORD="$PASSWORD" docker exec -e SQLCMDPASSWORD "$NAME" \
      /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -Q "SELECT 1" > /dev/null 2>&1; then
    echo "SQL Server is ready."
    exit 0
  fi
  sleep 2
done

echo "SQL Server did not become ready. Look for the reason with: docker logs $NAME"
echo "If you changed the password in the secret, see 'Changing the database password' in README.md."
exit 1
