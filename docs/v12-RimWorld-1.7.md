# v12 – RimWorld 1.7 / 1.6 zusammen in identischem Modordner

**Basis:** v11-learn-persistent-selection (Learn-Auswahlfenster, Timeshunt-Vault, Gravity Pulse 3 × 30 mit Licht).

- **Mod-Ordner:** `CoolerPsycastsTweaks` – exakt unverändert.
- **packageId:** `local.coolerpsycasts.tweaks` – exakt unverändert.
- **Modname:** `Cooler Psycasts Tweaks` – exakt unverändert.
- **1.6:** vorhandener net472-Build unter `1.6/Assemblies` mit identischen Defs/Patches.
- **1.7:** neuer net10.0-Build gegen `Krafs.Rimworld.Ref 1.7.5028` mit Harmony `3.0.0-rc.10`, unter `1.7/Assemblies`.
- Beide Versionen enthalten ihre eigenen Defs/Patches. RimWorld selektiert die Version anhand des Versionsordners.
- Externe Abhängigkeiten: Original `Cooler Psycasts` (`metalocif.coolerpsycasts`) sowie Harmony. Laut Workshop-Anzeige war der Originalmod zuletzt als 1.5/1.6 markiert, daher **1.7-Laufzeitkompatibilität des Originals nicht nachgewiesen**.
- Die CI prüft die C#-Kompilierung beider DLLs und XML-Syntax. Das garantiert **keine** Laufzeitkompatibilität von Harmony-Patches, visuellen Effekten und modifizierten Fähigkeiten.
- Die beim Nutzer bisher bereitgestellten 1.6-Unity-/Game-DLLs sind **keine 1.7-Game-Assemblies**; die CI verwendet aktuelle öffentliche RimRef-Referenzassemblies.

## Notwendige 1.7-Spieltests
1. RimWorld 1.7 mit Harmony, Cooler Psycasts Original und Cooler Psycasts Tweaks starten; Player.log auf Patch-/Def-/Method-Fehler prüfen.
2. Learn: Dialog offen lassen, abbrechen (kein Psyfocus-Verlust), bestätigen (erwartete XP).
3. Timeshunt: vor Rückkehr speichern, neu laden, ursprüngliche Karte schließen; Rückkehr und Notfallbutton testen.
4. Gravity Pulse: visueller Sog und Lichter, drei Treffer, 3s Stun; Gamma Ray direkt; Reverse Gravity.
5. Reverse Time, Unmake und andere Änderungen mit echter Modliste testen.

Originaldateien und v11-Zweig bleiben unverändert.