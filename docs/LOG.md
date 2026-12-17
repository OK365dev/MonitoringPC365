# Deník projektu

## 14. 12. 2026 · M1-01 až M1-04

- Vytvořen projekt WPF pro .NET 10 a Windows 11 x64. Projektový skill `monitoringpc365` prošel validátorem `quick_validate.py`.
- Sestavení Release včetně kontrol s varováními jako chybami prošlo s nulou varování a chyb. Samostatně spuštěný MonitoringPC365.exe otevřel hlavní okno, přijal běžný požadavek na zavření a skončil s kódem 0.
- Živé ověření na vývojovém PC vrátilo číselné hodnoty obou diskových čítačů, CPU i RAM. Během pětisekundové zkoušky okna se v tabulce zobrazilo 15 procesů. Při posledním samostatném odečtu bylo čtení nulové a zápis přibližně 284 KiB/s.
- Kontroly na umělých datech prošly pro rychlosti, nulovou i chybějící hodnotu, reset čítače, znovupoužití PID, řazení, vypršení výběru, návrat naživo, časovou mezeru i omezení na 3 600 vzorků. Jeden snímek uchovává nejvýše 35 řádků procesů. Nejstarší vzorky se odstraňují při příchodu nového snímku.
- Otevřeno pro M2 — přesné přiřazení fyzické diskové operace k procesu a souboru, porovnání s WPA. Otevřeno pro M4 — skutečný hodinový běh, měření režie a ruční scénáře na čistém systému. [Testovací plán](TESTING.md)

## 14. 12. 2026 · M1-05 a M2-01

- Doplněna pauza, vyhledávání podle názvu nebo PID, filtr aktivity a řazení v obou směrech. Snímky nyní obsahují všechny dostupné procesy. Historie má navíc limit dvou milionů řádků.
- Výběr disku a časového intervalu rozšiřuje přehled o aktivní čas, IOPS a latenci. Procesy se stále vztahují k celému počítači. Přesné přiřazení diskových operací čeká na ETW.
- Release bez varování a chyb. Živý test vrátil pět instancí čítače včetně souhrnu. V okně bylo 321 dostupných procesů. Samostatná aplikace se spustila a ukončila s kódem 0.
- Automatické kontroly prošly pro pauzu, pokračování, expiraci, kombinaci hledání s filtrem, řazení, změnu disku, chybějící data a vážené průměry. Ruční kontrola tažení myší, posunu ve velkém seznamu a hodinový běh zůstávají v testovacím plánu.

## 14. 12. 2026 · M2-01a a M2-01b

- Přidán detail řádku a tlačítka pro vyhledání názvu a otevření místního diagramu. Aplikace na vývojovém PC ověřila podpis Dell Technologies Inc. u AWCC.UCSubAgent. Kontrola ověřila složení URL včetně speciálních znaků bez odeslání dotazu.
- Samostatné sestavení v `bin/Detail` kvůli otevřené předchozí verzi. Test ověřil kliknutí na řádek, metadata, načtení WebView2 a přítomnost jména a PID ve vykresleném uzlu.
- Kontrolní proces spuštěný přes Codex a PowerShell zapsal 4 KiB do dočasného souboru. Jméno a umístění souboru známe z testu. Přiřazení souborových operací z Windows zůstává úkolem pro M2-03.
- Archify nedokázal dokončit standardní zápis protokolu příkazem finalize. Použili jsme lokální vykreslovací knihovnu a samostatnou kontrolu HTML. Šablona a ukázka prošly devíti kontrolami. Ruční vizuální kontrola zbývá.

## 14. 12. 2026 · M2-02 až M2-03a

- Přidán samostatný pomocník pro ETW, volitelné spuštění z WPF, výběr fyzických přenosů a souborových požadavků, omezená historie a souhrn v Archify. Sestavení Release je v `bin/Etw`.
- Pod běžným účtem prošla kontrola místní roury s procesní identitou, velikosti zpráv, přenosu dat, výběru času, PID a disku, ztrát, expirace, obou pohledů tabulky i vloženého diagramu. Výpočet ETW využíval připravené události. Živé PDH, detail procesu a běžné ukončení aplikace fungovaly.
- Zbývá živé ověření pomocníka s oprávněním správce, odmítnutí UAC, pádu rozhraní a porovnání s WPA. Pracovní účet při testu neměl zvýšená oprávnění.

