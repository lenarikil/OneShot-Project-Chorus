# Инструкции по сборке Project Chorus

## Требования

- Visual Studio 2019 или выше / Vs Code с C# Dev Kit расширением
- .NET Framework 4.7.2 SDK
- OneShot World Machine Edition (для ссылок на библиотеки игры)

## Сборка

### Visual Studio
1. Откройте `ProjectChorus.sln`
2. Соберите решение (Ctrl+Shift+B)
3. Готовые файлы: `ProjectChorus/bin/Release/`

### Командная строка
```bash
cd ProjectChorus
dotnet restore
msbuild ProjectChorus.sln /p:Configuration=Release
```

## Установка

1. Скопируйте `ProjectChorus/bin/Release/` в `OneShot/mods/ProjectChorus/`
2. Скопируйте `data/*.example.json` → `data/*.json`
3. Запустите игру через `WorldMachineLoader.exe`

## Отладка

Включите в `data/config.json`:
```json
{ "LoggingSettings": { "EnableDebugLogs": true } }
```

Для отладки в Visual Studio: запустите игру и подключите отладчик к процессу (`Прикрепить к процессу` → `OneShotMG.exe`).
