# Práce na MonitoringPC365

Pro vývoj a aktualizaci stavu použij projektový [skill](.agents/skills/monitoringpc365/SKILL.md). [Podrobná příručka](docs/PRIRUCKA.md) obsahuje mapu záznamů, [úkoly](TASKS.md) určují aktuální postup.

## Bezpečný a čitelný kód

- Drž dotazy do Windows v samostatné vrstvě. Vyžaduj nejnižší potřebná práva a uvolni každý handle, časovač i relaci. Rozhraní pracuje s daty, která mohou chybět.
- Zachovej jmenné a časové jednotky měření. Rozlišuj nulovou hodnotu, chybějící vzorek a reset čítače. Při výpočtu rozdílů ošetři znovupoužití PID.
- Odděl výpočty od UI. Pojmenuj metody podle činnosti a udržuj v nich jednu odpovědnost. U Win32 vysvětli důležité příznaky. Sdílej logiku, pokud má stejný význam a životní cyklus.
- Záznamy o ověření udržuj bez výpisů osobních cest, účtů a seznamů procesů. Zásahy ověřuj pouze na vlastních testovacích cílech.
- Po úpravě sestav Release s varováními jako chybami a proveď odpovídající scénáře z [testovacího plánu](docs/TESTING.md). Neověřené kroky uveď v deníku.

## Rozdělení práce v Codexu

Před každým úkolem vyber model podle typu práce. U smíšeného zadání rozděl činnosti podle následujících pravidel.

| Model | Práce |
| --- | --- |
| GPT-6 Luna (`gpt-6-luna`) | Dokumentace, české popisky, opakovatelné kontroly, příprava testovacích dat, shrnutí výsledků a aktualizace úkolů. |
| GPT-6.2 Sol (`gpt-6.2-sol`) | Plánování a koordinace. Použij ho také pro rutinní část, pokud Luna není dostupná. |
| GPT-6.3 Astra (`gpt-6.3-astra`) | Návrh a změny aplikačního kódu včetně testovacího kódu, diagnostika obtížných chyb a odborná revize změn oprávnění, životního cyklu a nakládání s daty. Pokud je k dispozici jiná verze Astry, použij dostupnou Astru. |

- Zadej modelu jen potřebné soubory, rozhodnutí a co má ověřit. Související rutinní podúkoly sluč. Výsledek předej jako krátké shrnutí s odkazy na soubory a testy.
- Agenta přidej tehdy, když převezme jasně ohraničenou část. U drobné změny stačí jedna relace. Astra pro revizi má vycházet z rozdílu změn a výsledků již provedených kontrol.
- Model lze zvolit pro novou relaci nebo pro dílčího agenta, pokud to podporuje dané prostředí. Jestli Astra není dostupná, u kódových úkolů tuto skutečnost sděl. Spotřebu sleduj v **Settings → Usage**, protože i práce dílčích agentů se započítává.

Zdroje · [Modely Codexu](https://learn.chatgpt.com/docs/models) · [Dílčí agenti](https://learn.chatgpt.com/docs/agent-configuration/subagents) · [Spotřeba v Codexu](https://help.openai.com/en/articles/20001516-managing-usage-with-gpt-6-astra-in-work-and-codex)

## Publikovaná vydání

- Obě distribuční varianty sestav ze stejné schválené revize. Použij stejné číslo verze, společný tag a jedno vydání na GitHubu. Nadpis přenosné varianty je **MonitoringPC365 X.Y.Z (Portable)**. Nadpis varianty s instalátorem je **MonitoringPC365 X.Y.Z**.
- Do [releases](releases/README.md) ukládej jen schválené a zveřejněné balíčky. Obě varianty a jejich otisky SHA-256 ulož ve stejné složce čísla verze, například `releases/1.1.0/`. Binární soubory publikuj přes GitHub Releases. V Gitu verzuj přehled, odkazy ke stažení v jednotlivých složkách verzí a kontrolní soubory.
- Po zveřejnění a ověření nového vydání ponech ve složce, přehledu a v nabídce balíčků ke stažení pouze dvě nejnovější schválené verze. Počítej čísla vydání, aby přenosná a instalační varianta vždy zůstaly spolu. Zdrojové tagy a historii Gitu zachovej.
