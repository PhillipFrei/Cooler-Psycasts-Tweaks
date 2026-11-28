# v11 – Learn: dauerhaftes Auswahlfenster, kein Verlust durch Abbrechen

Basiert auf v10 (Timeshunt-Vault) und ändert ausschließlich die Learn-Auswahl. Alle anderen Fähigkeiten bleiben gleich.

## Vorher
- Der Skill wurde nach dem Ausführen des Psycasts in einem `FloatMenu` gewählt. Das Menü konnte beim Verlassen der Menüfläche verschwinden.
- Ohne Skill-Auswahl gab es keine XP; der Zauber war dann aber bereits ausgeführt.

## Jetzt
1. Bei normalem Spieler-Cast auf einen erwachsenen Pawn wird **vor dem Einreihen des Cast-Jobs** ein `Window` mit Scroll-Liste geöffnet.
2. **Maus außerhalb:** Fenster bleibt offen; `forcePause` pausiert das Spiel, während die Auswahl sichtbar ist.
3. Skill auswählen und **Bestätigen**: Das Fenster schließt, danach wird der Cast-Jobs wie zuvor eingereiht. Die XP folgen erst nach erfolgreicher Anwendung des Psycasts. Es gibt weiterhin 10.000 Basis-XP × psychische Empfindlichkeit des Ziels.
4. **Abbrechen** oder Schließen per X: Es wird **kein Cast-Jobs gestartet**, also kein Psyfocus verbraucht und keine Archotech-Aktivität durch Learn ausgelöst. Es werden auch keine XP vergeben.
5. Die gewählte Fertigkeit wird in einem gespeicherten `GameComponent` hinterlegt, sodass Speichern/Laden zwischen Auswahl und Psycast-Anwendung die Auswahl nicht standardmäßig verliert.
6. Bei Kindern mit Lernbedürfnis bleibt die bisherige Wachstumseffekt-Logik erhalten (keine Skill-Auswahl); KI-Casts wählen weiterhin zufällig.
7. **Kompatibilitäts-Fallback:** Umgeht eine Drittmod die normale `Ability.QueueCastingJob`-Methode, wird nach Cast dennoch das dauerhaft sichtbare Fenster angeboten. Beim Abbrechen werden der bekannte Psyfocus-Betrag und gegebenenfalls Cooldown zurückgesetzt. Bereits ausgeführte Nebeneffekte anderer AbilityComps sind in diesem Sonderfall möglicherweise nicht rückgängig zu machen.

## Testplan
- Learn auf erwachsenen Kolonisten → Auswahlfenster öffnet sich, Cursor entfernen/über andere Fläche bewegen → Fenster bleibt sichtbar.
- Abbrechen/X → keine XP, kein neuer Cast und kein Psyfocus-Verlust.
- Auswahl + Bestätigen → Cast läuft, Zielskill bekommt die erwarteten XP.
- Spiel speichern/laden nach Auswahl, aber vor Cast-Ausführung → Skill-Auswahl bleibt erhalten.
- Kinder → gleiche Wachstumseffekte wie v10; modifizierte Pawn-Container-Ziele (z. B. Gebäude mit internem Pawn) testen.
- Mit deiner aktuellen Modliste testen, insbesondere andere Mods, die das Cast-Verhalten ändern.

**Grenze:** Der GitHub-Build prüft C#-Code und XML, nicht die tatsächliche Mod-UI oder Drittmod-Kompatibilität. v10 bleibt verfügbar.
