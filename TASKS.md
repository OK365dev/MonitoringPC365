# MonitoringPC365 · Úkoly

Pořadí vychází z [roadmapy](ROADMAP.md). Značky `[ ]` čeká, `[~]` rozpracováno, `[x]` ověřeno a `[-]` přeskočeno. Při uzavření úkolu připoj důkaz do [deníku](docs/LOG.md).

## M1 · Přehled

- [x] M1-01 Spustit desktopovou aplikaci s českým rozhraním a sběrem mimo vlákno UI.
- [x] M1-02 Změřit čtení a zápis fyzických disků, CPU a RAM. Ověřit také nedostupná data.
- [x] M1-03 Seřadit procesy podle celkového I/O, CPU a paměti. Při změně času vzniku PID začít novou řadu.
- [x] M1-04 Z grafu vybrat snímek a vrátit se k živým hodnotám. Ověřit vypršení historie a limit počtu uchovaných záznamů.
- [x] M1-05 Pozastavit zobrazení při pokračujícím sběru. Vyhledávat procesy podle názvu nebo PID, filtrovat podle aktivity a řadit podle všech sloupců.
- [x] M1-06 Vlastní ikona EXE a hlavního panelu, dialog O aplikaci s verzí a autorem.

## M2 · Detail disku

- [x] M2-01 Volba disku, latence, aktivní čas, IOPS a souhrn za výběr. Ověřit více zařízení i nedostupný čítač.
- [x] M2-01a Detail procesu, metadata souboru, ověření podpisu, vysvětlení AWCC a odkaz na hledání podle názvu.
- [x] M2-01b Dostupná posloupnost nadřazených procesů a místní interaktivní diagram Archify ve WPF.
- [x] M2-02 Navrhnout životní cyklus ETW a hranici oprávnění včetně odmítnutí UAC a pádu UI.
- [~] M2-02a Ověřeno potvrzení a zrušení UAC, přijetí dat, odpojení a zánik vlastní relace. Zbývá samostatná kontrola při pádu UI.
- [x] M2-03 Propojit události procesů, disků a souborů. Ověřen časový výběr, pokrytí a ztráty i živý přenos 64 KiB.
- [~] M2-03a Souhrn v Archify je napojen na detail ETW. Zbývá ověřit vazbu na konkrétní práci agenta a doplnit historii původu krátkých procesů.
- [x] M2-03b Doplnit časy zápisů, součet za interval, cestu v diagramu a připravit [simulaci pro článek](docs/clanek/Popisky.md).
- [ ] M2-04 Doplnit účet, službu a cesty. Porovnat s řízenou zátěží a WPA.

## M3 · Ruční akce

- [ ] M3-01 Zavřít vlastní testovací aplikaci standardním požadavkem, respektovat zrušení.
- [ ] M3-02 Ověřit potvrzení a ochrany při vynuceném ukončení procesu.
- [ ] M3-03 Zastavit povolenou testovací službu po kontrole závislostí, ukázat výsledek zásahu.

## M4 · Vydání

