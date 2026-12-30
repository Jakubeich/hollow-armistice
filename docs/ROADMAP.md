# Plán vývoje

## Etapy zadání

| Etapa | Obsah | Stav | Podmínka dokončení |
|---|---|---|---|
| M0 | jádro, příkazy, Lhota v konzoli | hotovo | šest kontrolních variant počítá test |
| M1 | hratelná Lhota v okně | hotovo | dokončení scénáře jen myší ověřuje `autotest lhota` |
| M2 | jednotky a boj | hotovo | ubránění Sedla rozhodnutími hráče ověřuje `autotest lhota10` |
| M3 | hospodářství, politika, výzkum | hotovo | změna dovozu mění výrobu, sklady a připravenost (`Import_chain`) |
| M4 | diplomacie, exil, mír, Zimní kongres | hotovo | testy T07 a kampaně do roku 1950 |
| M5 | letectvo, námořnictvo, Ostrovy v mlze | hotovo | testy T06, `autotest islands` |
| M6 | velká mapa, výkon, síťový prototyp | hotovo | zátěžový svět, viz [TESTS.md](TESTS.md) |
| M7 | dvě kampaně a historický obsah | hotovo | T11 a T13 |
| M8 | síť, modifikace, výuka, lokalizace | hotovo | testy T10 a 15.4 |
| M9 | vyvážení, testy, sestavení | rozpracováno | chybí níže uvedené body |

## Co chybí do verze 1.0

1. Vyzkoušení hry nejméně pěti novými hráči podle [USER_TESTING.md](USER_TESTING.md).
2. Spuštění hotových sestavení pro Windows a Linux na skutečném počítači.
3. Měření na referenčním šestijádrovém PC se střední grafikou.
4. Rozlišení 2560 × 1440 na skutečném monitoru této velikosti.
5. Podepsání a ověření balíčku pro macOS účtem vývojáře.

## Další nápady po 1.0

- Události pro nejmenší státy, které dnes mají jen společné krize a tři domácí úkoly.
- Podrobnější přístavy a kanály, vlastní mapové režimy z modifikací.
- Světové kampaně z editoru; dnes editor upravuje jen krátké scénáře.
- Rozdělení hostitele a klienta na dva programy, server bez okna.
