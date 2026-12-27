# Technoscope Windows Kokpit · Handbuch {#baslangic}

Windows 10 und 11 · by Kamil Özgen · Technoscope

Öffnet die hinter Menüs versteckten Einstellungsfenster von Windows mit einem Klick. Der Reiter **Reparatur** enthält Werkzeuge, die beschädigte Windows-Dateien reparieren und Platz schaffen.

- Die Reiter stehen links. Das Programm öffnet sich mit dem zuletzt benutzten Reiter.
- Die Knöpfe unter Ton, Netzwerk, Anzeige und System öffnen nur das jeweilige Windows-Fenster; sie ändern selbst keine Einstellung.
- Die Reparatur-Knöpfe (außer Papierkorb) sagen zuerst, was sie tun, und fragen nach.
- Der Knopf **?** in der Kopfzeile oder **F1** öffnet dieses Handbuch beim aktuellen Reiter.

Das Fenster lässt sich am Rand vergrößern oder maximieren; die Karten ordnen sich nebeneinander und die Größe wird gemerkt.

## Installation {#kurulum}

1. Die neueste Datei `Technoscope_Windows_Kokpit_vX.Y.zip` von der **Releases**-Seite auf GitHub herunterladen.
2. In einen Ordner entpacken und die exe doppelklicken. Keine Installation nötig.
3. Das Programm ist nicht signiert, daher kann Windows vor einem "unbekannten Herausgeber" warnen: **Weitere Informationen → Trotzdem ausführen**.

> Sterne, eigene Befehle, Sprache und Design stehen in `%AppData%\Technoscope\WindowsToolbox.txt`.

## Favoriten {#fav}

Jeder Knopf hat oben rechts einen Stern. Ein Klick darauf legt den Knopf auch in diesen Reiter. Ein weiterer Klick entfernt ihn.

Eigene Befehle und **Befehl hinzufügen** stehen ebenfalls hier.

## Ton {#ses}

| Knopf | Was geöffnet wird |
|---|---|
| Lautsprecher | Soundfenster, Standardausgabegerät |
| Mikrofone | Soundfenster, Standardaufnahmegerät |
| Windows-Klänge | Warn- und Ereignistöne |
| Kommunikation | Absenken anderer Töne bei Anrufen |
| Lautstärkemixer | Lautstärke pro Programm |
| Sound-Einstellungen, App-Lautstärke | Die Soundseiten der neuen Einstellungen |
| Mikrofon- und Kamerazugriff | Welche Programme sie nutzen dürfen |

## Netzwerk & Geräte {#ag}

Netzwerkadapter, Firewall, Bluetooth, Geräte-Manager, Maus und Gamecontroller.

## Anzeige & Sprache {#ekran}

Anzeigeeinstellungen, Energiesparplan, Datum und Uhrzeit, Regionsformate, Sprache und Tastatur.

## System {#sistem}

Task-Manager, Ressourcenmonitor, Programme deinstallieren, Systemeigenschaften, Autostart, Windows Update, Dienste, Aufgabenplanung, Ereignisanzeige, Datenträgerverwaltung, Systeminformationen und DirectX-Diagnose.

> Das Löschen einer Partition in der **Datenträgerverwaltung** löscht alles darauf. Dort nur ändern, wenn Sie sicher sind.

## Reparatur {#onarim}

| Wann | Knopf | Was läuft |
|---|---|---|
| Windows verhält sich seltsam | **Windows reparieren** | `DISM /RestoreHealth`, danach `sfc /scannow` |
| Nur eine schnelle Prüfung | **Dateiprüfung** | `sfc /scannow` |
| Verdacht auf Datenträgerfehler | **Datenträger prüfen** | `chkdsk C: /scan` |
| Einige Seiten laden nicht | **Internetadressen erneuern** | `ipconfig /flushdns` |
| Gar kein Internet, letztes Mittel | **Netzwerk zurücksetzen** | `netsh winsock reset` |
| Der Ton ist weg | **Ton neu starten** | Windows-Audiodienst |
| Die Taskleiste hängt | **Desktop neu laden** | explorer.exe startet neu |
| Um Platz zu schaffen | **Temporäre Dateien löschen** | Siehe unten |
| Um Platz zu schaffen | **Update-Reste löschen** | `DISM /StartComponentCleanup` |

- Reparaturen mit Administratorrechten laufen in einem eigenen Fenster. Die Prozentanzeige kann zeitweise stehen bleiben. Am Ende steht dort **FERTIG**; ein Tastendruck schließt das Fenster.
- **Nicht während Sendung oder Aufnahme reparieren oder bereinigen.** "Ton neu starten" unterbricht den Ton aller Programme.
- **Netzwerk zurücksetzen** wirkt nach einem Neustart. VPN- oder Sicherheitsprogramme müssen evtl. neu installiert werden.

### Temporäre Dateien löschen

- Zeigt zuerst, wie viel gelöscht werden kann, und löscht erst nach Ihrer Zustimmung. Die Dateien landen nicht im Papierkorb.
- Betrachtet nur den Ordner `%LocalAppData%\Temp`.
- In den letzten 24 Stunden erstellte oder geänderte und gerade benutzte Dateien bleiben.
- **Downloads, Dokumente, Browserverlauf und Passwörter bleiben unberührt.**

## Rechtsklick-Menü {#klasor}

