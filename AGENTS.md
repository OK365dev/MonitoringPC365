# Práce na MonitoringPC365

Pro vývoj a aktualizaci stavu použij projektový [skill](.agents/skills/monitoringpc365/SKILL.md). [Podrobná příručka](docs/PRIRUCKA.md) obsahuje mapu záznamů, [úkoly](TASKS.md) určují aktuální postup.

## Bezpečný a čitelný kód

- Drž dotazy do Windows v samostatné vrstvě. Vyžaduj nejnižší potřebná práva a uvolni každý handle, časovač i relaci. Rozhraní pracuje s daty, která mohou chybět.
- Zachovej jmenné a časové jednotky měření. Rozlišuj nulovou hodnotu, chybějící vzorek a reset čítače. Při výpočtu rozdílů ošetři znovupoužití PID.
- Odděl výpočty od UI. Pojmenuj metody podle činnosti a udržuj v nich jednu odpovědnost. U Win32 vysvětli důležité příznaky. Sdílej logiku, pokud má stejný význam a životní cyklus.
- Záznamy o ověření udržuj bez výpisů osobních cest, účtů a seznamů procesů. Zásahy ověřuj pouze na vlastních testovacích cílech.
- Po úpravě sestav Release s varováními jako chybami a proveď odpovídající scénáře z [testovacího plánu](docs/TESTING.md). Neověřené kroky uveď v deníku.
