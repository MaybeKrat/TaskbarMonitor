using System.Globalization;

namespace TaskbarMonitor;

/// <summary>Тексты интерфейса на языке Windows: русский, для остальных языков — английский.</summary>
internal static class Strings
{
    static readonly bool Russian = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru";

    public static readonly string Load = Russian ? "Загрузка" : "Load";
    public static readonly string Clock = Russian ? "Частота" : "Clock";
    public static readonly string Temperature = Russian ? "Температура" : "Temperature";
    public static readonly string Power = Russian ? "Потребление" : "Power";
    public static readonly string Used = Russian ? "Занято" : "Used";
    public static readonly string Free = Russian ? "Свободно" : "Free";
    public static readonly string Vram = Russian ? "Видеопамять" : "VRAM";
    public static readonly string Fans = Russian ? "Вентиляторы" : "Fans";
    public static readonly string Autostart = Russian ? "Автозапуск" : "Start with Windows";
    public static readonly string BackToTray = Russian ? "Вернуть к трею" : "Move back to the tray";
    public static readonly string Pin = Russian ? "Закрепить поверх окон" : "Pin on top";
    public static readonly string Unpin = Russian ? "Открепить" : "Unpin";
    public static readonly string SettingsMenu = Russian ? "Настройки…" : "Settings…";
    public static readonly string TaskManager = Russian ? "Диспетчер задач" : "Task Manager";

    // Окно настроек
    public static readonly string SettingsTitle = Russian ? "Настройки TaskbarMonitor" : "TaskbarMonitor settings";
    public static readonly string SettingsHeading = Russian ? "Настройки" : "Settings";
    public static readonly string Preview = Russian ? "Предпросмотр" : "Preview";
    public static readonly string LiveReadings = Russian ? "Данные компьютера" : "Live readings";
    public static readonly string ElementsHeader = Russian ? "Показатели" : "Readings";
    public static readonly string OrderHeader = Russian ? "Порядок датчиков" : "Sensor order";
    public static readonly string LayoutTab = Russian ? "Вид и запуск" : "Layout and startup";
    public static readonly string OnTaskbar = Russian ? "На панели задач" : "On the taskbar";
    public static readonly string OnDesktop = Russian ? "На рабочем столе" : "On the desktop";
    public static readonly string BehaviorExample = Russian ? "Пример поведения" : "Behavior preview";
    public static string PlacementBehavior(PlacementExampleMode mode, bool enabled) => (mode, enabled) switch
    {
        (PlacementExampleMode.Snap, true) => Russian ? "У края экрана виджет встраивается в панель задач." : "At the edge of the screen, the widget snaps into the taskbar.",
        (PlacementExampleMode.Snap, false) => Russian ? "У края экрана виджет остаётся отдельной карточкой." : "At the edge of the screen, the widget stays on the desktop.",
        (PlacementExampleMode.AutoHide, true) => Russian ? "При автоскрытии панели задач виджет остаётся на экране." : "The widget stays on screen when the taskbar auto-hides.",
        (PlacementExampleMode.AutoHide, false) => Russian ? "При автоскрытии виджет исчезает вместе с панелью задач." : "The widget disappears with the taskbar when it auto-hides.",
        (PlacementExampleMode.OnTop, true) => Russian ? "Виджет на рабочем столе остаётся поверх открытого окна." : "The desktop widget stays above an open window.",
        (PlacementExampleMode.OnTop, false) => Russian ? "Открытое окно перекрывает виджет на рабочем столе." : "An open window covers the desktop widget.",
        (PlacementExampleMode.Fullscreen, true) => Russian ? "Виджет скрывается, пока приложение занимает весь экран." : "The widget hides while an application fills the screen.",
        _ => Russian ? "Виджет остаётся виден поверх полноэкранного приложения." : "The widget stays visible above a full-screen application."
    };
    public static readonly string NoDevice = Russian ? "Нет данных" : "Unavailable";
    public static string InstalledRam(double gb) => Russian ? $"{gb:0.#} ГБ оперативной памяти" : $"{gb:0.#} GB installed";
    public static string ShowSensor(string name) => Russian ? $"Показывать {name}" : $"Show {name}";
    public static readonly string MoveUp = Russian ? "Выше" : "Move up";
    public static readonly string MoveDown = Russian ? "Ниже" : "Move down";
    public static readonly string LookHeader = Russian ? "Вид" : "Layout";
    public static readonly string Rings = Russian ? "Кольца загрузки" : "Load rings";
    public static readonly string ItemsFlow = Russian ? "Элементы" : "Items";
    public static readonly string ValuesFlow = Russian ? "Значения под подписью" : "Values under the label";
    public static readonly string ItemsFlowHint = Russian
        ? "Столбиком — только для панели на экране: на панели задач элементы всегда идут в строку."
        : "In a column applies only on the screen: on the taskbar items always go in a row.";
    public static readonly string InRow = Russian ? "В строку" : "In a row";
    public static readonly string InColumn = Russian ? "Столбиком" : "In a column";
    public static readonly string PlaceHeader = Russian ? "Размещение" : "Placement";
    public static readonly string PlaceTray = Russian ? "Сейчас у трея" : "Now next to the tray";
    public static readonly string PlaceTaskbar = Russian ? "Сейчас на панели задач" : "Now on the taskbar";
    public static readonly string PlaceScreen = Russian ? "Сейчас на экране" : "Now on the screen";
    public static readonly string PlaceHint = Russian
        ? "Чтобы переставить панель, перетащите её мышью: вдоль панели задач, на другой монитор или на экран."
        : "To move the panel, drag it with the mouse: along the taskbar, to another display or onto the screen.";
    public static readonly string SnapToTaskbar = Russian
        ? "Примагничиваться к панели задач при перетаскивании"
        : "Snap to the taskbar while dragging";
    public static readonly string StayWhenTaskbarHides = Russian
        ? "Оставаться на месте, когда панель задач скрывается"
        : "Stay in place when the taskbar auto-hides";
    public static readonly string OnTop = Russian ? "Поверх всех окон" : "On top of all windows";
    public static readonly string HideInFullscreen = Russian
        ? "Прятать, пока открыта игра или видео на весь экран"
        : "Hide while a full-screen game or video is in front";
    /// <summary>Название значения в настройках.</summary>
    public static string Of(Metric metric) => metric switch
    {
        Metric.Load => Load,
        Metric.Clock => Clock,
        Metric.Temperature => Temperature,
        Metric.Power => Power,
        Metric.Used => Used,
        Metric.Free => Free,
        Metric.Vram => Vram,
        _ => Fans,
    };
    public static readonly string Exit = Russian ? "Выход" : "Exit";
}
