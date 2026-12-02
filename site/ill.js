/* step schemes — the same drawing code as the program window (web/index.html of 1.1.0) */
/* step schemes: a phone drawn in lines — a scheme of the step, not a copy of the Marstek app */
function phone(inner) {
  return '<rect x="22" y="4" width="74" height="142" rx="13" fill="var(--ill-phone)"/><rect x="26" y="10" width="66" height="130" rx="9" fill="var(--ill-screen)"/>' +
    '<rect x="50" y="13" width="18" height="3" rx="1.5" fill="var(--ill-phone)"/>' + inner;
}
const A = "var(--ill)", R = "var(--ill-row)", M = "var(--t3)", TX = "var(--t1)";
const F = 'font-family="Segoe UI, sans-serif"';
const tap = (x, y) => '<circle cx="' + x + '" cy="' + y + '" r="9" fill="' + A + '" opacity=".22"><animate attributeName="r" values="7;12;7" dur="1.8s" repeatCount="indefinite"/></circle><circle cx="' + x + '" cy="' + y + '" r="4" fill="' + A + '"/>';
const head = (title, gear) => '<path d="M33 25l-3 3 3 3" stroke="' + M + '" stroke-width="1.6" fill="none" stroke-linecap="round"/>' +
  '<text x="38" y="31" font-size="8" font-weight="600" fill="' + TX + '" ' + F + '>' + title + '</text>' +
  (gear ? '<circle cx="82" cy="27.5" r="6.5" fill="' + R + '"/><g transform="translate(82 27.5)"><circle r="2.3" fill="none" stroke="' + TX + '" stroke-width="1.3"/>' +
    [0, 60, 120, 180, 240, 300].map(a => '<rect x="-.8" y="-4.6" width="1.6" height="1.9" rx=".4" fill="' + TX + '" transform="rotate(' + a + ')"/>').join("") + '</g>' : '');
const row = (y, w) => '<rect x="31" y="' + y + '" width="56" height="13" rx="4" fill="' + R + '"/><rect x="36" y="' + (y + 4.8) + '" width="' + (w || 26) + '" height="3.4" rx="1.7" fill="' + M + '"/>';
const ILL = {
  1: phone('<text x="31" y="31" font-size="8" font-weight="600" fill="' + TX + '" ' + F + '>Marstek</text>' +
    '<rect x="31" y="40" width="56" height="34" rx="7" fill="' + R + '" stroke="' + A + '" stroke-width="1.8"/>' +
    '<rect x="36" y="47" width="16" height="13" rx="2" fill="var(--ill-phone)"/><rect x="38" y="50" width="12" height="1.6" fill="' + M + '"/>' +
    '<text x="56" y="53" font-size="6.6" font-weight="700" fill="' + TX + '" ' + F + '>Venus A</text><rect x="56" y="57" width="20" height="2.6" rx="1.3" fill="' + M + '"/>' +
    '<rect x="36" y="66" width="46" height="2.6" rx="1.3" fill="' + A + '"/>' + row(82, 30) + row(100, 22) + tap(70, 60)),
  2: phone(head('Venus A', true) + '<rect x="31" y="40" width="56" height="22" rx="6" fill="' + R + '"/>' +
    '<text x="35" y="54" font-size="8" font-weight="700" fill="' + TX + '" ' + F + '>100%</text><rect x="35" y="57" width="48" height="2" rx="1" fill="' + A + '"/>' +
    '<path d="M42 104l17-14 17 14v18H42z" fill="none" stroke="' + M + '" stroke-width="1.4" stroke-linejoin="round"/><rect x="62" y="108" width="7" height="12" rx="1" fill="' + M + '"/>' +
    '<path d="M44 96l15-12 15 12" stroke="' + M + '" stroke-width="1" fill="none" opacity=".6"/>' + tap(82, 27.5)),
  3: phone(head('', false) + row(38, 30) + row(56, 24) +
    '<rect x="29" y="75" width="60" height="30" rx="6" fill="' + R + '" stroke="' + A + '" stroke-width="1.8"/>' +
    '<text x="34" y="87" font-size="7.4" font-weight="700" fill="' + TX + '" ' + F + '>Local API</text>' +
    '<rect x="70" y="80.5" width="14" height="8" rx="4" fill="' + A + '"/><circle cx="80" cy="84.5" r="3" fill="#fff"/>' +
    '<rect x="34" y="93" width="44" height="2.4" rx="1.2" fill="' + M + '"/><text x="34" y="101" font-size="4.6" fill="' + A + '" ' + F + '>Open API</text>' +
    row(111, 26) + tap(77, 84.5)),
  4: phone(head('', false) + '<rect x="31" y="38" width="56" height="18" rx="5" fill="' + R + '"/>' +
    '<text x="35" y="49.5" font-size="6.6" font-weight="700" fill="' + TX + '" ' + F + '>Local API</text><rect x="70" y="43" width="13" height="7.4" rx="3.7" fill="' + A + '"/><circle cx="79.4" cy="46.7" r="2.8" fill="#fff"/>' +
    '<rect x="29" y="62" width="60" height="24" rx="6" fill="' + R + '" stroke="' + A + '" stroke-width="1.8"/>' +
    '<rect x="34" y="70" width="16" height="3.4" rx="1.7" fill="' + M + '"/><text x="56" y="77" font-size="8" font-weight="700" fill="' + TX + '" font-family="Consolas, monospace">30000</text>' +
    '<rect x="34" y="78.5" width="12" height="2.4" rx="1.2" fill="' + M + '" opacity=".6"/>' + row(94, 30) + row(112, 20)),
  5: '<g transform="translate(0 4)"><rect x="40" y="26" width="38" height="18" rx="4" fill="var(--ill-box)" stroke="' + M + '" stroke-width="1.6"/>' +
    '<path d="M46 26l-3-9M72 26l3-9" stroke="' + M + '" stroke-width="1.6" stroke-linecap="round"/><circle cx="47" cy="35" r="1.8" fill="' + A + '"/><circle cx="53" cy="35" r="1.8" fill="' + A + '"/>' +
    '<text x="59" y="14" font-size="7.5" font-weight="700" fill="' + A + '" text-anchor="middle" ' + F + '>2.4 GHz</text>' +
    '<path d="M47 46L27 86" stroke="' + A + '" stroke-width="1.6" stroke-dasharray="3 3"/><path d="M71 46l20 40" stroke="' + A + '" stroke-width="1.6"/>' +
    '<rect x="13" y="88" width="28" height="42" rx="5" fill="var(--ill-box)" stroke="' + M + '" stroke-width="1.6"/><rect x="19" y="100" width="16" height="24" rx="2" fill="' + A + '"/>' +
    '<rect x="72" y="92" width="40" height="28" rx="3" fill="var(--ill-box)" stroke="' + M + '" stroke-width="1.6"/><path d="M85 124h14M92 120v4" stroke="' + M + '" stroke-width="1.6" stroke-linecap="round"/></g>',
  6: '<g transform="translate(59 75)"><circle r="40" fill="' + A + '" opacity=".14"/><circle r="27" fill="' + A + '"/><path d="M-11 1l7 7 15-15" stroke="#0b2a0f" stroke-width="5" fill="none" stroke-linecap="round" stroke-linejoin="round"/></g>'
};
