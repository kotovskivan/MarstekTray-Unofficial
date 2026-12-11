# Marstek Tray site (GitHub Pages): python -I -X utf8 site/sobrat.py  ->  site/gotovo/ (= gh-pages branch)
# Pages: / (Ukrainian, main), /en/, /pl/, /de/; old /uk/ -> redirect to /. Texts: site/teksty.py + the program's guide texts from src/Lang.cs.
# Static files: site/static/ (Google verification file, IndexNow key, icons, og.png, screenshots).
import datetime, html, json, os, re, shutil, sys
HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
OUT = os.environ.get("SITE_OUT") or os.path.join(HERE, "gotovo")   # SITE_OUT: preview folder (gotovo/ = gh-pages, only at release)
BASE = "https://kotovskivan.github.io/MarstekTray-Unofficial/"
REPO = "https://github.com/kotovskivan/MarstekTray-Unofficial"
DL = REPO + "/releases/latest/download/MarstekTray.exe"
DL_API = REPO.replace("github.com/", "api.github.com/repos/") + "/releases"
VERSION = "1.0.0"   # the download (releases/latest), updated build 02.12
EXE = os.path.join(ROOT, "..", "..", "relizy", VERSION, "MarstekTray.exe")
SIZE_B = os.path.getsize(EXE) if os.path.exists(EXE) else 203264
LANGS = ["uk", "en", "pl", "de"]
HOME = "uk"  # language of the site root (Vanya 02.12: main site in Ukrainian)
LNAME = {"en": "English", "uk": "Українська", "pl": "Polski", "de": "Deutsch"}
LSHORT = {"en": "EN", "uk": "UA", "pl": "PL", "de": "DE"}
OGLOC = {"en": "en_US", "uk": "uk_UA", "pl": "pl_PL", "de": "de_DE"}

ns = {}
exec(open(os.path.join(HERE, "teksty.py"), encoding="utf-8").read(), ns)
fn = {}   # "Everything it does": one block per feature with real window screenshots (04.12)
exec(open(os.path.join(HERE, "funkcii.py"), encoding="utf-8").read(), fn)
FN, SEC = fn["FN"], fn["SEC"]
rv = {}   # «Відгуки» (04.12): texts; backend — worker/ (Cloudflare Worker + D1), Turnstile, premoderation
exec(open(os.path.join(HERE, "otzyvy.py"), encoding="utf-8").read(), rv)
RV = rv["RV"]
# reviews API (the Worker) and the Turnstile site key (public by design). Preview: RV_API=http://127.0.0.1:8787 RV_SITEKEY=1x00000000000000000000BB
RV_API = os.environ.get("RV_API", "https://marstek-reviews.kotovskivan.workers.dev")
RV_SITEKEY = os.environ.get("RV_SITEKEY", "0x4AAAAAAGfapoivdHxiJwxa")   # Turnstile widget "Marstek Tray reviews": invisible, kotovskivan.github.io
RV_JS = open(os.path.join(HERE, "otzyvy.js"), encoding="utf-8").read()
DLC_JS = open(os.path.join(HERE, "skachivaniya.js"), encoding="utf-8").read()
STAR = '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M12 2.6l2.85 6.05 6.65.82-4.9 4.58 1.27 6.58L12 17.37l-5.87 3.26 1.27-6.58L2.5 9.47l6.65-.82z"/></svg>'
T = ns["T"]
BUG_FORM = ns["BUG_FORM"]
# guide texts of the program (same steps as in its window)
lang_cs = open(os.path.join(ROOT, "src", "Lang.cs"), encoding="utf-8").read()
for c in LANGS:
    m = re.search(r'const string ' + c.upper() + r' = @"\n(.*?)\n";', lang_cs, re.S)
    for line in m.group(1).split("\n"):
        if "=" in line:
            k, v = line.split("=", 1)
            k = k.strip()
            if re.match(r"^(s[1-6][td]|w_where[123]|grid|backup|solar|w_d_bat|w_d_mode|w_d_updated)$", k):
                T[c].setdefault(k, v.strip().replace('""', '"'))
for c in LANGS:
    miss = [k for k in T["en"] if k not in T[c]]
    assert not miss, (c, miss)

