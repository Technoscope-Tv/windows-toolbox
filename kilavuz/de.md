# Technoscope Windows Toolbox · Handbuch {#baslangic}

Windows 10 und 11 · by Kamil Özgen · Technoscope

Öffnet die hinter Menüs versteckten Einstellungsfenster von Windows mit einem Klick. Der Reiter **Reparatur** enthält Werkzeuge, die beschädigte Windows-Dateien reparieren und Platz schaffen.

- Die Reiter stehen links. Das Programm öffnet sich mit dem zuletzt benutzten Reiter.
- Die Knöpfe unter Ton, Netzwerk, Anzeige und System öffnen nur das jeweilige Windows-Fenster; sie ändern selbst keine Einstellung.
- Die Reparatur-Knöpfe (außer Papierkorb) sagen zuerst, was sie tun, und fragen nach.
- Der Knopf **?** in der Kopfzeile oder **F1** öffnet dieses Handbuch beim aktuellen Reiter.

## Installation {#kurulum}

1. Die neueste Datei `Technoscope_Windows_Toolbox_vX.Y.zip` von der **Releases**-Seite auf GitHub herunterladen.
2. In einen Ordner entpacken und die exe doppelklicken. Keine Installation nötig.
3. Das Programm ist nicht signiert, daher kann Windows vor einem "unbekannten Herausgeber" warnen: **Weitere Informationen → Trotzdem ausführen**.

> Sterne, eigene Befehle, Sprache und Design stehen in `%AppData%\Technoscope\WindowsToolbox.txt`.

## Favoriten {#fav}

Jeder Knopf hat oben rechts einen Stern. Ein Klick darauf legt den Knopf auch in diesen Reiter. Ein weiterer Klick entfernt ihn.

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

## Rechtsklick-Ordner {#klasor}

Legt häufig geöffnete Ordner in das Rechtsklick-Menü des Desktops.

1. **Ordner hinzufügen** drücken und den Ordner wählen.
2. Auf eine freie Stelle des Desktops rechtsklicken: die Ordner stehen direkt im Menü, zwischen zwei Linien.

- Mit dem Bild-Symbol auf einer Karte bekommt der Ordner ein eigenes Symbol: ein Windows-Symbol oder eine eigene PNG-, JPG-, ICO- oder EXE-Datei. Bilder werden nach `%AppData%\Technoscope\Ikonlar` kopiert.
- Das Menü steht in der Windows-Registrierung und funktioniert auch ohne laufendes Programm. Keine Administratorrechte nötig.
- Unter Windows 11 liegen die Ordner unter **Weitere Optionen anzeigen**; **Umschalt + Rechtsklick** öffnet dieses Menü direkt.
- Das Papierkorb-Symbol entfernt den Ordner nur aus dem Menü, gelöscht wird er nicht.
- Höchstens 16 Ordner.

## Meine Befehle {#kendi}

Auf **Befehl hinzufügen** klicken, Namen und Befehl eingeben. Der Befehl ist derselbe wie im Fenster Win + R: ein Programm (`notepad`), ein Datei- oder Ordnerpfad oder eine Webadresse. Das Papierkorbsymbol entfernt den Befehl aus der Liste; das Programm selbst bleibt unberührt.

## Sprache und Design {#ayarlar}

- **Sprache:** Türkçe, English oder Deutsch in der Liste der Kopfzeile.
- **Design:** der Knopf ☾ / ☀ wechselt zwischen dunkel und hell. Beim ersten Start gilt das Windows-Design.

## Aktualisierung {#guncelleme}

Beim Start sucht das Programm einmal im Internet nach einer neuen Version. Ohne Internet zeigt es nichts an.

- Gibt es eine neue Version, erscheint in der Kopfzeile ein gelber Link: **Neue Version vX.Y verfügbar · Aktualisieren**.
- Das Programm fragt zuerst. Bei **Ja** lädt es die neue Version in denselben Ordner, öffnet sie und löscht die alte exe.
- Es installiert nie etwas von selbst. Ihre Einstellungen bleiben erhalten.
- **Nach Updates suchen** links prüft jederzeit und meldet das Ergebnis.
- **Desktop-Verknüpfung** links legt eine Verknüpfung an; nach einem Update zeigt sie von selbst auf die neue Version.

## Kontakt {#iletisim}

Fragen und Vorschläge: der Link **Kontakt** im Programm oder info@technoscopetv.com. Neue Versionen: [github.com/Technoscope-Tv/windows-toolbox](https://github.com/Technoscope-Tv/windows-toolbox). Videos: [YouTube @Technoscope_Tv](https://www.youtube.com/@Technoscope_Tv).
