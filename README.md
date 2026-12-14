# MonitoringPC365

**Co právě vytěžuje můj počítač?** MonitoringPC365 je aplikace pro Windows 11, která pomáhá zjistit, proč disk pracuje, co zatěžuje procesor a které programy zabírají paměť. Když aktivita vyskočí jen na okamžik, můžeš se k ní vrátit v grafu.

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

## Jak aplikaci vyzkoušet

MonitoringPC365 je ve vývoji pro Windows 11 (64bit). Aktuální verzi lze sestavit ze zdrojového kódu podle postupu v [podrobné příručce](docs/PRIRUCKA.md#spuštění).

Aplikace sleduje výkon při otevřeném okně a naměřenou historii drží v paměti. Základní přehled se spouští bez oprávnění správce. Windows si vyžádá potvrzení při zapnutí podrobného měření.

## Autorství

**Radek Vlach** · vytvořeno s pomocí Codexu.

MonitoringPC365 můžeš zdarma používat i upravovat. Při dalším šíření musíš aplikaci poskytnout zdarma, uvést Radka Vlacha jako původního autora a zachovat stejné podmínky. [Úplné znění licence](LICENSE.md)
