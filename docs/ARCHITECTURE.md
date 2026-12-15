# Architektura a rozhodnutí

## Přijatá rozhodnutí · 14. 12. 2026

**ADR-01 · Lokální desktop.** C# a WPF na .NET 10 pro Windows 11 x64. Uživatel spouští aplikaci ručně. Výchozí režim běží s právy uživatele, bez služby, síťového posluchače a ukládání měření na disk.

**ADR-02 · Dva pohledy na přenosy.** Pro graf čteme souhrn čítačů PhysicalDisk přes PDH. Anglické názvy předáváme jazykově nezávislým API. Procesové čítače obsahují také síť a zařízení. Souběh přenosu a diskové špičky je vodítko. Až ETW poskytne podklady pro rozlišení konkrétních operací. [PDH](https://learn.microsoft.com/en-us/windows/win32/api/pdh/nf-pdh-pdhaddenglishcounterw) · [GetProcessIoCounters](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-getprocessiocounters)

**ADR-03 · Historie v RAM.** Zhruba jednou za sekundu vzniká snímek. Rychlosti vycházejí z rozdílu kumulativních čítačů za skutečný uplynulý čas. Proces je určen PID a časem vzniku. Nový proces potřebuje dva odečty pro výpočet rychlosti. Výpadek nebo chybějící oprávnění musí zůstat odlišitelné od nulové zátěže.

**ADR-04 · Vyhledávání a pauza.** Pro hledání uchováváme ve snímku všechny dostupné procesy. Nahrazuje se původní výběr nejaktivnějších řádků z M1. Shodné názvy stejné instance procesu sdílejí řetězec mezi sousedními vzorky. Historie průběžně vyřazuje staré snímky při překročení 60 minut, 3 600 snímků nebo dvou milionů řádků. Pauza drží čas konce viditelného okna, příjem nových snímků pokračuje. Vypršení dat má přednost před pauzou.

**ADR-05 · Detail disku.** Rozšíření ADR-02 o jednotlivé instance PhysicalDisk. Čítače spojujeme podle názvu instance. Chybějící metrika zůstane nedostupná. Průměry rychlostí, aktivity a IOPS vážíme délkou intervalu, latenci počtem operací. Mezery delší než tři sekundy vypouštíme z výpočtu. Tabulka procesů zobrazuje celosystémový snímek ke konci výběru. [Dokumentace PDH](https://learn.microsoft.com/en-us/windows/win32/api/pdh/nf-pdh-pdhgetformattedcounterarrayw)

**ADR-06 · Identita a původ procesu.** Při prvním odečtu uložíme cestu ze stejného handle jako čas vytvoření. Metadata a vložený podpis aktuálního souboru čteme až po kliknutí. WinVerifyTrust používá místní cache. Text výrobce v metadatech může vyplnit autor souboru, podepisujícího proto bereme z ověřeného řetězce. Jméno AWCC získá konkrétní vysvětlení jen při shodě produktu a ověřeného podpisu Dell. [Funkce Alienware Command Center](https://www.dell.com/support/kbdoc/en-us/000179513/alienware-command-center-quick-guide) · [WinTrust](https://learn.microsoft.com/en-us/windows/win32/api/wintrust/ns-wintrust-wintrust_data)

**ADR-07 · Trasa a síť.** Toolhelp se používá při otevření detailu. U živé instance musí souhlasit čas vytvoření. Řetězec končí při chybějícím či novějším rodiči, cyklu nebo po osmi úrovních. Původ spuštění sám nedokazuje konkrétní operaci. Archify 3.3.5 poskytuje předem vykreslenou šablonu v adresáři `src/MonitoringPC365/Trace`. Za běhu se do ní doplňují pouze omezené textové hodnoty. WebView2 ji načte v soukromém režimu z paměti. Příchozí požadavky na soubory a web, externí navigaci, stahování a nová okna blokujeme. Výslovné vyhledání ve výchozím prohlížeči předává Googlu pouze URL kódovaný název souboru.

**ADR-08 · Volitelný sběr ETW.** WPF vytváří místní jednosměrnou rouru pro aktuální účet s náhodným identifikátorem. Přes UAC spustí samostatný program ze složky aplikace. Obě strany kontrolují PID protistrany, pomocník navíc cestu hostitelského programu. Po připojení odesílá dávky událostí, včetně prázdných zpráv při nečinnosti. Rozhraní pomocníka nepřijímá žádné příkazy. Připojení má časový limit. Zrušení UAC, chyba připojení nebo ukončení ETW zachovává základní přehled.

Pomocník otevře vlastní náhodně pojmenovanou relaci Microsoft TraceEvent s NoRestartOnCreate. Sleduje ukončení monitoru a stav spojení. Odpojení, ukončení UI nebo překročení limitu pro zápis do roury vede k ukončení vlastní relace. Násilné ukončení samotného pomocníka může zanechat aktivní relaci, což vyžaduje samostatnou kontrolu před vydáním. [Microsoft TraceEvent](https://www.nuget.org/packages/Microsoft.Diagnostics.Tracing.TraceEvent/4.0.2)

**ADR-09 · Význam událostí.** DiskIO nese číslo disku, FileIO představuje požadavek na soubor. Dva pohledy se nesčítají. Rozhraní používá čas události, číslo disku a podle zvoleného detailu také PID s časem vytvoření. Všeobecný přehled ponechá i neověřené procesy nebo neznámou cestu. Limit přenosové fronty je 8 192 položek, velikost zprávy nejvýše 1 MiB a 96 událostí. Při zahlcení se počítají zahozené události. Historie je omezena na 32 768 událostí a 60 minut. Úplná cesta se zobrazuje v lokální tabulce. Archify dostává zkrácený souhrn.

**ADR-10 · Čas a objem zápisu.** Rozšíření ADR-09. Součet zápisů se počítá před omezením počtu řádků. První a poslední zápis určujeme podle nejnižšího a nejvyššího času události zápisu v každé skupině. Čtení tento rozsah nemění. Cesta k největšímu zobrazenému zápisu s ověřenou identitou je v nativním záhlaví okna Archify, mimo HTML a export WebView2. Při zastavení sběru zavíráme spojení a nejvýše osm sekund čekáme na ukončení pomocníka.

**ADR-11 · Identita přes UAC.** Upřesnění ADR-08. Implementace [klienta .NET 10](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.IO.Pipes/src/System/IO/Pipes/NamedPipeClientStream.Windows.cs#L187-L198) porovnává vlastníka tokenu. Ten se může při zvýšení oprávnění lišit. Proto server výslovně nastaví vlastníka a jediné přístupové pravidlo podle [SID uživatele](https://learn.microsoft.com/en-us/dotnet/api/system.security.principal.windowsidentity.user?view=net-10.0). Pomocník před přenosem ověří vlastníka roury vůči svému uživatelskému SID. Kontroly PID na obou koncích a cesty k monitoru zůstávají.

**ADR-12 · Přiřazení a stránkování.** Aktualizuje ADR-09. Při chybějícím PID se na stejném handle vlákna ověří čas vzniku a [vlastník vlákna](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-getprocessidofthread). Nepotvrzená identita neprojde filtrem detailu procesu. Z [FileIO](https://learn.microsoft.com/en-us/windows/win32/etw/fileio-readwrite) vypouštíme požadavky s příznakem [IRP_PAGING_IO](https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/wdm/ns-wdm-_irp), aby se do přímých požadavků nepřičítalo stránkování. DiskIO tento filtr nemá. Fronta nyní pojme 16 384 položek, čekání na další dávku přeruší příchozí událost. Při nečinnosti je interval zpráv půl sekundy.

**ADR-13 · Životnost dat a identity.** Doplňuje ADR-03, ADR-08 a ADR-12. Vyřazování přenosů se řídí časem události i při opožděném doručení. Údržba historie a stavu ETW v hlavním okně běží jednou za sekundu nezávisle na úspěchu základního měření. Po 12 sekundách čekání na připojení a první zprávu nebo po 6 sekundách bez další zprávy se přeruší čtení. Při každém přenosu kontroluje sběrač čas vzniku procesu přes [ProcessQuery](../src/MonitoringPC365.Collector/ProcessQuery.cs). Shoduje-li se PID i čas, lze znovu použít název. Čas události před vznikem aktuálního procesu vede k neověřené identitě.

## Navrženo pro M3

**Řízení procesů.** Oddělit sběr od ručního zásahu. Přijímat jen konkrétní operace, žádný libovolný příkaz. Pro potvrzené ukončení ověřit čas vzniku a oprávnění na stejném živém handle, na kterém má akce proběhnout. Historické PID samo nestačí. Nepovolit kritické, chráněné ani neověřené cíle. Běžné zavření respektuje dialog o uložení práce. U služeb ověřit povolený název, stav, podporu zastavení a běžící závislosti.

**Soukromí.** Cesty k souborům a účty mohou být osobní. Do projektových záznamů ukládat souhrny a anonymizované příklady. Při zavření uvolnit prostředky a zahodit historii.

## Navrženo pro M5 · Paměť a schránka

**Schránka.** Číst při výslovném místním požadavku v běžném uživatelském kontextu. Zobrazit omezený náhled bez vykonávání obsahu a aktivních odkazů. Obsah držet pouze po dobu zobrazení náhledu, mimo historické snímky, ETW, WebView2, výpisy i export. Připravit chování pro dočasně nedostupnou schránku a velikostní limity podle formátu.

Rozsah a pořadí ověření popisuje [roadmapa M5](../ROADMAP.md#m5--verze-11--schránka-a-paměť).

## Přijatá rozhodnutí · 15. 12. 2026

**ADR-14 · Přehled RAM.** Běžný sběr čte systémové počty stránek jedním voláním `K32GetPerformanceInfo`. Násobení velikostí stránky dává počet bajtů. Využití fyzické paměti vychází z rozdílu celkové a dostupné fyzické paměti. Hodnoty commit a jeho limit popisují samostatnou systémovou veličinu. Živý přehled, graf a detail paměti používají stejnou historii a volbu času. Seznam největších pracovních sad využívá údaje z již pořízeného snímku procesů. Pracovní sady mohou zahrnovat sdílené stránky. [GetPerformanceInfo](https://learn.microsoft.com/en-us/windows/win32/api/psapi/nf-psapi-getperformanceinfo) · [Význam počtů stránek](https://learn.microsoft.com/en-us/windows/win32/api/psapi/ns-psapi-performance_information) · [Pracovní sada procesu](https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.process.workingset64)

**ADR-15 · Souborová cache a standby.** Běžný vzorkovací cyklus čte velikost rezidentní části systémové souborové cache z anglického čítače PDH `Memory\System Cache Resident Bytes`. Celková standby je součet čítačů `Standby Cache Reserve Bytes`, `Standby Cache Normal Priority Bytes` a `Standby Cache Core Bytes`. Je součástí dostupné RAM a systém ji může znovu využít. Zobrazujeme ji vedle rezidentní cache jako samostatnou veličinu. Chybí-li některý čítač standby, celý její součet je nedostupný. Historie zachovává stávající časový a paměťový limit. Sběr funguje s běžnými uživatelskými právy. [Čítače paměti Windows](https://learn.microsoft.com/en-us/windows/win32/memory/memory-performance-information) · [Systémová souborová cache](https://learn.microsoft.com/en-us/windows-server/administration/performance-tuning/subsystem/cache-memory-management/troubleshoot)

## Distribuční balíčky

**Instalátor 1.0.0.** [Sestavovací skript](../tools/installer/README.md) ověří zveřejněný přenosný ZIP a použije všechny jeho aplikační soubory. Instalátor vyžádá oprávnění pro zápis do Program Files a založí vlastní zástupce a registraci odinstalace. Aplikace se spouští samostatně. Odinstalátor pracuje se seznamem souborů z balíčku, před mazáním ověřuje cíl a zachová cizí soubory i neznámé hodnoty registru.

Nová rozhodnutí přidávej s datem, důvodem a dopadem. Při změně označ původní rozhodnutí jako nahrazené.
