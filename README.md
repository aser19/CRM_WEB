# BiztvillCRM

Biztovill CRM – SaaS alapú mérés- és hitelesítés-nyilvántartó rendszer

## Technológiai Stack

| Réteg | Technológia |
|---|---|
| Frontend | Blazor Web App (.NET 8+, Interactive Auto) |
| UI Komponensek | MudBlazor (Material Design) |
| Backend | ASP.NET Core 8+ |
| ORM | Entity Framework Core + Pomelo.EntityFrameworkCore.MySql |
| Adatbázis | MySQL 8.0+ |
| Autentikáció | ASP.NET Core Identity + JWT |
| Validáció | FluentValidation |
| PDF generálás | QuestPDF |
| Email | MailKit |
| Háttérfeladatok | BackgroundService |

## Projekt Struktúra

```
BiztvillCRM.sln
├── BiztvillCRM.Web/           ← Szerver + Blazor host
├── BiztvillCRM.Client/        ← WASM kliens
├── BiztvillCRM.Shared/        ← Közös modellek, DTOs, enums
├── BiztvillCRM.Data/          ← EF Core DbContext, Repository
├── BiztvillCRM.Services/      ← Üzleti logika
└── Scripts/MYSQL_NEW/         ← Adatbázis scriptek
```

## Adatbázis

A Scripts/MYSQL_NEW/ mappában található scriptek sorrendben futtatandók (01→09).

## Külső mérési jegyzőkönyvek

A mérés szerkesztőjében a külső jegyzőkönyv leválasztása csak a mérés mentésekor lép életbe; a fájl fizikailag a tárhelyen marad. Megszakított feltöltések és leválasztások után nem hivatkozott fájlok is maradhatnak: az üzemeltető biztosítson mentést és olyan ellenőrzött megőrzési/tisztítási folyamatot, amely a korábbi hivatkozásokat is figyelembe veszi. Ez önmagában nem jelent teljes verziókövetést vagy változtathatatlan archívumot.

A verziókövetéshez tartozó `BiztvillCRM.Data\MeresVerzio_Migration.sql` append-only táblát hoz létre, és tiltja a verziórekordok módosítását/törlését. Az alkalmazás a migrációt nem futtatja automatikusan; éles futtatása előtt mentés, külön teszt és jóváhagyás szükséges. Az adatbázis-trigger nem helyettesíti a megfelelő adatbázis-jogosultságokat, mentést vagy rendszergazdai védelmet.

A lezárt mérés korábbi állapotáról automatikusan készül pillanatkép a `MeresService` alapadat-, jegyzőkönyv-, státusz-, aktiválási és címkeváltoztatásai, valamint a `MellekletJegyzokonyvService` mellékletmódosításai előtt. A rögzítés a változtatással azonos Serializable SQL-tranzakcióban történik, és az érintett főmérés, kapcsolt mellékletek, fájlok és tagnevek állapotát tárolja. A közös mérési címke átnevezése vagy törlése előtt az érintett lezárt főmérések egyszer archiválódnak, akkor is, ha a címke kapcsolt melléklet-mérésen szerepel. Lezárt vagy már archivált főmérés törlése tiltott. A pillanatkép ezen az automatikus útvonalon **nem tartalmaz kiállított PDF-et**; a PDF és a fájltár SQL-en kívüli egyidejű módosításainak összehangolása még nincs bekötve. Más, közvetlen adatbázis-hozzáférésű vagy később hozzáadott írási útvonalakra ez a védelem nem terjed ki, ezért a verziózás jelenleg nem tekinthető teljes, minden adatváltozást lefedő archiválásnak. AI-s meglévő mérésmódosítás továbbra sincs engedélyezve.

A méréslista mindkét nézetében elérhető előkészítő verziótörténeti felület a meglévő verziókat csak olvashatóan mutatja; a jogosultságot és az aktív mérési modult a történeti és jelenlegi cégre is ellenőrzi. Az üres lista nem jelenti azt, hogy nem volt korábbi állapot. A felület használatához az előkészítő migráció szükséges; hiányát a felület hibával jelzi.

A kapcsolt melléklet-mérés létrehozása már tranzakcióban történik: sikertelen összekapcsoláskor nem marad külön árva mérés, párhuzamos hívások ugyanazt a melléklet-mérést kapják vissza. Ez még nem védi a korábbi mellékleteket és nem biztosít teljes pillanatkép-konzisztenciát.

A migráció és a tároló integrációs tesztje csak a `CRM_TEST_SQLSERVER` környezeti változóval megadott, **kizárólag tesztelésre szánt** SQL Server-példányon fut: azon véletlen nevű adatbázist hoz létre, majd töröl. A beállítás hiányában a teszt nem fut le. Például egy külön elindított LocalDB-példánnyal PowerShellben:

```powershell
$env:CRM_TEST_SQLSERVER = 'Data Source=(localdb)\TesztPeldany;Integrated Security=True;TrustServerCertificate=True'
dotnet test .\BiztvillCRM.Web.Tests\BiztvillCRM.Web.Tests.csproj --filter FullyQualifiedName~MeresVerzioAdatbazisTests
Remove-Item Env:\CRM_TEST_SQLSERVER
```

## Claude Desktop – AI-javaslatok

