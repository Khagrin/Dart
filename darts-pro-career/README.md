# Darts Pro Career

Realistyczna gra w darta na Androida w Unity 6 (URP, FPP).
Sterowanie: lewy analog celowania, przytrzymanie POWER, przycisk THROW.
Mechanika: chwianie celownika, zmęczenie, presja, atrybuty, deterministyczna fizyka lotki, punktacja z rzeczywistej pozycji trafienia.
Zawartość: kariera 8 lig do Mistrzostw Świata, sparingi, wyzwanie dnia, 9 treningów, rozwój zawodnika, sklep z 32 zestawami markowych lotek i 12 akcesoriami, statystyki i osiągnięcia. Zapis lokalny JSON.

Build Android: menu Darts Pro Career > Build Android APK albo batchmode:
Unity -batchmode -quit -projectPath . -executeMethod DartsProCareer.Editor.BuildScript.BuildAndroidCi

Wersja 2.2.2 (code 11). GitHub Actions (`.github/workflows/build-apk.yml` w korzeniu
repozytorium) buduje APK po pushu na `main` i ręcznie (workflow_dispatch), a wynik
publikuje jako artefakt `DartsProCareer-APK`. Wymaga sekretów repozytorium
`UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`. APK jest podpisane kluczem debug
(instalacja bezpośrednia na telefonie; publikacja w Google Play wymagałaby
własnego keystore'a wydawniczego).

Grafika: Unity 6 URP, poziomy jakości Oszczędna / Wysoka (domyślna, dostrojona pod
średnie telefony pokroju Galaxy A34) / Ultra (render scale 1.0, MSAA 4x, głębszy
post-processing z głębią ostrości i motion blur).
