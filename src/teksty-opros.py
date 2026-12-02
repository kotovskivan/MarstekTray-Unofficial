# Poll interval texts (4 languages: en uk pl de), merged into teksty-okna.py's T before writing Lang.cs.
# Vanya 02.12: default every 2 minutes; less than 2 minutes only after a warning, at the user's own risk (tested on Vanya's own Venus A: 0 s hung it).
X = {}
X["en"] = dict(w_poll_menu="Update every", w_poll_min="{0} min", w_poll_sec="{0} s", w_poll_rec="(recommended)", w_poll_more="More often — at your own risk…",
    w_risk_title="Ask the station more often than every 2 minutes?",
    w_risk_text="Asking the station too often can hang its board. Tested on the author's own Venus A: with no pause between requests (0 s) the station hung; once every 2 minutes works without any problems. This is personal experience of using it, nothing more — not a guarantee.",
    w_risk_resp="If you set less than 2 minutes, you alone are responsible for your device and for how it works.",
    w_risk_accept="I understand and take full responsibility", w_risk_set="Set", w_risk_back="Keep every 2 minutes",
    w_risk_done="Done: the station is now asked every {0}.",
    w_pollfact="Asks the station once every 2 minutes (you can change it in the icon menu; more often only at your own risk).")
X["uk"] = dict(w_poll_menu="Оновлювати кожні", w_poll_min="{0} хв", w_poll_sec="{0} с", w_poll_rec="(рекомендовано)", w_poll_more="Частіше — на свій ризик…",
    w_risk_title="Питати станцію частіше, ніж раз на 2 хвилини?",
    w_risk_text="Занадто часті запити можуть повісити плату станції. Перевірено на власній Venus A автора: без паузи між запитами (0 с) станція зависала, раз на 2 хвилини — працює без жодних проблем. Це особистий досвід використання, не більше, і не гарантія.",
    w_risk_resp="Якщо ставиш менше 2 хвилин — за свій пристрій і за те, як він працюватиме, відповідаєш сам.",
    w_risk_accept="Розумію і беру повну відповідальність на себе", w_risk_set="Встановити", w_risk_back="Залишити раз на 2 хвилини",
    w_risk_done="Готово: тепер станцію питає кожні {0}.",
    w_pollfact="Питає станцію раз на 2 хвилини (змінити можна в меню значка; частіше — лише на свій ризик).")
X["pl"] = dict(w_poll_menu="Odświeżaj co", w_poll_min="{0} min", w_poll_sec="{0} s", w_poll_rec="(zalecane)", w_poll_more="Częściej — na własne ryzyko…",
    w_risk_title="Pytać stację częściej niż co 2 minuty?",
    w_risk_text="Zbyt częste zapytania mogą zawiesić płytę stacji. Sprawdzone na własnej Venus A autora: bez przerwy między zapytaniami (0 s) stacja się zawieszała, co 2 minuty — działa bez żadnych problemów. To osobiste doświadczenie z używania, nic więcej, a nie gwarancja.",
    w_risk_resp="Jeśli ustawisz mniej niż 2 minuty, sam odpowiadasz za swoje urządzenie i za to, jak będzie działać.",
    w_risk_accept="Rozumiem i biorę pełną odpowiedzialność", w_risk_set="Ustaw", w_risk_back="Zostaw co 2 minuty",
    w_risk_done="Gotowe: stacja jest teraz pytana co {0}.",
    w_pollfact="Pyta stację co 2 minuty (zmienisz to w menu ikony; częściej — tylko na własne ryzyko).")
X["de"] = dict(w_poll_menu="Aktualisieren alle", w_poll_min="{0} Min.", w_poll_sec="{0} s", w_poll_rec="(empfohlen)", w_poll_more="Häufiger – auf eigenes Risiko…",
    w_risk_title="Die Station öfter als alle 2 Minuten abfragen?",
    w_risk_text="Zu häufige Abfragen können die Platine der Station aufhängen. Getestet an der eigenen Venus A des Autors: ohne Pause zwischen den Abfragen (0 s) hing die Station, alle 2 Minuten läuft sie ohne Probleme. Das ist persönliche Erfahrung aus der Nutzung, nicht mehr – und keine Garantie.",
    w_risk_resp="Wenn du weniger als 2 Minuten einstellst, bist du allein für dein Gerät verantwortlich und dafür, wie es läuft.",
    w_risk_accept="Ich verstehe das und übernehme die volle Verantwortung", w_risk_set="Einstellen", w_risk_back="Bei 2 Minuten bleiben",
    w_risk_done="Fertig: Die Station wird jetzt alle {0} abgefragt.",
    w_pollfact="Fragt die Station alle 2 Minuten ab (änderbar im Symbolmenü; häufiger nur auf eigenes Risiko).")

# the program window (dashboard)
X["en"].update(w_open="Open", w_d_cap="capacity {0} kWh", w_d_left="{0} kWh left", w_d_bat="Battery", w_d_mode="Work mode", w_d_status="Status",
    w_d_updated="Updated", w_d_every="asked every {0}", w_d_refresh="Refresh", w_d_online="online", w_d_idle="standby", w_d_other="Another station / enter IP")
X["uk"].update(w_open="Відкрити", w_d_cap="ємність {0} кВт·год", w_d_left="лишилось {0} кВт·год", w_d_bat="Акумулятор", w_d_mode="Режим роботи", w_d_status="Стан",
    w_d_updated="Оновлено", w_d_every="питає кожні {0}", w_d_refresh="Оновити", w_d_online="на зв'язку", w_d_idle="очікування", w_d_other="Інша станція / ввести IP")
X["pl"].update(w_open="Otwórz", w_d_cap="pojemność {0} kWh", w_d_left="zostało {0} kWh", w_d_bat="Akumulator", w_d_mode="Tryb pracy", w_d_status="Stan",
    w_d_updated="Aktualizacja", w_d_every="pyta co {0}", w_d_refresh="Odśwież", w_d_online="online", w_d_idle="czuwanie", w_d_other="Inna stacja / wpisz IP")
X["de"].update(w_open="Öffnen", w_d_cap="Kapazität {0} kWh", w_d_left="noch {0} kWh", w_d_bat="Akku", w_d_mode="Betriebsmodus", w_d_status="Status",
    w_d_updated="Aktualisiert", w_d_every="Abfrage alle {0}", w_d_refresh="Aktualisieren", w_d_online="online", w_d_idle="Bereitschaft", w_d_other="Andere Station / IP eingeben")
