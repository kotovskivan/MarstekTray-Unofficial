# Site texts (4 languages). The step-by-step guide (s1t..s6d, w_where*) comes from the program (src/Lang.cs).
# In texts: **bold**, `code`. {version} {size} are filled in by sobrat.py.
T = {}
T["en"] = dict(
    meta_title="Marstek Tray (unofficial) — your Marstek battery's charge next to the Windows clock",
    meta_desc="Free unofficial Windows tray app for Marstek Venus home batteries: charge in % next to the clock, finds the station by itself over the Local API, read-only, no cloud.",
    og_alt="Marstek Tray: the charge of a Marstek home battery next to the Windows clock",
    nav_how="How it works", nav_stations="Stations", nav_faq="FAQ",
    warn_title="Read this first: the station is asked once every 2 minutes",
    warn_text="Tested on the author's own Venus A: with no pause between requests (0 s) the station hung; once every 2 minutes works without problems. You can make it more often in the app only after a warning — below 2 minutes you alone are responsible for your device and for how it works. This is personal experience of using it, not a guarantee. Unofficial app — use at your own risk.",
    hero_title="Your Marstek battery's charge — right next to the Windows clock",
    hero_sub="A tiny free app. Run it, and it finds your station in your home network by itself — no IP to type. Read-only, no cloud, no account.",
    dl_btn="Download for Windows", dl_meta="v{version} · {size} · Windows 10 / 11", src_btn="Source code",
    dlc={"one": "download", "other": "downloads"},
    hero_note="Unofficial · open source (MIT) · no installer",
    f1t="Finds the station by itself", f1d="Asks your home network — no IP address to type. If it can't, its window shows step-by-step help and keeps searching.",
    f2t="Charge at a glance", f2d="The percentage right in the tray icon: green, yellow below 50 %, red when low. Grid, backup socket and solar power in the menu.",
    f3t="Notifications", f3d="“Running on battery” when the charge starts going down, and “Low charge” below 20 % (10 / 20 / 30 / 50 % to choose).",
    f4t="Read-only", f4d="It only asks the station for its status (Get methods of the Local API). It never changes any setting of your station.",
    f5t="Private", f5d="Talks only to your station inside your home network. No internet, no cloud, no account, no telemetry.",
    f6t="Starts with Windows", f6d="No admin rights. One small exe, no installer. Turn autostart off or exit from the icon menu.",
    how_title="3 steps", how_sub="Two minutes, once.",
    step1t="Turn on Local API", step1d="In the Marstek app: your station → gear at the top right → scroll down → **Local API** on (port 30000).",
    step2t="Download", step2d="**MarstekTray.exe** — put it in a folder where it can stay, for example Documents.",
    step3t="Run it", step3d="It finds the station and shows the charge next to the clock. Windows SmartScreen? **More info → Run anyway** (the app is not code-signed).",
    guide_title="Turning on Local API — step by step", guide_sub="Drawn from the real Marstek app. The same steps are in the program's window.",
    shots_title="How it looks", shot1="Found it: the charge is next to the clock now", shot2="Not found yet: help with pictures, still searching", shot3="The tray icon: charge in %",
    st_title="Which stations", st_sub="Marstek stations with the Local API, as listed in Marstek's Local API document (Rev 3.1.2).",
    st_api="Local API", st_pv="Solar (PV) data", st_tested="Tested",
    st_note="Drawings are schematic, not the real look. Other Marstek devices are not listed in that document. The computer and the station must be on the same home network.",
    st_warn="Marstek's document says that turning on the Local API “may cause certain built-in features of the device to be disabled in order to prevent command conflicts”. Check what it means for your model.",
    faq_title="Questions",
    q1="Windows says “Windows protected your PC”", a1="The app is new and not code-signed, so SmartScreen does not know it yet. Click **More info → Run anyway**. The source code is open on GitHub, and every release lists its SHA-256 and VirusTotal result.",
    q2="“Station not found”", a2="Most often Local API is off in the Marstek app. Also check that the station is on **2.4 GHz** Wi-Fi of the same router as the computer (not a guest network). The window keeps searching and shows the station's data as soon as it is found.",
    q3="Can I type the IP address?", a3="Yes, as a last resort: **Enter the IP address manually** at the bottom of the window. The IP is in the Marstek app: station → gear → the first item, Wi-Fi, shows `IP: 192.168.…`.",
    q4="Does it change anything on my station?", a4="No. It only reads: `Marstek.GetDevice`, `ES.GetStatus`, `ES.GetMode`, `Bat.GetStatus`, `PV.GetStatus`. Anything else is blocked in the code before a packet leaves the computer.",
    q5="How often does it ask the station?", a5="Once every 2 minutes. You can choose 5, 10 or 30 minutes. More often only after a warning and “I take full responsibility” — see the note at the top of this page.",
    q6="How do I remove it?", a6="Right-click the icon → uncheck **Start with Windows** → **Exit**, then delete `MarstekTray.exe`. Settings: `%APPDATA%\\MarstekTray`, log: `%LOCALAPPDATA%\\MarstekTray`.",
    q7="Is this an official Marstek app?", a7="No. It is a free hobby project, not made, endorsed or supported by Marstek. Marstek is a trademark of its owner.",
    foot_unoff="Unofficial. Not affiliated with Marstek.", foot_made="Made by Kitivski with Claude", foot_license="MIT license",
    lang_hint="This page is also in English", skip="Download",
)
T["uk"] = dict(
    meta_title="Marstek Tray (неофіційна) — заряд станції Marstek біля годинника Windows",
    meta_desc="Безкоштовна неофіційна програма для Windows для домашніх станцій Marstek Venus: заряд у % біля годинника, сама знаходить станцію через Local API, тільки читає, без хмари.",
    og_alt="Marstek Tray: заряд домашньої станції Marstek біля годинника Windows",
    nav_how="Як це працює", nav_stations="Станції", nav_faq="Питання",
    warn_title="Спершу прочитай: станцію програма питає раз на 2 хвилини",
    warn_text="Перевірено на власній Venus A автора: без паузи між запитами (0 с) станція зависала, раз на 2 хвилини — працює без проблем. Частіше можна поставити в програмі лише після попередження — менше 2 хвилин: за свій пристрій і за те, як він працюватиме, відповідаєш сам. Це особистий досвід використання, не гарантія. Програма неофіційна — усе на твій ризик.",
    hero_title="Заряд твоєї станції Marstek — просто біля годинника Windows",
    hero_sub="Маленька безкоштовна програма. Запускаєш — і вона сама знаходить станцію в домашній мережі, IP вводити не треба. Тільки читає, без хмари й акаунта.",
    dl_btn="Завантажити для Windows", dl_meta="v{version} · {size} · Windows 10 / 11", src_btn="Вихідний код",
    dlc={"one": "завантаження", "few": "завантаження", "many": "завантажень", "other": "завантаження"},
    hero_note="Неофіційна · відкритий код (MIT) · без інсталятора",
    f1t="Сама знаходить станцію", f1d="Питає домашню мережу — IP вводити не треба. Якщо не знайшла — вікно покаже покрокову інструкцію і шукатиме далі.",
    f2t="Заряд одним поглядом", f2d="Відсоток просто в значку: зелений, жовтий нижче 50 %, червоний, коли мало. Мережа, резервна розетка й сонце — в меню.",
    f3t="Сповіщення", f3d="«Робота від батареї», коли заряд почав падати, і «Низький заряд» нижче 20 % (можна 10 / 20 / 30 / 50 %).",
    f4t="Тільки читає", f4d="Лише питає в станції стан (Get-методи Local API). Жодних налаштувань станції не змінює.",
    f5t="Приватно", f5d="Говорить тільки з твоєю станцією в домашній мережі. Без інтернету, хмари, акаунта й телеметрії.",
    f6t="Запускається з Windows", f6d="Без прав адміністратора. Один маленький exe, без інсталятора. Автозапуск і вихід — у меню значка.",
    how_title="3 кроки", how_sub="Дві хвилини, один раз.",
    step1t="Увімкни Local API", step1d="У застосунку Marstek: станція → шестерня справа вгорі → прокрути вниз → **Local API** увімкнено (порт 30000).",
    step2t="Завантаж", step2d="**MarstekTray.exe** — поклади в папку, де він житиме, наприклад «Документи».",
    step3t="Запусти", step3d="Програма знайде станцію і покаже заряд біля годинника. Windows SmartScreen? **Докладніше → Усе одно запустити** (у програми немає цифрового підпису).",
    guide_title="Як увімкнути Local API — крок за кроком", guide_sub="Намальовано за справжнім застосунком Marstek. Ті самі кроки є у вікні програми.",
    shots_title="Як це виглядає", shot1="Знайшла: заряд тепер біля годинника", shot2="Ще не знайшла: інструкція з картинками, шукає далі", shot3="Значок біля годинника: заряд у %",
    st_title="Які станції", st_sub="Станції Marstek з Local API — як у документі Marstek про Local API (Rev 3.1.2).",
    st_api="Local API", st_pv="Дані сонця (PV)", st_tested="Перевірено",
    st_note="Малюнки схематичні, не справжній вигляд. Інших пристроїв Marstek у цьому документі немає. Комп'ютер і станція мають бути в одній домашній мережі.",
    st_warn="У документі Marstek написано, що увімкнення Local API «може вимкнути деякі вбудовані функції пристрою, щоб уникнути конфлікту команд». Глянь, що це означає для твоєї моделі.",
    faq_title="Питання",
    q1="Windows пише «Windows захистила ваш ПК»", a1="Програма нова й без цифрового підпису, тому SmartScreen її ще не знає. Натисни **Докладніше → Усе одно запустити**. Код відкритий на GitHub, а в кожному релізі є SHA-256 і результат VirusTotal.",
    q2="«Станцію не знайдено»", a2="Найчастіше в застосунку Marstek вимкнено Local API. Ще перевір, що станція підключена до Wi-Fi **2,4 ГГц** того самого роутера, що й комп'ютер (не гостьового). Вікно шукає далі й покаже дані станції, щойно вона знайдеться.",
    q3="Можна ввести IP вручну?", a3="Так, як запасний варіант: **Ввести IP-адресу вручну** внизу вікна. IP є в застосунку Marstek: станція → шестерня → перший пункт «Налаштування Wi-Fi», під ним `IP: 192.168.…`.",
    q4="Програма щось змінює на станції?", a4="Ні. Вона тільки читає: `Marstek.GetDevice`, `ES.GetStatus`, `ES.GetMode`, `Bat.GetStatus`, `PV.GetStatus`. Усе інше заблоковано в коді ще до того, як пакет піде з комп'ютера.",
    q5="Як часто вона питає станцію?", a5="Раз на 2 хвилини. Можна вибрати 5, 10 або 30 хвилин. Частіше — лише після попередження і галочки «беру повну відповідальність» (див. плашку вгорі сторінки).",
    q6="Як прибрати?", a6="Права кнопка по значку → зніми **Запускати з Windows** → **Вийти**, потім видали `MarstekTray.exe`. Налаштування: `%APPDATA%\\MarstekTray`, журнал: `%LOCALAPPDATA%\\MarstekTray`.",
    q7="Це офіційна програма Marstek?", a7="Ні. Це безкоштовний аматорський проєкт, Marstek його не робив, не схвалював і не підтримує. Marstek — торгова марка свого власника.",
    foot_unoff="Неофіційна. Не пов'язана з Marstek.", foot_made="Зробили Kitivski і Claude", foot_license="Ліцензія MIT",
    lang_hint="Ця сторінка є українською", skip="Завантажити",
)
T["pl"] = dict(
    meta_title="Marstek Tray (nieoficjalny) — naładowanie stacji Marstek obok zegara Windows",
    meta_desc="Darmowy nieoficjalny program dla Windows do domowych stacji Marstek Venus: poziom naładowania w % obok zegara, sam znajduje stację przez Local API, tylko odczyt, bez chmury.",
    og_alt="Marstek Tray: poziom naładowania domowej stacji Marstek obok zegara Windows",
    nav_how="Jak to działa", nav_stations="Stacje", nav_faq="Pytania",
    warn_title="Przeczytaj najpierw: program pyta stację co 2 minuty",
    warn_text="Sprawdzone na własnej Venus A autora: bez przerwy między zapytaniami (0 s) stacja się zawieszała, co 2 minuty — działa bez problemów. Częściej można ustawić w programie tylko po ostrzeżeniu — poniżej 2 minut sam odpowiadasz za swoje urządzenie i za to, jak będzie działać. To osobiste doświadczenie z używania, a nie gwarancja. Program nieoficjalny — na własne ryzyko.",
    hero_title="Poziom naładowania stacji Marstek — tuż obok zegara Windows",
    hero_sub="Mały darmowy program. Uruchamiasz — i sam znajduje stację w sieci domowej, bez wpisywania IP. Tylko odczyt, bez chmury i konta.",
    dl_btn="Pobierz dla Windows", dl_meta="v{version} · {size} · Windows 10 / 11", src_btn="Kod źródłowy",
    dlc={"one": "pobranie", "few": "pobrania", "many": "pobrań", "other": "pobrania"},
    hero_note="Nieoficjalny · otwarty kod (MIT) · bez instalatora",
    f1t="Sam znajduje stację", f1d="Pyta sieć domową — bez wpisywania adresu IP. Jeśli nie znajdzie, okno pokaże instrukcję krok po kroku i będzie szukać dalej.",
    f2t="Naładowanie na pierwszy rzut oka", f2d="Procent w samej ikonie: zielony, żółty poniżej 50 %, czerwony, gdy mało. Sieć, gniazdo awaryjne i słońce — w menu.",
    f3t="Powiadomienia", f3d="„Praca na baterii”, gdy poziom zaczyna spadać, i „Niski poziom” poniżej 20 % (do wyboru 10 / 20 / 30 / 50 %).",
    f4t="Tylko odczyt", f4d="Pyta stację wyłącznie o stan (metody Get z Local API). Nigdy nie zmienia ustawień stacji.",
    f5t="Prywatnie", f5d="Rozmawia tylko z Twoją stacją w sieci domowej. Bez internetu, chmury, konta i telemetrii.",
    f6t="Startuje z Windows", f6d="Bez uprawnień administratora. Jeden mały exe, bez instalatora. Autostart i wyjście — w menu ikony.",
    how_title="3 kroki", how_sub="Dwie minuty, jeden raz.",
    step1t="Włącz Local API", step1d="W aplikacji Marstek: stacja → zębatka w prawym górnym rogu → przewiń w dół → **Local API** włączone (port 30000).",
    step2t="Pobierz", step2d="**MarstekTray.exe** — włóż do folderu, w którym zostanie, np. Dokumenty.",
    step3t="Uruchom", step3d="Program znajdzie stację i pokaże poziom naładowania obok zegara. Windows SmartScreen? **Więcej informacji → Uruchom mimo to** (program nie ma podpisu cyfrowego).",
    guide_title="Jak włączyć Local API — krok po kroku", guide_sub="Narysowane na podstawie prawdziwej aplikacji Marstek. Te same kroki są w oknie programu.",
    shots_title="Jak to wygląda", shot1="Znaleziono: poziom naładowania jest teraz obok zegara", shot2="Jeszcze nie znaleziono: instrukcja z obrazkami, szuka dalej", shot3="Ikona obok zegara: naładowanie w %",
    st_title="Które stacje", st_sub="Stacje Marstek z Local API, wymienione w dokumencie Marstek o Local API (Rev 3.1.2).",
    st_api="Local API", st_pv="Dane z paneli (PV)", st_tested="Sprawdzone",
    st_note="Rysunki są schematyczne, to nie prawdziwy wygląd. Innych urządzeń Marstek w tym dokumencie nie ma. Komputer i stacja muszą być w tej samej sieci domowej.",
    st_warn="Dokument Marstek mówi, że włączenie Local API „może wyłączyć niektóre wbudowane funkcje urządzenia, aby uniknąć konfliktu poleceń”. Sprawdź, co to oznacza dla Twojego modelu.",
    faq_title="Pytania",
    q1="Windows pisze „System Windows ochronił ten komputer”", a1="Program jest nowy i nie ma podpisu cyfrowego, więc SmartScreen jeszcze go nie zna. Kliknij **Więcej informacji → Uruchom mimo to**. Kod jest otwarty na GitHubie, a każde wydanie ma SHA-256 i wynik VirusTotal.",
    q2="„Nie znaleziono stacji”", a2="Najczęściej w aplikacji Marstek wyłączone jest Local API. Sprawdź też, czy stacja jest w Wi-Fi **2,4 GHz** tego samego routera co komputer (nie w sieci gościnnej). Okno szuka dalej i pokaże dane stacji, gdy tylko się znajdzie.",
    q3="Czy mogę wpisać IP ręcznie?", a3="Tak, w ostateczności: **Wpisz adres IP ręcznie** na dole okna. IP jest w aplikacji Marstek: stacja → zębatka → pierwsza pozycja, Wi-Fi, pokazuje `IP: 192.168.…`.",
    q4="Czy program coś zmienia w stacji?", a4="Nie. Tylko czyta: `Marstek.GetDevice`, `ES.GetStatus`, `ES.GetMode`, `Bat.GetStatus`, `PV.GetStatus`. Wszystko inne jest zablokowane w kodzie, zanim pakiet opuści komputer.",
    q5="Jak często pyta stację?", a5="Co 2 minuty. Możesz wybrać 5, 10 lub 30 minut. Częściej — tylko po ostrzeżeniu i zaznaczeniu „biorę pełną odpowiedzialność” (zobacz ramkę na górze strony).",
    q6="Jak go usunąć?", a6="Prawy przycisk na ikonie → odznacz **Uruchamiaj z Windows** → **Zakończ**, potem usuń `MarstekTray.exe`. Ustawienia: `%APPDATA%\\MarstekTray`, dziennik: `%LOCALAPPDATA%\\MarstekTray`.",
    q7="Czy to oficjalny program Marstek?", a7="Nie. To darmowy projekt hobbystyczny, którego Marstek nie stworzył, nie zatwierdził i nie wspiera. Marstek to znak towarowy jego właściciela.",
    foot_unoff="Nieoficjalny. Niezwiązany z Marstek.", foot_made="Zrobili Kitivski i Claude", foot_license="Licencja MIT",
    lang_hint="Ta strona jest też po polsku", skip="Pobierz",
)
T["de"] = dict(
    meta_title="Marstek Tray (inoffiziell) — Ladestand deines Marstek-Speichers neben der Windows-Uhr",
    meta_desc="Kostenlose inoffizielle Windows-App für Marstek-Venus-Heimspeicher: Ladestand in % neben der Uhr, findet die Station über die Local API selbst, nur lesend, ohne Cloud.",
    og_alt="Marstek Tray: Ladestand eines Marstek-Heimspeichers neben der Windows-Uhr",
    nav_how="So geht's", nav_stations="Stationen", nav_faq="Fragen",
    warn_title="Bitte zuerst lesen: Die Station wird alle 2 Minuten abgefragt",
    warn_text="Getestet an der eigenen Venus A des Autors: ohne Pause zwischen den Abfragen (0 s) hing die Station, alle 2 Minuten läuft sie ohne Probleme. Häufiger lässt es sich in der App nur nach einer Warnung einstellen — unter 2 Minuten bist du allein für dein Gerät verantwortlich und dafür, wie es läuft. Das ist persönliche Erfahrung aus der Nutzung, keine Garantie. Inoffizielle App — Nutzung auf eigenes Risiko.",
    hero_title="Der Ladestand deines Marstek-Speichers — direkt neben der Windows-Uhr",
    hero_sub="Eine kleine kostenlose App. Starten, und sie findet deine Station im Heimnetz selbst — ohne IP-Adresse. Nur lesend, keine Cloud, kein Konto.",
    dl_btn="Für Windows herunterladen", dl_meta="v{version} · {size} · Windows 10 / 11", src_btn="Quellcode",
    dlc={"one": "Download", "other": "Downloads"},
    hero_note="Inoffiziell · Open Source (MIT) · ohne Installation",
    f1t="Findet die Station selbst", f1d="Fragt dein Heimnetz — keine IP-Adresse nötig. Klappt es nicht, zeigt das Fenster eine Schritt-für-Schritt-Hilfe und sucht weiter.",
    f2t="Ladestand auf einen Blick", f2d="Die Prozentzahl direkt im Symbol: grün, gelb unter 50 %, rot bei wenig Ladung. Netz, Notstromsteckdose und Solar im Menü.",
    f3t="Benachrichtigungen", f3d="„Betrieb über Akku“, wenn der Ladestand sinkt, und „Niedriger Ladestand“ unter 20 % (10 / 20 / 30 / 50 % wählbar).",
    f4t="Nur lesend", f4d="Fragt die Station nur nach dem Status (Get-Methoden der Local API). Ändert nie eine Einstellung deiner Station.",
    f5t="Privat", f5d="Spricht nur mit deiner Station im Heimnetz. Kein Internet, keine Cloud, kein Konto, keine Telemetrie.",
    f6t="Startet mit Windows", f6d="Ohne Adminrechte. Eine kleine exe, keine Installation. Autostart aus oder Beenden im Symbolmenü.",
    how_title="3 Schritte", how_sub="Zwei Minuten, einmal.",
    step1t="Local API einschalten", step1d="In der Marstek-App: deine Station → Zahnrad oben rechts → nach unten scrollen → **Local API** an (Port 30000).",
    step2t="Herunterladen", step2d="**MarstekTray.exe** — in einen Ordner legen, in dem sie bleiben kann, z. B. Dokumente.",
    step3t="Starten", step3d="Sie findet die Station und zeigt den Ladestand neben der Uhr. Windows SmartScreen? **Weitere Informationen → Trotzdem ausführen** (die App ist nicht signiert).",
    guide_title="Local API einschalten — Schritt für Schritt", guide_sub="Nach der echten Marstek-App gezeichnet. Dieselben Schritte stehen im Fenster des Programms.",
    shots_title="So sieht es aus", shot1="Gefunden: Der Ladestand steht jetzt neben der Uhr", shot2="Noch nicht gefunden: Hilfe mit Bildern, sucht weiter", shot3="Das Symbol neben der Uhr: Ladestand in %",
    st_title="Welche Stationen", st_sub="Marstek-Stationen mit Local API, wie im Local-API-Dokument von Marstek aufgeführt (Rev 3.1.2).",
    st_api="Local API", st_pv="Solardaten (PV)", st_tested="Getestet",
    st_note="Die Zeichnungen sind schematisch, nicht das echte Aussehen. Andere Marstek-Geräte stehen nicht in dem Dokument. Computer und Station müssen im selben Heimnetz sein.",
    st_warn="Laut Marstek-Dokument kann das Einschalten der Local API „bestimmte eingebaute Funktionen des Geräts deaktivieren, um Befehlskonflikte zu vermeiden“. Prüfe, was das für dein Modell bedeutet.",
    faq_title="Fragen",
    q1="Windows meldet „Der Computer wurde durch Windows geschützt“", a1="Die App ist neu und nicht signiert, deshalb kennt SmartScreen sie noch nicht. Klick auf **Weitere Informationen → Trotzdem ausführen**. Der Quellcode ist offen auf GitHub, jede Version nennt SHA-256 und VirusTotal-Ergebnis.",
    q2="„Station nicht gefunden“", a2="Meist ist Local API in der Marstek-App aus. Prüfe auch, ob die Station im **2,4-GHz**-WLAN desselben Routers wie der Computer ist (nicht im Gastnetz). Das Fenster sucht weiter und zeigt die Daten der Station, sobald sie gefunden ist.",
    q3="Kann ich die IP-Adresse eingeben?", a3="Ja, als letzte Möglichkeit: **IP-Adresse von Hand eingeben** unten im Fenster. Die IP steht in der Marstek-App: Station → Zahnrad → erster Punkt, WLAN, zeigt `IP: 192.168.…`.",
    q4="Ändert die App etwas an meiner Station?", a4="Nein. Sie liest nur: `Marstek.GetDevice`, `ES.GetStatus`, `ES.GetMode`, `Bat.GetStatus`, `PV.GetStatus`. Alles andere ist im Code gesperrt, bevor ein Paket den Computer verlässt.",
    q5="Wie oft fragt sie die Station ab?", a5="Alle 2 Minuten. Wählbar sind auch 5, 10 oder 30 Minuten. Häufiger nur nach einer Warnung und „Ich übernehme die volle Verantwortung“ — siehe Hinweis oben auf der Seite.",
    q6="Wie entferne ich sie?", a6="Rechtsklick auf das Symbol → **Mit Windows starten** abhaken → **Beenden**, dann `MarstekTray.exe` löschen. Einstellungen: `%APPDATA%\\MarstekTray`, Log: `%LOCALAPPDATA%\\MarstekTray`.",
    q7="Ist das eine offizielle Marstek-App?", a7="Nein. Es ist ein kostenloses Hobbyprojekt, nicht von Marstek erstellt, empfohlen oder unterstützt. Marstek ist eine Marke ihres Inhabers.",
    foot_unoff="Inoffiziell. Nicht mit Marstek verbunden.", foot_made="Gemacht von Kitivski mit Claude", foot_license="MIT-Lizenz",
    lang_hint="Diese Seite gibt es auch auf Deutsch", skip="Herunterladen",
)

