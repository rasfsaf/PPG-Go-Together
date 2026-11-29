# PPGT Dedicated Server (Linux)

Выделенный ретранслятор для **PPG Together** (.NET 8, TCP + UDP).

## Вариант 1: Готовая капсула (для любого Linux-сервера)

Не требует установки .NET — бинарник `PPGT.Server` полностью автономный.

1. Скопируйте содержимое `dist/server-linux-x64/` на сервер (например, в `/tmp/ppgt-server`).
2. Запустите установщик:
   ```bash
   sudo bash setup.sh
   ```
   *(Для автоматической установки без вопросов: `sudo bash setup.sh --port 7777 --yes`)*
3. Скрипт сам создаст пользователя `ppgt`, настроит `systemd`-сервис, откроет порт в `ufw`/`firewalld`, запустит сервер и выведет готовый адрес `IP:PORT` для ввода в игре.

Управление после установки:
```bash
ppgt-ctl status       # статус сервиса
ppgt-ctl logs         # живые логи
ppgt-ctl restart      # перезапуск
ppgt-ctl port 7788    # смена порта
ppgt-ctl uninstall    # полное удаление
```

## Вариант 2: Docker (из корня репозитория)

```bash
docker compose -f Server/docker-compose.yml up -d
```

## Вариант 3: Локальный запуск на Windows (для себя и друзей)

Скопируйте `dist/server-win-x64/` (или запускайте прямо из `Server/`) и дважды кликните:
```text
start-local-server.bat
```
Скрипт сам определит ваш внешний IP, локальный LAN/VPN IP, при запуске от администратора откроет порты `7777 TCP+UDP` в Windows Firewall и покажет готовые адреса `IP:7777` для подключения.
*(Для прямого подключения друзей из интернета нужен белый IP и проброс порта `7777 TCP+UDP` на роутере, либо любая виртуальная сеть вроде Radmin VPN / ZeroTier).*

## Параметры конфигурации (`server.json` / ENV / CLI)

- `PPGT_BIND` / `--bind` — адрес прослушивания (по умолчанию `0.0.0.0`)
- `PPGT_PORT` / `--port` — TCP-порт (по умолчанию `7777`)
- `PPGT_UDP_PORT` / `--udp-port` — UDP-порт (по умолчанию `7777`)
- `PPGT_MAX_ROOMS` / `--max-rooms` — максимум комнат (по умолчанию `64`)
- `PPGT_STRICT_VERSION` / `--no-version-check` — проверка версий игры и мода (`true` по умолчанию)
