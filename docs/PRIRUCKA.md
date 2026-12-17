# MonitoringPC365 · Podrobná příručka

Lokální monitor pro Windows 11 x64. Zobrazuje souhrn i jednotlivé fyzické disky, vytížení CPU, obsazení RAM a dostupné procesy. Aplikace běží při otevřeném okně s právy uživatele.

Tato příručka popisuje verzi 1.1. Aktuální zveřejněné vydání 1.0.0 má vlastní balíčky v [přehledu vydání](../releases/README.md).

[Zpět na úvod projektu](../README.md)

## Spuštění

Vpravo nahoře otevři tlačítkem **ⓘ O aplikaci** údaje o verzi a autorovi. Pro hlavní panel používej aktuální sestavení ze složky `bin/Release`. Ikona je součástí programu.

Pro sestavení stačí .NET 10 SDK s podporou WPF. Z kořene projektu v PowerShellu spusť

```powershell
dotnet run --project src/MonitoringPC365 -c Release
```

Po sestavení lze přímo otevřít `src/MonitoringPC365/bin/Release/net10.0-windows/MonitoringPC365.exe`. Ponech ho vedle souborů DLL a JSON i podsložek. Ke spuštění sestavené verze je potřeba .NET Desktop Runtime 10 x64. Interaktivní diagram používá Microsoft Edge WebView2 Runtime.

V dialogu **O aplikaci / About** vyber **Czech** nebo **English** a volbu ulož. Jazyk rozhraní se změní při příštím spuštění aplikace.

## Paměť a cache

Na kartě **Paměť** sleduj využitou, dostupnou a celkovou RAM. **Souborová cache v RAM** označuje rezidentní část systémové souborové cache ve využité RAM. **Pohotovostní (standby)** patří do dostupné RAM a může obsahovat i jiná data než soubory. Hodnoty nesčítej.

Grafy ukazují vývoj využití paměti a cache. Kliknutím vyber snímek, tažením interval s údaji na jeho konci. Při zaměření grafu měň čas šipkami a klávesou Esc se vrať naživo.

## Pauza a historie

**Pozastavit** podrží zobrazení grafů i tabulky na stejném snímku. Sběr pokračuje na pozadí. **Pokračovat** nebo **Zpět naživo** obnoví aktuální přehled. Historie se uchovává v RAM nejvýše 60 minut. Po vypršení vybraného snímku se přehled vrátí naživo.

## Náhled schránky

Na kartě **Schránka** stiskni **Zobrazit obsah schránky** pouze tehdy, když chceš obsah zobrazit. Čtení proběhne na výslovný pokyn i při prohlížení historie. Náhled zobrazí nejvýše 4 096 jednotek UTF-16 prostého textu, u ostatních formátů uvede jejich typ. Obsah může být citlivý. Po zavření náhledu aplikace text zahodí a schránku ponechá beze změny.

## Popisky k simulovaným ukázkám verze 1.1

- **Paměť a cache** ukazuje využitou a dostupnou RAM spolu s rezidentní cache a standby. Hodnoty se překrývají podle svého významu.
- **Historický snímek** ukazuje společný čas grafů a tabulky při pozastaveném zobrazení.
- **Schránka** ukazuje simulovaný náhled se zkušebním textem.

## Jak číst grafy

- Po prvních dvou odečtech se zobrazí rychlosti. Tlačítka 1, 5 a 60 minut určují nejdelší zobrazený úsek. Časová osa se postupně naplňuje od spuštění.
- Klikni na diskový graf pro snímek nejbližší vybranému času. Šipkami přejdeš mezi vzorky. Esc při zaměření grafu nebo **Zpět naživo** obnoví aktuální přehled. Sběr pokračuje i během prohlížení historie. Po opuštění zobrazeného intervalu se výběr uvolní.
- Tažením v grafu vybereš interval. U disku uvidíš průměrné rychlosti, aktivní čas, počet operací za sekundu (IOPS) a průměrnou latenci. CPU, RAM a seznam procesů odpovídají konci výběru. Čas snímku je vedle názvu tabulky.
- Graf měří fyzické disky. Přenosy procesů zahrnují také síť a zařízení. Ruční zásahy jsou v plánu pro M3.

## Proč pracuje disk

1. Před sledovanou činností klikni na **Spustit ETW** a potvrď pomocný program `MonitoringPC365.Collector.exe` ve Windows. Při odmítnutí pokračuje základní měření. ETW je volitelné a pracuje od okamžiku spuštění.
2. Vyber konkrétní disk a tažením označ interval. Bez označeného intervalu se použije posledních 10 sekund před zobrazeným snímkem. **Pozastavit** podrží zobrazený čas.
3. Klikni na **Soubory ETW** pod grafem. Karta **Fyzický disk** ukazuje přenosy vybraného disku. Karta **Souborové požadavky** zahrnuje operace napříč disky včetně těch, které mohla vyřídit cache. Objemy obou karet se mohou překrývat. Tlačítko **Obnovit** načte i mezitím doručené události za stejný interval.
4. Pro konkrétní proces otevři jeho řádek a zvol **Soubory ETW**. Zde se zobrazí jen události přiřazené shodnému PID a času vzniku procesu. Souhrn v Archify obsahuje název souboru z největšího doloženého přenosu s dostupnou cestou. Přednost mají fyzické přenosy.
5. **Zastavit ETW** ukončí sběr. Záznamy zůstávají v paměti nejvýše hodinu, do zahájení nové relace nebo zavření okna. Při vysokém provozu může 32 768 událostí pokrýt jen krátký úsek. V záhlaví sleduj čas pokrytí a ztráty.

