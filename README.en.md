# MonitoringPC365

[Čeština](README.md) · **English**

**What’s keeping my computer busy?** MonitoringPC365 helps you find out why your disk is busy, what is using your CPU and which programs are taking up memory on Windows 11. When activity spikes briefly, you can revisit it in the graph.

## Download for Windows 11 x64

### MonitoringPC365 1.0.0

**[Download installer · EXE, about 63 MiB](https://github.com/OK365dev/MonitoringPC365/releases/download/v1.0.0-portable/MonitoringPC365-1.0.0-setup-win-x64.exe)** · [SHA-256 checksum file](https://github.com/OK365dev/MonitoringPC365/releases/download/v1.0.0-portable/MonitoringPC365-1.0.0-setup-win-x64.exe.sha256)

Before running the installer, compare the downloaded EXE's SHA-256 hash with the one on the release page. The installer requires administrator privileges and has no Authenticode digital signature. Windows may show an unknown publisher. After installation, open **MonitoringPC365** from the Start menu. To uninstall it, go to **Installed apps** in Windows Settings. [Release 1.0.0 and checksums](https://github.com/OK365dev/MonitoringPC365/releases/tag/v1.0.0-portable)

### MonitoringPC365 1.0.0 (Portable)

**[Download portable version · ZIP, about 66 MiB](https://github.com/OK365dev/MonitoringPC365/releases/download/v1.0.0-portable/MonitoringPC365-1.0.0-portable-win-x64.zip)** · [SHA-256 checksum file](https://github.com/OK365dev/MonitoringPC365/releases/download/v1.0.0-portable/MonitoringPC365-1.0.0-portable-win-x64.zip.sha256)

Compare the ZIP's SHA-256 hash with the one on the release page, extract the entire ZIP and run `MonitoringPC365.exe`. The portable version runs without installation. Both versions include .NET. Archify diagrams require Microsoft Edge WebView2 Runtime. [Release overview](releases/README.md)

![Main window with disk, CPU and memory graphs and PowerShell highlighted in the process table at the selected time.](docs/clanek/01-disk-D.png)

*Interface example with simulated values. Screenshots show the Czech interface.*

## What you can do

- **Monitor performance.** View CPU and memory usage, reads and writes for individual disks, and the process list in one window.
- **Pause and review up to 60 minutes of history.** Pause the display, select a spike in the graph and inspect the processes at that time.
- **Search and inspect processes.** Find programs by name, sort results by load and click to see available descriptions, paths and publisher information. Search the web for a name with one click.
- **Trace file writes and process launches.** Enable detailed monitoring to see which files were written to at a given time. When the launch history is available, the Archify diagram shows which program started the process that did the work.

## When the disk stays busy while your PC is idle

1. Select a disk and watch reads and writes in the graph.
2. To see individual files, click **Spustit ETW** (Start tracing) before the activity occurs and confirm the Windows permission prompt.
3. When the disk becomes busy, drag across the relevant time in the graph. You can also pause the display.
4. Open **Soubory ETW** (ETW files) to see available file names, data volumes, and the times of the first and last writes.

![Physical transfer table with file paths, first and last write times, and data volumes.](docs/clanek/04-zapisy.png)

*Example of writes to disk D: with simulated values.* [More screenshots, including the Archify diagram](docs/clanek/Popisky.md)

## Planned for version 1.1

- **Detailed RAM overview.** Used and available memory, changes over time and the processes using the most memory.
- **Windows file cache.** How much memory the cache occupies and how much the system can reuse as needed.
- **On-demand clipboard preview.** Click to display the current text. It stays local and is excluded from monitoring history.
- **Czech and English.** The installer offers **Czech** by default and **English** as the second option. The installed app opens in the language you choose.

See the [version 1.1 roadmap](ROADMAP.md#m5--verze-11--schránka-a-paměť) for the planned work and verification.

## User guide

The application monitors performance while its window is open and keeps measurement history in memory. The basic overview runs without administrator privileges. Windows prompts for confirmation when detailed monitoring is enabled.

The [detailed guide](docs/PRIRUCKA.md) covers usage and building from source.

## Authorship and license

**Radek Vlach** · created with assistance from Codex.

You may use and modify MonitoringPC365 free of charge. When redistributing it, provide it free of charge, credit Radek Vlach as the original author and retain the same terms. [Full license](LICENSE.md)
