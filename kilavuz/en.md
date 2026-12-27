# Technoscope DHCP Server · User manual {#baslangic}

Windows 10 / 11 · by Kamil Özgen · Technoscope

![Main window](https://technoscopetv.com/assets/img/dhcp-acik.webp)

## What does it do? {#ne}

This program turns a Windows PC into a **DHCP server**: Dante devices, audio consoles, cameras and computers on the network get their addresses automatically. Made for broadcast and audio networks without a router. It can run four separate networks at once, each on its own network card.

The program works while it is open and stops when you close it. No installation needed.

> **Important:** Don't use it on a company network or a network with a modem/router. The program refuses to start there anyway (see [Safety locks](#kilitler)).

## Quick start {#hizli}

1. Download and unzip, then double-click the exe. Click **Yes** when asked for administrator rights.
2. Choose a tab (e.g. **Dante Primary**).
3. Choose the card connected to that network in **Network card**.
4. Check the settings or click **Default settings**.
5. Click **Start**. If the card's address doesn't match the settings, the program offers to give the card a fixed address; click **Yes**.

Devices appear in **Devices with an address** as they ask for addresses.

> If Windows shows "unknown publisher": **More info → Run anyway**.

## Tabs {#sekmeler}

Each tab is a separate DHCP server on a separate network card. Presets:

| Tab | Network |
|---|---|
| Control | 172.21.10.x |
| Dante Primary | 172.21.20.x |
| Dante Secondary | 172.21.30.x |
| General | 172.21.40.x (rename it in **Tab name**, e.g. AES67) |

The same card can't be used on two tabs. Stop all servers before changing the language or theme.

## Settings {#ayarlar-alanlar}

| Field | Description |
|---|---|
| Network card | The card the server runs on. **Refresh** updates the list. |
| This computer's address | Fixed address of the card, e.g. `172.21.20.2`. Must be outside the address range. |
| Default settings | Restores the tab's presets. |
| Address range | Addresses handed out to devices, e.g. `.100` – `.199`. |
| Subnet mask | Usually `255.255.255.0` (/24). |
| Give gateway | If ticked, devices also get a gateway address (e.g. `.1`). The gateway must be outside the range and can't be this computer. |
| Give DNS server | If ticked, devices get a DNS server address (option 6) and the **Domain** (option 15, e.g. `yayin`). If the address is empty, this computer's address is used; leave it so when [DNS Server](https://github.com/Technoscope-Tv/dns-server) runs on this PC. |
| Lease time | 1 hour, 12 hours, 1 day, 7 days or unlimited. On site **1 day** or **unlimited** works well. |

On **Start**, if the card's address doesn't match the settings, the program sets this address on the card as fixed (no gateway). The card's previous setting is removed; you confirm when asked.

## Devices with an address {#liste}

The list shows IP address, device name, manufacturer (Audinate, Yamaha, Shure…), MAC address and lease end.

- The device name is the name the device sends in its DHCP request; if there is none, the program tries mDNS / NetBIOS a few seconds later.
- **Export to Excel** saves the list as a coloured, filterable `.xlsx` file.
- A device that reconnects gets the same address again.

## Safety locks {#kilitler}

- **If the card already got an address from DHCP**, it won't start: there is already a DHCP server on that network.
- **It listens for 3 seconds before starting;** if another DHCP server answers, it won't start.
- **While running**, it stops itself and warns you if it notices another DHCP server.
- It **skips addresses used by static devices**; each address is checked with ARP first.
- The servers stop when the program closes.

## Working with DNS Server {#dns}

The list of devices with an address is shared in `C:\ProgramData\Technoscope\DhcpKiralar.txt`. If [Technoscope DNS Server](https://github.com/Technoscope-Tv/dns-server) (v1.1+) runs on the same PC, these devices are added to DNS with their names automatically, e.g. `cam-studio-b.yayin`. The list is cleared when the server stops.

> Tick **Give DNS server**: devices get the DNS server and the domain from DHCP, so names work without manual settings.


## Updates {#guncelleme}

When it starts, the program checks once on the internet whether a new version exists. Without internet it shows nothing.

- If there is a new version, a yellow link replaces "by Kamil Özgen · Technoscope" in the header: **New version vX.Y available · Update**.
- Click it and the program asks first. If you click **Yes**, it downloads the new version into the same folder, starts it and deletes the old exe.
- The program never installs anything by itself. Nothing changes until you click.
- If the DHCP server is running, stop it first.
- Your settings are kept.
- If the program is in a folder it cannot write to, the release page opens in your browser; download the new zip there.
- **Check for updates** at the top right looks for a new version whenever you like.
- **Create desktop shortcut** at the bottom puts a shortcut named **DHCP** on your desktop. When the program is updated, the shortcut follows the new version.
- With **Close button keeps it running next to the clock** ticked, closing the window leaves the program running next to the clock. Click the icon to bring it back; right-click for **Exit**.
- The program does not open twice; the running window comes to the front.
- **Start with Windows** runs the program when you sign in (without the permission prompt). With **At Windows start, stay next to the clock** also ticked, it waits next to the clock without opening the window. DHCP does not start by itself; you press **Start**.

## Troubleshooting {#sorunlar}

**"Port 67 is in use"**
Windows Mobile Hotspot, Internet Connection Sharing or another DHCP program may be running. Close it and try again.

**"There is already a DHCP server in this network"**
The network has a router or another DHCP server. You don't need this program there; it doesn't start to avoid conflicts.

**A device gets no address**
Check the cable and the card; make sure the device is set to DHCP. Run the program as administrator (firewall rule). Dante devices fall back to 169.254 if they find no DHCP; restart the device after the server has started.

**The card's address could not be set**
Run the program as administrator. Check the card in the Windows settings or give it a fixed address by hand with [IP Setup](https://github.com/Technoscope-Tv/ip-setup).

## Settings file {#ayarlar}

The tabs' settings, language and theme are stored in `%AppData%\Technoscope\DhcpSunucu.txt`.

## Contact {#iletisim}

Questions and ideas: the **Contact** link in the program or info@technoscopetv.com. New versions: [github.com/Technoscope-Tv/dhcp-server](https://github.com/Technoscope-Tv/dhcp-server). Videos: [YouTube @Technoscope_Tv](https://www.youtube.com/@Technoscope_Tv).