Funkce ETW je experimentální. Živý test ověřil přiřazení kontrolního zápisu a čtení 64 KiB ke konkrétnímu procesu a souboru. Podrobný výsledek je v [deníku](LOG.md). UAC potvrď pod stejným účtem, pod kterým běží monitor. Souborové požadavky nezahrnují stránkování Windows. Fyzické přenosy zůstávají samostatné.

V tabulce najdeš čas prvního a posledního zaznamenaného zápisu do souboru v daném výběru. Pomlčka označuje chybějící zápis. Součet v záhlaví zahrnuje i řádky za limitem 100 položek. V Archify se nad diagramem zobrazí největší zápis mezi zobrazenými řádky s ověřenou instancí procesu a známou cestou. Přednost má fyzický disk. [Ukázka se simulovanými daty](clanek/Popisky.md) sleduje PowerShell spuštěný z Codexu.

## Jak najít proces

1. Klikni na **Pozastavit**. Grafy a řádky zůstanou na místě, další měření se ukládají do historie. **Pokračovat** přejde na poslední vzorek.
2. Napiš část názvu, název s příponou `.exe` nebo přesné číselné PID. Přidej filtr pro aktivní I/O, čtení, zápis nebo využití CPU. **Vymazat** zruší hledání i filtr.
3. Kliknutím na záhlaví vyber řazení. Další kliknutí na stejné záhlaví otočí směr. **I/O celkem** je součet čtení a zápisu. RAM odpovídá pracovní sadě. Pomlčka znamená nedostupný údaj.

Historie má nejvýše 60 minut, 3 600 snímků a dva miliony řádků procesů. Při větší zátěži na paměť kvůli počtu procesů může být kratší. Jakmile vyprší snímek, na kterém byl přehled pozastaven, zobrazení se vrátí naživo.

## Co je to za proces

Klikni na řádek nebo zaměř proces klávesnicí a stiskni Enter. Detail podrží vybraný snímek, zobrazí cestu, údaje souboru, stav podpisu a vysvětlení přenosů. Při prohlížení historie pocházejí verze a podpis z aktuálního souboru na zachycené cestě. U rozpoznané komponenty Dell AWCC je k dispozici české vysvětlení. U ostatních programů se detail opírá o dostupný název produktu a popis souboru.

- **Zobrazit trasu v Archify** otevře diagram v aplikaci. Ukazuje bezprostředního rodiče, vybraný proces a celkové I/O. Celý dostupný řetězec je také v kartě pod diagramem. Při ukončení procesu nebo nedostatku oprávnění může část původu chybět.
- **Vyhledat na internetu** otevře Google ve výchozím prohlížeči. Dotaz obsahuje pouze název spustitelného souboru. Před kliknutím jej lze zkontrolovat v nápovědě tlačítka.

Při zkoumání práce AI agenta zkontroluj i program spuštěný přes jeho terminál. Řetězec ukáže souvislost mezi procesy. U krátce běžících nástrojů může být identita i rodič nedostupný. V takovém případě zkontroluj události za celý disk.

## Kam co zapisujeme

| Obsah | Soubor |
| --- | --- |
| Rozsah, pořadí milníků a podmínky dokončení | [ROADMAP.md](../ROADMAP.md) |
| Konkrétní práce, chyby a jejich aktuální stav | [TASKS.md](../TASKS.md) |
| Rozhodnutí, důvody a hranice oprávnění | [docs/ARCHITECTURE.md](ARCHITECTURE.md) |
| Opakovatelné kontroly a ruční scénáře | [docs/TESTING.md](TESTING.md) |
| Datované výsledky, omezení a otevřené otázky | [docs/LOG.md](LOG.md) |
| Zásady bezpečného a čitelného kódu | [AGENTS.md](../AGENTS.md) |
| Pracovní postup pro Codex | [SKILL.md](../.agents/skills/monitoringpc365/SKILL.md) |
| Agent pro revizi před testy | [monitoring-review](../.codex/agents/monitoring-review.toml) |
| Opravy, výsledky a meze předběžné kontroly | [Revize ze 14. 12. 2026](REVIEW-2026-12-14.md) |

V dalším chatu lze zadat třeba „Použij $monitoringpc365 a ověř živý sběr ETW podle testovacího plánu.“
