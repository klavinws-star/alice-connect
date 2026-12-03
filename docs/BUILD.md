# Разработка Alice Connect

Исходники, ресурсы, скрипты установки и лицензии зависимостей находятся в `src/`. В корне оставлены три команды сборки.

```powershell
.\get-tools.ps1
.\build.ps1 -Output "D:\AliceBuild"
.\build-lite.ps1 -Output "D:\AliceLiteBuild"
```

Используется .NET Framework 4.8 (Windows x64). Зависимости Full закреплены по версиям и SHA-256, Lite не требует btaudio.exe. Встроенный тест: `AliceConnect.exe --self-test`. Сборка CI описана в `.github/workflows/build.yml`.

Сторонние компоненты: Bluetooth Audio Switch и BluetoothDevicePairing (MIT), NAudio 1.10 (MS-PL). Тексты лицензий в `src/third-party/`. Не публикуйте диагностику с личными данными.

Windows 10, другие контроллеры, реальный смешанный DPI и многочасовая стабильность требуют отдельной проверки.
