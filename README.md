# MonitoringPC365

**Co právě vytěžuje můj počítač?** MonitoringPC365 je aplikace pro Windows 11, která pomáhá zjistit, proč disk pracuje, co zatěžuje procesor a které programy zabírají paměť. Když aktivita vyskočí jen na okamžik, můžeš se k ní vrátit v grafu.

## Stáhnout pro Windows 11 x64

**[Stáhnout MonitoringPC365 1.0.0 (Portable) · ZIP, přibližně 66 MiB](https://github.com/OK365dev/MonitoringPC365/releases/download/v1.0.0-portable/MonitoringPC365-1.0.0-portable-win-x64.zip)** · [Kontrolní soubor SHA-256](https://github.com/OK365dev/MonitoringPC365/releases/download/v1.0.0-portable/MonitoringPC365-1.0.0-portable-win-x64.zip.sha256) · [Přehled vydání](releases/README.md)

Před spuštěním porovnej SHA-256 staženého ZIPu s otiskem na stránce vydání. Pak rozbal celý ZIP a spusť `MonitoringPC365.exe`. Přenosná verze obsahuje vlastní .NET a funguje bez instalace aplikace. Pro diagram Archify potřebuje Microsoft Edge WebView2 Runtime. Základní provoz byl ověřen i pod běžným účtem v čistých Windows 11. Balíček je bez digitálního podpisu Authenticode. [Záznam ověření](docs/LOG.md#15-12-2026--m4-02b-ověření-portable-na-čistých-windows-11)

**Instalátor je připravený ke schválení.** Instalace i odinstalace verze 1.0.0 prošly ověřením v čistých Windows 11. Před zveřejněním je otevřený digitální podpis. [Milník vydání](ROADMAP.md#m4--ověření-a-distribuce)

![Hlavní okno s grafy disku, procesoru a paměti. Ve vybraném okamžiku je v tabulce zvýrazněný PowerShell.](docs/clanek/01-disk-D.png)

*Ukázka rozhraní se simulovanými hodnotami.*

## Co v aplikaci najdeš

- **Přehled výkonu.** Sleduj využití procesoru a paměti, čtení a zápis na jednotlivých discích a přehled procesů v jednom okně.
- **Pauzu a historii až 60 minut.** Zastav aktualizaci obrazovky, vyber špičku v grafu a v klidu si prohlédni procesy v daném čase.
- **Vyhledávání a detail procesu.** Najdi program podle názvu, seřaď výsledky podle zátěže a kliknutím zobraz dostupný popis, cestu a údaje o vydavateli. Název můžeš jedním kliknutím vyhledat na webu.
- **Soubory a původ spuštění.** Zapni podrobné měření a zjisti, do kterých souborů se v daném čase zapisovalo. Diagram Archify ukáže dostupnou cestu od programu, který práci spustil, k procesu, který ji provedl.

## Když disk pracuje i v nečinnosti

1. Vyber disk a sleduj čtení a zápis v grafu.
2. Jestli chceš vidět konkrétní soubory, před měřením klikni na **Spustit ETW** a potvrď oprávnění ve Windows.
3. Jakmile disk začne pracovat, označ tažením příslušný čas v grafu. Přehled můžeš zároveň pozastavit.
4. Otevři **Soubory ETW**. Uvidíš dostupné názvy souborů, množství dat a čas prvního a posledního zápisu.

![Tabulka fyzických přenosů s cestami k souborům, časy prvního a posledního zápisu a objemem dat.](docs/clanek/04-zapisy.png)

*Ukázka zápisů na disk D: se simulovanými hodnotami.* [Další snímky včetně diagramu Archify](docs/clanek/Popisky.md)

## Co chystáme ve verzi 1.1

- **Podrobnější přehled RAM.** Využitá a dostupná paměť, vývoj v čase a procesy s nejvyšší spotřebou.
- **Souborová cache Windows.** Kolik paměti zabírá mezipaměť a kterou její část může systém podle potřeby využít znovu.
- **Náhled schránky na vyžádání.** Po kliknutí se zobrazí aktuální text. Obsah zůstane místní a nebude v historii měření.

Pořadí práce a plán ověření najdeš v [roadmapě verze 1.1](ROADMAP.md#m5--verze-11--schránka-a-paměť).

## Podrobná příručka

Aplikace sleduje výkon při otevřeném okně a naměřenou historii drží v paměti. Základní přehled se spouští bez oprávnění správce. Windows si vyžádá potvrzení při zapnutí podrobného měření.

Další informace k používání a postup sestavení ze zdrojů jsou v [podrobné příručce](docs/PRIRUCKA.md).

## Autorství

**Radek Vlach** · vytvořeno s pomocí Codexu.

MonitoringPC365 můžeš zdarma používat i upravovat. Při dalším šíření musíš aplikaci poskytnout zdarma, uvést Radka Vlacha jako původního autora a zachovat stejné podmínky. [Úplné znění licence](LICENSE.md)
