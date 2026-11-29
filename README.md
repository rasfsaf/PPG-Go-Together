# Go Together (Dedicated Server Edition)

Мультиплеерный мод для **People Playground**, переведённый с Steam P2P/Lobbies на выделенный кроссплатформенный сервер (.NET 8, Linux/Windows).

## Структура проекта

- `Shared/Protocol.cs` — общий бинарный протокол (`PacketType`, `ControlOp`, `RouteTarget`, `DeliveryMode`) для клиента и сервера.
- `PPGT_Source/` — исходный код клиентского мода (`PPGT.dll`), без зависимости от `Facepunch.Steamworks`.
- `BepInExLoader/` — плагин-обёртка для BepInEx 5 (`PPGT.BepInEx.dll`), загружающий `PPGT.dll`, совместимые моды из `CompiledModAssemblies/` и модуль оптимизации `PerformanceBooster` (лимит обломков, адаптивные итерации `Physics2D`, усыпление покоящихся тел; настраивается в `BepInEx/config/com.ppgt.together.cfg`).
- `Installer/` — одноразовый установщик для друзей (`install.bat` + `install.ps1`).
- `Server/` — выделенный ретранслятор и координатор комнат (`PPGT.Server`) под Linux x64 / Windows (`TCP` + `UDP` с авто-fallback на `TCP`).
- `Mod.cs` и `mod.json` — манифест мода (проверка SHA256 по `hashes.txt` и метаданные).
- `Tests/` — интеграционные тесты сервера, протокола и структуры мода.
- `build.bat` / `build.ps1` — единая сборка клиента, BepInEx-загрузчика, установщика для друзей (`dist/PPGT-Friend-Installer.zip`), сервера под Linux/Windows и прогон тестов.
- `deploy-server.ps1` — деплой и перезапуск `systemd`-демона `ppgt-server` на вашем сервере (`-SshHost <host>`).

## Сборка

Запустите `build.bat` или выполните:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -SkipDistUpload
```

> Перед первой сборкой поместите BepInEx 5 в `vendor/BepInEx/` и `0Harmony.dll` в `libs/` (или соберите через `PPGT_Source/PPGT.csproj`).

Скрипт:
1. Собирает `PPGT_Source/PPGT.csproj` (`Release`) в `PPGT.dll` и `BepInExLoader/PPGT.BepInEx.csproj` в `PPGT.BepInEx.dll`.
2. Формирует пакет установщика для друзей `dist/PPGT-Friend-Installer.zip` (содержит `install.bat`, `BepInEx 5` и плагин `PPGT`).
3. Копирует `BepInEx` и плагин в `People Playground/`.
4. Публикует self-contained бинарники сервера для `linux-x64` и `win-x64` в `dist/`.
5. Запускает интеграционные тесты (`dotnet test Tests/PPGT.SmokeTests.csproj`).

## Установка у друга

1. Передайте другу архив `dist/PPGT-Friend-Installer.zip`.
2. Распаковать архив и запустить `install.bat` — скрипт сам найдёт папку с **People Playground** и установит `BepInEx 5` и плагин.

## Запуск сервера

- **Локально на Windows:** запустите `Server/start-local-server.bat` (или из собранного пакета `dist/server-win-x64/start-local-server.bat`).
- **На Linux / Docker:** инструкции находятся в [`Server/README.md`](Server/README.md).

## Использование в игре

1. В главном меню игры введите адрес сервера в формате `IP:Port` (по умолчанию `127.0.0.1:7777`) и нажмите **Play Together**.
2. Первый игрок автоматически создаёт комнату и становится хостом, остальные по нажатию **Play Together** подключаются к нему.
3. Участники отображаются цветными слотами и цветными курсорами без привязки к Steam.
