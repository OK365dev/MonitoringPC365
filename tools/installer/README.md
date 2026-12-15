# Sestavení instalátoru MonitoringPC365 1.0.0

Instalátor a přenosný ZIP verze 1.0.0 obsahují stejné aplikační soubory. Skript ověří zveřejněný ZIP pomocí SHA-256 a použije jeho obsah ve vlastním adresáři sestavení. Licenční oznámení NSIS přidá k oznámením přibalených knihoven.

## Vstupy

- Ověřený přenosný ZIP v `releases/1.0.0/`. [Oficiální vydání 1.0.0](https://github.com/OK365dev/MonitoringPC365/releases/tag/v1.0.0-portable)
- Kompilátor `makensis.exe` z ověřeného přenosného NSIS 3.13 a složka s licenčním souborem `COPYING` z téhož archivu. Pro ověřené sestavení se použila kopie z [vydání Tauri](https://github.com/tauri-apps/binary-releases/releases/tag/nsis-3.13) se SHA-256 `ba63dffc4410ee89193e1cb5a41989991bd77c61068da17e3156d136b7b0b3d8`. [Licence NSIS](https://nsis.sourceforge.io/License)

## Sestavení

Z kořene projektu v PowerShellu 5.1 nebo 7 zadej ověřené cesty k oběma vstupům.

```powershell
& .\tools\installer\Build-Installer.ps1 -MakeNsisPath 'C:\BuildTools\NSIS\makensis.exe' -NsisLicenseDirectory 'C:\BuildTools\NSIS-Licenses'
```

Skript vytvoří `MonitoringPC365-1.0.0-setup-win-x64.exe` a jeho soubor `.sha256` ve složce sestavení pod `.artifacts`. Tam zůstávají rozpracované balíčky. Výsledný balíček zkontroluj podle [testovacího plánu](../../docs/TESTING.md).

## Chování instalátoru

Instaluje pro všechny uživatele do `Program Files\MonitoringPC365`. Přidá zástupce do nabídky Start a položku pro odinstalaci v nastavení Windows. Při instalaci požádá o práva správce. Aplikaci pak uživatel spouští samostatně ze Startu s běžnými právy.

Před novou instalací odinstaluj předchozí verzi. Pokud v instalační složce zůstaly tvoje vlastní soubory, přesuň je jinam. Odinstalátor odstraní známé soubory balíčku a vlastní údaje z registrace. Neznámé soubory, neznámé hodnoty registru a data v profilu uživatele zachová.
