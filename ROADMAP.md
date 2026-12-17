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

- Prověřit výpadky sběru, uspání, odpojení zařízení, škálování displeje a ovládání klávesnicí. Pro vydání 1.0.0 stačí krátké funkční a regresní kontroly. Hodinový zátěžový test se přeskočí.
- Zkontrolovat rozsah oprávnění pomocníka a ukončení relací. Připravit instalátor pro Windows 11, vyřešit podpis, aktualizaci a odinstalaci.
- Hotovo po zkoušce na čistých Windows 11 s běžným účtem a zaznamenání výsledků do [deníku](docs/LOG.md).

Mimo rozsah první verze jsou vzdálená správa, monitorování po zavření aplikace, GPU, samostatný síťový panel a automatická reakce na hrozby.

## M5 · Verze 1.1 · Schránka a paměť

Plánované rozšíření navazuje na ověření první verze. Přidá záložku **Paměť** a samostatný pohled **Schránka**. Cache v této verzi znamená souborovou mezipaměť Windows v RAM.

| Etapa | Co uvidí uživatel | Jak ověříme výsledek |
| --- | --- | --- |
| 1. RAM | Využitá a dostupná fyzická paměť, vývoj v čase a nejsilnější spotřebitelé mezi procesy. Vedle paměti fyzicky přítomné v RAM bude vysvětlený i ukazatel potvrzené paměti (commit). | Porovnání stejných veličin se Správcem úloh před spuštěním vlastního testovacího programu, při jeho růstu a po ukončení. Hodnoty procesů mohou zahrnovat sdílené stránky. |
| 2. Cache | Velikost souborové cache Windows a, podle dostupných údajů, množství paměti v pohotovostním seznamu (standby). Popis vysvětlí, kterou paměť může systém podle potřeby využít znovu. | Porovnání proti RAMMap při opakovaném čtení vlastního testovacího souboru. Vysvětlit překryv počítadel a chybějící údaje označit jako nedostupné. |
| 3. Schránka | Tlačítko **Zobrazit obsah schránky** načte její aktuální stav. Začneme omezeným náhledem obyčejného textu a informací o ostatních formátech. Podporu náhledu obrázků a seznamů souborů přidáme po ověření limitů. | Ověřit prázdnou a obsazenou schránku, velká data, nepodporované formáty a zavření náhledu. Používat jen připravené vzorky. |
| 4. Ověření | Záložky fungují s běžnými uživatelskými právy. Měření paměti zachovává pauzu a historii do 60 minut. | Zopakovat srovnání metrik a zkoušku ukončení aplikace. Hodinový zátěžový běh pro verzi 1.1 přeskočíme. Hranici historie pokrývají regresní kontroly. Připravit snímky se simulovanými daty. |

Obsah schránky se načítá na výslovný pokyn a zobrazuje se jen v nativním okně. Po jeho zavření aplikace náhled zahodí. Obsah se automaticky nesleduje, neukládá do historie ani záznamů a neodesílá. V této verzi se nepřidává mazání schránky, vyprazdňování cache, čtení obsahu paměti procesů ani prohlížení cache jednotlivých aplikací.

### Čeština a angličtina

- **Instalátor.** Na začátku nabídne **Czech** jako předvolenou volbu a **English** jako druhou možnost. Zvolený jazyk se použije v instalačním průvodci i v nainstalované aplikaci.
- **Aplikace.** Při volbě **English** se anglicky zobrazí hlavní okno, grafy, detaily, dialogy, stavová a chybová hlášení i nové přehledy paměti a schránky. Volba **Czech** zobrazí stejné funkce česky. Jazyk zůstane nastavený i při dalším spuštění z nabídky Start.
- **README.** Vedle českého `README.md` vznikne anglický `README.en.md` s popisem funkcí, stažením, postupem instalace a ukázkami. Obě verze budou mít odkaz na druhý jazyk.
- **Ověření.** Na čistých Windows 11 otestujeme obě volby instalátoru, první i opakované spuštění aplikace pod běžným účtem a odkazy z obou README. [Úkoly verze 1.1](TASKS.md#úkoly-verze-11)

Podklady pro měření a náhled poskytují [Windows Performance Information](https://learn.microsoft.com/en-us/windows/win32/api/psapi/ns-psapi-performance_information), [RAMMap](https://learn.microsoft.com/en-us/sysinternals/downloads/rammap) a [dokumentace schránky Windows](https://learn.microsoft.com/en-us/windows/win32/dataxchg/using-the-clipboard). Úkoly M5 mají přiřazené modely v [TASKS.md](TASKS.md#úkoly-verze-11). Rozdělení práce platí pro celý projekt podle [AGENTS.md](AGENTS.md#rozdělení-práce-v-codexu).
