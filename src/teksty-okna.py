# Тексты окна Marstek Tray (4 языка: en uk pl de) -> вставка в src/Lang.cs (python -I -X utf8 src/teksty-okna.py).
# Путь в приложении Marstek — по скринам Вани 02.12 (iPhone, укр.): станция -> шестеренка -> «Налаштування»: Wi-Fi (под ним IP),
# ниже «Local API» (подпись про Open API) -> «Порти 30000». Названия пунктов на других языках не видели: шестеренка, «Local API», 30000 — везде одинаковы.
# В data-h текстах можно <b>…</b> и <code>…</code>; в остальных — только текст.
import re, sys, os

T = {}
T["en"] = dict(
    w_about="About",
    w_search="Looking for your Marstek station",
    w_search_sub="In your home network, no IP address needed. Usually takes a few seconds.",
    w_found="Station found",
    w_found_sub="The charge is now shown next to the clock. Your station's data opens in a moment.",
    w_done="Done",
    w_nf="The station is not found yet",
    w_live="Still searching by myself — as soon as the station is found, this window shows its data.",
    w_why="Most likely the station's Local API is off. It is one switch in the Marstek app and takes a minute:",
    w_ble="Automatically, over Bluetooth",
    w_ble_sub="The computer must be near the station with Bluetooth on.",
    w_ble_btn="Turn on over Bluetooth",
    w_ble_busy="Connecting over Bluetooth…",
    w_app="In the Marstek app on your phone — step by step",
    s1t="Open your station",
    s1d="Open the <b>Marstek</b> app and tap your station (for example, <b>Venus A</b>).",
    s2t="Tap the gear at the top right",
    s2d="The station's <b>Settings</b> open.",
    s3t="Scroll down and turn on Local API",
    s3d="Find the <b>Local API</b> switch and turn it on. Under it the app says the device will support the <b>Open API</b> protocol — that is the one.",
    s4t="Leave the port at 30000",
    s4d="A port line with <code>30000</code> appears below the switch. It is the default — do not change it.",
    s5t="Check the network",
    s5d="The station works only with <b>2.4 GHz</b> Wi-Fi. This computer must be on the <b>same router</b> — by cable or any of its Wi-Fi networks, but not a guest network.",
    s6t="Done — come back here",
    s6d="The program finds the station by itself and shows its data in this window.",
    w_manual="Enter the IP address manually",
    w_manual_sub="Only if the search still does not find the station.",
    w_port="If the port in the Marstek app is not 30000, add it after a colon: <code>192.168.1.50:49200</code>",
    w_where="Where to find the station's IP address",
    w_where1="In the Marstek app: your station → gear at the top right → settings. The first item is <b>Wi-Fi</b>, and right under it: <code>IP: 192.168.…</code>",
    w_where2="Or in your router: open its page (the address is usually on a sticker on the router, like <code>192.168.0.1</code>), find the list of connected devices and look for one with <b>Venus</b> or <b>Marstek</b> in its name.",
    w_where3="Type that address above and press Connect.",
    w_current="Your station",
    w_change="Search for a station again",
    w_unoff_chip="unofficial",
    w_unofficial="Unofficial app. It is not made, endorsed or supported by Marstek.",
    w_readonly="Read-only: it only asks the station for its status and never changes its settings.",
    w_privacy="Talks only to your station inside your home network. No internet, no cloud, no account.",
    w_log="Open the log folder",
    w_back="Back",
)
T["uk"] = dict(
    w_about="Про програму",
    w_search="Шукаю твою станцію Marstek",
    w_search_sub="У домашній мережі, IP вводити не треба. Зазвичай кілька секунд.",
    w_found="Станцію знайдено",
    w_found_sub="Заряд тепер біля годинника. За мить відкриються дані станції.",
    w_done="Готово",
    w_nf="Станцію поки не знайдено",
    w_live="Шукаю далі сам — щойно станція знайдеться, тут з'являться її дані.",
    w_why="Найімовірніше, у станції вимкнено Local API. Це один перемикач у застосунку Marstek, справа на хвилину:",
    w_ble="Автоматично, через Bluetooth",
    w_ble_sub="Комп'ютер має бути поруч зі станцією, Bluetooth увімкнено.",
    w_ble_btn="Увімкнути через Bluetooth",
    w_ble_busy="Підключаюся через Bluetooth…",
    w_app="У застосунку Marstek на телефоні — крок за кроком",
    s1t="Відкрий свою станцію",
    s1d="Відкрий застосунок <b>Marstek</b> і натисни на свою станцію (наприклад, <b>Venus A</b>).",
    s2t="Натисни шестерню справа вгорі",
    s2d="Відкриються <b>Налаштування</b> станції.",
    s3t="Прокрути вниз і увімкни Local API",
    s3d="Знайди перемикач <b>Local API</b> і увімкни його. Під ним написано, що пристрій підтримуватиме зв'язок через протокол <b>Open API</b> — це він.",
    s4t="Порт залиш 30000",
    s4d="Під перемикачем з'явиться рядок <b>Порти</b> — <code>30000</code>. Це за замовчуванням, не змінюй.",
    s5t="Перевір мережу",
    s5d="Станція працює лише з Wi-Fi <b>2,4 ГГц</b>. Комп'ютер має бути підключений до <b>того самого роутера</b> — кабелем або будь-яким його Wi-Fi, але не гостьовим.",
    s6t="Готово — повертайся сюди",
    s6d="Програма сама знайде станцію і покаже її дані в цьому вікні.",
    w_manual="Ввести IP-адресу вручну",
    w_manual_sub="Тільки якщо пошук так і не знаходить станцію.",
    w_port="Якщо в застосунку Marstek порт не 30000 — допиши його через двокрапку: <code>192.168.1.50:49200</code>",
    w_where="Де взяти IP-адресу станції",
    w_where1="У застосунку Marstek: станція → шестерня справа вгорі → <b>Налаштування</b>. Перший пункт — <b>Налаштування Wi-Fi</b>, а одразу під ним: <code>IP: 192.168.…</code>",
    w_where2="Або в роутері: відкрий його сторінку (адреса зазвичай на наліпці роутера, наприклад <code>192.168.0.1</code>), знайди список підключених пристроїв і шукай той, де в назві є <b>Venus</b> або <b>Marstek</b>.",
    w_where3="Впиши цю адресу вище й натисни «Підключити».",
    w_current="Твоя станція",
    w_change="Шукати станцію заново",
    w_unoff_chip="неофіційна",
    w_unofficial="Неофіційна програма. Marstek її не робив, не схвалював і не підтримує.",
    w_readonly="Тільки читає: лише питає в станції стан і ніколи не змінює її налаштувань.",
    w_privacy="Говорить тільки з твоєю станцією в домашній мережі. Без інтернету, хмари й акаунта.",
    w_log="Відкрити папку журналу",
    w_back="Назад",
)