## 14. 12. 2026 · M1-06, M2-02a a M2-03b

- Hlavní Release a dřívější sestavení Detail, Etw a TraceCheck mají totožné EXE s novou ikonou. Prošla kontrola verze, autorství, obou ikon nativního okna a vizuální kontrola tlačítka na hlavním panelu Windows.
- Release bez varování a chyb. Prošly výpočty časů a objemu zápisů, zrušení a odpojení testovací roury, živé PDH, detail procesu, tabulky a místní WebView2.
- První pokus o živou kontrolu ETW skončil uzavřením spojení před první dávkou. Doplněny návratové kódy a čekání na ukončení pomocníka. Další pokus skončil zrušením UAC. Skutečné přiřazení řízeného přenosu 64 KiB a uvolnění systémové relace vyžadují další ověření.
- Šest snímků rozhraní z modelových dat pro článek. V ukázce bylo zapsáno 64 MiB za osm sekund. Řetězec spuštění odpovídá pozorování na vývojovém PC, údaje o zápisech jsou výhradně simulované.

## 14. 12. 2026 · M2-02a a M2-03, živá kontrola po opravě

- Po přechodu na výslovnou kontrolu SID účtu se pomocník se zvýšenými právy připojil. První běh nepřiřadil přenos testovacímu procesu. Doplněna kontrola vlastníka vlákna včetně jeho času vzniku a krátké čekání před zápisem v testu.
- Druhý běh přiřadil správnou cestu i instanci. Souborové požadavky vykázaly 128 KiB zápisu při 64 KiB na fyzickém disku. V této relaci bylo hlášeno 12 436 ztrát. Doplněno rozlišení stránkování, rychlejší odběr dávek a větší omezená fronta.
- Závěrečný živý test prošel s návratovým kódem 0. FileIO vykázalo 65 536 B zápisu a 65 536 B čtení. DiskIO vykázalo 65 536 B zápisu. Všechny tři události kontrolního souboru odpovídaly PID a času vzniku procesu. Z 12 761 přijatých událostí nebyla hlášena žádná ztráta. Po ukončení zůstalo 0 pomocníků a 0 relací MonitoringPC365 podle logman.
- Sestavení Release bez chyb a varování. Prošly kontroly SID a přístupových pravidel, časů vlákna, příznaků stránkování, řízeného odpojení, živého PDH, WPF i WebView2. Zbývá vynucený pád UI v izolovaném prostředí, dlouhodobá zátěž a porovnání s WPA.

## 14. 12. 2026 · M4-02a, revize před závěrečným testem

- Samostatný agent zkontroloval kód a zapracování pěti připomínek. Projektová definice monitoring-review prošla kontrolou TOML. Opravy a jejich omezení popisuje [zpráva](REVIEW-2026-12-14.md).
- Release bez varování a chyb. Regresní kontroly včetně živého PDH, WPF a nastavení WebView2 prošly. Otisky hlavního EXE a obou kontrolovaných DLL se shodovaly se sestavením Review.
- Živý test přijal 11 430 událostí bez hlášené ztráty. Přiřadil 64 KiB čtení i zápisu kontrolnímu souboru a 64 KiB zápisu fyzickému disku. Po testu zbylo 0 relací a 0 pomocníků. Hodinová zátěž a nezávislý bezpečnostní audit zůstávají neověřené.

## 14. 12. 2026 · M5-01 až M5-04

- Naplánována verze 1.1 s přehledem RAM, systémové souborové cache a místním náhledem schránky na vyžádání. Implementace všech čtyř úkolů M5 čeká.
- V AGENTS.md je pravidlo pro celý projekt. Luna přebírá rutinní práci, Astra změny kódu a Sol hlavní plánování a koordinaci.
- Ověřeny odkazy a rozdíl dokumentace. Sestavení Release v oddělené výstupní složce prošlo bez chyb a varování. Původní výstupní složka byla při kontrole obsazená spuštěným procesem.

