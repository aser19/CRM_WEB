# VBF mérésjavaslat – Claude adatátadási sablon

Ez a különálló adatátadási lap időszakos és használatba vételt megelőző VBF-mérésekhez készült. A mezőket a `crm_katalogus` eszközben ellenőrzött rekordokból és a felhasználó által közölt tényekből töltsd ki. Ne találj ki hiányzó adatot; a kihagyott mezőket a CRM webes felületén lehet ellenőrizni vagy pótolni.

## Azonosítók és forrásadatok

A `crm_katalogus` lekérdezésből válaszd ki és ellenőrizd:

- `kiallito`: a CRM által visszaadott, aktuális cég adatai. Ezt a szerver rendeli a méréshez; a kérésben nem módosítható.
- `ugyfelId`, `telephelyId`: meglévő aktív CRM rekordok azonosítói. A katalógus a hozzájuk tartozó ügyfél- és telephelyadatokat (név, cím, elérhetőség) is megadja. Ezek a meglévő rekordok nem módosulnak a mérésjavaslattól.
- `meresTipusId`: válaszd ki a ténylegesen megfelelő aktív típust. A katalógus a `sablonId` mezőt is visszaadja. A `vbfAdatok` csak VBF, időszakos VBF vagy használatba vételt megelőző VBF típusnál használható.

## Javaslat JSON-sablon

A `crm_javaslat_meres` eszköznek ezt az objektumot add át; a példaszövegeket cseréld a tényleges adatokra, az ismeretlen mezőt hagyd el.

```json
{
  "ugyfelId": 123,
  "telephelyId": 456,
  "meresTipusId": 2,
  "datum": "2026-12-19",
  "kovetkezoDatum": "2029-12-19",
  "eredmeny": "A felhasználó által közölt / ellenőrzött eredményszöveg",
  "megjegyzes": "A méréshez tartozó általános megjegyzés",
  "vbfAdatok": {
	"vizsgalatTargya": "A vizsgálat tárgya",
	"vizsgaltBerendezes": "A vizsgált berendezés leírása",
	"megrendelo": "Megrendelő",
	"vizsgalatIdotartama": "2026-12-19 08:00–12:00",
	"megjegyzes": "Megjegyzés a minősítő irathoz",
	"uzemiKisero": "Üzemi kísérő neve",
	"kapcsolatTarto": "Kapcsolattartó neve",
	"felulvizsgaloNev": "Felelős felülvizsgáló neve",
	"felulvizsgaloBizonyitvany": "Bizonyítványszám",
	"felulvizsgaloKepzes": "Képzettség",
	"segitoFelulvizsgalo": "Segítő neve",
	"segitoBizonyitvany": "Segítő bizonyítványszáma",
	"segitoKepzes": "Segítő képzettsége",
	"ellenor": "Ellenőr neve",
	"ellenorBizonyitvany": "Ellenőr bizonyítványszáma",
	"ellenorKepzes": "Ellenőr képzettsége",
	"muszerek": [
	  { "tipus": "Műszer típusa", "gyariSzam": "Gyári szám", "kalibralas": "Kalibrálás/érvényesség" }
	],
	"kovetkezoFelulvizsgalatTipus": "A CRM-ben használt típusérték, ha ismert",
	"kovetkezoFelulvizsgalatEgyeb": "Egyéb eset leírása, ha alkalmazandó",
	"kovetkezoFelulvizsgalatDatum": "2029-12-19",
	"hataridoTipus": "A CRM-ben használt határidő-kategória, ha ismert",
	"hataridoEgyeb": "Egyéb határidő leírása, ha alkalmazandó",
	"minositoIratMegjegyzes": "A minősítő irat megjegyzése",
	"sablonErtekek": { "oldal_tetelKulcs": "A ténylegesen rögzített érték" },
	"sablonMegjegyzesek": { "oldal_tetelKulcs_M": "A tétel tényleges megjegyzése" },
	"ellenorzesek": {
	  "Ellen5_Me_A": "MF",
	  "Ellen6_A": "MF",
	  "Ellen7_Megjegyzes": "A ténylegesen rögzített szöveg"
	}
  }
}
```

A minta csak mezőszerkezet; az azonosítók és értékek nem használhatók automatikusan. Dátumot `ÉÉÉÉ-HH-NN` formában adj meg. A `kovetkezoDatum` a mérés CRM-határidője; a VBF-jegyzőkönyv határidőadatai külön a `vbfAdatok` objektumba kerülnek. A `sablonErtekek` és `sablonMegjegyzesek` kulcsai a CRM által használt sablonkulcsok legyenek. Az `ellenorzesek` kulcsai pontos, kis- és nagybetűhelyes `JegyzokonyvAdatok` mezőnevek; csak `Ellen5_`, `Ellen6_`, `Ellen6V_` vagy `Ellen7_` kezdetű ellenőrzési mező adható meg. Szöveges mező értéke szöveg, logikai mezőé `true`/`false` legyen.

A `vbfAdatok` mező tartalmazza a vizsgálat tárgyát és berendezést, megrendelőt, vizsgálati időtartamot, eredményhez kapcsolódó adatokat, megjegyzéseket, kísérőt, kapcsolattartót, felülvizsgálót, segítőt, ellenőrt, műszerek típusát/gyári számát/kalibrálását, határidőket, valamint a rögzíthető sablon- és ellenőrzőmezőket. A kiállító, az ügyfél és a telephely alapadatai a kiválasztott CRM-rekordokból származnak; ne küldj velük rekordmódosítást kérő mezőt.

## Biztonság és jóváhagyás

1. A beküldés előtt mutasd meg a felhasználónak az ügyfelet, telephelyet, kiállítót, mérés típusát, dátumokat, eredményt és a kitöltött VBF-adatokat; kérj kifejezett megerősítést.
2. A javaslat csak tervezett mérésként kerül be. A beküldés nem végleges jegyzőkönyv, nem igazolja a vizsgálat elvégzését és nem hagyja jóvá az eredményt.
3. Az ellenőrzési értékeket, mért adatokat és megfelelőséget kizárólag helyszíni dokumentáció vagy felhasználói közlés alapján add át. A műszaki minősítést a felülvizsgáló ellenőrizze; ismeretlen érték helyett ne adj meg becslést.
4. A felhasználó a CRM webes **AI-javaslatok** oldalán hagyhatja jóvá vagy utasíthatja el a javaslatot. Claude nem módosíthat és nem törölhet rekordot, és nem hagyhatja jóvá a javaslatot.