# step schemes: the same drawing code as in the program window (web/index.html)
# step schemes and station drawings: copies of the program window's code, kept in site/ (ill.js, stancii.js)
ILL_JS = open(os.path.join(HERE, "ill.js"), encoding="utf-8").read()
FOTO_JS = open(os.path.join(HERE, "stancii.js"), encoding="utf-8").read()
ST_KEYS = {"c": "venus-c-e", "e": "venus-c-e", "a": "venus-a", "d": "venus-d", "m": "venus-e-mini"}


def size_text(lang):
    kb = round(SIZE_B / 1024)
    return ("%d KB" % kb) if lang == "en" else ("%d KB" % kb)


def md(s):
    """**bold**, `code` -> HTML (text is escaped first)"""
    s = html.escape(s, quote=False)
    s = re.sub(r"\*\*(.+?)\*\*", r"<b>\1</b>", s)
    s = re.sub(r"`(.+?)`", r"<code>\1</code>", s)
    return s


def app_h(s):
    """program texts: <b>, <code> allowed"""
    s = html.escape(s, quote=False)
    return s.replace("&lt;b&gt;", "<b>").replace("&lt;/b&gt;", "</b>").replace("&lt;code&gt;", "<code>").replace("&lt;/code&gt;", "</code>")


def url(lang):
    return BASE if lang == HOME else BASE + lang + "/"


# schematic station drawings (not the real look)
def station_svg(kind):
    A = "var(--accent)"
    body = {
        "e": '<rect x="34" y="18" width="52" height="96" rx="9" fill="var(--surface2)" stroke="var(--faint)" stroke-width="2"/><rect x="44" y="30" width="32" height="5" rx="2.5" fill="var(--faint)"/><circle cx="60" cy="98" r="4" fill="' + A + '"/>',
        "c": '<rect x="30" y="34" width="60" height="78" rx="9" fill="var(--surface2)" stroke="var(--faint)" stroke-width="2"/><path d="M42 34v-8h36v8" stroke="var(--faint)" stroke-width="2" fill="none"/><rect x="44" y="62" width="32" height="22" rx="5" fill="none" stroke="var(--faint)" stroke-width="2"/><path d="M55 70v5M65 70v5" stroke="var(--faint)" stroke-width="2" stroke-linecap="round"/><circle cx="60" cy="100" r="4" fill="' + A + '"/>',
        "a": '<rect x="28" y="16" width="64" height="34" rx="7" fill="var(--surface2)" stroke="var(--faint)" stroke-width="2"/><rect x="28" y="54" width="64" height="28" rx="6" fill="var(--surface2)" stroke="var(--faint)" stroke-width="2"/><rect x="28" y="86" width="64" height="28" rx="6" fill="var(--surface2)" stroke="var(--faint)" stroke-width="2"/><rect x="38" y="26" width="26" height="4" rx="2" fill="var(--faint)"/><circle cx="80" cy="33" r="4" fill="' + A + '"/>',
        "d": '<rect x="20" y="30" width="80" height="80" rx="9" fill="var(--surface2)" stroke="var(--faint)" stroke-width="2"/><rect x="32" y="44" width="40" height="5" rx="2.5" fill="var(--faint)"/><circle cx="84" cy="46" r="4" fill="' + A + '"/><path d="M34 92h10M50 92h10M66 92h10M82 92h6" stroke="var(--faint)" stroke-width="3" stroke-linecap="round"/>',
        "m": '<rect x="38" y="46" width="44" height="66" rx="8" fill="var(--surface2)" stroke="var(--faint)" stroke-width="2"/><rect x="46" y="56" width="22" height="4" rx="2" fill="var(--faint)"/><circle cx="60" cy="98" r="3.5" fill="' + A + '"/>',
    }[kind]
    return '<svg viewBox="0 0 120 124" aria-hidden="true">' + body + '</svg>'


SUN = '<svg viewBox="0 0 24 24" fill="none"><circle cx="12" cy="12" r="4" stroke="currentColor" stroke-width="1.6"/><path d="M12 2.5v2.2M12 19.3v2.2M2.5 12h2.2M19.3 12h2.2M5.3 5.3l1.6 1.6M17.1 17.1l1.6 1.6M5.3 18.7l1.6-1.6M17.1 6.9l1.6-1.6" stroke="currentColor" stroke-width="1.6" stroke-linecap="round"/></svg>'
STATIONS = [("Venus C", "c", False, False), ("Venus E", "e", False, False), ("Venus A", "a", True, True), ("Venus D", "d", True, False), ("Venus E mini", "m", False, False)]

