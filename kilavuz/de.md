# Technoscope DHCP Server · Handbuch {#baslangic}

Windows 10 / 11 · by Kamil Özgen · Technoscope

![Hauptfenster](https://technoscopetv.com/assets/img/dhcp-acik.webp)

## Wozu dient das Programm? {#ne}

Das Programm macht einen Windows-PC zum **DHCP-Server**: Dante-Geräte, Audiopulte, Kameras und Computer im Netz erhalten ihre Adressen automatisch. Gemacht für Sende- und Audionetze ohne Router. Es kann vier getrennte Netze gleichzeitig betreiben, jedes auf einer eigenen Netzwerkkarte.

Das Programm läuft, solange es geöffnet ist, und stoppt beim Schließen. Keine Installation nötig.

> **Wichtig:** Nicht im Firmennetz oder in einem Netz mit Modem/Router verwenden. Das Programm startet dort ohnehin nicht (siehe [Sicherheitssperren](#kilitler)).

## Schnellstart {#hizli}

1. Zip herunterladen, entpacken und die exe doppelklicken. Die Frage nach Administratorrechten mit **Ja** beantworten.
2. Einen Tab wählen (z. B. **Dante Primary**).
3. Unter **Netzwerkkarte** die Karte dieses Netzes wählen.
4. Einstellungen prüfen oder **Standardwerte** klicken.
5. **Starten** klicken. Passt die Adresse der Karte nicht, bietet das Programm an, der Karte eine feste Adresse zu geben; mit **Ja** bestätigen.

Geräte erscheinen unter **Geräte mit Adresse**, sobald sie eine Adresse anfragen.

> Meldet Windows „Unbekannter Herausgeber“: **Weitere Informationen → Trotzdem ausführen**.

## Tabs {#sekmeler}

Jeder Tab ist ein eigener DHCP-Server auf einer eigenen Netzwerkkarte. Voreinstellungen:

| Tab | Netz |
|---|---|
| Control | 172.21.10.x |
| Dante Primary | 172.21.20.x |
| Dante Secondary | 172.21.30.x |
| Allgemein | 172.21.40.x (Name unter **Tab-Name** änderbar, z. B. AES67) |

Dieselbe Karte kann nicht in zwei Tabs verwendet werden. Vor dem Wechsel von Sprache oder Design alle Server stoppen.

## Einstellungen {#ayarlar-alanlar}

| Feld | Beschreibung |
|---|---|
| Netzwerkkarte | Karte, auf der der Server läuft. **Aktualisieren** erneuert die Liste. |
| Adresse dieses Computers | Feste Adresse der Karte, z. B. `172.21.20.2`. Muss außerhalb des Adressbereichs liegen. |
| Standardwerte | Stellt die Voreinstellungen des Tabs wieder her. |
| Adressbereich | Adressen für die Geräte, z. B. `.100` – `.199`. |
| Subnetzmaske | Meist `255.255.255.0` (/24). |
| Gateway vergeben | Wenn angekreuzt, erhalten die Geräte auch ein Gateway (z. B. `.1`). Das Gateway muss außerhalb des Bereichs liegen und darf nicht dieser Computer sein. |
| DNS-Server vergeben | Wenn angekreuzt, erhalten die Geräte eine DNS-Server-Adresse (Option 6) und die **Domäne** (Option 15, z. B. `yayin`). Ist die Adresse leer, wird die Adresse dieses Computers verwendet; so lassen, wenn der [DNS-Server](https://github.com/Technoscope-Tv/dns-server) auf diesem PC läuft. |
| Lease-Dauer | 1 Stunde, 12 Stunden, 1 Tag, 7 Tage oder unbegrenzt. Vor Ort passen **1 Tag** oder **unbegrenzt**. |

Bei **Starten** setzt das Programm diese Adresse fest auf die Karte, wenn sie nicht passt (ohne Gateway). Die bisherige Einstellung der Karte wird gelöscht; Sie bestätigen das vorher.

## Geräte mit Adresse {#liste}

Die Liste zeigt IP-Adresse, Gerätename, Hersteller (Audinate, Yamaha, Shure…), MAC-Adresse und Lease-Ende.

- Der Gerätename ist der Name aus der DHCP-Anfrage des Geräts; fehlt er, versucht das Programm einige Sekunden später mDNS / NetBIOS.
- **Excel-Export** speichert die Liste als farbige, filterbare `.xlsx`-Datei.
- Ein Gerät, das sich erneut verbindet, erhält wieder dieselbe Adresse.

## Sicherheitssperren {#kilitler}

- **Hat die Karte schon eine DHCP-Adresse**, startet der Server nicht: In diesem Netz gibt es bereits einen DHCP-Server.
- **Vor dem Start lauscht er 3 Sekunden;** antwortet ein anderer DHCP-Server, startet er nicht.
- **Im Betrieb** stoppt er sich selbst und warnt, wenn ein anderer DHCP-Server auftaucht.
- **Adressen statischer Geräte** werden übersprungen; jede Adresse wird vorher per ARP geprüft.
- Beim Schließen des Programms stoppen die Server.

## Zusammen mit dem DNS-Server {#dns}

Die Liste der Geräte mit Adresse wird in `C:\ProgramData\Technoscope\DhcpKiralar.txt` geteilt. Läuft der [Technoscope DNS Server](https://github.com/Technoscope-Tv/dns-server) (ab v1.1) auf demselben PC, erscheinen diese Geräte automatisch mit Namen im DNS, z. B. `cam-studio-b.yayin`. Stoppt der Server, wird die Liste geleert.

> **DNS-Server vergeben** ankreuzen: Die Geräte erhalten DNS-Server und Domäne per DHCP, Namen funktionieren ohne manuelle Einstellung.


## Aktualisierung {#guncelleme}

Beim Start prüft das Programm einmal im Internet, ob es eine neue Version gibt. Ohne Internet wird nichts angezeigt.

- Gibt es eine neue Version, erscheint im Kopfbereich statt "by Kamil Özgen · Technoscope" ein gelber Link: **Neue Version vX.Y verfügbar · Aktualisieren**.
- Nach einem Klick fragt das Programm nach. Mit **Ja** lädt es die neue Version in denselben Ordner, startet sie und löscht die alte exe.
- Das Programm installiert nie etwas von selbst. Ohne Klick ändert sich nichts.
- Läuft der DHCP-Server, ihn zuerst stoppen.
- Ihre Einstellungen bleiben erhalten.
- Liegt das Programm in einem Ordner ohne Schreibrecht, öffnet sich die Release-Seite im Browser; dort die neue Zip-Datei laden.
- **Nach Updates suchen** oben rechts prüft jederzeit, ob es eine neue Version gibt.
- **Desktop-Verknüpfung** unten legt eine Verknüpfung **DHCP** auf den Desktop. Bei einem Update wird sie auf die neue Version umgestellt.
- Ist **Schließen: neben der Uhr weiterlaufen** angehakt, läuft das Programm nach dem Schließen neben der Uhr weiter. Ein Klick auf das Symbol holt das Fenster zurück; Rechtsklick für **Beenden**.
- Das Programm öffnet sich nicht zweimal; das offene Fenster kommt nach vorne.
- **Mit Windows starten** startet das Programm bei der Anmeldung (ohne Rückfrage). Ist zusätzlich **Beim Windows-Start neben der Uhr starten** angehakt, wartet es neben der Uhr, ohne das Fenster zu öffnen. DHCP startet nicht von selbst; Sie drücken **Starten**.

## Fehlerbehebung {#sorunlar}

**„Port 67 ist belegt“**
Mobiler Hotspot, Internetverbindungsfreigabe oder ein anderes DHCP-Programm läuft evtl. Schließen und erneut versuchen.

**„In diesem Netz gibt es schon einen DHCP-Server“**
Im Netz gibt es einen Router oder anderen DHCP-Server. Dieses Programm wird dort nicht gebraucht und startet zur Vermeidung von Konflikten nicht.

**Ein Gerät erhält keine Adresse**
Kabel und Karte prüfen; sicherstellen, dass das Gerät auf DHCP steht. Programm als Administrator starten (Firewall-Regel). Dante-Geräte fallen ohne DHCP auf 169.254 zurück; nach dem Start des Servers das Gerät neu starten.

**Adresse der Karte konnte nicht gesetzt werden**
Programm als Administrator starten. Karte in den Windows-Einstellungen prüfen oder mit [IP Setup](https://github.com/Technoscope-Tv/ip-setup) manuell eine feste Adresse vergeben.

## Einstellungsdatei {#ayarlar}

Die Einstellungen der Tabs, Sprache und Design werden in `%AppData%\Technoscope\DhcpSunucu.txt` gespeichert.

## Kontakt {#iletisim}

Fragen und Vorschläge: der Link **Kontakt** im Programm oder info@technoscopetv.com. Neue Versionen: [github.com/Technoscope-Tv/dhcp-server](https://github.com/Technoscope-Tv/dhcp-server). Videos: [YouTube @Technoscope_Tv](https://www.youtube.com/@Technoscope_Tv).
