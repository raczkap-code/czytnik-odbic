/**
 * Czytnik odbić – monitoring placówek (Google Apps Script, wersja 1.0)
 *
 * Wdrożenie (jednorazowo):
 *  1. Utwórz nowy Arkusz Google, np. "Czytnik odbić – monitoring".
 *  2. Rozszerzenia -> Apps Script. Usuń przykładowy kod i wklej cały ten plik. Zapisz.
 *  3. Na górze wybierz funkcję "instaluj" i kliknij Uruchom. Zatwierdź uprawnienia.
 *  4. Wdróż -> Nowe wdrożenie -> typ "Aplikacja internetowa":
 *       Wykonuj jako: Ja,  Kto ma dostęp: Każdy.  Kliknij Wdróż i skopiuj adres URL (…/exec).
 *  5. Prześlij adres URL – zostanie wpisany do programu Czytnik odbić.
 */

var KLUCZ = 'CzytnikOdbic-raport-2026';      // ten sam klucz jest wpisany w programie
var GODZINA_PRZEGLADU = 7;                    // codzienny e-mail o tej godzinie (czas polski)
var BRAK_RAPORTU_GODZ = 26;                   // po tylu godzinach bez raportu komputer = szary / problem
var TRZYMAJ_DNI = 60;                         // raporty starsze są usuwane

var NAGLOWKI_RAPORTY = ['Czas', 'Placówka', 'Komputer', 'Wersja', 'Stan', 'Opis problemu',
  'Czytniki', 'Ostatni pobrany dzień', 'Zdarzeń wczoraj', 'Błędy (doba)', 'Dziennik (ostatnie wpisy)'];
var NAGLOWKI_STAN = ['Placówka', 'Komputer', 'Ostatni raport', 'Wersja', 'Stan', 'Opis problemu',
  'Czytniki', 'Ostatni pobrany dzień', 'Zdarzeń wczoraj'];

function arkusz_(nazwa, naglowki) {
  var ss = SpreadsheetApp.getActive();
  var sh = ss.getSheetByName(nazwa);
  if (!sh) {
    sh = ss.insertSheet(nazwa);
    sh.getRange(1, 1, 1, naglowki.length).setValues([naglowki]).setFontWeight('bold').setBackground('#e8eaed');
    sh.setFrozenRows(1);
  }
  return sh;
}

function instaluj() {
  arkusz_('Stan placówek', NAGLOWKI_STAN);
  arkusz_('Raporty', NAGLOWKI_RAPORTY);
  var ss = SpreadsheetApp.getActive();
  ['Arkusz1', 'Sheet1'].forEach(function (n) { var s = ss.getSheetByName(n); if (s && ss.getSheets().length > 1) ss.deleteSheet(s); });
  ScriptApp.getProjectTriggers().forEach(function (t) { ScriptApp.deleteTrigger(t); });
  ScriptApp.newTrigger('przegladDzienny').timeBased().atHour(GODZINA_PRZEGLADU).everyDays(1).inTimezone('Europe/Warsaw').create();
  Logger.log('Zainstalowano. Teraz: Wdróż -> Nowe wdrożenie -> Aplikacja internetowa.');
}