A helyi MCP-csatlakozó nem kap adatbázis-hozzáférést: a CRM HTTPS API-jának küld javaslatot. Ügyfél, telephely, mérés és hitelesítés kizárólag a tulajdonos webes jóváhagyása után jön létre. A mérés tervezett állapotú; a hitelesítés tényleges eredményét az ellenőrző felhasználó választja ki. A csatlakozó nem támogat módosítást, törlést vagy jóváhagyást. A mobil CRM API változatlanul csak olvasható.

1. Az alkalmazás által használt **SQL Server** adatbázison az üzemeltető futtassa a `BiztvillCRM.Data\AiJavaslat_Migration.sql` scriptet. Készítsen mentést, és telepítés előtt tesztelje a scriptet. Ezt az alkalmazás nem futtatja automatikusan.
2. A webes felhasználókezelésben a robot ikon alatt régi felhasználóhoz is létrehozható a `.ai` fiók. A kezdetben inaktív fióknak külön jelszót kell beállítani és aktiválni. A fiók csak a tulajdonos aktív elsődleges cégéhez és annak jogosult moduljaihoz fér hozzá; AI-fiókkal a webre és a mobil CRM-be nem lehet belépni.
3. A Claude Desktopot futtató Windows gépen telepítsen Node.js 20 vagy újabb verziót, majd PowerShellben futtassa: `Set-Location <a-repo-utvonala>\BiztvillCRM.Mcp` és `npm ci`. Az ellenőrzések: `npm run check` és `npm test`.
4. A `BiztvillCRM.Mcp\claude_desktop_config.example.json` alapján vegye fel a csatlakozót a `%APPDATA%\Claude\claude_desktop_config.json` fájl `mcpServers` részébe; a többi meglévő szerver beállítását őrizze meg. A `command` szükség esetén a `node.exe` teljes elérési útja, az `args` a gépen található `src\index.js` abszolút útvonala. Adja meg a CRM HTTPS-alapcímét és az AI-fiók nevét/jelszavát, majd indítsa újra a Claude Desktopot. HTTP csak helyi loopback fejlesztési címre engedélyezett, és a CRM is csak fejlesztői módban fogadja el.
5. A beküldött tételeket a webes **AI-javaslatok** menüben lehet ellenőrizni, jóváhagyni vagy elutasítani. A meglévő aktív hitelesítés megújítását és az ütköző tételeket a CRM-ben kell kezelni. A katalógus kereshető és lapozható; a javaslat csak meglévő, aktív ügyfélre/telephelyre hivatkozhat, ezért ezeket előbb külön jóvá kell hagyni.

Az `crm_modok` és `crm_tularamvedelmek` eszközök az aktív mérési módokat és védelmi típusokat adják vissza. A `crm_javaslat_meres` legfeljebb 300 `meresiPontok` és 50 `avkSorok` elemet, `rendszerTipus` (TN/TT/IT) és `hibak` mezőt fogad. A pontok csak nyers adatokat tartalmazhatnak, minősítést nem; egyedi szorzós védelemnél az `aramkorTipus` értéke `Eloszto` vagy `Vegaramkor`. Az ÁVK mért mezőinek neve például `iDnMertL1` és `t1xL1`; mért adathoz a `polusszam` is szükséges, két pólus esetén csak az L1 mezők használhatók. A hiányzó ÁVK-adatokat a webes szerkesztőben kell pótolni. Időszakos és használatba vételt megelőző VBF méréshez külön részletes adatátadási sablon készült: `BiztvillCRM.Mcp\VBF_ADATATADASI_SABLON.md`; a kiállító, ügyfél és telephely adatai a tenant-korlátozott katalógusból jönnek, és a Claude-javaslat nem módosítja a törzsadatokat.

A mérési pontok és ÁVK-adatok AI-importja jelenleg csak az **Egy mérés** típusú szerkesztőhöz támogatott; más mérési típus esetén az API elutasítja ezeket a mezőket. Az Ω-minősítés előzetes, a PE-folytonosság, az ÁVK mérései, működési próbája és szemrevételezése külön emberi ellenőrzést igényelnek. Jóváhagyás után a mérés tervezett marad, és az Egy mérés szerkesztőben kell személyesen ellenőrizni az adatokat és ezt igazolni. A véglegesítés és PDF csak ezután engedélyezett.

A Claude Desktop konfigurációjában megadott jelszó olvasható szövegként szerepelhet: ne kerüljön verziókezelésbe vagy megosztott gépre, a fájl jogosultságait korlátozza, és használjon egyedi, erős jelszót. A hozzáférés a webes felületen inaktiválható. HTTPS-t megszüntető reverse proxy esetén a CRM csak megfelelően beállított, megbízható proxytól fogadhat továbbított séma- és klienscím-információt; enélkül az API a kapcsolatot elutasíthatja. Az alkalmazás nem bízik meg tetszőleges, ügyféltől érkező forwarded fejlécekben.

Ez a csatlakozó helyi stdio MCP-kiszolgáló, ezért közvetlenül Claude Desktophoz készült; a Claude mobilalkalmazásból távoli eléréséhez külön biztonságos távoli MCP/OAuth megoldás szükséges. A CRM saját mobilalkalmazásának jogai ettől nem változnak.

## Licensz modell

Hibrid: szintalapú (Próba/Alap/Profi/Vállalati) + modulalapú funkciók.
