# Ověření MonitoringPC365

Příkazy spouštěj z kořene projektu v PowerShellu na Windows 11 x64 s .NET 10 SDK. Běžné měření zkoušej pod uživatelským účtem.

```powershell
dotnet build tests/MonitoringPC365.Checks -c Release -warnaserror
dotnet run --project tests/MonitoringPC365.Checks -c Release --no-build
dotnet run --project tests/MonitoringPC365.Checks -c Release --no-build -- --live --ui
```

První běh kontroluje výpočty z umělých vzorků, ztracené údaje, změnu identity PID, limit počtu snímků a vypršení historie. Druhý navíc čte živé čítače Windows a otevře na pět sekund okno. Ověřuje přepnutí snímku, návrat k živým hodnotám, vypršení výběru a příchod měření do tabulky. Při omezení přístupu k čítačům může živá kontrola selhat. Zaznamenej prostředí a konkrétní nedostupnou metriku.

Kontroly také ověřují vyhledání neaktivního procesu, filtrování, řazení s neznámou hodnotou, omezení počtu řádků a vážení diskových údajů. Zkouška okna navíc prověřuje pauzu, zachování seznamu při příchodu nového vzorku, změnu filtru a řazení, přepnutí disku, interval a návrat k aktuálním datům.

## Ruční kontrola

Před ručními zkouškami spusť i výše uvedené regresní kontroly. Zahrnují opožděné přenosy při naplnění fronty, hodinovou hranici, výměnu procesu bez doručené události, neodpovídajícího pomocníka a stav zobrazení bez dalšího vzorku. Test WebView2 kontroluje skutečné nastavení profilu po vykreslení. Rozsah a omezení shrnuje [zpráva z revize](REVIEW-2026-12-14.md).

U vydání 1.0.0 se hodinový běh přeskočí. Regresní test vypršení historie použije simulovanou hodinovou hranici.

1. Spusť aplikaci. Při kopírování vlastního většího souboru sleduj čtení a zápis. Vliv cache může posunout fyzický přenos v čase.
2. Vyber špičku myší. Šipkami procházej vzorky, přepni řazení a ověř stejný čas grafu i tabulky. Esc při zaměření grafu nebo tlačítko vrátí živý přehled.
3. Přepni časová okna 1, 5 a 60 minut. Po 61 minutách ověř vypršení nejstaršího vzorku, po uspání mezeru a po novém spuštění prázdnou historii.
4. Porovnej CPU a RAM se Správcem úloh a disky s čítači PhysicalDisk v nástroji Perfmon. Zaznamenej dobu měření, interval vzorkování a odchylku. U procesů zohledni souhrn všech typů I/O.
5. Změř paměť, čas CPU a vlastní zápisy monitoru po zahřátí a po hodině. Porovnej s klidovým stavem, ověř odezvu při změně velikosti okna i při 150% měřítku.
6. Zavři okno a ověř ukončení procesu. Výsledek a zbývající omezení přidej do [deníku](LOG.md).
7. Při pozastavení odroluj do středu tabulky, počkej několik vzorků a ověř zachování řádků i pozice. Otestuj hledání, kombinaci s filtrem a dvojí kliknutí na záhlaví s odstupem. Po obnovení ověř zachování filtru.
8. Tažením v obou směrech vyber stejný interval v grafu disku. Porovnej průměry a čas posledního snímku u procesů. Změň disk a ověř, že se graf vztahuje k vybrané instanci.
9. Otevři detail řádku Enterem a myší. Porovnej jeho čas a hodnoty s tabulkou. U ukončeného procesu zkontroluj, že se za něj nevydává jiná instance stejného PID. V Archify ověř čitelnost a reakci při kliknutí na uzel. Dotaz pro internet kontroluj v nápovědě tlačítka.

## Ruční kontrola RAM