Alles zum Rechtsklick-Menü des Desktops steht in diesem Reiter. Die drei Knöpfe oben öffnen seine Teile: **Von mir**, **Sichtbar** und **Liste "Neu"**. Die **Vorschau** rechts zeigt ungefähr das Menü und bleibt stehen.

### Von mir

Häufig geöffnete Ordner, Dateien und Programme kommen ins Menü.

1. **Ordner hinzufügen** oder **Datei / Programm** drücken und auswählen.
2. Rechtsklick auf eine freie Stelle des Desktops: Ihre Einträge stehen zwischen zwei Linien.

- **Reihenfolge:** eine Karte mit der Maus fassen, ziehen und auf einer anderen Karte ablegen.
- **Name:** mit dem Stift einen eigenen Namen vergeben.
- **Symbol:** mit dem Bild-Knopf ein Windows-Symbol oder eine eigene PNG-, JPG-, ICO- oder EXE-Datei wählen.
- **Entfernen:** der Papierkorb nimmt den Eintrag nur aus dem Menü, gelöscht wird nichts.
- Höchstens 16 Einträge. Das Menü funktioniert auch ohne laufendes Programm.
- Unter Windows 11 steht es unter **Weitere Optionen anzeigen**; **Umschalt + Rechtsklick** öffnet es direkt.

## Rechtsklick-Menü: Sichtbar {#gizle}

Die Einträge, die Programme ins Desktop-Menü gesetzt haben. Ein Klick auf die Karte blendet aus, ein weiterer holt sie zurück.

- Oben stehen die **sichtbaren** Einträge, darunter blass die **ausgeblendeten**.
- Die Liste zeigt nur Einträge, die im Menü wirklich eine Zeile haben, und die von Ihnen ausgeblendeten.
- Bei manchen Programmen ist danach **Desktop neu laden** nötig. Sie verschwinden auch aus dem Rechtsklick-Menü von Dateien.
- Kein Programm wird gelöscht; ausgeblendet wird nur für Ihren Benutzer.
- Windows-eigene Zeilen wie Ansicht, Sortieren, Aktualisieren und Einfügen lassen sich nicht entfernen.

## Rechtsklick-Menü: Liste "Neu" {#yeni}

Die Typen unter **Neu** beim Rechtsklick auf den Desktop. Die Vorschau zeigt das Untermenü **Neu**.

- **Ausblenden:** Karte anklicken; sie rutscht nach unten. Für die meisten Zeilen fragt Windows nach Administratorrechten.
- **Typ hinzufügen:** Endung eingeben, optional eine Vorlage wählen; neue Dateien sind Kopien davon. Der Papierkorb löscht selbst Hinzugefügtes.
- **Name:** mit dem Stift einen eigenen Namen vergeben. Er erscheint auch in der Spalte "Typ" des Explorers. Leer lassen für den Windows-Namen.
- **Ordner** und **Verknüpfung** lassen sich nicht entfernen. Ändert sich das Menü nicht sofort, **Desktop neu laden** drücken.

## Eigene Befehle {#kendi}

Im Reiter **Favoriten** auf **Befehl hinzufügen** drücken, Name und Befehl eingeben. Der Befehl ist das, was Sie bei Win + R eintippen würden: ein Programm (`notepad`), ein Datei- oder Ordnerpfad oder eine Webadresse. Der Papierkorb entfernt den Befehl aus der Liste, das Programm bleibt.

## Sprache und Design {#ayarlar}

- **Sprache:** Türkçe, English oder Deutsch in der Liste der Kopfzeile.
- **Design:** der Knopf ☾ / ☀ wechselt zwischen dunkel und hell. Beim ersten Start gilt das Windows-Design.

## Neben der Uhr weiterlaufen {#tepsi}

Die drei Kästchen unten im Fenster:

- **Schließen: neben der Uhr weiterlaufen:** das Fenster wird ausgeblendet, neben der Uhr bleibt das Symbol **Kokpit**. Ein Klick holt das Fenster zurück; Rechtsklick: **Öffnen** und **Beenden**. Auch die Verknüpfung holt dasselbe Fenster.
- **Mit Windows starten:** das Programm öffnet sich beim Windows-Start.
- **Beim Windows-Start neben der Uhr starten:** beim Windows-Start läuft es verborgen. Wirkt, wenn **Mit Windows starten** angehakt ist.

## Aktualisierung {#guncelleme}

Beim Start sucht das Programm einmal im Internet nach einer neuen Version. Ohne Internet zeigt es nichts an.

- Gibt es eine neue Version, erscheint in der Kopfzeile ein gelber Link: **Neue Version vX.Y verfügbar · Aktualisieren**.
- Das Programm fragt zuerst. Bei **Ja** lädt es die neue Version in denselben Ordner, öffnet sie und löscht die alte exe.
- Es installiert nie etwas von selbst. Ihre Einstellungen bleiben erhalten.
- **Nach Updates suchen** oben prüft jederzeit und meldet das Ergebnis.
- **Desktop-Verknüpfung** links legt eine Verknüpfung namens **Kokpit** auf den Desktop; nach einem Update zeigt sie von selbst auf die neue Version.

## Kontakt {#iletisim}

Fragen und Vorschläge: der Link **Kontakt** im Programm oder info@technoscopetv.com. Neue Versionen: [github.com/Technoscope-Tv/windows-toolbox](https://github.com/Technoscope-Tv/windows-toolbox). Videos: [YouTube @Technoscope_Tv](https://www.youtube.com/@Technoscope_Tv).
