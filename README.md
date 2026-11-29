# PartCount EXE

Нативный офлайн-счётчик деталей под Windows x64: C# / WPF / .NET 10 LTS. Дизайн Production Center перенесён из [Part Counter PWA](https://github.com/Saitama21/part-counter/tree/e092f64986083853d2f9882eccbb00b7a5906ce8). Исходный PWA не изменяется.

## Запуск
Готовые сборки находятся в Releases (предварительные версии) или в артефактах Actions. Скачайте PartCount.exe и запустите. Установка .NET не требуется. EXE не подписан.

## Возможности
План, факт, остаток, запас, кольцо из 32 сегментов, шкала из 20 сегментов, сброс с подтверждением, архив последних 100 партий, автоматическое локальное сохранение. Пробел на кнопке — стандартное клавиатурное управление; Ctrl+N — новая партия. Данные: %LOCALAPPDATA%\PartCount\state.json.

## Сборка
Windows x64, .NET 10 SDK, PowerShell. Выполните `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Prepare-Assets.ps1`, затем `dotnet run --project tests/PartCount.Tests` и `dotnet publish src/PartCount -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true`.

Графические ресурсы загружаются при сборке из фиксированной ревизии авторского PWA. В опубликованном приложении они встроены; интернет при запуске не нужен. Новых UI-пакетов нет: стандартный WPF достаточен для точного переноса существующих слоёв. Никакая сторонняя лицензия на исходные материалы не добавлена автоматически.

## v0.1.1
Нормализация PNG, стандартная многокадровая DIB-иконка EXE, PNG для WPF-окна, явные pack URI. При ошибке запуска подробный журнал: %LOCALAPPDATA%\PartCount\startup.log. CI запускает опубликованный EXE с --smoke-test, проверяет декодирование каждого изображения, открытие и отрисовку окна, счёт и сохранение в отдельной временной папке. Релиз публикуется только при успехе.
