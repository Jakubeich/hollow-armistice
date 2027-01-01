# Architektura

## Projekty

| Projekt | Obsah | Závisí na |
|---|---|---|
| `src/Simulation` | stav světa a všechna pravidla, žádný soubor, síť ani grafika | – |
| `src/Content` | čtení a kontrola JSON, překlady, modifikace | Simulation |
| `src/Session` | uložené hry, síťová hra | Simulation |
| `src/Client` | Godot 4.7.2 .NET: mapa, obrazovky, zvuk | všechny |
| `src/Runner` | konzolové běhy, měření, porovnání, přehrání | všechny kromě Client |
| `tests` | xUnit | Simulation, Content, Session |

Obrázky a modely klienta vyrábějí skripty v `tools/models`, viz [MODELS.md](MODELS.md).

Klient nikdy nemění stav přímo. Každé rozhodnutí je `Command`, který projde `CommandSystem.Submit`, a výsledek se vrátí jako `CommandResult` s důvodem. Stejnou cestou jdou rozkazy v síťové hře i při přehrání.

## Opakovatelnost

- Výpočty jsou v celých číslech nebo v pevné desetinné čárce (`Fix`), množství zboží v tisícinách, podíly v promile.
- Náhoda má oddělené generátory podle oblasti (`RngSet`), jejich stav se ukládá.
- Rychlost času jen určuje, kolikrát za sekundu se zavolá `Step()`. Snímková frekvence nemá na výsledek vliv.
- Hodina se umí počítat po částech (`Advance()`), aby jedna náročná hodina nezdržela snímek. Části běží vždy ve stejném pořadí, takže výsledek je stejný jako u celé hodiny; hlídá to test `HourTests`. Rozkaz, uložení, porovnání plánů, pauza i obnovení panelů vždy pracují s dokončenou hodinou (`Complete()`). Síťová hra počítá celé hodiny.
- Hra při běhu času sama upravuje, kolik milisekund ze snímku smí simulace použít (4–14 ms). Opožděný snímek podíl zmenší, včasné ho pomalu vracejí.
- Slovníky ve stavu jsou seřazené, denní výpočty států jsou rozložené po hodinách podle pevného pořadí.
- `Json.Hash(stav)` je otisk celého světa. Porovnávají ho testy uložení, síťové hry i přehrání.

Přijaté příkazy zůstávají v `WorldState.History` s hodinou provedení. `Replay` z nich a z počátečního nastavení vytvoří celou hru znovu.

## Pořadí hodiny světa (`WorldSim.Step`)

1. čekající a přehrávané příkazy
2. nový den v dopravě (hodina 0), počasí (každých 6 hodin)
3. zásilky, operace, pozemní pohyb a boj
4. letectvo (každých 6 hodin), námořnictvo
5. denní výpočet států; stát číslo *i* v hodině *i* mod 24
6. války a diplomacie (5. hodina), události (7. hodina)
7. zjišťování, taktická AI (každých 6 hodin)
8. správa krajů podle fronty a přesun vlád ze ztracených měst
9. hodnocení a kontrola bilancí (23. hodina)

## Texty

Simulace nevytváří věty. Vrací `Msg(klíč, argumenty)`, argument může být odkaz: `$CZE` stát, `#r12` kraj, `#s12` sektor, `#z12` námořní zóna, `@klíč` další text. Větu složí klient v jazyce hráče. Zdroj překladů je `tools/loc/*.tsv`, převádí ho `python3 tools/build_loc.py` a chybějící klíče hledá `python3 tools/missing_keys.py`.

## Data

`data/` se vytváří nástroji v `tools/content` a `tools/map` a při načtení se kontroluje. Chyba vždy uvádí soubor a pole. `WorldContent.Fingerprint` je otisk dat; uložená hra a síťová hra ho porovnávají.

## Uložená hra

Soubor `.khsave`: řádek `KHSAVE1`, řádek s hlavičkou v JSON, potom stav v JSON zabalený gzipem. Nová hra se nejdřív zapíše vedle, přečte a porovná, a teprve potom nahradí starou, která zůstane jako `.bak`. Automatické ukládání střídá tři místa.

## Síťová hra

Svět počítá jen hostitel. Host posílá rozkazy s pořadovým číslem a hodinou, kterou viděl. Zpět dostává `PlayerView`: stav, ze kterého je odstraněno vše, co jeho stát nesmí vědět, včetně generátorů náhody a historie rozkazů. Podrobnosti jsou v [MULTIPLAYER.md](MULTIPLAYER.md).

## AI

Měsíčně volí AI cíl státu, týdně průmysl, výzkum a nábor, denně rozmístění a každých šest hodin útoky. Cíl změní, jen když je jiný aspoň o 15 % lepší. O cizích vojskách ví jen to, co je v `Country.Contacts`. Používá stejná pravidla jako hráč; obtížnost mění kvalitu rozhodování, ne zboží ani boj.

## Státy, které teprve vzniknou

Slovenský stát, Vichistická Francie a Island v roce 1937 neexistují, ale události je mohou založit. V datech mají `dormant: true`. Svět je připraví bez území, vojska a cílů (`Alive = false`). Efekt události `release` jim předá kraje, vládu a cíle. Hráč je při nové hře nevybere.

## Texty a čísla bez knihoven systému

Sestavená hra běží bez knihovny ICU, proto formát čísel, české řazení a hledání bez háčků zajišťuje `src/Client/Core/Words.cs`. Nepoužívejte `CultureInfo.GetCultureInfo("cs-CZ")` ani `string.Normalize`: ve vývoji fungují, v sestavené hře ne.

## Nástroje

| Nástroj | K čemu je |
|---|---|
| `tools/run.sh campaign` | kampaň bez okna; `--save`, `--load`, `--states`, `--front`, `--goods`, `--shortages`, `--log 0..4` |
| `tools/run.sh full` | celá kampaň do 31. 12. 1949 s denní kontrolou stavu (T13), výsledek v JSON |
| `tools/run.sh stress` | zátěžový svět podle zadání, opakovaná měření do CSV |
| `python3 tools/t13_report.py` | tabulka z výsledků `build/t13` |
| `python3 tools/testlog.py` | čitelný záznam z `dotnet test --logger trx` |
| `tools/autotest.sh <zkouška>` | zkoušky ve skutečném okně, snímky v `build/shots` |
| `tools/autotest_release.sh`, `tools/release/t14.sh` | totéž nad sestavenou hrou; `t14.sh` používá čistý profil |
| `python3 tools/missing_keys.py`, `python3 tools/dynamic_keys.py` | chybějící texty, i ty, jejichž klíč vzniká až za běhu |
| `python3 tools/map/exonyms.py` | česká jména míst na mapě |
| `tools/release/build.sh` | sestavení hry pro jednu platformu |

F3 ve hře otevře diagnostiku: rozpis času, objednávky dopravy, bilance a pravidla AI. Údaje cizích států ukáže jen ve hře spuštěné s `--dev`.
