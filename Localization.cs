using System.Globalization;

namespace PixelToad;

internal enum AppLanguage
{
    Ru,
    En
}

internal static class Localization
{
    public static AppLanguage DetectSystemLanguage()
    {
        string lang = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
        return lang is "ru" or "uk" or "be" or "kk" ? AppLanguage.Ru : AppLanguage.En;
    }

    public static string TrayTooltip(AppLanguage lang) => lang == AppLanguage.Ru
        ? "Пиксельная жаба (ПКМ — меню)"
        : "Pixel Toad (Right-click for menu)";

    public static string MenuTitle(AppLanguage lang) => lang == AppLanguage.Ru
        ? "🐸 Пиксельная жаба"
        : "🐸 Pixel Toad";

    public static string MenuPause(AppLanguage lang) => lang == AppLanguage.Ru
        ? "Пауза (спать)"
        : "Pause (sleep)";

    public static string MenuGameMode(AppLanguage lang) => lang == AppLanguage.Ru
        ? "Игровой режим (скрывать в полноэкранном)"
        : "Game mode (hide in fullscreen)";

    public static string MenuGameModeTip(AppLanguage lang) => lang == AppLanguage.Ru
        ? "Автоматически скрывает жабу и ставит на паузу, когда открыта полноэкранная игра или видео."
        : "Automatically hides and pauses the toad while a fullscreen game or video is active.";

    public static string MenuTongueAttack(AppLanguage lang) => lang == AppLanguage.Ru
        ? "Атаковать курсор языком"
        : "Attack cursor with tongue";

    public static string MenuNudgeCursor(AppLanguage lang) => lang == AppLanguage.Ru
        ? "Дёргать курсор при попадании"
        : "Nudge cursor on hit";

    public static string MenuNudgeCursorTip(AppLanguage lang) => lang == AppLanguage.Ru
        ? "Совет: в играх со строгим античитом (Vanguard, FACEIT, EAC, BattlEye) лучше отключить эту опцию или закрывать жабу."
        : "Tip: For games with strict anti-cheat (Vanguard, FACEIT, EAC, BattlEye), consider disabling this option or closing PixelToad.";

    public static string MenuSound(AppLanguage lang) => lang == AppLanguage.Ru
        ? "Звуки (8-bit)"
        : "Sounds (8-bit)";

    public static string MenuAutostart(AppLanguage lang) => lang == AppLanguage.Ru
        ? "Автозапуск с Windows"
        : "Start with Windows";

    public static string MenuPalette(AppLanguage lang) => lang == AppLanguage.Ru
        ? "Расцветка жабы"
        : "Toad color";

    public static string PaletteName(ToadPalette palette, AppLanguage lang) => (palette, lang) switch
    {
        (ToadPalette.ClassicGreen, AppLanguage.Ru) => "Классическая зелёная",
        (ToadPalette.ClassicGreen, AppLanguage.En) => "Classic Green",

        (ToadPalette.SwampToad, AppLanguage.Ru) => "Болотная (Bufo bufo)",
        (ToadPalette.SwampToad, AppLanguage.En) => "Swamp Toad (Bufo bufo)",

        (ToadPalette.FireBellied, AppLanguage.Ru) => "Огненная жерлянка",
        (ToadPalette.FireBellied, AppLanguage.En) => "Fire-Bellied Toad",

        (ToadPalette.DesertSand, AppLanguage.Ru) => "Песчаная",
        (ToadPalette.DesertSand, AppLanguage.En) => "Desert Sand",

        (ToadPalette.GoldenToad, AppLanguage.Ru) => "Золотая",
        (ToadPalette.GoldenToad, AppLanguage.En) => "Golden Toad",

        _ => palette.ToString()
    };

    public static string MenuPosition(AppLanguage lang) => lang == AppLanguage.Ru
        ? "Позиция на панели задач"
        : "Taskbar position";

    public static string MenuPosTopEdge(AppLanguage lang) => lang == AppLanguage.Ru
        ? "Поверх края панели (не мешает иконкам)"
        : "Perch on top edge (keeps icons clear)";

    public static string MenuPosOnBar(AppLanguage lang) => lang == AppLanguage.Ru
        ? "Прямо внутри панели задач"
        : "Inside the taskbar";

    public static string MenuScale(AppLanguage lang) => lang == AppLanguage.Ru
        ? "Размер жабы"
        : "Toad size";

    public static string ScaleLabel(int scale, AppLanguage lang) => (scale, lang) switch
    {
        (2, AppLanguage.Ru) => "2x (Маленькая)",
        (2, AppLanguage.En) => "2x (Small)",
        (3, AppLanguage.Ru) => "3x (Средняя)",
        (3, AppLanguage.En) => "3x (Medium)",
        (4, AppLanguage.Ru) => "4x (Крупная)",
        (4, AppLanguage.En) => "4x (Large)",
        (5, AppLanguage.Ru) => "5x (Гигантская)",
        (5, AppLanguage.En) => "5x (Giant)",
        _ => $"{scale}x"
    };

    public static string MenuLanguage(AppLanguage lang) => lang == AppLanguage.Ru
        ? "Язык / Language"
        : "Language / Язык";

    public static string MenuScratchNow(AppLanguage lang) => lang == AppLanguage.Ru
        ? "Почесать голову"
        : "Scratch head";

    public static string MenuYawnNow(AppLanguage lang) => lang == AppLanguage.Ru
        ? "Зевнуть"
        : "Yawn";

    public static string MenuHopNow(AppLanguage lang) => lang == AppLanguage.Ru
        ? "Прыгнуть!"
        : "Hop!";

    public static string MenuGamingAdvice(AppLanguage lang) => lang == AppLanguage.Ru
        ? "Совет для игр / О программе"
        : "Gaming tip / About";

    public static string GamingAdviceTitle(AppLanguage lang) => lang == AppLanguage.Ru
        ? "PixelToad — Совет для игр"
        : "PixelToad — Gaming Tip";

    public static string GamingAdviceBody(AppLanguage lang) => lang == AppLanguage.Ru
        ? "🐸 PixelToad — пиксельная жаба для панели задач Windows.\n\n" +
          "• ЛКМ по жабе — погладить\n" +
          "• Зажать и швырнуть — полетит по инерции с отскоками\n" +
          "• Схватить ЛКМ за язык — можно раскрутить как на верёвочке и запустить пращой!\n\n" +
          "💡 Рекомендация для онлайн-игр:\n" +
          "Игровой режим автоматически скрывает жабу и ставит её на паузу в полноэкранных приложениях.\n" +
          "Тем не менее, для соревновательных игр со строгим античитом (Vanguard, FACEIT AC, EAC, BattlEye) рекомендуем отключать опцию «Дёргать курсор при попадании» или закрывать PixelToad на время матча."
        : "🐸 PixelToad — pixel-art desktop pet for the Windows taskbar.\n\n" +
          "• Left-click — pet the toad\n" +
          "• Drag & fling — toss it across the screen with inertia\n" +
          "• Grab the tongue (hold LMB) — swing it around like a yo-yo and slingshot-launch!\n\n" +
          "💡 Recommendation for online games:\n" +
          "Game Mode automatically hides and pauses the toad in fullscreen apps.\n" +
          "However, for competitive games with strict anti-cheat (Vanguard, FACEIT AC, EAC, BattlEye), we recommend disabling \"Nudge cursor on hit\" or exiting PixelToad while playing.";

    public static string MenuExit(AppLanguage lang) => lang == AppLanguage.Ru
        ? "Выход"
        : "Exit";
}
