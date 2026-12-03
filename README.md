# PPG Go Together v2.1

> **EN:** Multiplayer mod for **People Playground** running over a custom dedicated server (.NET 8, Linux / Windows) instead of Steam P2P and Steam Lobbies.
>
> **RU:** Мультиплеерный мод для **People Playground**, работающий через собственный выделенный сервер (.NET 8, Linux / Windows) вместо Steam P2P и Steam Lobbies.

[English](#english) | [Русский](#русский) | [Releases](https://github.com/rasfsaf/PPG-Go-Together/releases/latest)

---

<a id="english"></a>

## English

Multiplayer mod for **People Playground** running over a custom dedicated server (.NET 8, Linux / Windows) instead of Steam P2P and Steam Lobbies.

### Pre-built Archives (Root & Releases)

No manual build required — ready-to-use ZIP archives are available directly in the **repository root** and in **[Releases](https://github.com/rasfsaf/PPG-Go-Together/releases/latest)**:
- **`PPGT-Friend-Installer.zip`** — pre-built mod + BepInEx 5 (includes `install.bat`).
- **`PPGT-Server-win-x64.zip`** — pre-built dedicated server for Windows (includes `start-local-server.bat`).
- **`PPGT-Server-linux-x64.zip`** — pre-built self-contained server for Linux x64 (includes `setup.sh`, `Dockerfile`, and `systemd` unit).

### Quick Start (From Source)

| File | Purpose |
|---|---|
| **`build.bat`** | Build the mod, friend installer, server binaries, and run smoke tests |
| **`install-mod.bat`** | Install the built mod + BepInEx 5 into the People Playground directory |
| **`start-server.bat`** | Launch a local Windows server (displays the ready-to-share `IP:Port`) |

### How It Works

- **Client (`PPGT_Source/` → `PPGT.dll`)** — intercepts spawning, physics, wires, cursors, chat, and room state, sending binary packets to the dedicated server instead of Steamworks.
- **Loader (`BepInExLoader/` → `PPGT.BepInEx.dll`)** — BepInEx 5 plugin that loads `PPGT.dll`, compatible mods from `CompiledModAssemblies/`, and the `PerformanceBooster` optimization module (debris limits, adaptive `Physics2D` iterations, resting body sleeping; configured in `BepInEx/config/com.ppgt.together.cfg`).
- **Shared Protocol (`Shared/Protocol.cs`)** — unified binary packet format (`PacketType`, `ControlOp`, `RouteTarget`, `DeliveryMode`) shared between client and server.
- **Dedicated Server (`Server/` → `PPGT.Server`)** — room coordinator and traffic relay. Uses `TCP` for reliable commands and `UDP` for low-latency state sync (with automatic `TCP` fallback if UDP is blocked).

### How to Play (Mod Installation)

1. Download or build `PPGT-Friend-Installer.zip`.
2. Extract the archive into any folder and run **`install.bat`**.
   - The script automatically closes the game (if running), locates the **People Playground** installation via Steam, and installs `BepInEx 5` + the `PPG Together` plugin.
3. Launch **People Playground** via Steam.
4. In the main menu, enter the server address in `IP:Port` format (default `127.0.0.1:7777`) and click **Play Together**:
   - the first player creates the room and becomes the host;
   - other players join the room by clicking **Play Together**.

### How to Run a Server

#### Option 1: Locally on Windows
1. Run **`Server/start-local-server.bat`** (or `start-local-server.bat` from `PPGT-Server-win-x64.zip` / `dist/server-win-x64`).
2. The script starts the server on port `7777` (TCP + UDP), opens the port in Windows Firewall (when run with administrator privileges), and prints the local/external address for players.
3. For internet play, forward port `7777` (TCP + UDP) on your router or use a virtual LAN (e.g., ZeroTier / Radmin VPN).

#### Option 2: Linux VPS / Docker
Detailed instructions for `systemd` service installation (`setup.sh`) and Docker deployment (`docker-compose.yml`) are available in [`Server/README.md`](Server/README.md).

### Building from Source

#### Requirements
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Visual Studio 2022 or Visual Studio Build Tools (MSBuild)
- Installed **People Playground**

> `0Harmony.dll` and `BepInEx 5` are downloaded automatically on the first run of `build.bat`.

#### Build Command
Run **`build.bat`** in the repository root, or execute in PowerShell:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -SkipDistUpload
```

The script:
1. Builds the client (`PPGT_Source/PPGT.csproj`) and BepInEx loader (`BepInExLoader/PPGT.BepInEx.csproj`).
2. Packages the friend installer `dist/PPGT-Friend-Installer.zip`.
3. Copies the plugin and `BepInEx` into the game directory.
4. Publishes self-contained servers for `linux-x64` and `win-x64` into `dist/`.
5. Runs integration and smoke tests (`Tests/PPGT.SmokeTests.csproj`).

#### Running Tests Separately
```powershell
dotnet test Tests/PPGT.SmokeTests.csproj -c Release
```

### Repository Structure

- `PPGT_Source/` — client mod source code.
- `BepInExLoader/` — BepInEx 5 wrapper and `PerformanceBooster`.
- `Shared/` — shared binary protocol for client and server.
- `Server/` — dedicated `PPGT.Server`, Docker/systemd configs, and `start-local-server.bat`.
- `Installer/` — player mod installer (`install.bat` + `install.ps1`).
- `Tests/` — protocol and server integration/smoke tests.
- `Resources/` — mod UI sprites.
- `build.bat` / `build.ps1` — full project build pipeline.
- `deploy-server.ps1` — deploy the built server to Linux over SSH (`-SshHost <host>`).

---

<a id="русский"></a>

## Русский

Мультиплеерный мод для **People Playground**, работающий через собственный выделенный сервер (.NET 8, Linux / Windows) вместо Steam P2P и Steam Lobbies.

### Готовые архивы (в корне и в Releases)

Не нужно ничего собирать вручную — готовые ZIP-архивы лежат прямо в **корне репозитория** и в разделе **[Releases](https://github.com/rasfsaf/PPG-Go-Together/releases/latest)**:
- **`PPGT-Friend-Installer.zip`** — готовый мод + BepInEx 5 (`install.bat` внутри).
- **`PPGT-Server-win-x64.zip`** — готовый выделенный сервер для Windows (`start-local-server.bat` внутри).
- **`PPGT-Server-linux-x64.zip`** — готовый self-contained сервер для Linux x64 (`setup.sh`, `Dockerfile`, `systemd`-юнит).

### Быстрый старт (из исходников)

| Файл | Зачем нужен |
|---|---|
| **`build.bat`** | Собрать мод, установщик для друзей, сервер и прогнать тесты |
| **`install-mod.bat`** | Установить собранный мод + BepInEx 5 в папку People Playground |
| **`start-server.bat`** | Запустить свой сервер на Windows (покажет готовый `IP:Port` для друзей) |

### Как это работает

- **Клиент (`PPGT_Source/` → `PPGT.dll`)** — перехватывает спавн, физику, провода, курсоры, чат и состояние комнаты, отправляя бинарные пакеты на сервер вместо Steamworks.
- **Загрузчик (`BepInExLoader/` → `PPGT.BepInEx.dll`)** — плагин для BepInEx 5, который загружает `PPGT.dll`, совместимые моды из `CompiledModAssemblies/` и модуль оптимизации `PerformanceBooster` (лимит обломков, адаптивные итерации `Physics2D`, усыпление покоящихся тел; настройки в `BepInEx/config/com.ppgt.together.cfg`).
- **Общий протокол (`Shared/Protocol.cs`)** — единый бинарный формат пакетов (`PacketType`, `ControlOp`, `RouteTarget`, `DeliveryMode`) для клиента и сервера.
- **Выделенный сервер (`Server/` → `PPGT.Server`)** — координатор комнат и ретранслятор трафика. Использует `TCP` для надёжных команд и `UDP` для быстрого обмена состоянием (с автоматическим fallback на `TCP`, если UDP заблокирован).

### Как играть (установка мода)

1. Скачайте или соберите пакет установщика `PPGT-Friend-Installer.zip`.
2. Распакуйте архив в любую папку и запустите **`install.bat`**.
   - Скрипт автоматически закроет игру (если запущена), найдёт папку **People Playground** через Steam и установит `BepInEx 5` + плагин `PPG Together`.
3. Запустите **People Playground** через Steam.
4. В главном меню введите адрес сервера в формате `IP:Port` (по умолчанию `127.0.0.1:7777`) и нажмите **Play Together**:
   - первый игрок создаёт комнату и становится хостом;
   - остальные игроки по нажатию **Play Together** подключаются к ней.

### Как запустить сервер

#### Вариант 1: Локально на Windows
1. Запустите **`Server/start-local-server.bat`** (или `start-local-server.bat` из `PPGT-Server-win-x64.zip` / `dist/server-win-x64`).
2. Скрипт запустит сервер на порту `7777` (TCP + UDP), при наличии прав администратора откроет порт в брандмауэре Windows и покажет локальный/внешний адрес для подключения.
3. Для игры по интернету пробросьте порт `7777` (TCP + UDP) на роутере или используйте виртуальную локальную сеть (например, ZeroTier / Radmin VPN).

#### Вариант 2: Linux VPS / Docker
Подробная инструкция по установке `systemd`-сервиса (`setup.sh`) и запуску в Docker (`docker-compose.yml`) находится в [`Server/README.md`](Server/README.md).

### Сборка из исходников

#### Требования
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Visual Studio 2022 или Visual Studio Build Tools (MSBuild)
- Установленная игра **People Playground**

> `0Harmony.dll` и `BepInEx 5` скачиваются автоматически при первом запуске `build.bat`.

#### Запуск сборки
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

#### Отдельный запуск тестов
```powershell
dotnet test Tests/PPGT.SmokeTests.csproj -c Release
```

### Структура репозитория

- `PPGT_Source/` — исходный код клиентского мода.
- `BepInExLoader/` — обёртка для BepInEx 5 и `PerformanceBooster`.
- `Shared/` — общий бинарный протокол клиента и сервера.
- `Server/` — выделенный сервер `PPGT.Server`, Docker/systemd-конфиги и `start-local-server.bat`.
- `Installer/` — установщик мода для игроков (`install.bat` + `install.ps1`).
- `Tests/` — интеграционные и smoke-тесты протокола и сервера.
- `Resources/` — спрайты интерфейса мода.
- `build.bat` / `build.ps1` — полная сборка проекта.
- `deploy-server.ps1` — деплой собранного сервера на Linux по SSH (`-SshHost <host>`).
