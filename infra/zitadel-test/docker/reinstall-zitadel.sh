#!/bin/bash

set -e

echo "🚧 Stopping and removing current setup..."
docker compose down -v

echo "🧹 Cleaning bind mount folders..."
rm -rf /opt/docker/zitadel/zitadel/*
#rm -rf /opt/docker/zitadel/db/data/*

echo "📁 Recreating folder structure..."
mkdir -p /opt/docker/zitadel/zitadel
mkdir -p /opt/docker/zitadel/db/data

echo "🔐 Setting permissions..."
# Zitadel (App + Logs) → UID 1000 ( ohne user:0 im Zitadel Container YML)
#chown -R 1000:1000 /opt/docker/zitadel/zitadel
#chmod -R 700 /opt/docker/zitadel/zitadel

#Zitadel (App + Logs) → UID 1000 ( MIT user:0 im Zitadel Container YML)
chown -R 0:0 /opt/docker/zitadel/zitadel
chmod -R 700 /opt/docker/zitadel/zitadel

# Postgres (DB) → UID 999
chown -R 999:999 /opt/docker/zitadel/db/data
chmod 700 /opt/docker/zitadel/db/data

echo "🔐 Fixing secrets permissions..."

# Masterkey: nur lesbar für Owner (wird im Container readonly gemountet) OHNE User0
#chown 1000:1000 /opt/secrets/zitadel-masterkey.txt
#chmod 400 /opt/secrets/zitadel-masterkey.txt

# Masterkey: nur lesbar für Owner (wird im Container readonly gemountet) MIT User0
chown 0:0 /opt/secrets/zitadel-masterkey.txt
chmod 400 /opt/secrets/zitadel-masterkey.txt

# env file = root read/write
chown 0:0 /opt/secrets/zitadel.env
chmod 600 /opt/secrets/zitadel.env

echo "⬇️ Pulling latest images..."
#docker compose pull

echo "🚀 Starting fresh containers..."
docker compose up -d

echo "🪵 Showing latest logs..."
docker compose logs --tail=100 zitadel