## 14. 12. 2026 · M4-03, licenční oznámení Archify

- Čtyři licenční soubory odpovídají vydání Archify 3.3.5. HTML šablona obsahuje na začátku označení našich úprav.
- V místním výstupu `dotnet publish` zůstaly všechny čtyři soubory beze změny. V prostředcích sestavené knihovny bylo ověřeno označení úprav, oznámení Archify i licence písma JetBrains Mono. Finální instalátor se bude ověřovat při vydání.

## 14. 12. 2026 · M4-03a, přenosná verze

- Místní balíček `MonitoringPC365-1.0.0-portable-win-x64.zip` (68 703 555 bajtů) vznikl ze zdrojů revize [1d635ad](https://github.com/OK365dev/MonitoringPC365/commit/1d635add5b35e443703d6bf25c4f2ef5555459e6). Obě spustitelné části používají přibalený .NET 10.0.16. Balíček má záznam o ověření, český postup a licence přibalených součástí.
- Po rozbalení prošla kontrola všech 439 položek uvedených v manifestu. Zkouška s upravenou kopií souboru vedla k odlišnému otisku.
- Z rozbaleného archivu proběhlo spuštění WPF s místním runtime, příjem základního vzorku, přijetí první dávky ETW se zvýšenými právy a standardní ukončení pomocníka přes UI. Ověření proběhlo na vývojovém PC. Test na čistém systému a podpis Authenticode patří do milníku vydání.
- Kontrolní otisk SHA-256 pro tento konkrétní ZIP je `6da4e13126281ec12c8ee8967396a2d7e6639a8216a7997c4b8a5ae329a080af`. Ověření původu vyžaduje porovnání s otiskem z důvěryhodného zdroje, například s tímto záznamem v oficiálním repozitáři.

## 15. 12. 2026 · M4-03b, složka zveřejněných vydání

- Přenosný ZIP verze 1.0.0 a jeho kontrolní soubor byly zkopírovány do `Vydani/1.0.0`. SHA-256 kopie odpovídá zveřejněnému souboru. Pod novým nadpisem **MonitoringPC365 1.0.0 (Portable)** zůstaly na GitHubu dostupné oba soubory.
- Pravidla ukládají ponechat dvě nejnovější schválené verze. Instalátor a přenosný balíček mají společné číslo i zdrojovou revizi. První vydání má zatím přenosný balíček.

Složka byla následně přejmenována na `releases`. Místní balíček se přesunul do `releases/1.0.0/`. Přehled i stránka verze obsahují přímé stažení zveřejněného ZIPu.

## 15. 12. 2026 · M4-02b, ověření portable na čistých Windows 11

- Ověřen zveřejněný [ZIP verze 1.0.0 (Portable)](https://github.com/OK365dev/MonitoringPC365/releases/tag/v1.0.0-portable) podle SHA-256 uvedeného ve vydání. Čerstvý Windows Sandbox běžel bez sítě a sdílení schránky. Složka se ZIPem byla sdílena pouze pro čtení.
- Stejný balíček se spustil pod běžným místním účtem uvnitř Sandboxu se standardním tokenem a bez systémového .NET 10 x64. Použil `coreclr.dll` z rozbalené složky, otevřel okno, přijal první živý vzorek a po zavření skončil s kódem 0. Sandbox byl po ověření ukončen.
- Na vývojovém PC prošlo samostatné sestavení Release bez chyb a varování i regresní kontrola `--live --ui` včetně živých čítačů, místní roury a diagramu Archify. Čistý test ověřil základní provoz portable balíčku. Podrobné ETW přes UAC, WebView2 a instalátor se v Sandboxu neověřovaly. Hodinový běh zůstává samostatným úkolem M4-01.

## 15. 12. 2026 · M4-03c, instalátor 1.0.0

- Hodinový zátěžový test M4-01 byl na pokyn uživatele pro 1.0.0 přeskočen. Sestavení Release prošlo bez chyb a varování. Příprava instalátoru s NSIS 3.13 prošla v PowerShellu 5.1 i 7.
- V čistém Windows Sandboxu bez sítě byl ověřen pevný cíl v Program Files, zástupce ve Startu, registrace odinstalace a shoda všech 439 položek kontrolního manifestu Portable. Nainstalovaná aplikace přijala první vzorek a po zavření skončila s kódem 0.
- Odinstalace během běhu a opakovaná instalace přes existující adresář byly odmítnuty s kódem 2. Běžná odinstalace skončila s kódem 0. Odstranila soubory aplikace a její údaje z registrace. Zachovala zkušební soubory i neznámou hodnotu registru. Úklid po přerušené instalaci byl zkontrolován staticky.
- Ověřený testovací soubor `MonitoringPC365-1.0.0-setup-win-x64.exe` má 66 038 120 bajtů a SHA-256 `1198fbf6642c743da0f83ff1c73673017efc66d5751c7ecf14f186e2e1230965`. Čeká na schválení zveřejnění. Na vývojovém PC nebyl k dispozici podpisový certifikát. V Sandboxu se ověřoval tichý scénář. Zobrazení UAC a interaktivní průchod instalátorem zůstávají k ověření.

## 15. 12. 2026 · M4-03d, klikací instalace a vydání

- V čerstvém Windows Sandboxu bez sítě a sdílení schránky prošlo spuštění instalátoru dvojklikem, potvrzení českého dialogu a spuštění aplikace z nabídky Start. Kontrola ověřila otevřené okno, zástupce, registraci odinstalace a shodu všech 439 položek manifestu Portable. Odinstalace je ověřená tichým scénářem z M4-03c.
- Na hostitelských Windows 11 Radek potvrdil výzvu UAC a samostatný dialog instalátoru zavřel. Poté byl ověřen ukončený instalační proces a nepřítomnost instalační složky, registrace odinstalace a zástupce na hlavním PC. Ověření UAC vychází z pozorování na hostiteli. V čistém Sandboxu měl parametr `EnableLUA` hodnotu 0.
- Stejný instalační EXE a jeho kontrolní soubor byly přidány ke stávajícímu vydání 1.0.0 a uloženy do `releases/1.0.0/`. EXE stažený z veřejného odkazu má 66 038 120 bajtů a SHA-256 `1198fbf6642c743da0f83ff1c73673017efc66d5751c7ecf14f186e2e1230965`. Podpis Authenticode chybí. Otisky obou původních příloh Portable souhlasí s údaji před zveřejněním instalátoru. [GitHub Releases](https://github.com/OK365dev/MonitoringPC365/releases/tag/v1.0.0-portable)

## 15. 12. 2026 · M5-05 až M5-07, plán lokalizace 1.1

- Do plánu verze 1.1 přibyl výběr jazyka instalátoru a aplikace. Předvolená je čeština, druhá možnost je angličtina. Ve verzi 1.1 vznikne také uživatelské README v angličtině s odkazem z českého README. [Roadmapa](../ROADMAP.md#čeština-a-angličtina)

## 15. 12. 2026 · M5-01, přehled RAM

- Karta **Paměť** ukazuje využitou, dostupnou a celkovou fyzickou RAM, potvrzenou paměť a její limit, graf a deset největších pracovních sad. Sdílí pauzu, výběr času a nejvýše 60 minut historie s kartou **Přehled**. Sběr používá stávající uživatelská oprávnění a běžný vzorkovací cyklus. [Zdroj měření](ARCHITECTURE.md#přijatá-rozhodnutí--15-12-2026)
- Release s varováními jako chybami prošlo s nulou varování a chyb. Běžné kontroly a `--live --ui` ověřily výpočty a neznámé hodnoty, živý snímek, pořadí pracovních sad, pauzu, výběr, návrat naživo a vypršení historie. Nezávislá revize vedla k doplnění názvu grafu pro asistivní technologie a viditelného zaměření klávesnicí. Automatický test název a možnost zaměření ověřil.
- Ve vývojovém sestavení byla karta otevřena kliknutím. Souběžné porovnání s čítači Windows přes CIM dalo shodu celkové fyzické paměti a limitu potvrzení na dvě desetinná místa v GiB. Během zkušební alokace 128 MiB se průběžné hodnoty ze dvou odečtů s odstupem přibližně čtyř sekund lišily nejvýše o 0,17 GiB. Vlastní zkušební proces se ukončil po uplynutí intervalu.
- Ruční porovnání přímo s oknem Správce úloh a zkouška pomocí čtečky obrazovky jsou součástí ověření verze M5-04. [Testovací postup](TESTING.md#ruční-kontrola-ram)

## 15. 12. 2026 · M5-02, souborová cache

- Karta **Paměť** zobrazuje rezidentní systémovou souborovou cache a celkovou standby včetně společného časového grafu. Chybějící údaje mají vlastní stav. Release s varováními jako chybami, regresní kontroly a `--live --ui` prošly. Nezávislá revize vedla k opravě vykreslení izolovaných platných vzorků včetně nuly. [Čítače a hranice oprávnění](ARCHITECTURE.md#přijatá-rozhodnutí--15-12-2026)
- Nainstalovaný RAMMap 1.62 na hlavním PC neukázal čitelné údaje. Porovnání proběhlo se samostatným podepsaným RAMMap 1.64 v čistém Windows Sandboxu bez sítě a sdílení schránky. Oba nástroje měřily tentýž systém, každý ve vlastním okamžiku. [Postup kontroly](TESTING.md#kontrola-souborové-cache-pomocí-rammap)

| Fáze | Standby v monitoru | Standby v RAMMap | Odchylka |
| --- | ---: | ---: | ---: |
| Před opakovaným čtením | 1 831,21 MiB | 1 836,96 MiB | 0,31 % |
| Po třech čteních | 1 883,42 MiB | 1 887,53 MiB | 0,22 % |

- Test třikrát přečetl vlastní 64MiB soubor, celkem 192 MiB. V kartě **File Summary** měl soubor v obou snímcích 64 MiB ve standby. Mezi snímky s časovým odstupem se promítla také běžná správa paměti systému.
- Rezidentní souborová cache má vlastní čítač. V obou fázích se její vzorek v aplikaci shodoval na bajt s následným odečtem `SystemCacheResidentBytes` přes CIM. RAMMap poskytl souhrn standby a kontrolu konkrétního souboru. [Popis RAMMap](https://learn.microsoft.com/en-us/sysinternals/downloads/rammap) · [Význam rezidentní cache](https://learn.microsoft.com/en-us/windows-server/administration/performance-tuning/subsystem/cache-memory-management/troubleshoot)

## 16. 12. 2026 · M5-03, náhled schránky

- Tlačítko na kartě **Schránka** otevře nativní náhled prostého textu s limitem 4 096 jednotek UTF-16. U obrázků, souborů a formátovaného textu zobrazí zjištěný typ. Náhled se při zavření vyčistí. [Pravidla čtení a životního cyklu](ARCHITECTURE.md#přijatá-rozhodnutí--16-12-2026)
- Release s varováními jako chybami, regresní kontroly a `--live --ui` prošly. Syntetické scénáře ověřily neplatné Unicode, zkrácení na hranici páru UTF-16, ukončení čekání a nejvýše jedno běžící čtení. Revize ověřila oddělení od historie měření a datových výstupů.
- V čistém Windows Sandboxu s vypnutou sítí a přesměrováním schránky prošly prázdný stav, Unicode, obsazená schránka a čtení po uvolnění, přesný limit, zkrácení i rozpoznání obrázku, souboru a formátovaného textu. Zkouška otevřela náhled dvakrát přes tlačítko a ověřila vyčištění i načtení čerstvého vzorku. Při chybějící nebo povolené deklaraci přesměrování test skončil před operací se schránkou. [Testovací postup](TESTING.md#m5-03--ruční-kontrola-náhledu-schránky)

## 16. 12. 2026 · M5-05, lokalizace aplikace

- Hlavní přehled, paměť, schránka, detaily procesů, ETW a místní diagram Archify používají české a anglické prostředky. V novém profilu je výchozí čeština. Změnu jazyka lze uložit v dialogu **O aplikaci / About** a projeví se při příštím spuštění. [Nastavení jazyka](ARCHITECTURE.md#přijatá-rozhodnutí--16-12-2026)
- Nezávislá revize a regresní kontroly ověřily paritu 658 klíčů a parametrů, volbu kultury i oddělené kódování lokalizace Archify podle kontextu. Sestavení Release prošlo s nulou chyb a varování. Živé kontroly `--live --ui` prošly v češtině i angličtině včetně dialogů, syntetické schránky, tabulek ETW a vykreslení Archify.
- V čistém Windows Sandboxu proběhlo prvotní spuštění v češtině, uložení angličtiny, běžné spuštění v angličtině a návrat do češtiny po změně. Anglické spuštění s `--language en` použilo jednorázovou volbu při uložené češtině. Oba jazyky byly viditelné v přehledu, detailu procesu i diagramu. Zkušební balíček obsahoval jazykovou sestavu `en/MonitoringPC365.resources.dll`.
- Lokalizace instalačního průvodce a předání jeho volby aplikaci patří do úkolu M5-06. [Testovací postup](TESTING.md#m5-05--ověření-jazyka-aplikace)

## 16. 12. 2026 · M5-06, jazyk instalátoru

- Kandidát 1.1.0 prošel ve dvou samostatných čistých prostředích Windows Sandbox. Nabídka předvolila **Czech**. Potvrzení i dokončení instalace se zobrazily česky po potvrzení výchozí volby a anglicky po výběru **English**. Ve stejném jazyce se otevřelo hlavní okno při prvním i druhém spuštění přes zástupce Startu bez parametrů pod běžným účtem bez uložené volby. [Testovací postup](TESTING.md#m5-06--jazyk-instalátoru)
- Nezávislá revize vedla ke kontrole nadřazených složek před jejich potomky. Release s varováními jako chybami prošlo s nulou varování a chyb. Regresní kontroly a `--live --ui` prošly v obou jazycích. Sestavení instalátoru prošlo v PowerShellu 5.1 i 7. Při obou klikacích instalacích se shodovaly otisky všech 428 souborů z přenosného ZIPu.
- Zrušení anglického zkušebního průvodce před instalací nezanechalo registraci, instalační složku ani zástupce. V dalším čistém Sandboxu finální tichá instalace s `/S` nastavila češtinu. Tichá odinstalace odstranila všechny tři položky. Ruční kontrola obou jazyků odinstalátoru, scénáře selhání instalace a souběžné spuštění přenosné kopie patří do ověření vydání. [Pravidla pro volbu jazyka](ARCHITECTURE.md#přijatá-rozhodnutí--16-12-2026)

## 16. 12. 2026 · M5-07, anglické README

- Český a anglický návod mají vzájemné odkazy nahoře. Anglický postup zachovává popisky ovládacích prvků aktuálně vydané české aplikace. Oba návody uvádějí volbu jazyka instalátoru a další novinky v části věnované plánované verzi 1.1. [Český návod](../README.md) · [Anglický návod](../README.en.md)
- Ověřena dostupnost stránky vydání a přímých odkazů na instalátor EXE a Portable ZIP 1.0.0 dílčím stažením z GitHubu bez přihlášení. Oba stažené kontrolní soubory SHA-256 se shodovaly se soubory v repozitáři. [Vydání 1.0.0](https://github.com/OK365dev/MonitoringPC365/releases/tag/v1.0.0-portable)
- Vykreslení Markdownu na GitHubu obsahovalo v obou návodech dva snímky s alternativními popisky. Vizuální kontrola ověřila hlavní okno, přehled zápisů a viditelné označení simulace. Kontrola odkazů ověřila cíle včetně kotvy roadmapy. Release s varováními jako chybami a základní regresní kontroly prošly. [Popis snímků](clanek/Popisky.md)

## 16. 12. 2026 · M5-04, ověření RAM, cache a schránky

- Kandidát 1.1.0 zobrazil pod běžným účtem v češtině i angličtině fyzickou a potvrzenou RAM, pracovní sady, rezidentní cache a standby. Pauza zachovala čas i hodnoty. Výběr, šipky a Esc pracovaly se stejnou historií obou grafů. Zavření okna v samostatných bězích pod stejným účtem jako čtečka skončilo s kódem 0. Hodinový zátěžový test byl vynechán. Vypršení hodinové historie ověřila regresní zkouška s připravenými snímky. [Testovací postup](TESTING.md#ruční-kontrola-ram)
- Při společném odečtu v 20:23:54 ukázal monitor 6,00 GiB celkové, 4,00 GiB dostupné a 2,00 GiB využité fyzické RAM. Sledování prostředků ukázalo 6 142 MiB celkové a 4 097 MiB dostupné. Zbývajících 2 045 MiB tvořilo 2 012 MiB používané a 33 MiB změněné paměti. Standby byl 1 578 MiB oproti 1 578,52 MiB v monitoru. Správce úloh v Sandboxu skončil s `c0000005`.
- Po opětovné obnově RAMMap 1.64 činil rozdíl standby 0,66 % v českém odečtu a 0,71 % v anglickém. Odečty proběhly v průběhu jednoho obnovení zobrazeného v témže snímku. Rezidentní cache se v obou bězích shodovala na bajt s následným čítačem CIM. [RAMMap](https://learn.microsoft.com/en-us/sysinternals/downloads/rammap) · [Čítač rezidentní cache](https://learn.microsoft.com/en-us/windows-server/administration/performance-tuning/subsystem/cache-memory-management/troubleshoot)
- Izolovaná zkouška náhledu prošla v obou jazycích s vypnutým přesměrováním schránky. Ověřila prázdný a obsazený stav, Unicode, nový vzorek po opětovném otevření, limit a zkrácení, nepodporované formáty a vyčištění zobrazených polí. [Testovací postup schránky](TESTING.md#m5-03--ruční-kontrola-náhledu-schránky)
- Oba grafy převzaly fokus klávesnicí i se zapnutým Předčítáním. Kontroly UI Automation ověřily přístupné názvy. Rekapitulace řeči v Sandboxu v daném scénáři zobrazovala hlášení „Žádná položka v zobrazení“ i při zaměření záložky. [Příručka Předčítání](https://support.microsoft.com/en-us/accessibility/windows/narrator/complete-guide-to-narrator)
- Release s varováními jako chybami prošlo s nulou varování a chyb. Regresní kontroly a krátké `--live --ui` prošly v češtině i angličtině. Příručka a čtyři místní snímky se simulovanými daty pokrývají oba jazyky. Revize ověřila ochranné podmínky živé schránky a vedla k odmítnutí chybných parametrů generátoru. [Příručka](PRIRUCKA.md#paměť-a-cache)

Dne 17. 12. prošla také kontrola přesné shody obou názvů grafů s českými a anglickými jazykovými prostředky. Při dalším pokusu na hostiteli zabránil ovládání Správce úloh rozdíl úrovní oprávnění. Připojení k oknu Předčítání skončilo chybou při identifikaci procesu okna.

Radek Vlach schválil uzavření M5-04 v rozsahu provedených zkoušek. Před vydáním 1.1 se přeskočily přímé porovnání se Správcem úloh, ověření slovního výstupu čtečky a hodinový zátěžový test.

## 17. 12. 2026 · Vydání 1.1.0

- Radek Vlach schválil zveřejnění. Portable ZIP a instalátor Windows 11 x64 vznikly ze stejné revize `941e08f11afbce2aa05629a776929d9a27d120c7`. Tag `v1.1.0` ukazuje na tuto revizi. [Vydání 1.1.0](https://github.com/OK365dev/MonitoringPC365/releases/tag/v1.1.0)
- V čistých Windows 11 Sandbox prošlo spuštění Portable v obou jazycích, česká i anglická instalace a odinstalace a opakované spuštění ze Startu s vybraným jazykem. Kontrola ověřila shodu 439 souborů v Portable ZIP a v obou instalacích. Instalátor je bez digitálního podpisu. Požadavek na oprávnění správce je v manifestu a zobrazení výzvy UAC se u finálního kandidáta samostatně neopakovalo.
- Po zveřejnění proběhlo úplné stažení obou balíčků i obou souborů SHA-256 bez přihlášení. Velikosti a otisky všech čtyř souborů se shodují se schválenými kopiemi. V GitHub Releases i v místní složce jsou k dispozici verze 1.1.0 a 1.0.0. [Přehled vydání](../releases/README.md)
