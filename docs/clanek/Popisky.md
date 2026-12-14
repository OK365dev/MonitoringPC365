# Kdo zapisuje na disk D:, když pracuje Codex?

V modelovém příkladu dostal Codex úkol vytvořit index projektu Atlas. Spustil PowerShell, který načetl vstupní soubor a zapsal pět souborů do složky `D:\AI\Atlas\index`. Ve Windows je proto u samotného zápisu vidět PowerShell.

Snímky pocházejí z rozhraní MonitoringPC365 se simulovanými daty. Ověřená část řetězce spuštění v místním prostředí je **ChatGPT.exe → codex.exe → pwsh.exe**. Časy, identifikátory, zátěž, cesty a operace se soubory v ukázce jsou smyšlené. Snímky nedokládají skutečné zápisy Codexu. Označení SIMULACE ponechte při publikaci viditelné.

## Doporučené pořadí snímků

### 1. [Špička zápisu na D:](01-disk-D.png)

Ve 14:32:28 vystoupil zápis na disku D: na 24 MiB/s. Ve stejnou chvíli je na prvním místě v tabulce proces pwsh s PID 18420. Čítače procesu zahrnují i síť a další zařízení. K ověření zápisu na konkrétní disk je potřeba podrobnější záznam.

### 2. [Osm sekund pod lupou](02-interval.png)

Od 14:32:20 do 14:32:28 dosáhl průměrný zápis 8 MiB/s. Za osm sekund tedy přibylo 64 MiB zápisů. Tabulka pod grafem ukazuje hodnoty posledního vzorku, kdy byl přenos nejrychlejší.

### 3. [Kdo spustil PowerShell](03-proces.png)

V detailu pwsh je vidět nadřazený proces codex.exe a před ním ChatGPT.exe. Řetězec ukazuje původ spuštění. Sám o sobě neprozradí obsah zadání ani účel každého zápisu.

### 4. [Kam a kdy se zapisovalo](04-zapisy.png)

Na fyzickém disku 0 odpovídá v ukázce svazku D: pět výstupů. Největší objem připadl na soubor `D:\AI\Atlas\index\obsah.jsonl`. První zápis do něj přišel ve 14:32:26.112 a poslední ve 14:32:27.952. Celkem šlo o 32 MiB ve 128 přenosech. U vstupního manifestu je pouze čtení.

### 5. [Co požadoval proces](05-soubory.png)

Souborové požadavky PowerShellu začínají v tomto scénáři o dvě milisekundy dříve než odpovídající fyzické přenosy. Jde o zvolenou ilustraci časového posunu. Obě tabulky zachycují tutéž práci z různých pohledů a jejich součty se nesčítají.

### 6. [Trasa v Archify](06-archify.png)

Diagram spojuje nadřazený proces codex.exe s PowerShellem a jeho okamžitými rychlostmi čtení a zápisu. V záhlaví je vidět celý zobrazený řetězec, časové rozpětí a cesta k souboru s největším objemem zápisu.

## Zdroje

- Rozhraní MonitoringPC365 a simulace v souboru `tests/MonitoringPC365.Checks/ArticleScreens.cs`.
- Microsoft popisuje [požadavky na soubory](https://learn.microsoft.com/en-us/windows/win32/etw/fileio-readwrite) a [diskové přenosy](https://learn.microsoft.com/en-us/windows/win32/etw/diskio-typegroup1) v dokumentaci ETW.
- Diagram vykresluje integrovaná šablona [Archify](https://github.com/tt-a1i/archify).