# ---- update (02.12): window in the Windows 11 style, the flyout and menu next to the clock, 10 icons, the bug report form ----
BUG_FORM = "https://forms.gle/iTHjGx9VbypUK4Lo8"
T["en"].update(
    shot_fly="Click the icon: the flyout next to the clock", shot_menu="Right click: a short menu", shot_icons="10 icons to choose from in Settings",
    shot_search="Finds the station by itself", shot_charge="Where the energy goes: grid, sun, backup socket", shot_ip="Not found? Enter the IP by hand",
    bug_link="Found a bug? Tell me in the form", st_draw="Drawings of the real stations, the same as in the program.")
T["uk"].update(
    shot_fly="Натиснеш на значок — віконце біля годинника", shot_menu="Правий клік — коротке меню", shot_icons="10 значків на вибір у «Налаштуваннях»",
    shot_search="Сама шукає станцію", shot_charge="Звідки йде енергія: мережа, сонце, розетка", shot_ip="Не знайшла — IP можна ввести вручну",
    bug_link="Знайшов помилку? Напиши у формі", st_draw="Рисунки справжніх станцій — такі самі, як у програмі.")
T["pl"].update(
    shot_fly="Kliknij ikonę: okienko przy zegarze", shot_menu="Prawy klik: krótkie menu", shot_icons="10 ikon do wyboru w Ustawieniach",
    shot_search="Sam znajduje stację", shot_charge="Skąd płynie energia: sieć, słońce, gniazdo", shot_ip="Nie znalazł? Wpisz IP ręcznie",
    bug_link="Znalazłeś błąd? Napisz w formularzu", st_draw="Rysunki prawdziwych stacji — takie same jak w programie.")