- [-] M4-01 Hodinový zátěžový test pro 1.0.0 přeskočen. Zůstávají krátké funkční kontroly a regresní testy podle [testovacího plánu](docs/TESTING.md).
- [ ] M4-02 Ověřit hranici oprávnění, soukromí, přístupnost a instalaci na čistém PC.
- [x] M4-02a Vyčistit správu historie a ETW, vytvořit agenta pro revize, ověřit opravy a vybraná pravidla soukromí. [Zpráva z kontroly](docs/REVIEW-2026-12-14.md).
- [x] M4-02b Ověřit spuštění zveřejněné portable verze, základní měření a ukončení pod běžným účtem na čistých Windows 11 bez .NET 10. [Záznam ověření](docs/LOG.md#15-12-2026--m4-02b-ověření-portable-na-čistých-windows-11).
- [x] M4-03 Vydat instalátor 1.0.0 s ověřenou instalací a odinstalací vedle přenosné varianty. [Přehled vydání](releases/README.md).
- [x] M4-03a Připravit a ověřit místní přenosný ZIP pro Windows 11 x64 s přibaleným .NET a kontrolními otisky. [Záznam a SHA-256](docs/LOG.md#14-12-2026--m4-03a-přenosná-verze).
- [x] M4-03b Založit složku pro zveřejněné balíčky a ukládat obě varianty společně podle čísla verze. [Přehled vydání](releases/README.md).
- [x] M4-03c Sestavit a ověřit místní instalátor 1.0.0 ze stejného balíčku jako Portable. [Výsledek a kontrolní otisk](docs/LOG.md#15-12-2026--m4-03c-instalátor-100).
- [x] M4-03d Ověřit klikací instalaci, spuštění ze Startu a výzvu UAC. Zveřejnit instalátor a SHA-256 ve stávajícím vydání. [Záznam ověření](docs/LOG.md#15-12-2026--m4-03d-klikací-instalace-a-vydání).
- [-] M4-03e Podpis Authenticode pro 1.0.0 vynechán. Vhodný bezplatný veřejně důvěryhodný podpis pro samostatný instalační EXE a současnou licenci se nepodařilo najít.

## Úkoly verze 1.1

| Úkol | Stav | Astra · implementace | Luna · příprava a rutinní ověření |
| --- | --- | --- | --- |
| M5-01 · RAM | [x] | Doplnit systémové a procesní metriky, záložku Paměť a regresní testy výpočtů. | Sepsat české popisky a kontrolní scénář. Výsledek je v [deníku](docs/LOG.md#15-12-2026--m5-01-přehled-ram). |
| M5-02 · Cache | [x] | Ověřit a zapojit podporované zdroje údajů o souborové cache a standby. Ošetřit překryv a nedostupnost. | Vyhodnotit porovnání s RAMMap a čítači Windows. [Záznam ověření](docs/LOG.md#15-12-2026--m5-02-souborová-cache). |
| M5-03 · Schránka | [x] | Přidat čtení na vyžádání, omezený textový náhled a stavy pro chyby a nepodporované formáty. Ověřit vyřazení náhledu. | Připravit neosobní vzorky a ověřit čtení v izolovaném systému. [Záznam ověření](docs/LOG.md#16-12-2026--m5-03-náhled-schránky). |
| M5-05 · Lokalizace aplikace | [x] | Převést uživatelské texty do jazykových prostředků a při startu nastavit zvolený jazyk. Čeština je výchozí. | Ověřit oba jazyky v oknech, dialozích i diagramu Archify a ověřit uložení jazyka v čistém systému. [Záznam ověření](docs/LOG.md#16-12-2026--m5-05-lokalizace-aplikace). |
| M5-06 · Jazyk instalátoru | [x] | Instalátor nabízí předvolenou volbu Czech a druhou volbu English. | Průvodce i obě spuštění ze Startu pod běžným účtem ověřeny v obou jazycích. [Výsledky](docs/LOG.md#16-12-2026--m5-06-jazyk-instalátoru) |
| M5-07 · Anglické README | [x] | Český a anglický návod mají vzájemné odkazy. | Ověřeny odkazy na oba balíčky 1.0.0, kontrolní soubory a obě obrazové ukázky. [Výsledky](docs/LOG.md#16-12-2026--m5-07-anglické-readme) |
| M5-04 · Ověření verze | [x] | Ověřeny RAM, cache, náhled schránky, překlady i klávesnicové ovládání v obou jazycích. | Podle rozhodnutí Radka Vlacha byly přeskočeny hodinový zátěžový test, přímé porovnání se Správcem úloh a ověření slovního výstupu čtečky. [Výsledky](docs/LOG.md#16-12-2026--m5-04-ověření-ram-cache-a-schránky) |