FEAT_IC = [
    '<svg viewBox="0 0 24 24" fill="none"><circle cx="11" cy="11" r="6.5" stroke="currentColor" stroke-width="1.6"/><path d="M16 16l4.5 4.5" stroke="currentColor" stroke-width="1.6" stroke-linecap="round"/></svg>',
    '<svg viewBox="0 0 24 24" fill="none"><rect x="7" y="4" width="10" height="17" rx="2.5" stroke="currentColor" stroke-width="1.6"/><rect x="9.5" y="11" width="5" height="7.5" rx="1" fill="currentColor"/><path d="M10 2.5h4" stroke="currentColor" stroke-width="1.6" stroke-linecap="round"/></svg>',
    '<svg viewBox="0 0 24 24" fill="none"><path d="M6 16V11a6 6 0 1112 0v5l1.5 2h-15z" stroke="currentColor" stroke-width="1.6" stroke-linejoin="round"/><path d="M10 20.5h4" stroke="currentColor" stroke-width="1.6" stroke-linecap="round"/></svg>',
    '<svg viewBox="0 0 24 24" fill="none"><path d="M2.5 12S6 5.5 12 5.5 21.5 12 21.5 12 18 18.5 12 18.5 2.5 12 2.5 12z" stroke="currentColor" stroke-width="1.6"/><circle cx="12" cy="12" r="3" fill="currentColor"/></svg>',
    '<svg viewBox="0 0 24 24" fill="none"><path d="M3.5 11L12 4l8.5 7v8.5a1 1 0 01-1 1h-15a1 1 0 01-1-1z" stroke="currentColor" stroke-width="1.6" stroke-linejoin="round"/></svg>',
    '<svg viewBox="0 0 24 24" fill="none"><rect x="3" y="4" width="18" height="13" rx="2" stroke="currentColor" stroke-width="1.6"/><path d="M8 20.5h8M12 17v3.5" stroke="currentColor" stroke-width="1.6" stroke-linecap="round"/></svg>',
]
WARN_IC = '<svg viewBox="0 0 20 20" fill="none"><path d="M10 2.5l8 14H2z" stroke="var(--warn)" stroke-width="1.6" stroke-linejoin="round"/><path d="M10 8v4M10 14.3v.2" stroke="var(--warn)" stroke-width="1.8" stroke-linecap="round"/></svg>'
LOGO = '<svg viewBox="0 0 24 24" fill="none"><rect x="6" y="4" width="12" height="18" rx="3" fill="#262b33"/><rect x="9.5" y="1.6" width="5" height="3" rx="1" fill="#262b33"/><rect x="8" y="10" width="8" height="10" rx="1.6" fill="#2fbf5b"/><path d="M12.8 11.2l-2.6 4h2l-.8 3.6 2.8-4.4h-2z" fill="#fff"/></svg>'

CSS = open(os.path.join(HERE, "stil.css"), encoding="utf-8").read()


