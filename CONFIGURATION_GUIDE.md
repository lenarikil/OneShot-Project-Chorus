# Руководство по настройке Project Chorus

## Быстрый старт

### 1. Ручная настройка
Отредактируйте файлы конфигурации в папке `data/`:
- `config.json` - основные настройки
- `globalkeys.json` - правила глобальных ключей

## Подробная настройка

### Основные настройки (config.json)

#### Пути к файлам
```json
{
  "JsonBankPath": "data/textbank.json",     // Путь к JSON банку данных
  "VoiceLinesPath": "data/VoiceLines"       // Путь к папке с аудиофайлами
}
```

#### Настройки аудио
```json
{
  "AudioSettings": {
    "DefaultVolume": 1.0,           // Громкость (0.0 = тихо, 1.0 = громко)
    "DefaultPitch": 0.0,           // Высота тона (0.0 = нормально)
    "AutoPlay": true,               // Автоматически воспроизводить аудио
    "StopPreviousAudio": true       // Останавливать предыдущее аудио
  }
}
```

#### Настройки логирования
```json
{
  "LoggingSettings": {
    "EnableDebugLogs": false,       // Отладочные логи (только для разработчиков)
    "EnableVoiceLogs": true,        // Логи воспроизведения аудио
    "EnableBankLogs": true,         // Логи операций с JSON банком
    "EnableMapLogs": true           // Логи смены уровней
  }
}
```

### Правила глобальных ключей (globalkeys.json)

Глобальные ключи - это тексты, которые считаются одинаковыми во всех уровнях игры. Например, сообщения об ошибках или системные уведомления.

#### Типы правил:

**1. Точное совпадение (ExactText)**
```json
{
  "Name": "Error Message",
  "Type": "ExactText",
  "Pattern": "[Эти вещи не сочетаются.]",
  "IsEnabled": true,
  "Description": "Конкретное сообщение об ошибке"
}
```

**2. Содержит текст (ContainsText)**
```json
{
  "Name": "Error Messages",
  "Type": "ContainsText",
  "Pattern": "ошибка",
  "IsEnabled": true,
  "Description": "Все сообщения содержащие слово 'ошибка'"
}
```

**3. Имя патча (PatchName)**
```json
{
  "Name": "System Patches",
  "Type": "PatchName",
  "Pattern": "UnknownPatch",
  "IsEnabled": true,
  "Description": "Все тексты из системных патчей"
}
```

**4. Регулярное выражение (RegexPattern)**
```json
{
  "Name": "Bracketed Messages",
  "Type": "RegexPattern",
  "Pattern": "^\\[.*\\]$",
  "IsEnabled": true,
  "Description": "Все сообщения в квадратных скобках"
}
```

**5. Длина текста (TextLength)**
```json
{
  "Name": "Short Messages",
  "Type": "TextLength",
  "Pattern": "10",
  "IsEnabled": true,
  "Description": "Сообщения короче 10 символов"
}
```

## Пример конфигурации

```json
{
  "JsonBankPath": "data/textbank.json",
  "VoiceLinesPath": "data/VoiceLines",
  "AudioSettings": {
    "DefaultVolume": 0.9,
    "DefaultPitch": 0.0,
    "AutoPlay": true,
    "StopPreviousAudio": true
  },
  "LoggingSettings": {
    "EnableDebugLogs": false,
    "EnableVoiceLogs": true,
    "EnableBankLogs": true,
    "EnableMapLogs": true
  },
  "GlobalKeysConfiguration": {
    "EnableCustomRules": true,
    "EnableDefaultRules": true
  }
}
```

## Решение проблем

### Конфигурация не загружается
- Убедитесь, что папка `data/` существует
- Скопируйте `data/*.example.json` → `data/*.json` (уберите `.example`)
- Проверьте синтаксис JSON валидатором

### Глобальные ключи не работают
- Проверьте, что правило включено (`IsEnabled: true`)
- Проверьте правильность паттерна
- Проверьте тип правила

### Аудио не воспроизводится
- Проверьте настройки громкости и `AutoPlay`
- Убедитесь, что аудиофайл есть в `data/VoiceLines/`