Porovnání prováděj na stejném počítači a ve stejnou dobu. Ve Správci úloh otevři **Výkon → Paměť** a v monitoru záložku **Paměť**. Počkej na ustálení alespoň dvou po sobě jdoucích vzorků. Zaznamenej časy a interval vzorkování. Porovnávej využitou, dostupnou a celkovou fyzickou paměť se stejně pojmenovanými údaji Správce úloh. Potvrzenou paměť porovnávej samostatně s hodnotami potvrzené paměti a limitem potvrzení. Tyto údaje neodečítej od fyzické paměti. Hodnotu pracovní sady procesu porovnávej pouze se sloupcem Správce úloh pro pracovní sadu. Zobrazená pracovní sada může zahrnovat sdílené stránky.

Pro bezpečnou zkoušku můžeš spustit vlastní krátký proces, který si vyhradí a postupně zapíše nejvýše 128 MiB a poté paměť uvolní. Následující příkaz běží v PowerShellu 5.1 i 7 a cílí pouze na svůj vlastní proces.

```powershell
$sample = Start-Job -ScriptBlock {
    $bytes = 128MB
    $memory = [byte[]]::new($bytes)
    for ($i = 0; $i -lt $memory.Length; $i += [Environment]::SystemPageSize) {
        $memory[$i] = 1
    }
    $PID
    Start-Sleep -Seconds 30
    [GC]::KeepAlive($memory)
}
```

Před spuštěním zaznamenej výchozí stav. Příkaz `Receive-Job -Job $sample -Keep` vypíše PID vlastního zkušebního procesu, jakmile se paměť naplní. Počkej na ustálené vzorky a poznamenej maximum i čas. Po automatickém skončení úlohy ověř návrat hodnot směrem k výchozímu stavu a použij `Remove-Job -Job $sample`. K dřívějšímu ukončení úlohy slouží `Stop-Job -Job $sample`. Sleduj samostatně změnu pracovní sady procesu a změnu systémové potvrzené paměti. Změnu dostupné a využité fyzické paměti může ovlivnit správce paměti Windows i ostatní procesy. Odchylku mezi nástroji zapisuj jen pro odpovídající metriku a časové okno. Záznam o ověření obsahuje jen souhrnné hodnoty a údaje o zkušebním procesu.

Při zapnuté pauze ověř, že graf i tabulka zůstávají na stejném historickém vzorku, zatímco nové vzorky přicházejí na pozadí. Po obnovení musí přehled přejít k aktuálním údajům. Opakuj ruční porovnání při návratu k živým hodnotám, aby se historický čas nemíchal s aktuálním odečtem Správce úloh.

### Kontrola souborové cache pomocí RAMMap

Na stejném počítači otevři RAMMap a monitor ponech spuštěný s běžnými uživatelskými právy. Aktualizuj snímek RAMMap z nabídky **File → Refresh** nebo klávesou F5. Na kartě **Use Counts** porovnej sloupec **Standby** v řádku **Total** s hodnotou **Pohotovostní (standby)** na kartě **Paměť** v monitoru. Hodnotu RAMMap v KiB vyděl 1 024, pokud monitor ukazuje MiB. Odečty pořiď ve stejném časovém okně a zaznamenej jejich odstup a odchylku.

