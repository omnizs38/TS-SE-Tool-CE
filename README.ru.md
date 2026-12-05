# TS-SE Tool CE — редактор сохранений для Euro Truck Simulator 2/American Truck Simulator

[English](README.md) | **Русский**

Небольшая программа для редактирования сохранений **Euro Truck Simulator 2** и
**American Truck Simulator**.

![Главное окно](docs/screenshots/main-window.png)

## Возможности

* Свои пути к сохранениям, локальные профили и Steam Cloud.
* Редактирование уровня, опыта и навыков игрока.
* Редактирование денег на счёте.
* Редактирование и обмен сохранёнными цветами для грузовиков и прицепов.
* Открытие городов и разблокировка грузов из открытых городов.
* Покупка и улучшение гаражей.
* Ремонт и заправка грузовиков, ремонт прицепов.
* Создание своих заданий для рынка грузов (Freight market) и базовые правки для Cargo market.
* Обмен раскрасками, позициями грузовиков, маршрутами GPS и пакетами Convoy Control.

## Поддерживаемые версии игры

| Игра | Версия сохранения | Версия игры |
|------|-------------------|-------------|
| Euro Truck Simulator 2 | 61 – 105 | 1.43.x – 1.62.x |
| American Truck Simulator | 61 – 105 | 1.43.x – 1.62.x |

Старые сохранения по-прежнему читаются. Блоки и поля, добавленные новыми версиями игры,
сохраняются без изменений, поэтому неизвестные данные не теряются.

## Требования

* Windows x64.
* [.NET 11 Desktop Runtime (x64)](https://dotnet.microsoft.com/download/dotnet/11.0).
* Файлы ресурсов (`img`, `lang`, `gameref`) из архива релиза.

## Сборка

```powershell
dotnet build "TS SE Tool.sln" -c Release
```

Программа распространяется как папка: рядом с файлами сборки должны лежать `img`, `lang`,
`gameref` и `updater`.

## Обновления

При запуске программа проверяет обновления (не чаще раза в 24 часа) и может скачать и установить
новую версию в один клик.

* Лента обновлений: `https://github.com/omnizs38/TS-SE-Tool-CE/releases/latest/download/fileData.txt`
* Архив скачивается с CDN GitHub релизов параллельными диапазонными запросами (до 6 соединений,
  с откатом на обычную загрузку) и проверяется по SHA-512 перед установкой.
* `updater.exe` заменяет файлы после закрытия программы.

![Окно «О программе»](docs/screenshots/about-box.png)

### Публикация релиза

1. Соберите `Release` и подготовьте папку дистрибутива (`TS SE Tool.exe`, DLL, `updater\`,
   `img\`, `lang\`, `gameref\`).
2. Упакуйте её в `TS.SE.Tool.<версия>.zip`.
3. Сгенерируйте файл ленты рядом с архивом: `updater.exe path\to\TS.SE.Tool.<версия>.zip`
   — появится `fileData.txt` с именем файла и его SHA-512.
4. Создайте релиз на GitHub с тегом, совпадающим с версией, и прикрепите **оба** файла:
   `fileData.txt` и `.zip`. Программа сама найдёт `releases/latest/download/fileData.txt`.

В репозитории только исходный код; `img`, `lang` и `gameref` поставляются с релизами.

## Релизы

В каждом релизе на GitHub:

* `TS.SE.Tool.<версия>.zip` — портативная сборка (нужен .NET 11 Desktop Runtime); распакуйте и
  запустите.
* `TS-SE-Tool-CE-<версия>-win-x64.exe` — самодостаточный одиночный файл, установка .NET не нужна.
  При первом запуске распаковывает `img`, `lang` и `gameref` рядом с собой.
* `SHA256SUMS.txt` — SHA-256 архива и exe.
* `fileData.txt` — лента автообновления с SHA-512 архива.

Релизы собирает GitHub Actions (`.github/workflows/release.yml`) по тегам `v*`. Тот же workflow
загружает файлы на VirusTotal и добавляет ссылки на отчёты в описание релиза.

## Авторы

* Оригинальный автор: **LIPtoH** — <liptoh.codebase@gmail.com> — https://github.com/LIPtoH/TS-SE-Tool
* Сопровождающий: **omnizs38** — https://github.com/omnizs38/TS-SE-Tool-CE

## Лицензия

Apache License 2.0 — см. [LICENSE](LICENSE). Копирайты оригинального автора сохранены, см.
[NOTICE](NOTICE).

## Сторонние компоненты

* [SII Decrypt (C++)](https://github.com/liam-dong/SII-Decrypt-cpp) — MIT, см.
  [LICENSES/SII_Decrypt.txt](LICENSES/SII_Decrypt.txt).
