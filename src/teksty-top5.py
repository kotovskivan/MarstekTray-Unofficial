# Тексты «топ-5 из разбора HACS» (4 языка: en uk pl de): температура, прошивка, счетчики, PV по входам, «майже порожня», помощь при пропаже станции.
# Вливаются в T из teksty-okna.py перед записью Lang.cs. Все ключи w_t5_*.
F = {}
F["en"] = dict(
    w_t5_temp="Battery", w_t5_fw="Firmware", w_t5_kwh="kWh", w_t5_c="°C",
    w_t5_grid_in="From the grid, total", w_t5_grid_out="To the grid, total", w_t5_pv_total="Solar, total", w_t5_load_total="Backup outlet, total",
    w_t5_empty_soon="almost empty",
    w_t5_lost_t="The station does not answer",
    w_t5_lost_1="A short silence of about 10 s, roughly every half hour, is normal: when the station cannot reach the Marstek cloud, it restarts its Wi-Fi module.",
    w_t5_lost_2="If it lasts longer: in the Marstek app open the station → ⚙ → Settings and check that Local API is still on (port 30000). Firmware below 150 (Venus C / E 2.0 — below 156) can switch Local API off by itself and reset settings — update the firmware in the Marstek app.",
    w_t5_lost_3="The program also tries asking from port 30000 by itself: some firmwares answer only there.",
    w_t5_fw_old="Old firmware ({0}): it can switch Local API off by itself. Update the firmware in the Marstek app.",
    w_t5_help_t="The station was found before and is gone now?",
    w_t5_ct="On Venus C and Venus E 2.0 the Local API and the CT meter share one Wi-Fi channel: asking more often than every 2 minutes breaks the Auto mode. So for this station the program asks every 2 minutes or less often.",
)
F["uk"] = dict(
    w_t5_temp="Батарея", w_t5_fw="Прошивка", w_t5_kwh="кВт·год", w_t5_c="°C",
    w_t5_grid_in="З мережі, всього", w_t5_grid_out="У мережу, всього", w_t5_pv_total="Сонце, всього", w_t5_load_total="Резервна розетка, всього",
    w_t5_empty_soon="майже порожня",
    w_t5_lost_t="Станція не відповідає",
    w_t5_lost_1="Коротка тиша, секунд 10 приблизно раз на пів години, — це нормально: коли станція не достукується до хмари Marstek, вона перезапускає свій Wi-Fi-модуль.",
    w_t5_lost_2="Якщо довше: у застосунку Marstek відкрий станцію → ⚙ → «Налаштування» і перевір, що Local API досі увімкнено (порт 30000). Прошивки нижче 150 (Venus C / E 2.0 — нижче 156) можуть самі вимикати Local API і скидати налаштування — онови прошивку в застосунку Marstek.",
    w_t5_lost_3="Програма сама пробує спитати ще й з порту 30000: деякі прошивки відповідають тільки туди.",
    w_t5_fw_old="Стара прошивка ({0}): може сама вимикати Local API. Онови прошивку в застосунку Marstek.",
    w_t5_help_t="Станція раніше знаходилась, а тепер пропала?",
    w_t5_ct="У Venus C і Venus E 2.0 Local API і лічильник CT ділять один канал Wi-Fi: частіше ніж раз на 2 хвилини — і ламається режим Auto. Тому для цієї станції програма питає раз на 2 хвилини або рідше.",
)
F["pl"] = dict(
    w_t5_temp="Bateria", w_t5_fw="Oprogramowanie", w_t5_kwh="kWh", w_t5_c="°C",
    w_t5_grid_in="Z sieci, łącznie", w_t5_grid_out="Do sieci, łącznie", w_t5_pv_total="Słońce, łącznie", w_t5_load_total="Gniazdo zapasowe, łącznie",
    w_t5_empty_soon="prawie pusta",
    w_t5_lost_t="Stacja nie odpowiada",
    w_t5_lost_1="Krótka cisza, około 10 s mniej więcej co pół godziny, to norma: gdy stacja nie może połączyć się z chmurą Marstek, restartuje swój moduł Wi-Fi.",
    w_t5_lost_2="Jeśli trwa dłużej: w aplikacji Marstek otwórz stację → ⚙ → Ustawienia i sprawdź, czy Local API jest nadal włączone (port 30000). Oprogramowanie poniżej 150 (Venus C / E 2.0 — poniżej 156) potrafi samo wyłączyć Local API i zresetować ustawienia — zaktualizuj oprogramowanie w aplikacji Marstek.",
    w_t5_lost_3="Program sam próbuje też pytać z portu 30000: niektóre wersje oprogramowania odpowiadają tylko tam.",
    w_t5_fw_old="Stare oprogramowanie ({0}): może samo wyłączać Local API. Zaktualizuj je w aplikacji Marstek.",
    w_t5_help_t="Stacja była już znaleziona, a teraz zniknęła?",
    w_t5_ct="W Venus C i Venus E 2.0 Local API i licznik CT dzielą jeden kanał Wi-Fi: pytanie częściej niż co 2 minuty psuje tryb Auto. Dlatego dla tej stacji program pyta co 2 minuty lub rzadziej.",
)
F["de"] = dict(
    w_t5_temp="Akku", w_t5_fw="Firmware", w_t5_kwh="kWh", w_t5_c="°C",
    w_t5_grid_in="Aus dem Netz, gesamt", w_t5_grid_out="Ins Netz, gesamt", w_t5_pv_total="Solar, gesamt", w_t5_load_total="Notstromsteckdose, gesamt",
    w_t5_empty_soon="fast leer",
    w_t5_lost_t="Die Station antwortet nicht",
    w_t5_lost_1="Eine kurze Pause von etwa 10 s, ungefähr jede halbe Stunde, ist normal: Erreicht die Station die Marstek-Cloud nicht, startet sie ihr WLAN-Modul neu.",
    w_t5_lost_2="Dauert es länger: in der Marstek-App die Station → ⚙ → Einstellungen öffnen und prüfen, ob Local API noch an ist (Port 30000). Firmware unter 150 (Venus C / E 2.0 — unter 156) kann Local API selbst abschalten und Einstellungen zurücksetzen — Firmware in der Marstek-App aktualisieren.",
    w_t5_lost_3="Das Programm versucht es selbst auch von Port 30000 aus: manche Firmwares antworten nur dorthin.",
    w_t5_fw_old="Alte Firmware ({0}): Sie kann Local API selbst abschalten. Aktualisiere die Firmware in der Marstek-App.",
    w_t5_help_t="Die Station wurde schon gefunden und ist jetzt weg?",
    w_t5_ct="Bei Venus C und Venus E 2.0 teilen sich Local API und der CT-Zähler einen WLAN-Kanal: häufiger als alle 2 Minuten fragen stört den Auto-Modus. Deshalb fragt das Programm diese Station alle 2 Minuten oder seltener.",
)