Pro opakovatelnou kontrolu použij vlastní neosobní testovací soubor o velikosti nejvýše 64 MiB. V **File Summary** najdi jeho řádek, pak soubor opakovaně přečti přes běžné čtení s vyrovnávací pamětí. Po obnovení snímku porovnej údaje o testovacím souboru a po skončení vlastní soubor odstraň. Stav systému ponech bez zásahu do obsahu cache. Řádek **Mapped File** a jeho sloupec **Active** v RAMMap pomáhají diagnostikovat přítomnost souborových stránek v RAM. Pro číselné ověření **System Cache Resident Bytes** použij stejnojmenný čítač z třídy CIM `Win32_PerfFormattedData_PerfOS_Memory`. Do deníku patří jen souhrnné údaje, odchylky a výsledky pro vlastní zkušební soubor. [Karty RAMMap](https://learn.microsoft.com/en-us/sysinternals/downloads/rammap) · [Čítače cache Windows](https://learn.microsoft.com/en-us/windows-server/administration/performance-tuning/subsystem/cache-memory-management/troubleshoot)

## Živá kontrola ETW ve Windows 11

Volitelná kontrola používá zvláštní sestavení. Po potvrzení UAC čeká na první dávku, pak zapíše a načte 64 KiB v novém dočasném souboru s automatickým odstraněním. Kontroluje čas, PID, čas vzniku procesu, jedinečné jméno a oba objemy FileIO. Objem fyzického zápisu uvádí zvlášť. Test neprokazuje zánik systémové relace při pádu.

```powershell
dotnet build src/MonitoringPC365 -c Release -warnaserror -p:EtwCheck=true
& .\src\MonitoringPC365\bin\EtwProbe\Release\net10.0-windows\MonitoringPC365.exe --check-etw
```

Kód 0 znamená úspěch, 3 zrušenou výzvu UAC, 4 chybu měření, 5 chybějící začátek sběru, 6 neúplné přiřazení a 7 chybu oznámenou pomocníkem.

1. Spusť monitor s běžnými právy. Odmítni UAC a ověř pokračování základních čítačů. Poté zahaj novou relaci a potvrď samostatný pomocný program.
2. Ve vlastním testovacím adresáři zapiš a načti soubor s jedinečným názvem. Ponech testovací proces otevřený. Zaznamenej časy operací a vyčkej na doručení událostí.
3. Vyber interval a ověř zdroj, cestu a objem souborového požadavku. Porovnej fyzické přenosy s WPA s ohledem na cache. Přepni na jiný fyzický disk a ověř výběr. Detail procesu musí odpovídat konkrétní instanci. Zkontroluj i souhrn v Archify.
4. Zopakuj se zaniklým krátkým procesem. Ověř, že nejistá identita nezpůsobí záměnu. Zkontroluj hlášení ztrát při vysokém provozu.
5. Ukonči ETW, pak zavři monitor při nové aktivní relaci. V izolovaném testovacím prostředí vyzkoušej i pád vlastního testovacího UI. Zkontroluj uvolnění pomocníka a jeho relace. Ponech ostatní systémové relace nedotčené.

## Licenční soubory v distribučním balíčku

Po sestavení distribučního balíčku ověř, že složka `Trace` obsahuje soubory `LICENSE`, `NOTICE`, `LICENSE-MIT` a `THIRD_PARTY_NOTICES.md` z vydání Archify uvedeného ve šabloně. Vložená šablona obsahuje označení úprav a text licence písma JetBrains Mono. Tyto údaje zachovej také při aktualizaci Archify.

## Spuštění portable na čistých Windows 11

1. Použij čisté Windows 11 x64 bez samostatně instalovaného .NET 10. V [Windows Sandboxu](https://learn.microsoft.com/en-us/windows/security/application-security/application-isolation/windows-sandbox/) vypni síť a sdílení schránky a mapuj složku se schváleným ZIPem jen pro čtení.
2. Porovnej SHA-256 ZIPu s otiskem z oficiálního vydání. Rozbal jej do nové složky uvnitř testovacího systému.
3. Spusť `MonitoringPC365.exe` jako běžný uživatel. Ověř otevření okna, načtení přibaleného runtime a aktivaci tlačítka **Soubory ETW** po příchodu prvního vzorku.
4. Zavři aplikaci a ověř, že její proces skončil. Zapiš výsledek, stav .NET a roli účtu do deníku. Podrobné měření ETW, WebView2 a instalátor ověř samostatně.

## Instalace a odinstalace na čistých Windows 11

1. Připrav [instalátor](../tools/installer/README.md), ověř jeho SHA-256 a spusť ho v čistém [Windows Sandboxu](https://learn.microsoft.com/en-us/windows/security/application-security/application-isolation/windows-sandbox/) nebo na testovacím počítači. Ověř umístění v `Program Files`, zástupce ve Startu a položku odinstalace v nastavení.
2. Porovnej soubory instalace s manifestem SHA-256 ověřeného přenosného ZIPu téže verze. Spusť aplikaci a ověř příchod prvního vzorku.
3. Ověř odmítnutí přeinstalace přes existující instalaci. Při běžící aplikaci ověř, že se odinstalace zastaví a stav instalace zůstane zachovaný.
4. Po zavření aplikace spusť odinstalaci. Ověř odstranění souborů z instalátoru, zástupce a záznamu v nastavení. V izolovaném testovacím systému použij neosobní zkušební soubor v instalační složce i v profilu a ověř, že oba zůstaly zachované.

## Podklady pro článek

Po běžném sestavení spusť z kořene projektu následující příkaz. Vytvoří nebo nahradí šest PNG v `docs/clanek`. Nepoužívá živé měření ani soubory v modelové složce Atlas. Diagram potřebuje WebView2.

```powershell
& .\tests\MonitoringPC365.Checks\bin\Release\net10.0-windows\MonitoringPC365.Checks.exe --article
```

Ověř 64 MiB ve výběru, 32 MiB u největšího výstupu, pomlčky u čteného manifestu a označení SIMULACE na všech snímcích. Kontrola `--ui` navíc ověřuje malou a velkou ikonu okna přes [WM_GETICON](https://learn.microsoft.com/en-us/windows/win32/winmsg/wm-geticon) a verzi s autorem v dialogu.

Pro ukázky verze 1.1 spusť nástroj s `--article-m5 --language cs` a poté s `--article-m5 --language en`. Zobrazí simulovaný interval měření RAM a cache a náhled předem připraveného textu. Čtyři soubory PNG vzniknou v `.artifacts/article-m5`. Obrazové ukázky nepoužívají systémovou schránku.

## M5-03 · Ruční kontrola náhledu schránky

Spusť Windows Sandbox s nastavením `<ClipboardRedirection>Disable</ClipboardRedirection>`. Aplikaci i testovací vzorky otevři uvnitř izolovaného systému. [Konfigurace Windows Sandbox](https://learn.microsoft.com/en-us/windows/security/application-security/application-isolation/windows-sandbox/windows-sandbox-configure-using-wsb-file) · [Rozhraní schránky Windows](https://learn.microsoft.com/en-us/windows/win32/dataxchg/clipboard)

1. Spusť regresní kontroly podle úvodu tohoto dokumentu. Otevři monitor a ověř, že před stisknutím tlačítka pro náhled schránky se obsah nezobrazuje.
2. V sandboxu zkopíruj z Poznámkového bloku neosobní text „Příliš žluťoučký kůň 🐎“. Vyžádej náhled a ověř diakritiku i znak mimo základní rovinu Unicode. Zopakuj s prázdnou schránkou a ověř odpovídající stav.
3. Zkopíruj delší syntetický text, například řetězec vytvořený v PowerShellu výrazem `'A' * 5000`. Ověř omezení náhledu na 4 096 jednotek UTF-16 a označení zkrácení. Zkus také znak mimo základní rovinu na hranici zkrácení a zkontroluj čitelnost konce.
4. V sandboxu zkopíruj obrázek z Malování a poté vlastní testovací soubor v Průzkumníku. U každého vyžádej náhled a ověř stav nepodporovaného formátu bez zobrazení obsahu souboru.
5. Při dočasně obsazené schránce ověř srozumitelný chybový stav a po uvolnění zopakuj čtení. Zavři náhled během čtení, pokud je to možné, a otevři jej znovu po zkopírování nového vzorku. Ověř, že se zobrazí aktuální vzorek a monitor dál přijímá měření.
6. Ověř, že zavření náhledu odstraní zobrazený text a že opětovné otevření vyžaduje nové čtení na vyžádání. Zkontroluj, že aplikace nemění schránku a neukládá historii jejího obsahu. Do deníku zapiš jen výsledky a omezení ověření.

Automatizovaná zkouška `MonitoringPC365.Checks.exe --clipboard-sandbox` používá skutečnou schránku izolovaného systému a vlastní vzorky. Spouští se uvnitř Sandboxu se vstupní složkou `C:\MpcInput` namapovanou jen ke čtení. Složka obsahuje spouštěcí konfiguraci `clipboard-test.wsb` a soubor `clipboard-sandbox-test.marker` s textem `MonitoringPC365 M5-03 synthetic clipboard test`. Test před přístupem ke schránce ověří účet, marker a výslovně zakázané přesměrování v souboru.

Pro M5-04 spusť stejnou zkoušku s `--clipboard-sandbox --language cs` a poté s `--clipboard-sandbox --language en`. Zkouška ověří jazyk náhledu, stavy prázdné a obsazené schránky, zkrácení, nepodporované soubory a vyčištění náhledu po každém zavření.

## M5-05 · Ověření jazyka aplikace

1. V čistém izolovaném profilu Windows spusť aplikaci bez parametrů. Ověř češtinu a v distribuční složce soubor `en/MonitoringPC365.resources.dll`.
2. V dialogu **O aplikaci / About** vyber angličtinu a výslovně ulož. Zavři aplikaci a spusť ji znovu bez parametrů. Ověř angličtinu.
3. V dialogu ulož češtinu a opět ověř stav po restartu. Spusť samostatně `--language en` a `--language cs`. Každý parametr platí jen pro daný běh. Po každém zavření spusť aplikaci bez parametrů a ověř zachování uložené češtiny. Zopakuj s uloženou angličtinou.
4. V obou jazycích zkontroluj popisky přehledu, paměti, schránky, detailu procesu, ETW a dialogu Archify. Ověř čísla, jednotky a datum podle jazykové kultury. Pro kontrolu překladu schránky nevyžaduj její obsah a kvůli překladu nespouštěj zvýšená oprávnění ETW.
5. Zaznamenej výsledky a případné neověřené kroky bez osobních údajů. Pro kontrolu živého UI lze použít `MonitoringPC365.Checks.exe --live --ui --language en`.

## M5-06 · Jazyk instalátoru

Každý jazyk ověř v samostatném čistém Windows 11 x64 s běžným uživatelským účtem. Použij kandidátní instalátor a přenosný ZIP stejné verze. Postup sestavení je v [příručce instalátoru](../tools/installer/README.md).

| Scénář | Očekávaný výsledek |
| --- | --- |
| První spuštění instalátoru | Předvolena čeština. Zkontroluj české potvrzení, průběh a dokončení. |
| Nová instalace s angličtinou | Vyber angličtinu a ověř anglické potvrzení, průběh a dokončení. |
| Zrušení a tichá instalace | Zruš instalaci před potvrzením a ověř, že nezůstala registrace ani zástupce. V čistém systému spusť tichou instalaci s /S a ověř výchozí češtinu. |
| Spuštění aplikace | V každé instalaci spusť skutečného zástupce ze Startu s běžnými právy dvakrát. Ověř jazyk instalace při prvním spuštění a zachování volby při druhém. |
| Přednost jazyka | Parametr `--language en` nebo `--language cs` platí pro daný běh. Poté má přednost uložená uživatelská volba, jazyk odpovídající instalace a nakonec čeština. S anglickou instalací spusť také přenosnou kopii v čistém profilu a ověř její výchozí češtinu. |
| Odinstalace | Ověř jazyk odinstalátoru podle zvolené instalace. Zkontroluj odstranění zástupce a registrace. Při zrušení ověř zachování registrace a souborů. Při neúspěšné instalaci ověř úklid nebo obnovení registrace. |

Výzva UAC používá jazyk Windows. Zaznamenej jazyk systému a výsledky jednotlivých scénářů bez osobních údajů. [Příručka NSIS](https://nsis.sourceforge.io/Docs/Chapter4.html)
