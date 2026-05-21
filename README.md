# OneShot: Project Chorus

Мод для игры OneShot, который логирует все диалоги и сопоставляет текст с внешними аудиофайлами для озвучки.

## 📋 Требования

- [WorldMachineLoader](https://github.com/ref-err/WorldMachineLoader)
- .NET Framework 4.7.2 или выше
- OneShot World Machine Edition

## 🚀 Установка

1. Скачайте последний релиз
2. Скопируйте содержимое архива в папку игры
3. Запустите игру через `WorldMachineLoader.exe`

## 📁 Структура проекта

```
ProjectChorus/
├── Core/                        # Основная логика мода
│   ├── Interfaces/              # Интерфейсы
│   ├── Services/                # Реализации сервисов
│   ├── Constants/               # Константы
│   └── ProjectChorusCore.cs    # Главный класс
├── data/                        # Конфиги и JSON банк
└── ProjectChorusMod.cs         # Точка входа
```

Подробнее: [CONFIGURATION_GUIDE.md](CONFIGURATION_GUIDE.md), [BUILD.md](BUILD.md).

---

**Версия**: 0.2.0  
**Автор**: lenarikil  
**Лицензия**: MIT