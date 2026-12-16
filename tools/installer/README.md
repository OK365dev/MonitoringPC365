# Sestavení instalátoru MonitoringPC365

Instalátor používá stejný aplikační obsah jako přenosný ZIP zadané verze. Skript ověří SHA-256 ZIPu a rozbalí jej do vlastního adresáře sestavení. Licenční oznámení NSIS přidá k oznámením přibalených knihoven.

## Vstupy

- Kandidátní přenosný ZIP, jeho ověřený otisk SHA-256 a číslo verze. Kandidátní sestavení samo o sobě neznamená zveřejnění.
- Kompilátor `makensis.exe` z ověřeného přenosného NSIS 3.13 a složka s licenčním souborem `COPYING` z téhož archivu. Pro ověřené sestavení 1.0.0 se použila kopie z [vydání Tauri](https://github.com/tauri-apps/binary-releases/releases/tag/nsis-3.13) se SHA-256 `ba63dffc4410ee89193e1cb5a41989991bd77c61068da17e3156d136b7b0b3d8`. [Licence NSIS](https://nsis.sourceforge.io/License)
- [Oficiální vydání 1.0.0](https://github.com/OK365dev/MonitoringPC365/releases/tag/v1.0.0-portable) slouží jako zdroj pro historické ověření verze 1.0.0.

## Sestavení

Pro instalátory od verze 1.1 zadej z kořene projektu v PowerShellu 5.1 nebo 7 ověřené cesty, očekávaný otisk a verzi kandidáta. ZIP musí obsahovat anglickou jazykovou sestavu odpovídající verze. Otisk souboru lze zkontrolovat příkazem `Get-FileHash -Algorithm SHA256`.

```powershell
& .\tools\installer\Build-Installer.ps1 -MakeNsisPath 'C:\BuildTools\NSIS\makensis.exe' -NsisLicenseDirectory 'C:\BuildTools\NSIS-Licenses' -PortableZip 'C:\BuildTools\MonitoringPC365-portable.zip' -PortableSha256 '<64hex>' -Version '1.1.0'
```

Skript vytvoří instalační EXE a jeho soubor `.sha256` ve složce sestavení pod `.artifacts`. Tam zůstávají rozpracované balíčky. Výsledný balíček zkontroluj podle [testovacího plánu](../../docs/TESTING.md).

## Chování instalátoru

Instalátor předvolí češtinu a umožní vybrat angličtinu. Tichá instalace s `/S` používá češtinu. Jazyk výzvy UAC určuje Windows. [Příručka NSIS](https://nsis.sourceforge.io/Docs/Chapter4.html)

Instaluje pro všechny uživatele do `Program Files\MonitoringPC365`. Přidá zástupce do nabídky Start a položku pro odinstalaci v nastavení Windows. Při instalaci požádá o práva správce. Aplikaci pak uživatel spouští samostatně ze Startu s běžnými právy.

Výslovný parametr jazyka aplikace má přednost před uloženou volbou uživatele, ta má přednost před jazykem instalace. Bez těchto voleb aplikace použije češtinu.

Před novou instalací odinstaluj předchozí verzi. Pokud v instalační složce zůstaly tvoje vlastní soubory, přesuň je jinam. Odinstalátor odstraní známé soubory balíčku a vlastní údaje z registrace. Neznámé soubory, neznámé hodnoty registru a data v profilu uživatele zachová.