def page(lang):
    t = T[lang]
    pre = "" if lang == HOME else "../"
    alt = "\n".join('<link rel="alternate" hreflang="%s" href="%s">' % (c, url(c)) for c in LANGS) + '\n<link rel="alternate" hreflang="x-default" href="%s">' % url("en")
    langs = "".join('<a href="%s"%s hreflang="%s" lang="%s">%s</a>' % (pre + ("" if c == "en" else c + "/") if True else "", ' class="on" aria-current="true"' if c == lang else "", c, c, LSHORT[c]) for c in LANGS)
    langs = ""
    for c in LANGS:
        href = (pre if lang != HOME else "") + ("" if c == HOME else c + "/")
        if href == "":
            href = "./"
        langs += '<a href="%s" hreflang="%s" lang="%s"%s>%s</a>' % (href, c, c, ' class="on" aria-current="true"' if c == lang else "", LSHORT[c])
    feats = "".join('<div class="feat">%s<b>%s</b><p>%s</p></div>' % (FEAT_IC[i], html.escape(t["f%dt" % (i + 1)]), md(t["f%dd" % (i + 1)])) for i in range(6))
    steps3 = "".join('<li><span class="n">%d</span><b>%s</b><p>%s</p></li>' % (i + 1, html.escape(t["step%dt" % (i + 1)]), md(t["step%dd" % (i + 1)])) for i in range(3))
    guide = "".join('<li class="gs"><div class="num">%d</div><div><b>%s</b><span>%s</span></div><svg class="ill" viewBox="0 0 118 150" data-ill="%d"></svg></li>' % (i, html.escape(t["s%dt" % i]), app_h(t["s%dd" % i]), i) for i in range(1, 7))
    where = "".join("<li>%s</li>" % app_h(t["w_where%d" % i]) for i in (1, 2))
    cards = ""
    for name, kind, pv, tested in STATIONS:
        tags = '<span class="tag ok">✓ %s</span>' % html.escape(t["st_api"])
        if pv:
            tags += '<span class="tag">%s %s</span>' % (SUN, html.escape(t["st_pv"]))
        if tested:
            tags += '<span class="tag tested">✓ %s</span>' % html.escape(t["st_tested"])
        cards += '<div class="st"><div class="pic" data-st="%s"></div><b>%s</b><div class="tags">%s</div></div>' % (ST_KEYS[kind], name, tags)
    icons = "".join('<div class="ic"><span class="chip"><img src="%s" width="48" height="48" alt="" loading="lazy"></span><span>%s</span></div>' % (pre + "img/znachok-" + k + ".png", html.escape(n))
                    for k, n in zip(["classic", "side", "column", "digits", "battery", "glass", "modules", "stack", "stacknum", "ring"], t["icon_names"]))
    faq = "".join('<details><summary>%s</summary><p>%s</p></details>' % (html.escape(t["q%d" % i]), md(t["a%d" % i])) for i in range(1, 8))
    ld = {"@context": "https://schema.org", "@type": "SoftwareApplication", "name": "Marstek Tray (unofficial)", "operatingSystem": "Windows 10, Windows 11",
          "applicationCategory": "UtilitiesApplication", "softwareVersion": VERSION, "fileSize": "%dKB" % round(SIZE_B / 1024), "downloadUrl": DL,
          "url": url(lang), "inLanguage": lang, "license": "https://opensource.org/licenses/MIT", "description": t["meta_desc"],
          "image": BASE + "og.png", "offers": {"@type": "Offer", "price": "0", "priceCurrency": "EUR"}}
    img = lambda n: pre + "img/" + n
    sec = SEC[lang]
    rv_t = RV[lang]
    picks = "".join('<input type="radio" name="stars" value="%d" id="rv-s%d"><label for="rv-s%d" title="%s">%s<span class="vh">%s</span></label>' % (i, i, i, html.escape(rv_t["star_n"][i - 1]), STAR, html.escape(rv_t["star_n"][i - 1])) for i in range(1, 6))
    bars = "".join('<li><span>%d</span><i><b data-bar="%d"></b></i><em data-n="%d">0</em></li>' % (i, i, i) for i in range(5, 0, -1))
    stars5 = '<span class="stars" aria-hidden="true">' + STAR * 5 + '<span class="on" style="width:0%">' + STAR * 5 + '</span></span>'
    rv_cfg = {k: rv_t[k] for k in ("none", "none2", "count", "of5", "star_n", "sending", "send", "again", "ok_new", "ok_rep", "e_stars", "e_text", "e_captcha", "e_rate", "e_net", "anon", "load_err", "first", "nav", "opt", "req", "e_name")}
    rv_cfg.update(lang=lang, api=RV_API, sitekey=RV_SITEKEY, short=LSHORT)
    reviews = f"""<section id="reviews" class="block">
  <h2>{html.escape(rv_t["t"])}</h2><p class="sub">{html.escape(rv_t["sub"])}</p>
  <div class="rvg">
    <div class="card rvs" aria-live="polite">
      <div class="rvbig"><span class="rvavg">—</span><span class="rvof">{html.escape(rv_t["of5"])}</span></div>
      {stars5}
      <p class="rvcnt empty"><b>{html.escape(rv_t["none"])}</b>{html.escape(rv_t["none2"])}</p>
      <ol class="rvbars">{bars}</ol>
    </div>
    <form class="card rvf" novalidate>
      <h3>{html.escape(rv_t["form_t"])}</h3>
      <fieldset class="rvpick" data-show="0"><legend>{html.escape(rv_t["stars_l"])}</legend>{picks}</fieldset>
      <label class="rvl"><span>{html.escape(rv_t["text_l"])} <span class="opt">· {html.escape(rv_t["opt"])}</span></span><textarea name="text" maxlength="1000" rows="4" placeholder="{html.escape(rv_t["text_ph"])}"></textarea></label>
      <label class="rvl"><span>{html.escape(rv_t["name_l"])} <span class="opt rvnopt">· {html.escape(rv_t["opt"])}</span></span><input type="text" name="name" maxlength="40" autocomplete="nickname" placeholder="{html.escape(rv_t["name_ph"])}"></label>
      <input class="rvhp" type="text" name="website" tabindex="-1" autocomplete="off" aria-hidden="true">
      <p class="rvagain" hidden>{html.escape(rv_t["again"])}</p>
      <div id="rv-ts"></div>
      <div class="rvrow"><button class="btn primary" type="submit">{html.escape(rv_t["send"])}</button><p class="rvmsg" role="status"></p></div>
      <p class="rvfine">{html.escape(rv_t["fine"])}</p>
    </form>
  </div>
  <div class="rvlist"></div>
  <div class="rvmw" hidden><button class="btn rvmore" type="button">{html.escape(rv_t["more"])}</button></div>
</section>"""
    def shot_src(n):   # "@name" = an older real screenshot "<lang>-<name>.png"; otherwise f-<name>-<lang>.webp (window 979x622 at 150 %)
        return img(lang + "-" + n[1:] + ".png") if n.startswith("@") else img("f-%s-%s.webp" % (n, lang))
    def shot_wh(n):
        return {"@vsplyvashka": (1008, 628), "@menyu": (648, 511), "@poshuk": (1200, 785), "@ip": (1200, 785)}.get(n, (1469, 933))
    fblocks = ""
    for i, (key, shots, tx) in enumerate(FN):
        title, text, wh = tx[lang]
        figs = ""
        for j, n in enumerate(shots):
            w, h = shot_wh(n)
            cls = "pop" if n in ("@vsplyvashka", "@menyu") else ""
            figs += '<img class="%s%s" src="%s" width="%d" height="%d" loading="lazy" alt="%s">' % ("big " if j == 0 else "sm ", cls, shot_src(n), w, h, html.escape(title))
        fblocks += ('<article class="fn%s" id="f-%s"><div class="fs n%d">%s</div><div class="ft"><h3>%s</h3><p>%s</p>'
                    '<p class="wh"><svg viewBox="0 0 20 20" aria-hidden="true"><path d="M10 6.6a3.4 3.4 0 1 0 0 6.8 3.4 3.4 0 0 0 0-6.8z" fill="none" stroke="currentColor" stroke-width="1.5"/><path d="M8.6 2.5h2.8l.5 2.1 1.6.9 2-.7 1.4 2.4-1.6 1.5v1.8l1.6 1.5-1.4 2.4-2-.7-1.6.9-.5 2.1H8.6l-.5-2.1-1.6-.9-2 .7-1.4-2.4 1.6-1.5V8.7L3.1 7.2l1.4-2.4 2 .7 1.6-.9z" fill="none" stroke="currentColor" stroke-width="1.3" stroke-linejoin="round"/></svg>'
                    '<span><b>%s:</b> %s</span></p></div></article>') % (" rev" if i % 2 else "", key, len(shots), figs, html.escape(title), md(text), html.escape(sec["where"]), md(wh))
    also = "".join("<li>%s</li>" % md(x) for x in sec["also"])
    dl_meta = t["dl_meta"].replace("{version}", VERSION).replace("{size}", size_text(lang))
    return f"""<!doctype html>
<html lang="{lang}">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>{html.escape(t["meta_title"])}</title>
<meta name="description" content="{html.escape(t["meta_desc"])}">
<link rel="canonical" href="{url(lang)}">
{alt}
<meta property="og:type" content="website">
<meta property="og:site_name" content="Marstek Tray (unofficial)">
<meta property="og:title" content="{html.escape(t["meta_title"])}">
<meta property="og:description" content="{html.escape(t["meta_desc"])}">
<meta property="og:url" content="{url(lang)}">
<meta property="og:image" content="{BASE}og.png">
<meta property="og:image:width" content="1200">
<meta property="og:image:height" content="630">
<meta property="og:image:alt" content="{html.escape(t["og_alt"])}">
<meta property="og:locale" content="{OGLOC[lang]}">
<meta name="twitter:card" content="summary_large_image">
<meta name="twitter:title" content="{html.escape(t["meta_title"])}">
<meta name="twitter:description" content="{html.escape(t["meta_desc"])}">
<meta name="twitter:image" content="{BASE}og.png">
<meta name="theme-color" content="#202020">
<link rel="preconnect" href="https://fonts.googleapis.com">
<link rel="preconnect" href="https://fonts.gstatic.com" crossorigin>
<link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Wix+Madefor+Display:wght@600&family=Wix+Madefor+Text:wght@400;500;600&display=swap">
<link rel="icon" type="image/png" href="{pre}favicon.png">
<link rel="apple-touch-icon" href="{pre}apple-touch-icon.png">
<script type="application/ld+json">{json.dumps(ld, ensure_ascii=False)}</script>
<style>{CSS}</style>
</head>
<body>
<header class="top">
  <a class="brand" href="./">{LOGO}<span>Marstek Tray</span><span class="chip">{html.escape(t["foot_unoff"].split(".")[0].lower())}</span></a>
  <nav><a href="#stations">{html.escape(t["nav_stations"])}</a><a href="#features">{html.escape(sec["nav"])}</a><a href="#how">{html.escape(t["nav_how"])}</a><a href="#faq">{html.escape(t["nav_faq"])}</a><a href="#reviews">{html.escape(rv_t["nav"])}</a></nav>
  <div class="ghl"><a href="{REPO}" target="_blank" rel="noopener" title="{html.escape(t["gh_code_t"])}" aria-label="{html.escape(t["gh_code_t"])}"><svg viewBox="0 0 16 16" aria-hidden="true"><path fill="currentColor" d="M8 0C3.58 0 0 3.58 0 8a8 8 0 005.47 7.59c.4.07.55-.17.55-.38v-1.33c-2.23.48-2.7-1.07-2.7-1.07-.36-.92-.89-1.17-.89-1.17-.73-.5.06-.49.06-.49.8.06 1.23.83 1.23.83.72 1.22 1.88.87 2.34.66.07-.52.28-.87.5-1.07-1.78-.2-3.65-.89-3.65-3.95 0-.87.31-1.59.82-2.15-.08-.2-.36-1.02.08-2.13 0 0 .67-.21 2.2.82a7.6 7.6 0 014 0c1.53-1.04 2.2-.82 2.2-.82.44 1.11.16 1.93.08 2.13.51.56.82 1.28.82 2.15 0 3.07-1.87 3.75-3.65 3.95.29.25.54.73.54 1.48v2.2c0 .21.15.46.55.38A8 8 0 0016 8c0-4.42-3.58-8-8-8z"/></svg><span>{html.escape(t["gh_code"])}</span></a><a href="https://github.com/kotovskivan" target="_blank" rel="noopener" title="{html.escape(t["gh_me_t"])}" aria-label="{html.escape(t["gh_me_t"])}"><svg viewBox="0 0 16 16" aria-hidden="true"><circle cx="8" cy="5" r="3.2" fill="none" stroke="currentColor" stroke-width="1.6"/><path d="M1.8 15.2c.6-3.3 3.1-5.3 6.2-5.3s5.6 2 6.2 5.3" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round"/></svg><span translate="no">kotovskivan</span></a></div>
  <div class="langs">{langs}</div>
</header>

<main>
<section class="warn" role="note">
  <div class="wi">!</div>
  <div><b>{html.escape(t["warn_title"])}</b><p>{html.escape(t["warn_text"])}</p></div>
</section>

<section class="hero">
  <div class="ht">
    <h1>{html.escape(t["hero_title"])}</h1>
    <p class="lead">{html.escape(t["hero_sub"])}</p>
    <div class="cta">
      <a class="btn primary" href="{DL}"><svg viewBox="0 0 20 20" fill="none"><path d="M10 3v10M5.5 8.5L10 13l4.5-4.5M4 16.5h12" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"/></svg>{html.escape(t["dl_btn"])}</a>
      <a class="btn" href="{REPO}">{html.escape(t["src_btn"])}</a>
    </div>
    <div class="hstat">
      <a class="hrate" href="#reviews" aria-live="polite">{stars5}<span class="hr-n"></span><span class="hr-c"></span></a>
      <span class="hdl"><svg viewBox="0 0 20 20" fill="none" aria-hidden="true"><path d="M10 3v10M5.5 8.5L10 13l4.5-4.5M4 16.5h12" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round"/></svg><b class="hdl-n"></b><span class="hdl-w"></span></span>
    </div>
    <p class="meta">{html.escape(dl_meta)} · {html.escape(t["hero_note"])}</p>
  </div>
  <div class="hs">
    <img class="win" src="{img('f-glavne-' + lang + '.webp')}" width="1469" height="933" alt="{html.escape(t["shot1"])}" fetchpriority="high">
    <img class="fly" src="{img(lang + '-vsplyvashka.png')}" width="1008" height="634" alt="{html.escape(t["shot_fly"])}">
  </div>
</section>

<section id="stations" class="block">
  <h2>{html.escape(t["st_title"])}</h2><p class="sub">{html.escape(t["st_sub"])}</p>
  <div class="stations">{cards}</div>
  <p class="res"><b>✓ {html.escape(t["st_res_h"])}</b>{html.escape(t["st_res"])}</p>
  <p class="note">{html.escape(t["st_draw"])} {html.escape(t["st_note"].split(". ", 1)[-1])}</p>
  <p class="note">{html.escape(t["st_warn"])}</p>
</section>

<section class="feats">{feats}</section>

<section id="features" class="block">
  <h2>{html.escape(sec["t"])}</h2><p class="sub">{html.escape(sec["sub"])}</p>
  <div class="fns">{fblocks}</div>
  <div class="card also"><h3>{html.escape(sec["also_t"])}</h3><ul>{also}</ul></div>
</section>

<section id="how" class="block">
  <h2>{html.escape(t["how_title"])}</h2><p class="sub">{html.escape(t["how_sub"])}</p>
  <ol class="three">{steps3}</ol>
  <div class="card guide">
    <h3>{html.escape(t["guide_title"])}</h3><p class="sub">{html.escape(t["guide_sub"])}</p>
    <ol class="gsteps">{guide}</ol>
    <ul class="where">{where}</ul>
  </div>
</section>


<section id="faq" class="block">
  <h2>{html.escape(t["faq_title"])}</h2>
  <div class="faq">{faq}</div>
</section>

{reviews}

<section class="final">
  <a class="btn primary big" href="{DL}"><svg viewBox="0 0 20 20" fill="none"><path d="M10 3v10M5.5 8.5L10 13l4.5-4.5M4 16.5h12" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"/></svg>{html.escape(t["dl_btn"])}</a>
  <p class="meta">{html.escape(dl_meta)}</p>
  <p class="bug"><a href="{BUG_FORM}">{html.escape(t["bug_link"])}</a></p>
</section>
</main>

<footer>
  <p><b>{html.escape(t["foot_unoff"])}</b> {html.escape(t["a7"].split(". ", 1)[-1]) if False else ""}</p>
  <p>{html.escape(t["foot_made"])} · <a href="{REPO}/blob/main/LICENSE">{html.escape(t["foot_license"])}</a> · <a href="{REPO}">GitHub</a> · <a href="{BUG_FORM}">{html.escape(t["bug_link"])}</a></p>
  <p class="langs-f">{" · ".join('<a href="%s" hreflang="%s">%s</a>' % (url(c), c, LNAME[c]) for c in LANGS)}</p>
</footer>
<script>
/* step schemes — the same drawings as in the program window */
{ILL_JS}
document.querySelectorAll("svg[data-ill]").forEach(s => {{ s.innerHTML = ILL[s.dataset.ill]; }});
/* station drawings — the same as in the program window */
{FOTO_JS}
/* screenshots: click = full size */
(() => {{ const z = document.createElement("div"); z.className = "zoom"; z.innerHTML = '<img alt="">'; document.body.appendChild(z);
  document.querySelectorAll(".fn .fs img").forEach(i => i.addEventListener("click", () => {{ z.firstChild.src = i.src; z.classList.add("on"); }}));
  z.addEventListener("click", () => z.classList.remove("on")); addEventListener("keydown", e => {{ if (e.key === "Escape") z.classList.remove("on"); }}); }})();
/* reviews: Cloudflare Worker + Turnstile (site/otzyvy.js) */
const RVC = {json.dumps(rv_cfg, ensure_ascii=False)};
{RV_JS}
/* download counter next to the rating (site/skachivaniya.js) */
const DLC = {json.dumps(dict(lang=lang, words=t["dlc"], url=DL_API), ensure_ascii=False)};
{DLC_JS}
document.querySelectorAll("[data-st]").forEach((el, i) => {{ el.innerHTML = FOTO.draw(el.dataset.st, {{ id: "s" + i, soc: 67, status: "", online: true, labels: false }}); }});
</script>
</body>
</html>
"""


