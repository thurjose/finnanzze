#!/usr/bin/env bash
# Daily backup (D-110): the database and the keys of the app, encrypted with age, kept on the server
# for some days and copied to another place with rclone. Run it from cron, for example at 03:30:
#   30 3 * * * /opt/finnanzze/backup.sh >> /opt/finnanzze/backups/backup.log 2>&1
set -euo pipefail
cd "$(dirname "$0")"

# Reads one setting of the .env without running the file, which may have characters the shell would read
setting() { grep -E "^$1=" .env | tail -n 1 | cut -d= -f2- || true; }

recipient=$(setting BACKUP_AGE_RECIPIENT)
remote=$(setting BACKUP_RCLONE_REMOTE)
keep_days=$(setting BACKUP_KEEP_DAYS)

if [[ -z "$recipient" ]]; then
  echo "Set BACKUP_AGE_RECIPIENT in .env: without it the backup would not be encrypted." >&2
  exit 1
fi

work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
mkdir -p backups
file="backups/finnanzze-$(date -u +%Y-%m-%dT%H%M%SZ).tar.age"

# The custom format is compressed and lets pg_restore recreate everything, tables and data
docker compose exec -T db pg_dump --username finnanzze --dbname finnanzze --format custom > "$work/database.dump"
# docker cp writes a tar, so it works on an image without shell
docker compose cp app:/data/keys - > "$work/keys.tar"

tar -C "$work" -c database.dump keys.tar | age --recipient "$recipient" > "$file.partial"
mv "$file.partial" "$file"
echo "$(date -u +%FT%TZ) saved $file ($(du -h "$file" | cut -f1))"

find backups -name 'finnanzze-*.tar.age' -mtime +"${keep_days:-14}" -delete

if [[ -n "$remote" ]]; then
  # copy and not sync: a backup deleted here stays on the other side until it is old there too
  rclone copy backups "$remote" --include 'finnanzze-*.tar.age'
  rclone delete "$remote" --include 'finnanzze-*.tar.age' --min-age "$((${keep_days:-14} * 2))d"
  echo "$(date -u +%FT%TZ) copied to $remote"
else
  echo "BACKUP_RCLONE_REMOTE is empty: this backup exists only on this server." >&2
fi
