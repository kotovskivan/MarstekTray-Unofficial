// Marstek Tray (unofficial) — texts in 4 languages: English, Ukrainian, Polish, German.
// One block per language: key=value, "\n" = new line, {0} = value. Missing keys fall back to English.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace MarstekTray
{
    static class Lang
    {
        public static readonly string[] Codes = { "en", "uk", "pl", "de" };
        public static readonly string[] Names = { "English", "Українська", "Polski", "Deutsch" };

        static Dictionary<string, Dictionary<string, string>> all;
        static Dictionary<string, string> cur, en;
        public static string Current = "en";

        public static string T(string key)
        {
            string v;
            if (cur != null && cur.TryGetValue(key, out v)) return v;
            if (en != null && en.TryGetValue(key, out v)) return v;
            return key;
        }

        public static string F(string key, params object[] a)
        {
            return string.Format(T(key), a);
        }

        public static string Pct(int v)
        {
            return string.Format(T("pct"), v);
        }

        public static void Set(string code)
        {
            Load();
            if (string.IsNullOrEmpty(code) || code == "auto")
            {
                // the Windows language if it is one of the 4, otherwise English
                code = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
            }
            if (!all.ContainsKey(code)) code = "en";
            Current = code;
            cur = all[code];
        }

        // all texts of the current language (English for missing keys) — for the window
        public static Dictionary<string, string> All()
        {
            Load();
            Dictionary<string, string> d = new Dictionary<string, string>(en);
            if (cur != null) foreach (KeyValuePair<string, string> kv in cur) d[kv.Key] = kv.Value;
            return d;
        }

        // keys missing in a language (self-test)
        public static List<string> Missing()
        {
            Load();
            List<string> m = new List<string>();
            foreach (string c in Codes)
                foreach (string k in en.Keys)
                    if (!all[c].ContainsKey(k)) m.Add(c + ":" + k);
            return m;
        }

        static void Load()
        {
            if (all != null) return;
            all = new Dictionary<string, Dictionary<string, string>>();
            string[] blocks = { EN, UK, PL, DE };
            for (int i = 0; i < Codes.Length; i++)
            {
                Dictionary<string, string> d = new Dictionary<string, string>();
                foreach (string raw in blocks[i].Split('\n'))
                {
                    string line = raw.Trim('\r', ' ', '\t');
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    d[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim().Replace("\\n", "\n");
                }
                all[Codes[i]] = d;
            }
            en = all["en"];
        }

        const string EN = @"
pct={0}%
charging=charging
discharging=discharging
full=full
offline=no answer
searching=looking for the station…
notfound_tip=station not found — click the icon
updated=updated {0}
grid=Grid
backup=Backup socket
solar=Solar
refresh=Refresh now
find=Find station / enter IP…
notify=Notifications
notify_bat=Running on battery
notify_low=Low charge (below {0})
language=Language
auto=Automatic
autostart=Start with Windows
exit=Exit
bat_title=Running on battery
bat_text=The station's charge is going down: {0}.
low_title=Low charge
low_text=Station charge: {0}.
already_title=Already running
already=The icon is next to the clock (it may be hidden under the ^ arrow).
found_title=Station found
found_text={0}, {1}. The charge is now shown next to the clock, and the app starts with Windows (you can turn this off in the icon menu). No icon? Drag it out from under the ^ arrow.
nf_title=Station not found
nf_text=No Marstek station answered in this network.\n\n1. In the Marstek app, open the station settings and turn on Local API (port 30000).\n2. Make sure this PC and the station are connected to the same router.\n\nThen press “{0}”, or enter the station's IP address (you can see it in the Marstek app or in your router).
again=Search again
connect=Connect
close=Close
ip_label=Station IP address:
noanswer=No answer from {0}. Is Local API turned on in the Marstek app?
badip=Enter an IP address, for example 192.168.1.50
many=Several stations found. Choose one:
use=Use selected
w_about=About
w_search=Looking for your Marstek station
w_search_sub=In your home network, no IP address needed. Usually takes a few seconds.
w_found=Station found
w_found_sub=The charge is now shown next to the clock. Your station's data opens in a moment.
w_done=Done
w_nf=The station is not found yet
w_live=Still searching by myself — as soon as the station is found, this window shows its data.
w_why=Most likely the station's Local API is off. It is one switch in the Marstek app and takes a minute:
w_ble=Automatically, over Bluetooth
w_ble_sub=The computer must be near the station with Bluetooth on.
w_ble_btn=Turn on over Bluetooth
w_ble_busy=Connecting over Bluetooth…
w_app=In the Marstek app on your phone — step by step
s1t=Open your station
s1d=Open the <b>Marstek</b> app and tap your station (for example, <b>Venus A</b>).
s2t=Tap the gear at the top right
s2d=The station's <b>Settings</b> open.
s3t=Scroll down and turn on Local API
s3d=Find the <b>Local API</b> switch and turn it on. Under it the app says the device will support the <b>Open API</b> protocol — that is the one.
s4t=Leave the port at 30000
s4d=A port line with <code>30000</code> appears below the switch. It is the default — do not change it.
s5t=Check the network
s5d=The station works only with <b>2.4 GHz</b> Wi-Fi. This computer must be on the <b>same router</b> — by cable or any of its Wi-Fi networks, but not a guest network.
s6t=Done — come back here
s6d=The program finds the station by itself and shows its data in this window.
w_manual=Enter the IP address manually
w_manual_sub=Only if the search still does not find the station.
w_port=If the port in the Marstek app is not 30000, add it after a colon: <code>192.168.1.50:49200</code>
w_where=Where to find the station's IP address
w_where1=In the Marstek app: your station → gear at the top right → settings. The first item is <b>Wi-Fi</b>, and right under it: <code>IP: 192.168.…</code>
w_where2=Or in your router: open its page (the address is usually on a sticker on the router, like <code>192.168.0.1</code>), find the list of connected devices and look for one with <b>Venus</b> or <b>Marstek</b> in its name.
w_where3=Type that address above and press Connect.
w_current=Your station
w_change=Search for a station again
w_unoff_chip=unofficial
w_unofficial=Unofficial app. It is not made, endorsed or supported by Marstek.
w_readonly=Read-only: it only asks the station for its status and never changes its settings.
w_privacy=Talks only to your station inside your home network. No internet, no cloud, no account.
w_log=Open the log folder
w_back=Back
w_poll_menu=Update every
w_poll_min={0} min
w_poll_sec={0} s
w_poll_rec=(recommended)
w_poll_more=More often — at your own risk…
w_risk_title=Ask the station more often than every 2 minutes?
w_risk_text=Asking the station too often can hang its board. Tested on the author's own Venus A: with no pause between requests (0 s) the station hung; once every 2 minutes works without any problems. This is personal experience of using it, nothing more — not a guarantee.
w_risk_resp=If you set less than 2 minutes, you alone are responsible for your device and for how it works.
w_risk_accept=I understand and take full responsibility
w_risk_set=Set
w_risk_back=Keep every 2 minutes
w_risk_done=Done: the station is now asked every {0}.
w_pollfact=Asks the station once every 2 minutes (you can change it in the icon menu; more often only at your own risk).
w_open=Open
w_d_cap=capacity {0} kWh
w_d_left={0} kWh left
w_d_bat=Battery
w_d_mode=Work mode
w_d_status=Status
w_d_updated=Updated
w_d_every=asked every {0}
w_d_refresh=Refresh
w_d_online=online
w_d_idle=standby
w_d_other=Another station / enter IP
w_a_charged={0} of {1} kWh charged
w_a_eta_full=full in ≈ {0}
w_a_eta_empty=lasts ≈ {0}
w_a_almost=almost full
w_a_hm={0} h {1} min
w_a_min={0} min
w_a_auto_q=Start Marstek Tray with Windows?
w_a_auto_sub=You can change it later in Settings.
w_a_yes=Yes
w_a_no=No
w_a_ref_busy=Updating…
w_a_ref_ok=Updated at {0}
w_a_ref_recent=Just updated at {0} — again in {1} s, so the station is not overloaded
w_a_ref_fail=The station does not answer. Check that the station and this computer are in the same home network (the station: Wi-Fi 2.4 GHz) and Local API is on in the Marstek app.
w_a_ref_nost=The station is not found yet — press “Find station / enter IP”
w_a_opened=Opened in your browser
w_a_all=All data
w_a_open=Open Marstek Tray
w_a_icon=Icon next to the clock
w_a_low_at=Low charge below
w_a_on=On
w_a_off=Off
w_a_bug=Report a bug
w_a_bug_row=Found a bug? Tell about it in the form — no sign-in needed.
w_a_from_bat=From battery
w_a_from_grid=From the grid
w_a_left={0} of {1} kWh left
w_a_upd=updated {0}
w_a_asks=Asks the station
w_a_every=every {0}
w_a_settings=Settings
w_a_lang=Language
w_a_station=Station
w_a_w=W
w_a_ip=Enter IP manually
w_a_ip_sub=If the search does not find the station, enter its IP address from the Marstek app.
w_t5_temp=Battery
w_t5_fw=Firmware
w_t5_kwh=kWh
w_t5_c=°C
w_t5_grid_in=From the grid, total
w_t5_grid_out=To the grid, total
w_t5_pv_total=Solar, total
w_t5_load_total=Backup outlet, total
w_t5_empty_soon=almost empty
w_t5_lost_t=The station does not answer
w_t5_lost_1=A short silence of about 10 s, roughly every half hour, is normal: when the station cannot reach the Marstek cloud, it restarts its Wi-Fi module.
w_t5_lost_2=If it lasts longer: in the Marstek app open the station → ⚙ → Settings and check that Local API is still on (port 30000). Firmware below 150 (Venus C / E 2.0 — below 156) can switch Local API off by itself and reset settings — update the firmware in the Marstek app.
w_t5_lost_3=The program also tries asking from port 30000 by itself: some firmwares answer only there.
w_t5_fw_old=Old firmware ({0}): it can switch Local API off by itself. Update the firmware in the Marstek app.
w_t5_help_t=The station was found before and is gone now?
w_t5_ct=On Venus C and Venus E 2.0 the Local API and the CT meter share one Wi-Fi channel: asking more often than every 2 minutes breaks the Auto mode. So for this station the program asks every 2 minutes or less often.
";

        const string UK = @"
pct={0}%
charging=заряджається
discharging=розряджається
full=повна
offline=немає відповіді
searching=шукаю станцію…
notfound_tip=станцію не знайдено — натисни на значок
updated=оновлено {0}
grid=Мережа
backup=Резервна розетка
solar=Сонце
refresh=Оновити зараз
find=Знайти станцію / ввести IP…
notify=Сповіщення
notify_bat=Робота від батареї
notify_low=Низький заряд (нижче {0})
language=Мова
auto=Автоматично
autostart=Запускати з Windows
exit=Вийти
bat_title=Робота від батареї
bat_text=Заряд станції падає: {0}.
low_title=Низький заряд
low_text=Заряд станції: {0}.
already_title=Вже запущено
already=Значок біля годинника (може бути схований під стрілкою ^).
found_title=Станцію знайдено
found_text={0}, {1}. Заряд тепер біля годинника, а програма запускається з Windows (вимкнути можна в меню значка). Не бачиш значок? Перетягни його з-під стрілки ^.
nf_title=Станцію не знайдено
nf_text=У цій мережі не відповіла жодна станція Marstek.\n\n1. У застосунку Marstek відкрий налаштування станції й увімкни Local API (порт 30000).\n2. Перевір, що комп'ютер і станція підключені до одного роутера.\n\nПотім натисни «{0}» або введи IP-адресу станції (її видно в застосунку Marstek або в роутері).
again=Шукати ще раз
connect=Підключити
close=Закрити
ip_label=IP-адреса станції:
noanswer={0} не відповідає. Local API увімкнено в застосунку Marstek?
badip=Введи IP-адресу, наприклад 192.168.1.50
many=Знайдено кілька станцій. Обери одну:
use=Вибрати
w_about=Про програму
w_search=Шукаю твою станцію Marstek
w_search_sub=У домашній мережі, IP вводити не треба. Зазвичай кілька секунд.
w_found=Станцію знайдено
w_found_sub=Заряд тепер біля годинника. За мить відкриються дані станції.
w_done=Готово
w_nf=Станцію поки не знайдено
w_live=Шукаю далі сам — щойно станція знайдеться, тут з'являться її дані.
w_why=Найімовірніше, у станції вимкнено Local API. Це один перемикач у застосунку Marstek, справа на хвилину:
w_ble=Автоматично, через Bluetooth
w_ble_sub=Комп'ютер має бути поруч зі станцією, Bluetooth увімкнено.
w_ble_btn=Увімкнути через Bluetooth
w_ble_busy=Підключаюся через Bluetooth…
w_app=У застосунку Marstek на телефоні — крок за кроком
s1t=Відкрий свою станцію
s1d=Відкрий застосунок <b>Marstek</b> і натисни на свою станцію (наприклад, <b>Venus A</b>).
s2t=Натисни шестерню справа вгорі
s2d=Відкриються <b>Налаштування</b> станції.
s3t=Прокрути вниз і увімкни Local API
s3d=Знайди перемикач <b>Local API</b> і увімкни його. Під ним написано, що пристрій підтримуватиме зв'язок через протокол <b>Open API</b> — це він.
s4t=Порт залиш 30000
s4d=Під перемикачем з'явиться рядок <b>Порти</b> — <code>30000</code>. Це за замовчуванням, не змінюй.
s5t=Перевір мережу
s5d=Станція працює лише з Wi-Fi <b>2,4 ГГц</b>. Комп'ютер має бути підключений до <b>того самого роутера</b> — кабелем або будь-яким його Wi-Fi, але не гостьовим.
s6t=Готово — повертайся сюди
s6d=Програма сама знайде станцію і покаже її дані в цьому вікні.
w_manual=Ввести IP-адресу вручну
w_manual_sub=Тільки якщо пошук так і не знаходить станцію.
w_port=Якщо в застосунку Marstek порт не 30000 — допиши його через двокрапку: <code>192.168.1.50:49200</code>
w_where=Де взяти IP-адресу станції
w_where1=У застосунку Marstek: станція → шестерня справа вгорі → <b>Налаштування</b>. Перший пункт — <b>Налаштування Wi-Fi</b>, а одразу під ним: <code>IP: 192.168.…</code>
w_where2=Або в роутері: відкрий його сторінку (адреса зазвичай на наліпці роутера, наприклад <code>192.168.0.1</code>), знайди список підключених пристроїв і шукай той, де в назві є <b>Venus</b> або <b>Marstek</b>.
w_where3=Впиши цю адресу вище й натисни «Підключити».
w_current=Твоя станція
w_change=Шукати станцію заново
w_unoff_chip=неофіційна
w_unofficial=Неофіційна програма. Marstek її не робив, не схвалював і не підтримує.
w_readonly=Тільки читає: лише питає в станції стан і ніколи не змінює її налаштувань.
w_privacy=Говорить тільки з твоєю станцією в домашній мережі. Без інтернету, хмари й акаунта.
w_log=Відкрити папку журналу
w_back=Назад
w_poll_menu=Оновлювати кожні
w_poll_min={0} хв
w_poll_sec={0} с
w_poll_rec=(рекомендовано)
w_poll_more=Частіше — на свій ризик…
w_risk_title=Питати станцію частіше, ніж раз на 2 хвилини?
w_risk_text=Занадто часті запити можуть повісити плату станції. Перевірено на власній Venus A автора: без паузи між запитами (0 с) станція зависала, раз на 2 хвилини — працює без жодних проблем. Це особистий досвід використання, не більше, і не гарантія.
w_risk_resp=Якщо ставиш менше 2 хвилин — за свій пристрій і за те, як він працюватиме, відповідаєш сам.
w_risk_accept=Розумію і беру повну відповідальність на себе
w_risk_set=Встановити
w_risk_back=Залишити раз на 2 хвилини
w_risk_done=Готово: тепер станцію питає кожні {0}.
w_pollfact=Питає станцію раз на 2 хвилини (змінити можна в меню значка; частіше — лише на свій ризик).
w_open=Відкрити
w_d_cap=ємність {0} кВт·год
w_d_left=лишилось {0} кВт·год
w_d_bat=Акумулятор
w_d_mode=Режим роботи
w_d_status=Стан
w_d_updated=Оновлено
w_d_every=питає кожні {0}
w_d_refresh=Оновити
w_d_online=на зв'язку
w_d_idle=очікування
w_d_other=Інша станція / ввести IP
w_a_charged=Заряджено {0} з {1} кВт·год
w_a_eta_full=до повної ≈ {0}
w_a_eta_empty=вистачить на ≈ {0}
w_a_almost=майже повна
w_a_hm={0} год {1} хв
w_a_min={0} хв
w_a_auto_q=Запускати Marstek Tray разом з Windows?
w_a_auto_sub=Змінити можна потім у «Налаштуваннях».
w_a_yes=Так
w_a_no=Ні
w_a_ref_busy=Оновлюю…
w_a_ref_ok=Оновлено о {0}
w_a_ref_recent=Щойно оновлено о {0} — ще раз через {1} с, щоб не перевантажувати станцію
w_a_ref_fail=Станція не відповідає. Перевір, що станція і комп'ютер в одній домашній мережі (станція — Wi-Fi 2,4 ГГц) і в застосунку Marstek увімкнено Local API.
w_a_ref_nost=Станцію ще не знайдено — натисни «Знайти станцію / ввести IP»
w_a_opened=Відкрито в браузері
w_a_all=Усі дані
w_a_open=Відкрити Marstek Tray
w_a_icon=Значок біля годинника
w_a_low_at=Мало — нижче
w_a_on=Увімкнено
w_a_off=Вимкнено
w_a_bug=Повідомити про помилку
w_a_bug_row=Знайшов помилку? Напиши про неї у формі — без входу в акаунт.
w_a_from_bat=Від батареї
w_a_from_grid=Від мережі
w_a_left=Лишилось {0} з {1} кВт·год
w_a_upd=оновлено {0}
w_a_asks=Питає станцію
w_a_every=кожні {0}
w_a_settings=Налаштування
w_a_lang=Мова
w_a_station=Станція
w_a_w=Вт
w_a_ip=Ввести IP вручну
w_a_ip_sub=Якщо пошук не знаходить станцію — введи її IP-адресу із застосунку Marstek.
w_t5_temp=Батарея
w_t5_fw=Прошивка
w_t5_kwh=кВт·год
w_t5_c=°C
w_t5_grid_in=З мережі, всього
w_t5_grid_out=У мережу, всього
w_t5_pv_total=Сонце, всього
w_t5_load_total=Резервна розетка, всього
w_t5_empty_soon=майже порожня
w_t5_lost_t=Станція не відповідає
w_t5_lost_1=Коротка тиша, секунд 10 приблизно раз на пів години, — це нормально: коли станція не достукується до хмари Marstek, вона перезапускає свій Wi-Fi-модуль.
w_t5_lost_2=Якщо довше: у застосунку Marstek відкрий станцію → ⚙ → «Налаштування» і перевір, що Local API досі увімкнено (порт 30000). Прошивки нижче 150 (Venus C / E 2.0 — нижче 156) можуть самі вимикати Local API і скидати налаштування — онови прошивку в застосунку Marstek.
w_t5_lost_3=Програма сама пробує спитати ще й з порту 30000: деякі прошивки відповідають тільки туди.
w_t5_fw_old=Стара прошивка ({0}): може сама вимикати Local API. Онови прошивку в застосунку Marstek.
w_t5_help_t=Станція раніше знаходилась, а тепер пропала?
w_t5_ct=У Venus C і Venus E 2.0 Local API і лічильник CT ділять один канал Wi-Fi: частіше ніж раз на 2 хвилини — і ламається режим Auto. Тому для цієї станції програма питає раз на 2 хвилини або рідше.
";

        const string PL = @"
pct={0}%
charging=ładuje się
discharging=rozładowuje się
full=pełna
offline=brak odpowiedzi
searching=szukam stacji…
notfound_tip=nie znaleziono stacji — kliknij ikonę
updated=zaktualizowano {0}
grid=Sieć
backup=Gniazdo awaryjne
solar=Słońce
refresh=Odśwież teraz
find=Znajdź stację / wpisz IP…
notify=Powiadomienia
notify_bat=Praca na baterii
notify_low=Niski poziom (poniżej {0})
language=Język
auto=Automatycznie
autostart=Uruchamiaj z Windows
exit=Zakończ
bat_title=Praca na baterii
bat_text=Poziom naładowania stacji spada: {0}.
low_title=Niski poziom naładowania
low_text=Naładowanie stacji: {0}.
already_title=Już działa
already=Ikona jest obok zegara (może być ukryta pod strzałką ^).
found_title=Znaleziono stację
found_text={0}, {1}. Poziom naładowania jest teraz obok zegara, a program uruchamia się z Windows (możesz to wyłączyć w menu ikony). Nie widzisz ikony? Przeciągnij ją spod strzałki ^.
nf_title=Nie znaleziono stacji
nf_text=W tej sieci nie odpowiedziała żadna stacja Marstek.\n\n1. W aplikacji Marstek otwórz ustawienia stacji i włącz Local API (port 30000).\n2. Sprawdź, czy ten komputer i stacja są podłączone do tego samego routera.\n\nPotem kliknij „{0}” albo wpisz adres IP stacji (widać go w aplikacji Marstek lub w routerze).
again=Szukaj ponownie
connect=Połącz
close=Zamknij
ip_label=Adres IP stacji:
noanswer=Brak odpowiedzi od {0}. Czy Local API jest włączone w aplikacji Marstek?
badip=Wpisz adres IP, np. 192.168.1.50
many=Znaleziono kilka stacji. Wybierz jedną:
use=Wybierz
w_about=O programie
w_search=Szukam Twojej stacji Marstek
w_search_sub=W sieci domowej, bez wpisywania IP. Zwykle trwa to kilka sekund.
w_found=Znaleziono stację
w_found_sub=Poziom naładowania jest teraz obok zegara. Za chwilę otworzą się dane stacji.
w_done=Gotowe
w_nf=Stacji jeszcze nie znaleziono
w_live=Szukam dalej sam — gdy tylko stacja się znajdzie, w tym oknie pojawią się jej dane.
w_why=Najpewniej Local API w stacji jest wyłączone. To jeden przełącznik w aplikacji Marstek, zajmie minutę:
w_ble=Automatycznie, przez Bluetooth
w_ble_sub=Komputer musi być blisko stacji, z włączonym Bluetooth.
w_ble_btn=Włącz przez Bluetooth
w_ble_busy=Łączę przez Bluetooth…
w_app=W aplikacji Marstek na telefonie — krok po kroku
s1t=Otwórz swoją stację
s1d=Otwórz aplikację <b>Marstek</b> i stuknij swoją stację (np. <b>Venus A</b>).
s2t=Stuknij zębatkę w prawym górnym rogu
s2d=Otworzą się <b>ustawienia</b> stacji.
s3t=Przewiń w dół i włącz Local API
s3d=Znajdź przełącznik <b>Local API</b> i włącz go. Pod nim jest napisane, że urządzenie będzie obsługiwać protokół <b>Open API</b> — to ten.
s4t=Port zostaw 30000
s4d=Pod przełącznikiem pojawi się wiersz z portem <code>30000</code>. To wartość domyślna — nie zmieniaj.
s5t=Sprawdź sieć
s5d=Stacja działa tylko z Wi-Fi <b>2,4 GHz</b>. Ten komputer musi być podłączony do <b>tego samego routera</b> — kablem lub dowolną jego siecią Wi-Fi, ale nie gościnną.
s6t=Gotowe — wróć tutaj
s6d=Program sam znajdzie stację i pokaże jej dane w tym oknie.
w_manual=Wpisz adres IP ręcznie
w_manual_sub=Tylko jeśli wyszukiwanie wciąż nie znajduje stacji.
w_port=Jeśli w aplikacji Marstek port to nie 30000, dopisz go po dwukropku: <code>192.168.1.50:49200</code>
w_where=Gdzie znaleźć adres IP stacji
w_where1=W aplikacji Marstek: stacja → zębatka w prawym górnym rogu → ustawienia. Pierwsza pozycja to <b>Wi-Fi</b>, a tuż pod nią: <code>IP: 192.168.…</code>
w_where2=Albo w routerze: otwórz jego stronę (adres jest zwykle na naklejce routera, np. <code>192.168.0.1</code>), znajdź listę podłączonych urządzeń i szukaj takiego, które ma w nazwie <b>Venus</b> lub <b>Marstek</b>.
w_where3=Wpisz ten adres powyżej i kliknij „Połącz”.
w_current=Twoja stacja
w_change=Szukaj stacji od nowa
w_unoff_chip=nieoficjalna
w_unofficial=Nieoficjalny program. Marstek go nie stworzył, nie zatwierdził i nie wspiera.
w_readonly=Tylko odczyt: pyta stację wyłącznie o stan i nigdy nie zmienia jej ustawień.
w_privacy=Rozmawia tylko z Twoją stacją w sieci domowej. Bez internetu, chmury i konta.
w_log=Otwórz folder dziennika
w_back=Wstecz
w_poll_menu=Odświeżaj co
w_poll_min={0} min
w_poll_sec={0} s
w_poll_rec=(zalecane)
w_poll_more=Częściej — na własne ryzyko…
w_risk_title=Pytać stację częściej niż co 2 minuty?
w_risk_text=Zbyt częste zapytania mogą zawiesić płytę stacji. Sprawdzone na własnej Venus A autora: bez przerwy między zapytaniami (0 s) stacja się zawieszała, co 2 minuty — działa bez żadnych problemów. To osobiste doświadczenie z używania, nic więcej, a nie gwarancja.
w_risk_resp=Jeśli ustawisz mniej niż 2 minuty, sam odpowiadasz za swoje urządzenie i za to, jak będzie działać.
w_risk_accept=Rozumiem i biorę pełną odpowiedzialność
w_risk_set=Ustaw
w_risk_back=Zostaw co 2 minuty
w_risk_done=Gotowe: stacja jest teraz pytana co {0}.
w_pollfact=Pyta stację co 2 minuty (zmienisz to w menu ikony; częściej — tylko na własne ryzyko).
w_open=Otwórz
w_d_cap=pojemność {0} kWh
w_d_left=zostało {0} kWh
w_d_bat=Akumulator
w_d_mode=Tryb pracy
w_d_status=Stan
w_d_updated=Aktualizacja
w_d_every=pyta co {0}
w_d_refresh=Odśwież
w_d_online=online
w_d_idle=czuwanie
w_d_other=Inna stacja / wpisz IP
w_a_charged=Naładowano {0} z {1} kWh
w_a_eta_full=do pełna ≈ {0}
w_a_eta_empty=wystarczy na ≈ {0}
w_a_almost=prawie pełna
w_a_hm={0} godz. {1} min
w_a_min={0} min
w_a_auto_q=Uruchamiać Marstek Tray razem z Windows?
w_a_auto_sub=Możesz to później zmienić w Ustawieniach.
w_a_yes=Tak
w_a_no=Nie
w_a_ref_busy=Odświeżam…
w_a_ref_ok=Zaktualizowano o {0}
w_a_ref_recent=Właśnie zaktualizowano o {0} — ponownie za {1} s, żeby nie przeciążać stacji
w_a_ref_fail=Stacja nie odpowiada. Sprawdź, czy stacja i komputer są w tej samej sieci domowej (stacja: Wi-Fi 2,4 GHz) i czy w aplikacji Marstek włączono Local API.
w_a_ref_nost=Stacji jeszcze nie znaleziono — naciśnij „Znajdź stację / wpisz IP”
w_a_opened=Otwarto w przeglądarce
w_a_all=Wszystkie dane
w_a_open=Otwórz Marstek Tray
w_a_icon=Ikona przy zegarze
w_a_low_at=Mało — poniżej
w_a_on=Włączone
w_a_off=Wyłączone
w_a_bug=Zgłoś błąd
w_a_bug_row=Znalazłeś błąd? Opisz go w formularzu — bez logowania.
w_a_from_bat=Z baterii
w_a_from_grid=Z sieci
w_a_left=Zostało {0} z {1} kWh
w_a_upd=zaktualizowano {0}
w_a_asks=Pyta stację
w_a_every=co {0}
w_a_settings=Ustawienia
w_a_lang=Język
w_a_station=Stacja
w_a_w=W
w_a_ip=Wpisz IP ręcznie
w_a_ip_sub=Jeśli wyszukiwanie nie znajduje stacji, wpisz jej adres IP z aplikacji Marstek.
w_t5_temp=Bateria
w_t5_fw=Oprogramowanie
w_t5_kwh=kWh
w_t5_c=°C
w_t5_grid_in=Z sieci, łącznie
w_t5_grid_out=Do sieci, łącznie
w_t5_pv_total=Słońce, łącznie
w_t5_load_total=Gniazdo zapasowe, łącznie
w_t5_empty_soon=prawie pusta
w_t5_lost_t=Stacja nie odpowiada
w_t5_lost_1=Krótka cisza, około 10 s mniej więcej co pół godziny, to norma: gdy stacja nie może połączyć się z chmurą Marstek, restartuje swój moduł Wi-Fi.
w_t5_lost_2=Jeśli trwa dłużej: w aplikacji Marstek otwórz stację → ⚙ → Ustawienia i sprawdź, czy Local API jest nadal włączone (port 30000). Oprogramowanie poniżej 150 (Venus C / E 2.0 — poniżej 156) potrafi samo wyłączyć Local API i zresetować ustawienia — zaktualizuj oprogramowanie w aplikacji Marstek.
w_t5_lost_3=Program sam próbuje też pytać z portu 30000: niektóre wersje oprogramowania odpowiadają tylko tam.
w_t5_fw_old=Stare oprogramowanie ({0}): może samo wyłączać Local API. Zaktualizuj je w aplikacji Marstek.
w_t5_help_t=Stacja była już znaleziona, a teraz zniknęła?
w_t5_ct=W Venus C i Venus E 2.0 Local API i licznik CT dzielą jeden kanał Wi-Fi: pytanie częściej niż co 2 minuty psuje tryb Auto. Dlatego dla tej stacji program pyta co 2 minuty lub rzadziej.
";

        const string DE = @"
pct={0} %
charging=lädt
discharging=entlädt
full=voll
offline=keine Antwort
searching=suche die Station…
notfound_tip=Station nicht gefunden – auf das Symbol klicken
updated=aktualisiert {0}
grid=Netz
backup=Notstromsteckdose
solar=Solar
refresh=Jetzt aktualisieren
find=Station suchen / IP eingeben…
notify=Benachrichtigungen
notify_bat=Betrieb über Akku
notify_low=Niedriger Ladestand (unter {0})
language=Sprache
auto=Automatisch
autostart=Mit Windows starten
exit=Beenden
bat_title=Betrieb über Akku
bat_text=Der Ladestand der Station sinkt: {0}.
low_title=Niedriger Ladestand
low_text=Ladestand der Station: {0}.
already_title=Läuft bereits
already=Das Symbol ist neben der Uhr (eventuell unter dem Pfeil ^ versteckt).
found_title=Station gefunden
found_text={0}, {1}. Der Ladestand wird jetzt neben der Uhr angezeigt, und die App startet mit Windows (im Symbolmenü abschaltbar). Kein Symbol? Zieh es unter dem Pfeil ^ hervor.
nf_title=Station nicht gefunden
nf_text=In diesem Netzwerk hat keine Marstek-Station geantwortet.\n\n1. Öffne in der Marstek-App die Einstellungen der Station und schalte Local API ein (Port 30000).\n2. Prüfe, ob dieser PC und die Station am selben Router hängen.\n\nDann klick auf „{0}“ oder gib die IP-Adresse der Station ein (steht in der Marstek-App oder im Router).
again=Erneut suchen
connect=Verbinden
close=Schließen
ip_label=IP-Adresse der Station:
noanswer=Keine Antwort von {0}. Ist Local API in der Marstek-App eingeschaltet?
badip=Gib eine IP-Adresse ein, z. B. 192.168.1.50
many=Mehrere Stationen gefunden. Wähle eine:
use=Auswählen
w_about=Info
w_search=Suche deine Marstek-Station
w_search_sub=Im Heimnetz, ohne IP-Adresse. Dauert meist nur ein paar Sekunden.
w_found=Station gefunden
w_found_sub=Der Ladestand steht jetzt neben der Uhr. Gleich öffnen sich die Daten deiner Station.
w_done=Fertig
w_nf=Station noch nicht gefunden
w_live=Ich suche selbst weiter — sobald die Station gefunden ist, zeigt dieses Fenster ihre Daten.
w_why=Wahrscheinlich ist Local API an der Station aus. Das ist ein Schalter in der Marstek-App und dauert eine Minute:
w_ble=Automatisch, über Bluetooth
w_ble_sub=Der Computer muss in der Nähe der Station sein, Bluetooth an.
w_ble_btn=Über Bluetooth einschalten
w_ble_busy=Verbinde über Bluetooth…
w_app=In der Marstek-App auf dem Handy — Schritt für Schritt
s1t=Öffne deine Station
s1d=Öffne die <b>Marstek</b>-App und tippe auf deine Station (z. B. <b>Venus A</b>).
s2t=Tippe oben rechts auf das Zahnrad
s2d=Die <b>Einstellungen</b> der Station öffnen sich.
s3t=Nach unten scrollen und Local API einschalten
s3d=Such den Schalter <b>Local API</b> und schalte ihn ein. Darunter steht, dass das Gerät das <b>Open API</b>-Protokoll unterstützt — genau der.
s4t=Port auf 30000 lassen
s4d=Unter dem Schalter erscheint eine Zeile mit dem Port <code>30000</code>. Das ist der Standard — nicht ändern.
s5t=Netzwerk prüfen
s5d=Die Station funkt nur im <b>2,4-GHz</b>-WLAN. Dieser Computer muss am <b>selben Router</b> hängen — per Kabel oder in einem seiner WLANs, aber nicht im Gastnetz.
s6t=Fertig — komm hierher zurück
s6d=Das Programm findet die Station selbst und zeigt ihre Daten in diesem Fenster.
w_manual=IP-Adresse von Hand eingeben
w_manual_sub=Nur wenn die Suche die Station immer noch nicht findet.
w_port=Ist der Port in der Marstek-App nicht 30000, häng ihn mit Doppelpunkt an: <code>192.168.1.50:49200</code>
w_where=Wo du die IP-Adresse der Station findest
w_where1=In der Marstek-App: Station → Zahnrad oben rechts → Einstellungen. Der erste Punkt ist <b>WLAN</b>, direkt darunter steht: <code>IP: 192.168.…</code>
w_where2=Oder im Router: öffne seine Seite (die Adresse steht meist auf einem Aufkleber am Router, z. B. <code>192.168.0.1</code>), such die Liste der verbundenen Geräte und dort eins mit <b>Venus</b> oder <b>Marstek</b> im Namen.
w_where3=Gib diese Adresse oben ein und klick auf „Verbinden“.
w_current=Deine Station
w_change=Station neu suchen
w_unoff_chip=inoffiziell
w_unofficial=Inoffizielles Programm. Es stammt nicht von Marstek und wird von Marstek weder unterstützt noch empfohlen.
w_readonly=Nur lesen: fragt die Station nur nach dem Status und ändert nie ihre Einstellungen.
w_privacy=Spricht nur mit deiner Station im Heimnetz. Kein Internet, keine Cloud, kein Konto.
w_log=Log-Ordner öffnen
w_back=Zurück
w_poll_menu=Aktualisieren alle
w_poll_min={0} Min.
w_poll_sec={0} s
w_poll_rec=(empfohlen)
w_poll_more=Häufiger – auf eigenes Risiko…
w_risk_title=Die Station öfter als alle 2 Minuten abfragen?
w_risk_text=Zu häufige Abfragen können die Platine der Station aufhängen. Getestet an der eigenen Venus A des Autors: ohne Pause zwischen den Abfragen (0 s) hing die Station, alle 2 Minuten läuft sie ohne Probleme. Das ist persönliche Erfahrung aus der Nutzung, nicht mehr – und keine Garantie.
w_risk_resp=Wenn du weniger als 2 Minuten einstellst, bist du allein für dein Gerät verantwortlich und dafür, wie es läuft.
w_risk_accept=Ich verstehe das und übernehme die volle Verantwortung
w_risk_set=Einstellen
w_risk_back=Bei 2 Minuten bleiben
w_risk_done=Fertig: Die Station wird jetzt alle {0} abgefragt.
w_pollfact=Fragt die Station alle 2 Minuten ab (änderbar im Symbolmenü; häufiger nur auf eigenes Risiko).
w_open=Öffnen
w_d_cap=Kapazität {0} kWh
w_d_left=noch {0} kWh
w_d_bat=Akku
w_d_mode=Betriebsmodus
w_d_status=Status
w_d_updated=Aktualisiert
w_d_every=Abfrage alle {0}
w_d_refresh=Aktualisieren
w_d_online=online
w_d_idle=Bereitschaft
w_d_other=Andere Station / IP eingeben
w_a_charged={0} von {1} kWh geladen
w_a_eta_full=voll in ≈ {0}
w_a_eta_empty=reicht ≈ {0}
w_a_almost=fast voll
w_a_hm={0} Std. {1} Min.
w_a_min={0} Min.
w_a_auto_q=Marstek Tray mit Windows starten?
w_a_auto_sub=Später in den Einstellungen änderbar.
w_a_yes=Ja
w_a_no=Nein
w_a_ref_busy=Aktualisiere…
w_a_ref_ok=Aktualisiert um {0}
w_a_ref_recent=Gerade um {0} aktualisiert — erneut in {1} s, damit die Station nicht überlastet wird
w_a_ref_fail=Die Station antwortet nicht. Prüfe, ob Station und Computer im selben Heimnetz sind (Station: WLAN 2,4 GHz) und Local API in der Marstek-App an ist.
w_a_ref_nost=Die Station ist noch nicht gefunden — drücke „Station suchen / IP eingeben”
w_a_opened=Im Browser geöffnet
w_a_all=Alle Daten
w_a_open=Marstek Tray öffnen
w_a_icon=Symbol neben der Uhr
w_a_low_at=Niedrig — unter
w_a_on=Ein
w_a_off=Aus
w_a_bug=Fehler melden
w_a_bug_row=Fehler gefunden? Beschreib ihn im Formular – ohne Anmeldung.
w_a_from_bat=Vom Akku
w_a_from_grid=Vom Netz
w_a_left={0} von {1} kWh übrig
w_a_upd=aktualisiert {0}
w_a_asks=Fragt die Station
w_a_every=alle {0}
w_a_settings=Einstellungen
w_a_lang=Sprache
w_a_station=Station
w_a_w=W
w_a_ip=IP manuell eingeben
w_a_ip_sub=Wenn die Suche die Station nicht findet, gib ihre IP-Adresse aus der Marstek-App ein.
w_t5_temp=Akku
w_t5_fw=Firmware
w_t5_kwh=kWh
w_t5_c=°C
w_t5_grid_in=Aus dem Netz, gesamt
w_t5_grid_out=Ins Netz, gesamt
w_t5_pv_total=Solar, gesamt
w_t5_load_total=Notstromsteckdose, gesamt
w_t5_empty_soon=fast leer
w_t5_lost_t=Die Station antwortet nicht
w_t5_lost_1=Eine kurze Pause von etwa 10 s, ungefähr jede halbe Stunde, ist normal: Erreicht die Station die Marstek-Cloud nicht, startet sie ihr WLAN-Modul neu.
w_t5_lost_2=Dauert es länger: in der Marstek-App die Station → ⚙ → Einstellungen öffnen und prüfen, ob Local API noch an ist (Port 30000). Firmware unter 150 (Venus C / E 2.0 — unter 156) kann Local API selbst abschalten und Einstellungen zurücksetzen — Firmware in der Marstek-App aktualisieren.
w_t5_lost_3=Das Programm versucht es selbst auch von Port 30000 aus: manche Firmwares antworten nur dorthin.
w_t5_fw_old=Alte Firmware ({0}): Sie kann Local API selbst abschalten. Aktualisiere die Firmware in der Marstek-App.
w_t5_help_t=Die Station wurde schon gefunden und ist jetzt weg?
w_t5_ct=Bei Venus C und Venus E 2.0 teilen sich Local API und der CT-Zähler einen WLAN-Kanal: häufiger als alle 2 Minuten fragen stört den Auto-Modus. Deshalb fragt das Programm diese Station alle 2 Minuten oder seltener.
";










    }
}
