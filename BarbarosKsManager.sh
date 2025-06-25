#!/bin/bash

# BarbarosKs MMO Linux Yönetim Script'i

command=${1:-status}
service=${2:-all}
no_browser=${3:-false}

SCRIPT_DIR="$(dirname "$(readlink -f "$0")")"
WEBAPI_PATH="$SCRIPT_DIR/BarbarosKs.WebAPI"
GAMESERVER_PATH="$SCRIPT_DIR/BarbarosKs.GameServer"

# Renk tanımları
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[0;33m'
CYAN='\033[0;36m'
NC='\033[0m' # No Color

# Process durumlarını kontrol etme fonksiyonu
get_service_status() {
    webapi_running=$(pgrep -f "dotnet.*BarbarosKs.WebAPI.dll" > /dev/null && echo true || echo false)
    gameserver_running=$(pgrep -f "dotnet.*BarbarosKs.GameServer.dll" > /dev/null && echo true || echo false)

    WEBAPI_RUNNING=$webapi_running
    GAMESERVER_RUNNING=$gameserver_running
}

# Servisleri başlatma fonksiyonu
start_services() {
    local service_type=$1
    get_service_status

    if [[ "$service_type" == "all" || "$service_type" == "webapi" ]]; then
        if [[ "$WEBAPI_RUNNING" == "false" ]]; then
            echo -e "${YELLOW}WebAPI başlatılıyor...${NC}"
            cd "$WEBAPI_PATH" && dotnet run > webapi.log 2>&1 &
            webapi_pid=$!

            if [[ "$no_browser" != "nobrowser" ]]; then
                sleep 5
                if command -v xdg-open > /dev/null; then
                    xdg-open "http://localhost:5000/swagger" &
                elif command -v open > /dev/null; then
                    open "http://localhost:5000/swagger" &
                fi
            fi

            echo -e "${GREEN}WebAPI başlatıldı. (PID: $webapi_pid)${NC}"
        else
            echo -e "${CYAN}WebAPI zaten çalışıyor.${NC}"
        fi
    fi

    if [[ "$service_type" == "all" || "$service_type" == "gameserver" ]]; then
        if [[ "$GAMESERVER_RUNNING" == "false" ]]; then
            echo -e "${YELLOW}Game Server başlatılıyor...${NC}"
            cd "$GAMESERVER_PATH" && dotnet run > gameserver.log 2>&1 &
            gameserver_pid=$!
            echo -e "${GREEN}Game Server başlatıldı. (PID: $gameserver_pid)${NC}"
        else
            echo -e "${CYAN}Game Server zaten çalışıyor.${NC}"
        fi
    fi
}

# Servisleri durdurma fonksiyonu
stop_services() {
    local service_type=$1

    if [[ "$service_type" == "all" || "$service_type" == "webapi" ]]; then
        webapi_pid=$(pgrep -f "dotnet.*BarbarosKs.WebAPI.dll")
        if [[ -n "$webapi_pid" ]]; then
            echo -e "${YELLOW}WebAPI durduruluyor...${NC}"
            kill -15 $webapi_pid
            echo -e "${GREEN}WebAPI durduruldu.${NC}"
        else
            echo -e "${CYAN}WebAPI zaten durdurulmuş.${NC}"
        fi
    fi

    if [[ "$service_type" == "all" || "$service_type" == "gameserver" ]]; then
        gameserver_pid=$(pgrep -f "dotnet.*BarbarosKs.GameServer.dll")
        if [[ -n "$gameserver_pid" ]]; then
            echo -e "${YELLOW}Game Server durduruluyor...${NC}"
            kill -15 $gameserver_pid
            echo -e "${GREEN}Game Server durduruldu.${NC}"
        else
            echo -e "${CYAN}Game Server zaten durdurulmuş.${NC}"
        fi
    fi
}

# Servis durumlarını görüntüleme fonksiyonu
show_status() {
    get_service_status

    echo -e "\n${CYAN}============= BarbarosKs MMO Durum ===============${NC}"

    if [[ "$WEBAPI_RUNNING" == "true" ]]; then
        echo -e "WebAPI: ${GREEN}ÇALIŞIYOR${NC}"
        echo "Erişim URL: http://localhost:5000/swagger"
    else
        echo -e "WebAPI: ${RED}DURDURULDU${NC}"
    fi

    if [[ "$GAMESERVER_RUNNING" == "true" ]]; then
        echo -e "Game Server: ${GREEN}ÇALIŞIYOR${NC}"
        echo "Port: 8081"
    else
        echo -e "Game Server: ${RED}DURDURULDU${NC}"
    fi

    echo -e "${CYAN}================================================${NC}"
}

# Ana komut işleme mantığı
case "$command" in
    start)
        echo -e "${CYAN}Servisler başlatılıyor...${NC}"
        start_services "$service"
        show_status
        ;;
    stop)
        echo -e "${CYAN}Servisler durduruluyor...${NC}"
        stop_services "$service"
        show_status
        ;;
    restart)
        echo -e "${CYAN}Servisler yeniden başlatılıyor...${NC}"
        stop_services "$service"
        sleep 2
        start_services "$service"
        show_status
        ;;
    status)
        show_status
        ;;
    *)
        echo -e "${RED}Geçersiz komut!${NC}"
        echo "Kullanım: ./BarbarosKsManager.sh {start|stop|restart|status} {all|webapi|gameserver} {nobrowser}"
        exit 1
        ;;
esac

exit 0
