---
name: monitoringpc365
description: Vývoj, ověřování měření a vedení úkolů projektu MonitoringPC365 pro Windows 11. Použij při práci na monitoru WPF, diskovém I/O, historii nebo ručních akcích v tomto projektu.
---

# MonitoringPC365

Z kořene projektu otevři TASKS.md a vyber úkol podle zadání. Při pokračování bez určení úkolu navazuj na nejbližší otevřený krok z ROADMAP.md. V docs/ARCHITECTURE.md ověř přijatá rozhodnutí a rozlišuj je od návrhů pro další etapy.

- Zachovej sběr jen po dobu běhu okna a historii nejvýše 60 minut v RAM. Zkontroluj i vypršení vybraného historického snímku.
- Rozlišuj fyzický disk, souborové události a celkové I/O procesu. Neznámé hodnoty označ jako nedostupné. Pro rozdíly čítačů použij skutečnou délku intervalu a identitu procesu včetně času vzniku.
- Změny oprávnění a ruční zásahy ověř podle docs/ARCHITECTURE.md. Testovací zásahy směřuj jen na vlastní testovací cíl. Vysoká zátěž je podnět k diagnostice.
- Proveď sestavení a příslušné scénáře podle docs/TESTING.md. Do docs/LOG.md napiš datum, ID úkolu, výsledek a zbývající omezení bez osobních údajů z monitoru. Stav úkolu aktualizuj v TASKS.md podle výsledku.
- Při změně rozsahu aktualizuj ROADMAP.md, při změně způsobu měření nebo hranice oprávnění zapiš důvod do docs/ARCHITECTURE.md.