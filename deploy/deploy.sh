#!/usr/bin/env bash
# Runs on the EC2 instance: deploy.sh <image tag>
# Applies the migrations, replaces the API container and goes back to the previous image if the new one is not healthy.
# The database is not rolled back, so migrations must keep working with the previous version.
set -euo pipefail

image="ghcr.io/felipelv199/expense-logger-api:$1"
region=us-east-2
name=expense-logger-api
previous=$(docker inspect -f '{{.Config.Image}}' "$name" 2>/dev/null || true)

start() {
  docker rm -f "$name" 2>/dev/null || true
  docker run -d --name "$name" --restart unless-stopped \
    --env-file "$env_file" -p 127.0.0.1:8080:8080 "$1"
}

# The settings are kept in Parameter Store. docker run needs them in a file, so they are written to memory only
# and removed when the script ends.
env_file=$(mktemp -p /dev/shm)
trap 'rm -f "$env_file"' EXIT
for setting in ConnectionStrings__ExpenseLoggerDatabase BankIds__Otp ApiKey__Value; do
  value=$(aws ssm get-parameter --region "$region" --name "/expense-logger/$setting" --with-decryption \
    --query Parameter.Value --output text)
  printf '%s=%s\n' "$setting" "$value" >> "$env_file"
done

docker pull "$image"
docker run --rm --env-file "$env_file" "$image" --migrate
start "$image"

if ! curl -fsS --retry 15 --retry-delay 2 --retry-all-errors http://127.0.0.1:8080/health; then
  docker logs --tail 50 "$name"
  if [ -n "$previous" ]; then start "$previous"; fi
  exit 1
fi