T["pl"] = dict(
    w_about="O programie",
    w_search="Szukam Twojej stacji Marstek",
    w_search_sub="W sieci domowej, bez wpisywania IP. Zwykle trwa to kilka sekund.",
    w_found="Znaleziono stację",
    w_found_sub="Poziom naładowania jest teraz obok zegara. Za chwilę otworzą się dane stacji.",
    w_done="Gotowe",
    w_nf="Stacji jeszcze nie znaleziono",
    w_live="Szukam dalej sam — gdy tylko stacja się znajdzie, w tym oknie pojawią się jej dane.",
    w_why="Najpewniej Local API w stacji jest wyłączone. To jeden przełącznik w aplikacji Marstek, zajmie minutę:",
    w_ble="Automatycznie, przez Bluetooth",
    w_ble_sub="Komputer musi być blisko stacji, z włączonym Bluetooth.",
    w_ble_btn="Włącz przez Bluetooth",
    w_ble_busy="Łączę przez Bluetooth…",
    w_app="W aplikacji Marstek na telefonie — krok po kroku",
    s1t="Otwórz swoją stację",
    s1d="Otwórz aplikację <b>Marstek</b> i stuknij swoją stację (np. <b>Venus A</b>).",
    s2t="Stuknij zębatkę w prawym górnym rogu",
    s2d="Otworzą się <b>ustawienia</b> stacji.",
    s3t="Przewiń w dół i włącz Local API",
    s3d="Znajdź przełącznik <b>Local API</b> i włącz go. Pod nim jest napisane, że urządzenie będzie obsługiwać protokół <b>Open API</b> — to ten.",
    s4t="Port zostaw 30000",
    s4d="Pod przełącznikiem pojawi się wiersz z portem <code>30000</code>. To wartość domyślna — nie zmieniaj.",
    s5t="Sprawdź sieć",
    s5d="Stacja działa tylko z Wi-Fi <b>2,4 GHz</b>. Ten komputer musi być podłączony do <b>tego samego routera</b> — kablem lub dowolną jego siecią Wi-Fi, ale nie gościnną.",
    s6t="Gotowe — wróć tutaj",
    s6d="Program sam znajdzie stację i pokaże jej dane w tym oknie.",
    w_manual="Wpisz adres IP ręcznie",
    w_manual_sub="Tylko jeśli wyszukiwanie wciąż nie znajduje stacji.",
    w_port="Jeśli w aplikacji Marstek port to nie 30000, dopisz go po dwukropku: <code>192.168.1.50:49200</code>",
    w_where="Gdzie znaleźć adres IP stacji",
    w_where1="W aplikacji Marstek: stacja → zębatka w prawym górnym rogu → ustawienia. Pierwsza pozycja to <b>Wi-Fi</b>, a tuż pod nią: <code>IP: 192.168.…</code>",
    w_where2="Albo w routerze: otwórz jego stronę (adres jest zwykle na naklejce routera, np. <code>192.168.0.1</code>), znajdź listę podłączonych urządzeń i szukaj takiego, które ma w nazwie <b>Venus</b> lub <b>Marstek</b>.",
    w_where3="Wpisz ten adres powyżej i kliknij „Połącz”.",
    w_current="Twoja stacja",
    w_change="Szukaj stacji od nowa",
    w_unoff_chip="nieoficjalna",
    w_unofficial="Nieoficjalny program. Marstek go nie stworzył, nie zatwierdził i nie wspiera.",
    w_readonly="Tylko odczyt: pyta stację wyłącznie o stan i nigdy nie zmienia jej ustawień.",
    w_privacy="Rozmawia tylko z Twoją stacją w sieci domowej. Bez internetu, chmury i konta.",
    w_log="Otwórz folder dziennika",
    w_back="Wstecz",
)
T["de"] = dict(
    w_about="Info",
    w_search="Suche deine Marstek-Station",
    w_search_sub="Im Heimnetz, ohne IP-Adresse. Dauert meist nur ein paar Sekunden.",
    w_found="Station gefunden",
    w_found_sub="Der Ladestand steht jetzt neben der Uhr. Gleich öffnen sich die Daten deiner Station.",
    w_done="Fertig",
    w_nf="Station noch nicht gefunden",
    w_live="Ich suche selbst weiter — sobald die Station gefunden ist, zeigt dieses Fenster ihre Daten.",
    w_why="Wahrscheinlich ist Local API an der Station aus. Das ist ein Schalter in der Marstek-App und dauert eine Minute:",
    w_ble="Automatisch, über Bluetooth",
    w_ble_sub="Der Computer muss in der Nähe der Station sein, Bluetooth an.",
    w_ble_btn="Über Bluetooth einschalten",
    w_ble_busy="Verbinde über Bluetooth…",
    w_app="In der Marstek-App auf dem Handy — Schritt für Schritt",
    s1t="Öffne deine Station",
    s1d="Öffne die <b>Marstek</b>-App und tippe auf deine Station (z. B. <b>Venus A</b>).",
    s2t="Tippe oben rechts auf das Zahnrad",
    s2d="Die <b>Einstellungen</b> der Station öffnen sich.",
    s3t="Nach unten scrollen und Local API einschalten",
    s3d="Such den Schalter <b>Local API</b> und schalte ihn ein. Darunter steht, dass das Gerät das <b>Open API</b>-Protokoll unterstützt — genau der.",
    s4t="Port auf 30000 lassen",
    s4d="Unter dem Schalter erscheint eine Zeile mit dem Port <code>30000</code>. Das ist der Standard — nicht ändern.",
    s5t="Netzwerk prüfen",
    s5d="Die Station funkt nur im <b>2,4-GHz</b>-WLAN. Dieser Computer muss am <b>selben Router</b> hängen — per Kabel oder in einem seiner WLANs, aber nicht im Gastnetz.",
    s6t="Fertig — komm hierher zurück",
    s6d="Das Programm findet die Station selbst und zeigt ihre Daten in diesem Fenster.",
    w_manual="IP-Adresse von Hand eingeben",
    w_manual_sub="Nur wenn die Suche die Station immer noch nicht findet.",
    w_port="Ist der Port in der Marstek-App nicht 30000, häng ihn mit Doppelpunkt an: <code>192.168.1.50:49200</code>",
    w_where="Wo du die IP-Adresse der Station findest",
    w_where1="In der Marstek-App: Station → Zahnrad oben rechts → Einstellungen. Der erste Punkt ist <b>WLAN</b>, direkt darunter steht: <code>IP: 192.168.…</code>",
    w_where2="Oder im Router: öffne seine Seite (die Adresse steht meist auf einem Aufkleber am Router, z. B. <code>192.168.0.1</code>), such die Liste der verbundenen Geräte und dort eins mit <b>Venus</b> oder <b>Marstek</b> im Namen.",
    w_where3="Gib diese Adresse oben ein und klick auf „Verbinden“.",
    w_current="Deine Station",
    w_change="Station neu suchen",
    w_unoff_chip="inoffiziell",
    w_unofficial="Inoffizielles Programm. Es stammt nicht von Marstek und wird von Marstek weder unterstützt noch empfohlen.",
    w_readonly="Nur lesen: fragt die Station nur nach dem Status und ändert nie ihre Einstellungen.",
    w_privacy="Spricht nur mit deiner Station im Heimnetz. Kein Internet, keine Cloud, kein Konto.",
    w_log="Log-Ordner öffnen",
    w_back="Zurück",
)










