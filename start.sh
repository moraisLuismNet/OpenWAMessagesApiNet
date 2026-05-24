#!/bin/bash

echo "=== OpenWAMessagesApiNet Start ==="
echo ""

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"

# 1. OpenWA Docker
if docker ps --format '{{.Names}}' 2>/dev/null | grep -qi "openwa"; then
    echo "[OK] OpenWA Docker is now running"
else
    for dir in "$HOME/OpenWA" "$SCRIPT_DIR/../OpenWA" "/c/OpenWA" "/d/OpenWA"; do
        if [ -f "$dir/docker-compose.yml" ] || [ -f "$dir/docker-compose.yaml" ]; then
            OPENWA_DIR="$dir"
            break
        fi
    done

    if [ -z "$OPENWA_DIR" ]; then
        echo "[...] OpenWA not found. Cloning in $SCRIPT_DIR/../OpenWA ..."
        cd "$SCRIPT_DIR/.."
        git clone https://github.com/rmyndharis/OpenWA.git
        OPENWA_DIR="$SCRIPT_DIR/../OpenWA"
        echo "[OK] OpenWA cloned"
    fi

    echo "[...] Starting OpenWA Docker from: $OPENWA_DIR"
    cd "$OPENWA_DIR" && docker compose up -d && cd - > /dev/null
    echo "[OK] OpenWA Docker up"
fi

# 2. Start API
echo "[...] Starting OpenWAMessagesApiNet..."
dotnet run --project "$SCRIPT_DIR/OpenWAMessagesApiNet.Api" &
API_PID=$!

for i in $(seq 1 30); do
    if curl -s http://localhost:5035/swagger/v1/swagger.json > /dev/null 2>&1; then
        echo "[OK] API working in http://localhost:5035"
        break
    fi
    sleep 1
done

wait $API_PID