T["de"].update(
    shot_fly="Klick aufs Symbol: das Fenster neben der Uhr", shot_menu="Rechtsklick: ein kurzes Menü", shot_icons="10 Symbole zur Wahl in den Einstellungen",
    shot_search="Findet die Station selbst", shot_charge="Wohin die Energie fließt: Netz, Sonne, Steckdose", shot_ip="Nicht gefunden? IP von Hand eingeben",
    bug_link="Fehler gefunden? Schreib es ins Formular", st_draw="Zeichnungen der echten Stationen — die gleichen wie im Programm.")

# ---- updated build of 1.0.0 is released (02.12): features texts ----
T["en"].update(soon="An update is on its way: a new window, a flyout next to the clock, 10 icons. For now the button downloads the previous build.", soon_shots="Screens of the updated program (coming soon).", icon_names=["Classic", "Battery and number", "Column", "Big number", "Battery only", "Black glass", "Modules and number", "Station", "Station with number", "Ring"])
T["uk"].update(soon="Скоро оновлення: нове вікно, віконце біля годинника, 10 значків. Поки кнопка завантажує попередню збірку.", soon_shots="Кадри оновленої програми (скоро).", icon_names=["Класика", "Батарейка і цифра", "Стовпчик", "Велика цифра", "Лише батарейка", "Чорне скло", "Модулі і цифра", "Станція", "Станція з цифрою", "Кільце"])
T["pl"].update(soon="Wkrótce aktualizacja: nowe okno, okienko przy zegarze, 10 ikon. Na razie przycisk pobiera poprzednią wersję.", soon_shots="Zrzuty zaktualizowanego programu (wkrótce).", icon_names=["Klasyczna", "Bateria i liczba", "Słupek", "Duża liczba", "Sama bateria", "Czarne szkło", "Moduły i liczba", "Stacja", "Stacja z liczbą", "Pierścień"])
T["de"].update(soon="Ein Update ist unterwegs: ein neues Fenster, ein Fenster neben der Uhr, 10 Symbole. Der Knopf lädt vorerst den vorigen Build.", soon_shots="Bilder des aktualisierten Programms (bald).", icon_names=["Klassisch", "Batterie und Zahl", "Säule", "Große Zahl", "Nur Batterie", "Schwarzes Glas", "Module und Zahl", "Station", "Station mit Zahl", "Ring"])
T["en"].update(f2d="The percentage right next to the clock — choose one of 10 icons in Settings. Click the icon: grid, backup socket and solar power in a small flyout.", f6d="No admin rights. One small exe, no installer. On the first start it asks about autostart; later — in Settings. Exit — in the icon menu.")
T["uk"].update(f2d="Відсоток просто біля годинника — один з 10 значків на вибір у «Налаштуваннях». Натиснеш на значок — мережа, резервна розетка й сонце у віконці.", f6d="Без прав адміністратора. Один маленький exe, без інсталятора. При першому запуску спитає про автозапуск, потім — у «Налаштуваннях». Вихід — у меню значка.")
T["pl"].update(f2d="Procent tuż przy zegarze — jedna z 10 ikon do wyboru w Ustawieniach. Kliknij ikonę: sieć, gniazdo awaryjne i słońce w małym okienku.", f6d="Bez uprawnień administratora. Jeden mały exe, bez instalatora. Przy pierwszym uruchomieniu zapyta o autostart, potem — w Ustawieniach. Wyjście — w menu ikony.")
T["de"].update(f2d="Der Prozentwert direkt neben der Uhr — eines von 10 Symbolen zur Wahl in den Einstellungen. Ein Klick aufs Symbol: Netz, Notstromsteckdose und Sonne im kleinen Fenster.", f6d="Keine Adminrechte. Eine kleine exe, kein Installer. Beim ersten Start fragt es nach dem Autostart, später — in den Einstellungen. Beenden im Symbolmenü.")

# 03.12: ссылки GitHub в шапке (nfs-own-music/github-shapka, Claude)
T["en"].update(gh_code='Code', gh_code_t='Project code on GitHub', gh_me_t='Author on GitHub — kotovskivan')
T["uk"].update(gh_code='Код', gh_code_t='Код проєкту на GitHub', gh_me_t='Автор на GitHub — kotovskivan')
T["pl"].update(gh_code='Kod', gh_code_t='Kod projektu na GitHubie', gh_me_t='Autor na GitHubie — kotovskivan')
T["de"].update(gh_code='Code', gh_code_t='Projektcode auf GitHub', gh_me_t='Autor auf GitHub — kotovskivan')
