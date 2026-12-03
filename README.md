<div align="center">

<img src="assets/banner.png" alt="Alice Connect" width="100%">

# Alice Connect

**Звук там, где вы.**

Подключайте Алису к Windows одним нажатием. Управляйте музыкой, громкостью и Bluetooth прямо с рабочего стола.

[![Full](https://img.shields.io/badge/FULL-1.6.7%20preview-8B68C7?style=for-the-badge)](https://github.com/klavinws-star/alice-connect/releases/tag/v1.6.7)
[![Lite](https://img.shields.io/badge/LITE-1.1.0%20native-514267?style=for-the-badge)](https://github.com/klavinws-star/alice-connect/releases/tag/lite-v1.1.0)
[![Windows](https://img.shields.io/badge/Windows-x64-343047?style=for-the-badge)](#совместимость)

</div>

## Выберите свою версию

| **Alice Connect Full** | **Alice Connect Lite** |
| :--- | :--- |
| Полноценное приложение для управления звуком | Только подключение колонки, ничего лишнего |
| Музыкальный виджет, плеер, 12 визуальных режимов, темы | Запуск с рабочего стола или необязательный значок трея |
| Настройки запуска, таймер, диагностика и восстановление пары | После подключения процесс завершается |
| [**Скачать установщик EXE**](https://github.com/klavinws-star/alice-connect/releases/download/v1.6.7/AliceConnect-Setup-x64.exe) · [Portable ZIP](https://github.com/klavinws-star/alice-connect/releases/download/v1.6.7/AliceConnect-Portable-x64.zip) | [**Lite EXE (329 КБ)**](https://github.com/klavinws-star/alice-connect/releases/download/lite-v1.1.0/AliceConnect-Lite-Setup-x64.exe) · [ZIP (166 КБ)](https://github.com/klavinws-star/alice-connect/releases/download/lite-v1.1.0/AliceConnect-Lite-x64.zip) |

Lite Native работает с классическими Bluetooth-аудиовыходами. Для несовместимых контроллеров сохранена [Lite 1.0.0](https://github.com/klavinws-star/alice-connect/releases/tag/lite-v1.0.0).

Обе версии предварительные. Для максимально простого подключения без фоновой нагрузки выберите Lite. Для управления музыкой и расширенных возможностей — Full.

## Интерфейс

<div align="center">
<img src="docs/images/dark.png" alt="Главное окно Alice Connect" width="85%">
</div>

<table>
<tr>
<td align="center" width="50%"><img src="docs/images/tray-167.png" alt="Компактная панель трея" width="300"><br><b>Трей 1.6.7</b><br>Связь, громкость и треки в одном месте.</td>
<td align="center" width="50%"><img src="docs/images/widget.png" alt="Музыкальный виджет" width="280"><br><b>Музыкальный виджет</b><br>Управление воспроизведением поверх окон.</td>
</tr>
</table>

Главное окно и виджет показаны на снимках предыдущих сборок; панель трея — из 1.6.7 с демонстрационными данными.

## Возможности Full

- **Bluetooth:** подключение, отключение, восстановление пары и диагностика.
- **Звук:** выбор аудиовыхода, громкость, ночной лимит и таймер.
- **Музыка:** системная медиасессия Windows, обложка, пауза, переключение треков.
- **Визуализация:** FFT, 24 полосы частот, анализ музыкальных атак, OpenGL с программным резервом.
- **Персонализация:** темы, размеры виджета, прозрачность, интенсивность, закрепление поверх окон.
- **Запуск:** окно, трей или подключение без постоянно работающего интерфейса.

## Быстрый старт

1. Скажите «Алиса, включи Bluetooth» и сопрягите колонку в настройках Windows.
2. Запустите Alice Connect и выберите нужное устройство.
3. Нажмите «Подключить». При необходимости выберите колонку как аудиовыход Windows.

В Lite распакуйте архив в постоянную папку, запустите EXE и выберите колонку. Скрипт «Создать ярлыки.cmd» добавит ярлыки на рабочий стол. Левый клик по значку Lite в трее подключает колонку, правый открывает меню. Для удаления используйте «Удалить ярлыки.cmd», затем удалите папку.

## Что нового в 1.6.7

Общий WASAPI-захват, аппаратный фон музыкального виджета, постоянный медиакомпонент, 12 эффектов и новая компактная панель трея 300 × 244. Автоскрытие заголовка виджета, запоминание положения и обновлённый установщик.

[Все релизы](https://github.com/klavinws-star/alice-connect/releases) · [История разработки](docs/CHANGELOG-history.md)

## Совместимость

Ориентир: Windows 10 2004+ / Windows 11 x64, .NET Framework 4.8, Bluetooth с классическим аудиопрофилем A2DP/HFP. LE Audio-only не поддерживается.

Проверки проводились на Windows 11 и Яндекс Лайт 2. Совместимость с Windows 10, другими моделями и адаптерами, длительная стабильность, смешанный DPI и чистая установка ещё требуют отдельной проверки. Синхронизация визуализации с акустическим звуком Bluetooth не измерена. Сборка не подписана, поэтому Windows может показать SmartScreen.

## Разработка

```powershell
.\get-tools.ps1
.\build.ps1
.\build-lite.ps1
```

Сборка использует закреплённые версии зависимостей с SHA-256. Встроенная проверка Full: `AliceConnect.exe --self-test`. CI выполняет сборку без автоматического выпуска релиза.

Сторонние компоненты: [Bluetooth Audio Switch](https://github.com/chrispoulter/bluetooth-audio-switch) (MIT), [BluetoothDevicePairing](https://github.com/PolarGoose/BluetoothDevicePairing) (MIT), [NAudio 1.10.0](https://github.com/naudio/NAudio) (MS-PL). Лицензии включены в дистрибутив.

## Обратная связь

[Сообщить об ошибке](https://github.com/klavinws-star/alice-connect/issues/new/choose) · [Посмотреть исходники](https://github.com/klavinws-star/alice-connect)

Укажите версию Windows, модель колонки, адаптер и шаги воспроизведения. Перед отправкой диагностики удалите личные данные.

---

<div align="center">

Независимый проект. Не является официальным продуктом Яндекса.<br>
Настройки и обработка аудиосигнала — локально. Аккаунт не нужен.

</div>
