# MonitoringPC365 · Roadmapa

**Cíl první verze** — Na vlastním počítači s Windows 11 rozkliknu okamžik, kdy disk pracoval během mé nečinnosti. Zjistím, jaké procesy četly či zapisovaly, a podle dostupného detailu vyberu další krok. Vysoká zátěž sama o sobě neprokazuje útok.

Sběr běží pouze po dobu otevření aplikace. Historie zůstává v paměti nejvýše 60 minut. Postup a konkrétní ověření sledujeme v [TASKS.md](TASKS.md).

## M1 · Použitelný přehled pro Windows 11

- Spustitelné WPF okno s živým čtením a zápisem za fyzické disky dohromady, vytížením CPU a obsazením RAM.
- Výběr času v grafu zobrazí odpovídající snímek procesů. Pauza podrží zobrazení při pokračujícím sběru. V seznamu dostupných procesů lze hledat podle PID a názvu, filtrovat aktivitu a řadit sloupce oběma směry.
- Hotovo, když prototyp bez zvýšení práv ukáže reálná měření, historie má časový i paměťový limit a výpadky čítačů jsou viditelné.

## M2 · Kdo vytěžuje konkrétní disk

- Po kliknutí vysvětlit účel procesu podle dostupných podkladů, zobrazit digitální podpis a nabídnout vyhledání názvu na internetu. Zobrazit původ spuštění v integrovaném diagramu Archify a později doplnit doložené operace se soubory.
- Umožnit volbu fyzického disku. Doplnit aktivní čas, počet operací za sekundu a latenci. Vybrat interval přes více vzorků.
- Přidat volitelný lokální sběr ETW pro Disk I/O, File I/O a životní cyklus procesů. Návrh oprávnění je v [architektuře](docs/ARCHITECTURE.md).
- Zobrazit zvlášť fyzickou práci disku a souborové operace. Ukázat proces, PID, účet, soubor a konkrétní službu podle dostupných důkazů. Přiznat nepřiřazené operace i ztracené události.
- Hotovo, když známý zápis a čtení v testovací složce najdeme ve správném čase a výsledek porovnáme s Windows Performance Analyzerem. Ověřit i krátký proces a zápis přes systémovou cache.

## M3 · Ruční řešení zátěže

- Nabídnout běžné zavření okna, zastavení konkrétní povolené služby a potvrzené vynucené ukončení běžného procesu. U každé možnosti popsat důsledek.
- Ověřit živý cíl a oprávnění, odmítnout kritické procesy a služby s běžícími závislostmi. Po zásahu ukázat výsledek i další průběh grafu.
- Hotovo po ověření na vlastním testovacím programu včetně odmítnutí, zrušení, zániku a záměny cíle. Zátěž nikdy sama nespustí zásah.

## M4 · Ověření a distribuce

- Změřit režii při nečinnosti, špičce a po hodině běhu. Prověřit výpadky sběru, uspání, odpojení zařízení, škálování displeje a ovládání klávesnicí.
- Zkontrolovat rozsah oprávnění pomocníka a ukončení relací. Připravit instalátor pro Windows 11, vyřešit podpis, aktualizaci a odinstalaci.
- Hotovo po zkoušce na čistých Windows 11 s běžným účtem a zaznamenání výsledků do [deníku](docs/LOG.md).

Mimo rozsah první verze jsou vzdálená správa, monitorování po zavření aplikace, GPU, samostatný síťový panel a automatická reakce na hrozby.
