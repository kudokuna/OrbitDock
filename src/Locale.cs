using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

internal static class L {
 internal static string Language="ru";
 internal static bool English{get{return Language=="en";}}
 static readonly Dictionary<string,string> pack=new Dictionary<string,string>(StringComparer.Ordinal);
 static string Folder{get{return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"docs","languages");}}
 static L(){Set("auto");}
 internal static string[] Languages(){
  var result=new List<string>{"auto","ru","en"};
  try{
   foreach(var name in Directory.GetFiles(Folder,"*.lang").Select(Path.GetFileNameWithoutExtension).OrderBy(x=>x)){
    if(System.Text.RegularExpressions.Regex.IsMatch(name,@"^[a-z]{2}(-[A-Z]{2})?$")&&!result.Contains(name))result.Add(name);
   }
  }catch(IOException){}catch(UnauthorizedAccessException){}
  return result.ToArray();
 }
 internal static string LanguageName(string code){
  if(code=="auto")return "Auto";
  if(code=="en")return "English";
  if(code=="ru")return "Русский";
  if(code=="uk")return "Українська";
  try{return CultureInfo.GetCultureInfo(code).NativeName;}catch(CultureNotFoundException){return code;}
 }
 internal static void Set(string lang){
  pack.Clear();
  bool automatic=lang=="auto";
  if(automatic)lang=CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
  Language=lang=="ru"||lang=="en"?lang:automatic?"ru":"en";
  if(lang==Language||!Languages().Contains(lang))return;
  try{
   var path=Path.Combine(Folder,lang+".lang");
   if(new FileInfo(path).Length>524288)return;
   foreach(var line in File.ReadLines(path,System.Text.Encoding.UTF8)){
    int eq=line.IndexOf('=');
    if(eq<=0||line.StartsWith("#"))continue;
    string key=line.Substring(0,eq).Trim(),value=line.Substring(eq+1).Trim();
    if(key.Length==0||value.Length==0||value.Length>1024)continue;
    if(key.Contains("|")&&key.Substring(key.IndexOf('|'))!=value.Substring(Math.Max(0,value.IndexOf('|'))))continue;
    if(value.IndexOfAny(new[]{'{','}'})>=0||key.Contains("{")){
     if(!key.Contains("{0}")||!value.Contains("{0}")||!value.Contains("{1}"))continue;
     if(value.Replace("{0}","").Replace("{1}","").IndexOfAny(new[]{'{','}'})>=0)continue;
    }
    pack[key]=value;
   }
   Language=lang;
  }catch(IOException){pack.Clear();}catch(UnauthorizedAccessException){pack.Clear();}
 }
 internal static string T(string text){
  string value;
  if(Language=="ru"||text==null||!translations.TryGetValue(text,out value))return text;
  string translated;
  if(pack.Count==0||!pack.TryGetValue(value.Trim(),out translated))return value;
  int left=value.Length-value.TrimStart().Length;
  return value.Substring(0,left)+translated+value.Substring(value.TrimEnd().Length);
 }
 static readonly Dictionary<string,string> translations=new Dictionary<string,string>(StringComparer.Ordinal){
  {"Не удалось прочесть профиль.","OrbitDock could not read your profile."},
  {"Основной файл профиля отсутствует.","The main profile file is missing."},
  {"Загрузить последнюю рабочую копию?","Restore the previous valid backup?"},
  {"Создать профиль с пятью стандартными значками?","Create a profile with five starter shortcuts?"},
  {"Исходный файл останется рядом с расширением .damaged.","The original file will stay in the same folder with a .damaged extension."},
  {"Импорт из RocketDock…","Import from RocketDock…"},
  {"Импорт из Settings.ini RocketDock…","Import RocketDock Settings.ini…"},
  {"Слишком большой файл профиля.","The profile is too large."},
  {"В этом профиле отсутствуют ярлыки RocketDock.","No RocketDock shortcuts were found in this profile."},
  {"Создать отдельный профиль RocketDock? Ярлыков {0}, разделителей {1}. Проверяйте пути перед запуском.","Save a separate RocketDock profile with {0} shortcuts and {1} separators? Review targets before launching."},
  {"Профиль сохранён. Выберите его в меню профилей ярлыков.","Saved. Select the new entry under Shortcut profiles."},
  {"Папка тем","Open skins folder"},
  {"Обновить темы","Reload themes"},
  {"Библиотека…","Library…"},
  {"Библиотека значков","Icon library"},
  {"Убрать папку из списка","Remove folder from list"},
  {"Добавить папку","Add folder"},
  {"На уровень выше","Parent folder"},
  {"Вложенные папки","Subfolders"},
  {"Выбрать","Choose"},
  {"Подписи","Captions"},
  {"Предпросмотр","Preview"},
  {"Показывать названия значков","Show icon labels"},
  {" пкс"," px"},
  {"Текст","Text"},
  {"Обводка","Outline"},
  {"Тень","Shadow"},
  {"Непрозрачность обводки","Outline opacity"},
  {"Непрозрачность тени","Shadow opacity"},
  {"Доклет остановлен. Перезапустите его через меню.","This docklet stopped. Restart it from the menu."},
  {"Доклеты","Docklets"},
  {"Передать файлы доклету «","Send files to docklet «"},
  {"Доклет недоступен или список файлов слишком длинный.","The docklet is unavailable or the file list is too long."},
  {"Меню доклета","Docklet menu"},
  {"Запустить ","Run "},
  {" с правами текущего пользователя? Выбирайте только доверенные модули."," as the current user? Only run modules you trust."},
  {"Настроить доклет…","Configure docklet…"},
  {"Перезапустить доклет","Restart docklet"},
  {"Открыть Корзину","Open Recycle Bin"},
  {"Очистить Корзину…","Empty Recycle Bin…"},
  {"Показать в проводнике","Show in File Explorer"},
  {"Открыть новый экземпляр","Open a new instance"},
  {"Переместить в Корзину? Выбрано объектов: ","Move the selected items to the Recycle Bin? Items selected: "},
  {"Для этого диска перемещение в Корзину недоступно.","The Recycle Bin is unavailable for this drive."},
  {"В Корзину…","Move to Recycle Bin…"},
  {"Открыть в «","Open with «"},
  {"Скопировать в «","Copy to «"},
  {"Добавить ярлыки","Add shortcuts"},
  {"Хром","Chrome"},
  {"Полуночное стекло","Midnight Glass"},
  {"Орех","Walnut"},
  {"Графит","Graphite"},
  {"Уголь","Coal"},
  {"Сверху","Top"},
  {"Снизу","Bottom"},
  {"Слева","Left"},
  {"Справа","Right"},
  {"Настройки OrbitDock","OrbitDock settings"},
  {"Настройки панели","Dock settings"},
  {"Значки","Icons"},
  {"Анимация","Animation"},
  {"Автоскрытие","Auto-hide"},
  {"Первоначальный размер значка","Base icon size"},
  {"Качество отображения","Rendering quality"},
  {"Низкое","Low"},
  {"Среднее","Medium"},
  {"Высокое","High"},
  {"При наведении","On hover"},
  {"Без увеличения","No zoom"},
  {"Один значок","Single icon"},
  {"Пузырь","Bubble"},
  {"Площадка","Plateau"},
  {"Все сразу","All icons"},
  {"Размер при увеличении","Zoomed icon size"},
  {"Соседей с каждой стороны","Neighbors on each side"},
  {"Длительность увеличения","Zoom duration"},
  {" мс"," ms"},
  {"Наведите курсор на панель для проверки. Если места мало, увеличение ограничивается шириной экрана.","Hover over the dock to preview. Zoom is limited by the available screen space."},
  {"При запуске приложения","On application launch"},
  {"Анимация при удалении ярлыка","Animate shortcut removal"},
  {"Без эффекта","None"},
  {"Подпрыгивание","Bounce"},
  {"Мигание","Flash"},
  {"Длительность эффекта","Effect duration"},
  {"Проверить эффект","Preview effect"},
  {"Автоматически скрывать панель","Automatically hide the dock"},
  {"Задержка скрытия","Hide delay"},
  {"Задержка появления","Show delay"},
  {"Длительность движения","Slide duration"},
  {"Выводить поверх окон при наведении","Bring the dock to the front on hover"},
  {"Задержка вывода","Delay before raising"},
  {"После закрытия настроек подведите курсор к краю рабочей области напротив панели. Внизу это граница над панелью задач Windows.","After closing settings, move the pointer to the edge of the work area in line with the dock. At the bottom, use the edge above the taskbar."},
  {"По умолчанию","Defaults"},
  {"Отмена","Cancel"},
  {"Сохранить","Save"},
  {"Восстановить","Restore"},
  {"Закрыть окно","Close window"},
  {"Расположение исходного файла","Open target location"},
  {"Открытые окна","Open windows"},
  {"Свойства в Windows…","Windows properties…"},
  {"Не показывать это приложение","Exclude this application"},
  {"Настройки панели…","Dock settings…"},
  {"Добавить элемент","Add item"},
  {"Приложение из Store","Store app"},
  {"Программа или файл…","Program or file…"},
  {"Разделитель","Separator"},
  {"Разрешить перемещение разделителей","Allow moving separators"},
  {"Удерживайте Ctrl и перетащите разделитель","Hold Ctrl and drag the separator"},
  {"Свойства значка…","Icon properties…"},
  {"Убрать с панели","Remove from dock"},
  {"Размер значков","Icon size"},
  {" пикс."," px"},
  {"Положение на экране","Screen position"},
  {"Монитор","Monitor"},
  {"Все мониторы","All monitors"},
  {"Сохранить снимок панели…","Save dock screenshot…"},
  {"Основной  ","Primary  "},
  {"Закрыть OrbitDock","Quit OrbitDock"},
  {"Найдено ","Results: "},
  {"   •   Двойной щелчок добавляет значок","   •   Double-click to pin"},
  {"Приложения Store  ·  OrbitDock","Store apps  ·  OrbitDock"},
  {"Выберите приложение для OrbitDock","Choose an app for OrbitDock"},
  {"Поиск","Search"},
  {"Добавить в OrbitDock","Add to OrbitDock"},
  {"Неизвестный формат Settings.ini. Исходный файл сохранён.","Unknown Settings.ini format. The original file was preserved."},
  {"Не удалось сохранить настройки. ","Could not save settings. "},
  {"Сначала закройте окно выбора приложения.","Close the app picker first."},
  {"Settings.ini уже существует рядом с программой.","Settings.ini already exists next to the executable."},
  {"Этот компьютер","This PC"},
  {"Документы","Documents"},
  {"Загрузки","Downloads"},
  {"Параметры Windows","Windows Settings"},
  {"Корзина","Recycle Bin"},
  {"Лёд","Ice"},
  {"Северное сияние","Northern Lights"},
  {"Лаванда","Lavender"},
  {"Стиль","Style"},
  {"Тема панели","Dock theme"},
  {"Непрозрачность фона","Background opacity"},
  {"Непрозрачность значков","Icon opacity"},
  {"Увеличенные значки непрозрачны","Make zoomed icons opaque"},
  {"Автоматически менять тему вечером","Switch themes at night"},
  {"Ночная тема","Night theme"},
  {"Начало дня","Day starts"},
  {"Начало ночи","Night starts"},
  {"Найти на панели…","Find on dock…"},
  {"Отменить изменение","Undo layout change"},
  {"Профили ярлыков","Shortcut profiles"},
  {"Сохранить текущий набор…","Save current layout…"},
  {"Новый профиль","New profile"},
  {"Профиль ","Profile "},
  {"Стандартные 5 значков","Five default shortcuts"},
  {"Загрузить","Load"},
  {"Удалить профиль","Delete profile"},
  {"Удалить профиль «","Delete profile «"},
  {"Закрепить значки","Lock icons"},
  {"Поиск по панели","Search dock"},
  {"Папка…","Folder…"},
  {"Новый ярлык…","New shortcut…"},
  {"Пустой значок","Blank icon"},
  {"Стандартный значок","Default icon"},
  {"Настройки","Settings"},
  {"Выход","Quit"},
  {"Значки|*.png;*.ico;*.exe;*.lnk;*.jpg;*.bmp;*.jpeg;*.gif;*.tiff","Icons|*.png;*.ico;*.exe;*.lnk;*.jpg;*.bmp;*.jpeg;*.gif;*.tiff"},
  {"Свойства значка","Icon properties"},
  {"Название","Name"},
  {"Пустая корзина","Empty Recycle Bin"},
  {"Значок","Icon"},
  {"Полная корзина","Full Recycle Bin"},
  {"Дополнительные действия в меню","Show additional menu actions"},
  {"Объект","Target"},
  {"Рабочая папка","Working directory"},
  {"Аргументы","Arguments"},
  {"Обычное окно","Normal window"},
  {"Свернуть","Minimized"},
  {"Развернуть","Maximized"},
  {"Открытие окна по общим настройкам","Follow global launch settings"},
  {"Всегда активировать запущенное окно","Always activate a running window"},
  {"Всегда запускать новый экземпляр","Always launch a new instance"},
  {"Положение","Position"},
  {"Задать ширину панели вручную","Set dock width manually"},
  {"Ширина панели","Dock width"},
  {"Задать расстояние между значками","Set icon spacing manually"},
  {"Расстояние","Spacing"},
  {"Смещение по границе экрана","Offset along the screen edge"},
  {"Задать отступ от края","Set edge offset manually"},
  {"Отступ от края","Edge offset"},
  {"Расположение","Window layer"},
  {"Поверх окон","Always on top"},
  {"На рабочем столе","On the desktop"},
  {"По умолчанию ширина зависит от количества и размера значков. Если они не помещаются, прокручивайте панель колёсиком мыши.","By default, the number and size of icons determine dock width. Use the mouse wheel to scroll if they do not fit."},
  {"Общие","General"},
  {"Запускать OrbitDock при входе в Windows","Start OrbitDock when I sign in to Windows"},
  {"Сохранять профиль в Settings.ini рядом с программой","Store Settings.ini next to OrbitDock"},
  {"Показывать свёрнутые окна на панели","Show minimized windows on the dock"},
  {"Показывать миниатюры окон","Show window thumbnails"},
  {"Отключить анимацию сворачивания","Disable minimize animation"},
  {"Очистить исключения","Clear exclusions"},
  {"Отмечать запущенные программы","Mark running programs"},
  {"Переключаться на открытое окно вместо запуска","Activate an existing window instead of launching a new one"},
  {"Показывать и скрывать панель по Ctrl + Alt + R","Toggle the dock with Ctrl + Alt + R"},
  {"Метки обновляются раз в секунду. Щёлкните по свёрнутому окну, чтобы восстановить его.","Indicators update every second. Click a minimized window to restore it."},
  {"Ctrl + Alt + R уже занято другой программой.","Another program is using Ctrl + Alt + R."},
  {"Язык интерфейса после сохранения","Language after saving"},
  {"Удерживайте Ctrl при сворачивании, чтобы пропустить окно один раз. Ctrl+Alt+Shift переключает исключение для приложения.","Hold Ctrl when minimizing to skip one window. Ctrl+Alt+Shift toggles an app exclusion."}
 };
}
