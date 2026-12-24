# 🐸 PixelToad

Маленькая пиксельная жаба для Windows, которая живёт прямо на панели задач.  
A tiny pixel-art toad desktop pet that lives on your Windows taskbar.

![PixelToad in action](docs/taskbar-action.png)

## Возможности / Features

- Скачет по панели задач, моргает, дышит и чешет себе голову
- Следит глазами за курсором и атакует его языком, когда тот рядом
- Можно погладить (ЛКМ) или перетащить мышкой по экрану
- **5 расцветок жаб**: классическая зелёная, болотная (*Bufo bufo*), огненная жерлянка, песчаная, золотая
- **Локализация**: Русский / English (переключается на лету в меню)
- **Автозапуск с Windows** и сохранение настроек в `%AppData%\PixelToad`
- Настройка размера (`2x`–`5x`), позиции на панели задач и 8-битных звуков через ПКМ / трей

![Toad palettes](docs/palettes.png)

## Запуск / How to Run

### Готовый `.exe`
Скачай `PixelToad.exe` со страницы [Releases](../../releases) и запусти — установка и .NET не требуются.

### Из исходников (требуется .NET 9 SDK)
```powershell
dotnet run -c Release
```

## Релиз / Auto Release

При пуше тега формата `v*` (например, `v1.1.0`) GitHub Actions автоматически собирает автономный `PixelToad.exe` и прикрепляет его к релизу:

```bash
git tag v1.1.0
git push origin v1.1.0
```
