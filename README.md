# PPG Go Together

Мультиплеерный мод для **People Playground**, работающий через собственный выделенный сервер (.NET 8, Linux / Windows) вместо Steam P2P и Steam Lobbies.

## Готовые архивы (в корне и в Releases)

Не нужно ничего собирать вручную — готовые ZIP-архивы лежат прямо в **корне репозитория** (и в разделе **[Releases](https://github.com/rasfsaf/PPG-Go-Together/releases/latest)**):
- **`PPGT-Friend-Installer.zip`** — готовый мод + BepInEx 5 (`install.bat` внутри).
- **`PPGT-Server-win-x64.zip`** — готовый выделенный сервер для Windows (`start-local-server.bat` внутри).
- **`PPGT-Server-linux-x64.zip`** — готовый self-contained сервер для Linux x64 (`setup.sh`, `Dockerfile`, `systemd`-юнит).

## Быстрый старт (из исходников)

| Файл | Зачем нужен |
|---|---|
| **`build.bat`** | Собрать мод, установщик для друзей, сервер и прогнать тесты |
| **`install-mod.bat`** | Установить собранный мод + BepInEx 5 в папку People Playground |
| **`start-server.bat`** | Запустить свой сервер на Windows (покажет готовый `IP:Port` для друзей) |

## Как это работает

- **Клиент (`PPGT_Source/` → `PPGT.dll`)** — перехватывает спавн, физику, провода, курсоры, чат и состояние комнаты, отправляя бинарные пакеты на сервер вместо Steamworks.
- **Загрузчик (`BepInExLoader/` → `PPGT.BepInEx.dll`)** — плагин для BepInEx 5, который загружает `PPGT.dll`, совместимые моды из `CompiledModAssemblies/` и модуль оптимизации `PerformanceBooster` (лимит обломков, адаптивные итерации `Physics2D`, усыпление покоящихся тел; настройки в `BepInEx/config/com.ppgt.together.cfg`).
- **Общий протокол (`Shared/Protocol.cs`)** — единый бинарный формат пакетов (`PacketType`, `ControlOp`, `RouteTarget`, `DeliveryMode`) для клиента и сервера.
- **Выделенный сервер (`Server/` → `PPGT.Server`)** — координатор комнат и ретранслятор трафика. Использует `TCP` для надёжных команд и `UDP` для быстрого обмена состоянием (с автоматическим fallback на `TCP`, если UDP заблокирован).

---

## Как играть (установка мода)

1. Скачайте или соберите пакет установщика `PPGT-Friend-Installer.zip`.
2. Распакуйте архив в любую папку и запустите **`install.bat`**.
   - Скрипт автоматически закроет игру (если запущена), найдёт папку **People Playground** через Steam и установит `BepInEx 5` + плагин `PPG Together`.
3. Запустите **People Playground** через Steam.
4. В главном меню введите адрес сервера в формате `IP:Port` (по умолчанию `127.0.0.1:7777`) и нажмите **Play Together**:
   - первый игрок создаёт комнату и становится хостом;
   - остальные игроки по нажатию **Play Together** подключаются к ней.

---

## Как запустить сервер

### Вариант 1: Локально на Windows
1. Запустите **`Server/start-local-server.bat`** (или `start-local-server.bat` из собранного архива `dist/server-win-x64`).
2. Скрипт запустит сервер на порту `7777` (TCP + UDP), при наличии прав администратора откроет порт в брандмауэре Windows и покажет локальный/внешний адрес для подключения.
3. Для игры по интернету пробросьте порт `7777` (TCP + UDP) на роутере или используйте виртуальную локальную сеть (например, ZeroTier / Radmin VPN).

### Вариант 2: Linux VPS / Docker
Подробная инструкция по установке `systemd`-сервиса (`setup.sh`) и запуску в Docker (`docker-compose.yml`) находится в [`Server/README.md`](Server/README.md).

---

## Сборка из исходников

### Требования
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Visual Studio 2022 или Visual Studio Build Tools (MSBuild)
- Установленная игра **People Playground**

> `0Harmony.dll` и `BepInEx 5` скачиваются автоматически при первом запуске `build.bat`.

### Запуск сборки
Запустите **`build.bat`** в корне проекта (или выполните в PowerShell):

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -SkipDistUpload
```

Скрипт:
1. Собирает клиент (`PPGT_Source/PPGT.csproj`) и BepInEx-загрузчик (`BepInExLoader/PPGT.BepInEx.csproj`).
2. Формирует установщик для друзей `dist/PPGT-Friend-Installer.zip`.
3. Копирует плагин и `BepInEx` в папку игры.
4. Собирает self-contained серверы под `linux-x64` и `win-x64` в `dist/`.
5. Запускает интеграционные тесты (`Tests/PPGT.SmokeTests.csproj`).

### Отдельный запуск тестов
```powershell
dotnet test Tests/PPGT.SmokeTests.csproj -c Release
```

---

## Структура репозитория

- `PPGT_Source/` — исходный код клиентского мода.
- `BepInExLoader/` — обёртка для BepInEx 5 и `PerformanceBooster`.
- `Shared/` — общий бинарный протокол клиента и сервера.
- `Server/` — выделенный сервер `PPGT.Server`, Docker/systemd-конфиги и `start-local-server.bat`.
- `Installer/` — установщик мода для игроков (`install.bat` + `install.ps1`).
- `Tests/` — интеграционные и smoke-тесты протокола и сервера.
- `Resources/` — спрайты интерфейса мода.
- `build.bat` / `build.ps1` — полная сборка проекта.
- `deploy-server.ps1` — деплой собранного сервера на Linux по SSH (`-SshHost <host>`).