def main():
    # release (gotovo/ = gh-pages): the reviews block needs the real Worker address and Turnstile key
    if not os.environ.get("SITE_OUT"):
        assert RV_API.startswith("https://") and RV_SITEKEY and not RV_SITEKEY.startswith(("1x", "2x", "3x")), "RV_API / RV_SITEKEY: real values for release"
    # gotovo/ is the gh-pages worktree: clear everything except .git
    os.makedirs(OUT, exist_ok=True)
    for n in os.listdir(OUT):
        if n == ".git":
            continue
        p = os.path.join(OUT, n)
        shutil.rmtree(p) if os.path.isdir(p) else os.remove(p)
    st = os.path.join(HERE, "static")
    for dp, dn, fn in os.walk(st):
        rel = os.path.relpath(dp, st)
        os.makedirs(os.path.join(OUT, rel), exist_ok=True)
        for f in fn:
            shutil.copy2(os.path.join(dp, f), os.path.join(OUT, rel, f))
    for c in LANGS:
        d = OUT if c == HOME else os.path.join(OUT, c)
        os.makedirs(d, exist_ok=True)
        open(os.path.join(d, "index.html"), "w", encoding="utf-8", newline="\n").write(page(c))
    # old /uk/ address (Ukrainian page until 02.12) -> redirect to the root, not in the sitemap
    os.makedirs(os.path.join(OUT, "uk"), exist_ok=True)
    open(os.path.join(OUT, "uk", "index.html"), "w", encoding="utf-8", newline="\n").write(
        '<!doctype html>\n<html lang="uk">\n<head>\n<meta charset="utf-8">\n<title>Marstek Tray</title>\n'
        '<link rel="canonical" href="%s">\n<meta http-equiv="refresh" content="0; url=%s">\n'
        '<script>location.replace("../" + location.search + location.hash);</script>\n</head>\n'
        '<body><p><a href="%s">Marstek Tray</a></p></body>\n</html>\n' % (BASE, BASE, BASE))
    # sitemap with language alternates
    sm = ['<?xml version="1.0" encoding="UTF-8"?>', '<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9" xmlns:xhtml="http://www.w3.org/1999/xhtml">']
    for c in LANGS:
        sm.append("  <url><loc>%s</loc><lastmod>%s</lastmod>" % (url(c), datetime.date.today().isoformat()))
        for c2 in LANGS:
            sm.append('    <xhtml:link rel="alternate" hreflang="%s" href="%s"/>' % (c2, url(c2)))
        sm.append('    <xhtml:link rel="alternate" hreflang="x-default" href="%s"/>' % url("en"))
        sm.append("  </url>")
    sm.append("</urlset>")
    open(os.path.join(OUT, "sitemap.xml"), "w", encoding="utf-8", newline="\n").write("\n".join(sm) + "\n")
    open(os.path.join(OUT, "robots.txt"), "w", encoding="utf-8", newline="\n").write("User-agent: *\nAllow: /\nSitemap: %ssitemap.xml\n" % BASE)
    open(os.path.join(OUT, ".nojekyll"), "w").write("")
    print("ok:", ", ".join(url(c) for c in LANGS), "| size", SIZE_B)


if __name__ == "__main__":
    main()