// Raport z programu Czytnik odbić (JSON)
function doPost(e) {
  var r;
  try { r = JSON.parse(e.postData.contents); } catch (err) { return odp_('blad: zly format'); }
  if (!r || r.klucz !== KLUCZ) return odp_('blad: zly klucz');
  var lock = LockService.getScriptLock();
  lock.waitLock(20000);
  try {
    var teraz = new Date();
    var czytniki = (r.czytniki || []).map(function (c) {
      return (c.ok ? '[OK] ' : '[BRAK] ') + c.nazwa + ' (ID ' + c.id + ', ' + c.adres + ')' + (c.ok ? '' : ' - ' + (c.info || ''));
    }).join('\n');
    var tekst = function (v, max) { v = (v === undefined || v === null) ? '' : String(v); return v.length > max ? v.substring(0, max) + '…' : v; };
    var wiersz = [teraz, tekst(r.placowka, 200), tekst(r.komputer, 100), tekst(r.wersja, 20), r.stan === 'OK' ? 'OK' : 'PROBLEM',
      tekst(r.opis, 2000), tekst(czytniki, 5000), tekst(r.ostatniDzien, 20), r.zdarzenWczoraj === undefined ? '' : r.zdarzenWczoraj,
      tekst((r.bledy || []).join('\n'), 10000), tekst((r.dziennik || []).join('\n'), 40000)];
    arkusz_('Raporty', NAGLOWKI_RAPORTY).appendRow(wiersz);

    var sh = arkusz_('Stan placówek', NAGLOWKI_STAN);
    var dane = sh.getDataRange().getValues();
    var nr = -1;
    for (var i = 1; i < dane.length; i++) if (dane[i][0] === wiersz[1] && dane[i][1] === wiersz[2]) { nr = i + 1; break; }
    var stan = [wiersz[1], wiersz[2], teraz, wiersz[3], wiersz[4], wiersz[5], wiersz[6], wiersz[7], wiersz[8]];
    if (nr < 0) { sh.appendRow(stan); nr = sh.getLastRow(); }
    else sh.getRange(nr, 1, 1, stan.length).setValues([stan]);
    koloruj_(sh, nr, wiersz[4]);
    return odp_('ok');
  } finally { lock.releaseLock(); }
}

function doGet() { return odp_('Czytnik odbić – monitoring działa.'); }

function odp_(t) { return ContentService.createTextOutput(t).setMimeType(ContentService.MimeType.TEXT); }

function koloruj_(sh, nr, stan) {
  var kolor = stan === 'OK' ? '#d9ead3' : stan === 'PROBLEM' ? '#f4cccc' : '#d9d9d9';
  sh.getRange(nr, 1, 1, NAGLOWKI_STAN.length).setBackground(kolor).setVerticalAlignment('top');
}

// Codziennie rano: oznacza komputery bez raportu, usuwa stare raporty, wysyła e-mail z problemami.
function przegladDzienny() {
  var sh = arkusz_('Stan placówek', NAGLOWKI_STAN);
  var dane = sh.getDataRange().getValues();
  var teraz = new Date(), problemy = [], ok = 0;
  for (var i = 1; i < dane.length; i++) {
    var d = dane[i], godz = (teraz - new Date(d[2])) / 3600000;
    if (godz > BRAK_RAPORTU_GODZ) {
      koloruj_(sh, i + 1, 'BRAK');
      problemy.push('• ' + d[0] + ' (' + d[1] + '): brak raportu od ' + Math.round(godz) + ' godz. (komputer wyłączony albo program nie działa)');
    } else if (d[4] !== 'OK') {
      problemy.push('• ' + d[0] + ' (' + d[1] + '): ' + (d[5] || 'problem') + '\n    ' + String(d[6]).replace(/\n/g, '\n    '));
    } else ok++;
  }
  // porzadki
  var rap = arkusz_('Raporty', NAGLOWKI_RAPORTY);
  var granica = new Date(teraz.getTime() - TRZYMAJ_DNI * 86400000);
  var r = rap.getDataRange().getValues(), doUsuniecia = 0;
  for (var j = 1; j < r.length; j++) { if (new Date(r[j][0]) < granica) doUsuniecia++; else break; }
  if (doUsuniecia > 0) rap.deleteRows(2, doUsuniecia);

  var temat = problemy.length ? 'Czytnik odbić: problemy w ' + problemy.length + ' placówkach' : 'Czytnik odbić: wszystko działa (' + ok + ')';
  var tresc = (problemy.length ? 'Wymagają uwagi:\n\n' + problemy.join('\n\n') + '\n\n' : '') +
    'Działa poprawnie: ' + ok + '\n\nArkusz: ' + SpreadsheetApp.getActive().getUrl();
  MailApp.sendEmail(Session.getEffectiveUser().getEmail(), temat, tresc);
}