# poll interval texts (teksty-opros.py next to this file)
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "teksty-opros.py"), encoding="utf-8").read())
for _c in X:
    T[_c].update(X[_c])
# variant A window texts (teksty-a.py next to this file)
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "teksty-a.py"), encoding="utf-8").read())
for _c in A:
    T[_c].update(A[_c])
# top-5 from the HACS review (teksty-top5.py next to this file)
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "teksty-top5.py"), encoding="utf-8").read())
for _c in F:
    T[_c].update(F[_c])
codes = ["en", "uk", "pl", "de"]
keys = list(T["en"].keys())
for c in codes:
    miss = [k for k in keys if k not in T[c]]
    extra = [k for k in T[c] if k not in T["en"]]
    assert not miss and not extra, (c, miss, extra)
    for k, v in T[c].items():
        assert "\n" not in v and "=" not in k
p = os.path.join(os.path.dirname(os.path.abspath(__file__)), "Lang.cs")
s = open(p, encoding="utf-8").read()
# drop old w_/s* lines (re-run safe), then append the block before the closing "; of each language
s = re.sub(r'(?m)^(w_[a-z0-9_]+|s[1-6][td])=.*\n', '', s)
for c in codes:
    name = c.upper()
    m = re.search(r'const string ' + name + r' = @"\n(.*?)\n";', s, re.S)
    assert m, name
    block = m.group(1)
    add = "\n".join(k + "=" + T[c][k].replace('"', '""') for k in keys)
    s = s[:m.start(1)] + block + "\n" + add + s[m.end(1):]
open(p, "w", encoding="utf-8").write(s)
print("ok", len(keys), "keys x", len(codes))
