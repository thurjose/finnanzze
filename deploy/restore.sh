#!/usr/bin/env bash
# Puts a backup back (D-110). REPLACES the data of this instance with the data of the backup.
#   ./restore.sh backups/finnanzze-2026-12-03T033000Z.tar.age ~/finnanzze-backup.key
set -euo pipefail
cd "$(dirname "$0")"

backup=${1:?usage: ./restore.sh <backup.tar.age> <age private key file>}
identity=${2:?usage: ./restore.sh <backup.tar.age> <age private key file>}

read -r -p "This replaces every data of this instance with the backup. Type 'restore' to go on: " answer
[[ "$answer" == "restore" ]] || { echo "Nothing changed."; exit 1; }

work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
age --decrypt --identity "$identity" "$backup" | tar -C "$work" -x

# The app stops, so nothing writes while the data changes
docker compose stop app
docker compose up -d --wait db
docker compose exec -T db pg_restore --username finnanzze --dbname finnanzze --clean --if-exists --no-owner < "$work/database.dump"
# The container exists even when stopped, and docker cp reads the tar with its owner
docker compose cp - app:/data < "$work/keys.tar"
docker compose up -d --wait app
echo "Restored. The sessions of before the backup may need a new sign-in."
