# Záznamy testů

Verze sestavení **0.9.0**, 30. 12. 2026. Počítač: Apple M2 (4 výkonná a 4 úsporná jádra), 16 GB paměti, macOS 27.2. Slovo „prošlo“ znamená, že test na tomto počítači opravdu proběhl a skončil očekávaným výsledkem.

| Test | Výsledek | Čím je ověřen |
|---|---|---|
| T01 Zásobovací scénář | prošlo | `LhotaTests`, `autotest lhota` |
| T02 Omezená doprava | prošlo | `WorldTests` |
| T03 Výroba | prošlo | `WorldTests` |
| T04 Obyvatelstvo | prošlo | `WorldTests`, `RulesTests` |
| T05 Boj | prošlo | `LhotaTests`, `WorldTests` |
| T06 Letectvo a námořnictvo | prošlo | `WorldTests`, `RulesTests`, `ShortScenarioTests` |
| T07 Diplomacie | prošlo | `WorldTests`, `RulesTests` |
| T08 Skryté informace | prošlo | `WorldTests`, `NetTests` |
| T09 Uložení a načtení | prošlo | `WorldTests` |
| T10 Hra více hráčů | prošlo na jednom počítači | `NetTests`, `autotest net`, `tools/run.sh net` |
| T11 Historické scénáře | prošlo | `WorldTests` |
| T12 Rozhraní | prošlo s výhradou výšky okna | `autotest ui` |
| Operace s fázemi (1. 1. 2027) | prošlo | `OperationTests`, `autotest ops` |
| Úklid paměti (1. 1. 2027) | prošlo | `autotest memory`, kontrola v `tools/autotest.sh` |
| Velení vojskům | prošlo | `PlanTests`, `autotest forces` |
| 3D modely | viz [MODELS.md](MODELS.md) | `autotest models` |
| T13 Dlouhodobá simulace | prošlo 30. 12. 2026, 20 z 20 kampaní; po opravě operací neopakováno | `tools/run.sh full` |
| T14 Výsledná sestavení | prošlo na macOS; Windows a Linux sestaveno, nespuštěno | `tools/release/t14.sh` |
| Výkon | viz [Výkon](#výkon) | `tools/run.sh stress`, `autotest stress` |
| Zkouška s novými hráči | **neprovedeno** | postup v [USER_TESTING.md](USER_TESTING.md) |

Úplný výpis automatických testů je v [zaznamy/testy.txt](zaznamy/testy.txt), výpisy zkoušek v okně v [zaznamy/okno.txt](zaznamy/okno.txt) a zkouška sestavené hry v [zaznamy/t14.txt](zaznamy/t14.txt).

## Jak testy zopakovat

```bash
source ./env.sh && dotnet test tests
```

```bash
tools/autotest.sh lhota
```

```bash
tools/release/t14.sh build/release/HollowArmistice-0.9.0-macos
```

## T01 – Zásobovací scénář

- **Výchozí podmínky:** Most u Lhoty, den 1, sklad Brod 60 zásilek, rezervy Hrádek 0 a Sedlo 6, důvěra 60, most 10 zásilek denně a od třetího dne 6.
- **Vstupní data:** `data/scenarios/lhota.json`, očekávané hodnoty každého dne v `tests/Scenarios/LhotaCases.json`.
- **Příkazy:** šest kontrolních variant plánu ze zadání.
- **Očekávaný výsledek:** denní dodávky, rezervy, sklad, důvěra a splnění podmínek přesně podle tabulky zadání.
- **Skutečný výsledek:** všech šest variant souhlasí v každém dni. Variantu s objížďkou navíc odehrála zkouška `lhota` jen klikáním: Hrádek 20, Sedlo 24, sklad 16.

## T02 – Omezená přepravní kapacita

- **Výchozí podmínky:** kampaň 1937, volný jediný vlak.
- **Příkazy:** dvě zásilky žádají o týž vlak; v druhé části se přeruší trať pod zásilkou na cestě.
- **Očekávaný výsledek:** vlak dostane jen jedna zásilka, zásilka na cestě se zastaví a po opravě dojede celá.
- **Skutečný výsledek:** odpovídá.

## T03 – Výroba

- **Výchozí podmínky:** linka s normou 40, zapracováním 0,75, pracovní silou 0,8, energií 1 a cenou 10.
- **Příkazy:** pět dní výroby; potom výpadek energie, chybějící materiál a změna výrobku.
- **Očekávaný výsledek:** 12 kusů za pět dní; bez energie žádná práce, bez materiálu se práce nehromadí, změna výrobku sníží zapracování.
- **Skutečný výsledek:** 12 kusů, ostatní případy odpovídají.

## T04 – Obyvatelstvo

- **Příkazy:** odvod pracujících, boj se zraněnými, návrat části zraněných.
- **Očekávaný výsledek:** ubude obsazených směn a součet lidí se nezmění.
- **Skutečný výsledek:** odpovídá. Součet obyvatel, vojáků, zraněných, zajatců a mrtvých se navíc kontroluje každý den každé kampaně.
- **Zásobení potravinami:** devět států včetně tří vedených nečinným hráčem má po 60 dnech zásobu alespoň na 12 dní. Švýcarsko roku 1941 kupuje jen od prodejce, ke kterému vede volná cesta. Test vznikl poté, co zkouška závěrečné obrazovky ukázala, že Československu bez zásahu docházejí potraviny.

## T05 – Bojový systém

- **Vstupní data:** dva stejné střety s opačným pořadím jednotek v souboru.
- **Očekávaný výsledek:** stejný stav po celém boji a hodinové hodnoty soudržnosti ze zadání.
- **Skutečný výsledek:** otisky stavu jsou stejné, hodinové hodnoty souhlasí.

## T06 – Letecké a námořní operace

| Případ | Očekávaný výsledek | Skutečný výsledek |
|---|---|---|
| nedostatek paliva, krátký dolet, poškozená dráha | letadla nevzlétnou a hra uvede důvod | odpovídá |
| přetížený přístav | vyloží jen svou kapacitu, zbytek čeká | odpovídá |
| ztracený kontakt | odhad slábne a po čase zmizí | odpovídá |
| přerušená námořní trasa | trasa se zavře a konvoj hledá jinou | odpovídá |
| přesměrování konvoje (Ostrovy v mlze) | změní se čas příjezdu, žádný náklad se neztratí | odpovídá |

## T07 – Diplomacie

- **Příkazy:** porušení závazku, protinávrh, odchod z aliance, záruka, vyhlášení války, kapitulace, exil, mír, rozpad Československa v březnu 1939, úplná porážka Osy a Japonska, oddělený mír posledního spojence, opakovaná příměří, příměří nabídnuté vítězící straně a válka trvající přes devět let.
- **Očekávaný výsledek:** odměna za závazek se vyplatí jednou, záruka přivede stát do války jednou a řetěz reakcí skončí, mír opravdu změní mapu, po porážce Osy existují Rakousko, celé Československo, Jugoslávie a jediná Francie a po porážce Japonska vznikne Korea, nemožný mír se odmítne před podpisem.
- **Skutečný výsledek:** odpovídá.

## T08 – Skryté informace

- **Příkazy:** nepřátelské divize se přesunou tam, kam druhý stát nevidí; náhoda zůstane stejná.
- **Očekávaný výsledek:** rozhodnutí druhého státu se nezmění.
- **Skutečný výsledek:** odpovídá. Test sítě navíc hledá zakázané údaje v tom, co dostává hráč.

## T09 – Uložení a načtení

- **Výchozí podmínky:** uložení během přepravy, hlasování a vícefázové operace.
- **Příkazy:** načtení a dalších 90 dní, vedle toho stejná hra bez přerušení.
- **Očekávaný výsledek:** stejný otisk stavu. Poškozený soubor se odmítne a nabídne se záloha.
- **Skutečný výsledek:** odpovídá.

## T10 – Hra více hráčů

- **Příkazy:** připojení, odpojení, návrat na stejné místo, opakovaný a opožděný rozkaz, rychlost, pauza, uložení a obnovení, poškozená data, špatná verze a kód.
- **Očekávaný výsledek:** rozkaz platí jednou, hráč vidí jen povolené údaje a po návratu pokračuje se stejným státem.
- **Skutečný výsledek:** odpovídá.
- **Osm samostatných programů:** `tools/run.sh net --days 30` spustí hostitele a sedm hostů, každého jako vlastní proces s vlastními daty. Dva hosté sdílejí vládu Německa. V polovině se jeden program násilně ukončí a spustí znovu. Třikrát po sobě se vrátil na stejné místo, všichni na konci viděli stejnou hodinu a hodnoty svého státu jako hostitel a rozkazy mimo svěřený úřad byly odmítnuty. Každému hráči přišlo za 30 dní asi 5–13 MB. Záznam: [zaznamy/sit.txt](zaznamy/sit.txt).
- **Neověřeno:** hra mezi dvěma skutečnými počítači a přes internet. Všechny zkoušky používají vnitřní adresu jednoho počítače.

## T11 – Historické scénáře

- **Vstupní data:** všechny státy, které lze zvolit 1. 7. 1937 a 1. 5. 1941.
- **Očekávaný výsledek:** platná vláda, území nebo exil, hospodářství odpovídající situaci, první úkol a přijatý rozkaz.
- **Skutečný výsledek:** odpovídá u 79 států v roce 1937 a 77 států v roce 1941. Tři krátké scénáře dohrají zkoušky `lhota10`, `islands` a `congress`.

## T12 – Uživatelské rozhraní

- **Příkazy:** všechny stránky ve třech velikostech okna, třech měřítkách a pěti paletách; ovládání jen klávesnicí.
- **Očekávaný výsledek:** tlačítka se nepřekrývají, nejsou mimo okno a text se do nich vejde.
- **Skutečný výsledek:** odpovídá.
- **Co test odhalil:** po změně měřítka se na mapě nevykreslila část názvů. Zkoušky v okně to dřív jen vypsaly jako chybu enginu; teď při takové chybě selžou.
- **Výhrada:** displej tohoto počítače dovolí okno vysoké nejvýš 1018 bodů. Velikosti 1920 × 1080 a 2560 × 1440 tak mají správnou šířku, ale menší výšku.

## T13 – Dlouhodobá simulace

- **Příkazy:** `tools/run.sh full --scenario 1937|1941 --seed 1…10`, historický režim, všechny státy vede AI.
- **Denní kontrola:** záporné zásoby, bilance zboží a lidí, poloha divizí, letadel a lodí, vlády, hlavní města a exil, války a mírové konference bez konce, rozpočty, velikost stavu a paměti, výjimky programu. Každý rok se svět uloží, načte a porovná.
- **Očekávaný výsledek:** hra dojde za 31. 12. 1949, vyhodnotí státy a nenajde žádný problém.

**Skutečný výsledek:** 30. 12. 2026 došlo všech 20 kampaní do 30. 1. 1950 bez jediného zjištěného problému. Běžely po šesti najednou, proto doba běhu neudává výkon. Sada běžela s konečnými pravidly včetně návrhů tanků a letadel, leteckých oblastí, zvláštních rozkazů, velitelů divizí, medailí, povah velitelů a vylodění podle plánů.

**Různost:** ve všech 20 průbězích vyšel jiný konečný stav. Válka v Evropě skončila v 19 kampaních porážkou Osy, mezi lednem 1942 a dubnem 1948: ve 12 do konce roku 1944, v 17 do listopadu 1945. V jedné (kampaň 1937, semínko 2) skončila v květnu 1947 dohodou a Německo si nechalo 58 krajů. Válka v Tichomoří skončila vždy, mezi říjnem 1944 a květnem 1947. Po válce vzniklo 15 různých uspořádání hranic. Německo se v této sadě nerozdělilo ani jednou, protože ho vždy obsadila jen jedna strana; rozdělení ověřují jen automatické testy a dřívější kampaně.

**Vyvážení po změně velení:** když počítačové vlády začaly používat plány, taktiky a vlastnosti velitelů, uvázla válka v kampani 1937 v 5 z 10 běhů až do dohody (předtím ve 3). Vyzkoušeli jsme deset semínek s různými hodnotami a s postupně vypnutými částmi. Žádná jednotlivá část rozdíl nevysvětlila, výsledky silně kolísaly. Pomohlo teprve rychlejší slábnutí útoku daleko od základen spolu se silnější obranou v sovětských událostech; s nimi uvázly 2 z 10.

**Vyvážení po návrhářích a velitelích divizí:** s novým pravidlem, že armády vlád útočí ve směru plánu, končila válka v kampani 1937 moc brzy, dvakrát ze sedmi zkoušek už v roce 1942. Sověti útočili soustředěněji a ztráceli méně divizí v obklíčení. Pravidlo jsme změnili tak, že mimo směr plánu stačí o polovinu větší převaha, a v událostech roku 1941 jsme oslabili sovětské protiútoky a zpevnili německou obranu. Na nových semínkách se ale kolaps v roce 1942 dvakrát objevil znovu. Německo tam mělo v červnu 1941 většinu armády na Balkáně nebo za mořem a na východě skoro nic. Proto přibyla v prosinci 1940 „Směrnice číslo 21“, která shromažďuje vojska u sovětské hranice, a pravidlo, že kdo bojuje na pevnině, nedrží za mořem víc než zhruba desetinu armády. Kolaps v roce 1942 je teď vzácnější, úplně ale nezmizel: z 20 kampaní 1937 (semínka 1–10 a 21–30) nastal jednou (semínko 2, listopad 1942). Dál jsme pravidla neladili, aby se nepřizpůsobovala jednotlivým semínkům.

**Vyvážení po převodu vylodění na plány:** po prvním převodu se válka v 5 z 20 kampaní vlekla do let 1947–1949. Kampaně odhalily pět chyb: loďstvo čekalo na plán a plán na loďstvo, z přístavů spojence se vojsko nedokázalo nalodit, tábor přeskakoval mezi dvěma nepřáteli, posily se hromadily v severním Norsku a vyčerpané divize se vracely na tutéž pláž. Po opravách se vojsko shromažďuje v Británii nebo Norsku a vyloďuje se blízko německé metropole. Opravili jsme i vládu bez domova, která zbytkem cizího území držela válku otevřenou až do roku 1950. Kolaps Německa v roce 1942 se objevil v jedné z 30 kampaní (1937, semínko 9, leden 1942).

**Kontrola na nových semínkách:** semínka 1–30 sloužila i k ladění, proto konečná pravidla dostala deset dalších (31–40), která při ladění nikdo neviděl. Všech deset kampaní 1937 došlo do 30. 1. 1950 bez zjištěného problému a Osa prohrála ve všech, mezi dubnem 1943 a červnem 1946, v osmi do listopadu 1944. Výsledky jsou v `build/t13/nova-seminka-3`.

**Závěrečné hodnocení** (1 641 států ve 20 kampaních): medián 74 bodů, slabší desetina nejvýš 50, silnější desetina alespoň 82. Na 70 bodů potřebných k úspěchu dosáhlo 65 % států.

**Události:** v historickém režimu jich ve 20 kampaních nenastalo 26 z 321. Jsou to větve pro jiný vývoj (například válka kvůli anšlusu nebo Sudetům, rozdělení a sjednocení Německa) a události, které dostává jen hráč. Seznam vypisuje `tools/t13_report.py`.

**Co kampaně odhalily během vývoje:** přežívající loutkové státy, příměří bez konce, kapitulaci Japonska, která nikdy nepřišla, zpomalení na konci války, závěrečné hodnocení, které skoro nerozlišovalo, neskutečný průběh války v Číně, válku v Tichomoří, která uvázla v přeplněném předmostí a v jedné kampani neskončila vůbec, události s nesplnitelnou podmínkou, stejnou poválečnou Evropu a hodnocení neexistujících států. Všechno je opravené a uvedená sada běžela až s opravami.

### Kampaň 1937: 10 úplných průchodů

| Semínko | Konec | Doba běhu | Zjištěné problémy | Německo | SSSR | Japonsko | Čína | Válek | Nejdelší den | Stav na konci | Otisk |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 1950-01-30 | 11 min | žádné | 15 | 100 | 13 | 46 | 6 | 0.9 s | 16.6 MB | `71D8A8C7` |
| 2 | 1950-01-30 | 12 min | žádné | 59 | 77 | 13 | 46 | 6 | 0.7 s | 16.6 MB | `8F0EE25A` |
| 3 | 1950-01-30 | 12 min | žádné | 15 | 100 | 13 | 46 | 6 | 0.8 s | 16.3 MB | `B4C1F2EB` |
| 4 | 1950-01-30 | 11 min | žádné | 18 | 85 | 13 | 46 | 6 | 0.9 s | 17.0 MB | `B7A831FB` |
| 5 | 1950-01-30 | 11 min | žádné | 15 | 100 | 13 | 46 | 6 | 1.0 s | 16.8 MB | `CB7EED29` |
| 6 | 1950-01-30 | 11 min | žádné | 15 | 100 | 13 | 46 | 6 | 0.7 s | 16.9 MB | `59036431` |
| 7 | 1950-01-30 | 11 min | žádné | 15 | 96 | 13 | 46 | 6 | 0.9 s | 16.8 MB | `C88BE88B` |
| 8 | 1950-01-30 | 11 min | žádné | 15 | 100 | 13 | 46 | 6 | 0.9 s | 16.5 MB | `E593200A` |
| 9 | 1950-01-30 | 10 min | žádné | 15 | 100 | 12 | 48 | 6 | 0.9 s | 16.6 MB | `63534A6D` |
| 10 | 1950-01-30 | 12 min | žádné | 15 | 100 | 13 | 46 | 7 | 0.9 s | 16.8 MB | `A36757DC` |

Poválečné uspořádání (kraje ve vlastnictví na konci běhu; – znamená, že stát neexistuje):

| Semínko | 2. světová válka | Válka v Tichomoří | GER | GDR | AUT | CZE | POL | FRA | VIC | YUG | CRO | CHI | MAN | KOR | SOV | EST | LAT | LIT |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 1944-09 vyrovnání | 1945-07 vyrovnání | 15 | – | 6 | 11 | 15 | 66 | – | 11 | – | 46 | – | 4 | 100 | – | – | – |
| 2 | 1947-05 dohoda | 1947-05 vyrovnání | 58 | – | – | 4 | 5 | 19 | 46 | 10 | – | 46 | – | 4 | 77 | – | – | – |
| 3 | 1947-07 vyrovnání | 1945-09 vyrovnání | 15 | – | 6 | 11 | 15 | 66 | – | 12 | – | 46 | – | 4 | 100 | – | – | – |
| 4 | 1945-01 vyrovnání | 1945-06 vyrovnání | 18 | – | 6 | 12 | 21 | 66 | – | 11 | – | 46 | – | 4 | 85 | 1 | 2 | 2 |
| 5 | 1945-03 vyrovnání | 1945-06 vyrovnání | 15 | – | 6 | 11 | 15 | 67 | – | 11 | – | 46 | – | 4 | 100 | – | – | – |
| 6 | 1943-07 vyrovnání | 1945-07 vyrovnání | 15 | – | 6 | 11 | 15 | 66 | – | 11 | – | 46 | – | 4 | 100 | – | – | – |
| 7 | 1943-10 vyrovnání | 1945-07 vyrovnání | 15 | – | 6 | 11 | 19 | 66 | – | 11 | – | 46 | – | 4 | 96 | – | – | – |
| 8 | 1944-06 vyrovnání | 1945-07 vyrovnání | 15 | – | 6 | 12 | 14 | 66 | – | 11 | – | 46 | – | 4 | 100 | – | – | – |
| 9 | 1942-01 vyrovnání | 1944-10 vyrovnání | 15 | – | 6 | 11 | 15 | 66 | – | 11 | – | 48 | – | 4 | 100 | – | – | – |
| 10 | 1945-03 vyrovnání | 1945-11 vyrovnání | 15 | – | 6 | 11 | 15 | 66 | – | 11 | – | 46 | – | 4 | 100 | – | – | – |

Průměr prvního a posledního roku: živá paměť 54 → 143 MB, uložený stav 7.0 → 16.7 MB, průmysl světa 1092 → 2220 závodů, zásilek 6758 → 9759.
Různých konečných stavů (otisků): 10 z 10.

### Kampaň 1941: 10 úplných průchodů

| Semínko | Konec | Doba běhu | Zjištěné problémy | Německo | SSSR | Japonsko | Čína | Válek | Nejdelší den | Stav na konci | Otisk |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 1950-01-30 | 10 min | žádné | 15 | 91 | 13 | 46 | 6 | 0.9 s | 16.4 MB | `7A71B9D3` |
| 2 | 1950-01-30 | 10 min | žádné | 15 | 99 | 13 | 46 | 6 | 0.8 s | 16.2 MB | `79F06B97` |
| 3 | 1950-01-30 | 11 min | žádné | 18 | 88 | 13 | 46 | 5 | 1.0 s | 16.0 MB | `8C2755D5` |
| 4 | 1950-01-30 | 10 min | žádné | 18 | 92 | 13 | 46 | 6 | 0.9 s | 16.9 MB | `4260C092` |
| 5 | 1950-01-30 | 9 min | žádné | 18 | 89 | 13 | 46 | 6 | 0.9 s | 16.9 MB | `EC4769C3` |
| 6 | 1950-01-30 | 10 min | žádné | 15 | 96 | 13 | 46 | 6 | 0.8 s | 16.3 MB | `BAC63F9F` |
| 7 | 1950-01-30 | 9 min | žádné | 18 | 86 | 13 | 46 | 6 | 1.0 s | 16.5 MB | `152E171A` |
| 8 | 1950-01-30 | 10 min | žádné | 18 | 89 | 13 | 46 | 6 | 1.0 s | 16.6 MB | `581AA6F7` |
| 9 | 1950-01-30 | 5 min | žádné | 15 | 100 | 13 | 46 | 6 | 0.8 s | 16.4 MB | `E6B424D9` |
| 10 | 1950-01-30 | 5 min | žádné | 15 | 100 | 13 | 46 | 6 | 0.8 s | 16.7 MB | `61D7DD80` |

Poválečné uspořádání (kraje ve vlastnictví na konci běhu; – znamená, že stát neexistuje):

| Semínko | 2. světová válka | Válka v Tichomoří | GER | GDR | AUT | CZE | POL | FRA | VIC | YUG | CRO | CHI | MAN | KOR | SOV | EST | LAT | LIT |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 1943-09 vyrovnání | 1946-01 vyrovnání | 15 | – | 6 | 12 | 18 | 66 | – | 11 | – | 46 | – | 4 | 91 | 1 | 2 | 2 |
| 2 | 1944-07 vyrovnání | 1946-02 vyrovnání | 15 | – | 6 | 12 | 14 | 66 | – | 11 | – | 46 | – | 4 | 99 | 1 | – | – |
| 3 | 1948-04 vyrovnání | 1946-07 vyrovnání | 18 | – | 6 | 12 | 21 | 66 | – | 12 | – | 46 | – | 4 | 88 | – | – | 2 |
| 4 | 1944-03 vyrovnání | 1946-04 vyrovnání | 18 | – | 6 | 12 | 19 | 66 | – | 11 | – | 46 | – | 4 | 92 | – | – | – |
| 5 | 1944-05 vyrovnání | 1946-02 vyrovnání | 18 | – | 6 | 12 | 20 | 66 | – | 11 | – | 46 | – | 4 | 89 | – | – | 2 |
| 6 | 1945-07 vyrovnání | 1946-06 vyrovnání | 15 | – | 6 | 12 | 14 | 66 | – | 11 | – | 46 | – | 4 | 96 | – | 2 | 2 |
| 7 | 1944-07 vyrovnání | 1945-12 vyrovnání | 18 | – | 6 | 12 | 21 | 66 | – | 11 | – | 46 | – | 4 | 86 | – | 2 | 2 |
| 8 | 1945-11 vyrovnání | 1946-08 vyrovnání | 18 | – | 6 | 12 | 20 | 66 | – | 11 | – | 46 | – | 4 | 89 | – | – | 2 |
| 9 | 1944-04 vyrovnání | 1945-10 vyrovnání | 15 | – | 6 | 12 | 14 | 66 | – | 11 | – | 46 | – | 4 | 100 | – | – | – |
| 10 | 1944-10 vyrovnání | 1945-12 vyrovnání | 15 | – | 6 | 12 | 14 | 66 | – | 11 | – | 46 | – | 4 | 100 | – | – | – |

Průměr prvního a posledního roku: živá paměť 88 → 138 MB, uložený stav 9.5 → 16.5 MB, průmysl světa 1195 → 1742 závodů, zásilek 8358 → 10109.
Různých konečných stavů (otisků): 10 z 10.

## T14 – Instalace a výsledná sestavení

- **Výchozí podmínky:** sestavená hra zkopírovaná do dočasné složky, prázdný profil, prostředí bez .NET, Godot a projektu.
- **Příkazy:** spuštění, hlavní nabídka, změna nastavení, dohrání Lhoty, nová kampaň 1937, tři dny hry, pojmenované uložení, tlačítko Ukončit, druhé spuštění, načtení a další den.
- **Očekávaný výsledek:** nastavení i uložená hra přežijí nové spuštění a stav je stejný.
- **Skutečný výsledek:** prošlo na macOS (Apple M2). Výpis je v [zaznamy/t14.txt](zaznamy/t14.txt).
- **Co test odhalil:** první sestavení neotevřelo kampaň, protože v něm chybí české formáty systému. Hra si je teď nese sama.
- **macOS, celá sada na sestavené hře:** 30. 12. 2026 prošlo všech 14 okenních zkoušek (314 kontrol) i zátěž přímo na výsledné aplikaci, výpis je v [zaznamy/okno-balicek.txt](zaznamy/okno-balicek.txt). Předtím zkouška `forces` odhalila chybu, která se ve vývojové verzi neprojeví: návrhář tanků a letadel se v sestavené hře neotevřel, protože žádal systém o českou kulturu, kterou balíček nenese. Chyba je opravená a hlídá ji test zdrojového kódu.
- **Windows a Linux, sestavení:** hotové 30. 12. 2026 s běhovými balíčky .NET 10.0.16 z nuget.org (ověřený podpis Microsoftu). Programy mají správný formát (PE32+ a ELF pro x86-64), nesou vlastní .NET a knihovny simulace, obsahu a sítě i herní zdroje jsou bajt po bajtu shodné s verzí pro macOS.
- **Náhradní zkouška cest pro Linux** (s předchozím sestavením téhož dne, s posledním se neopakovala)**:** verze pro macOS prošla pěti zkouškami (`first`, `second`, `library`, `islands`, `congress`) na disku, který rozlišuje velikost písmen.
- **Vlastní složka zkoušek:** vestavěné zkoušky dřív přepisovaly nastavení hráče. Teď zapisují do podsložky `autotest` a po všech tehdejších 12 zkouškách zůstala složka hráče beze změny.
- **Neprovedeno:** spuštění na Windows a na Linuxu. Chybí počítače s těmito systémy. Postup pro toho, kdo je má, je v [RELEASE_NOTES.md](RELEASE_NOTES.md).

- **Sestavení z 1. 1. 2027 (oprava operací):** zkoušela se hra rozbalená z hotového archivu pro macOS. T14 prošlo a uložená hra z předchozího sestavení se otevřela. Prošlo všech 19 okenních zkoušek a žádná nehlásila únik paměti. Počítač přitom vytěžoval jiný program, proto `lhota`, `world`, `forces` a `memory` napoprvé selhaly na ztraceném kliknutí a prošly až při opakování (`forces` třikrát ze čtyř dalších běhů). Zkouška `stress` se neopakovala. U balíčků pro Windows a Linux se ověřil jen obsah archivu, spuštěné nebyly.

## Mírová konference a rozdělené Německo

- **Výchozí podmínky:** kampaň 1941, hráč vede USA; zkouška nastaví, že SSSR drží pět východních krajů Německa a USA zbylých deset, a nechá Osu kapitulovat.
- **Příkazy:** `tools/autotest.sh peace`: pozvání ke konferenci, návrh se založením druhého státu, podpis myší, mapa a panel nového státu. Pravidla ověřují testy `TwoGermanies` (6, 2 a 15 krajů v rukou SSSR, 40 dalších dní, sjednocení) a `Conference`.
- **Skutečný výsledek:** prošlo.
- **Co test odhalil:** hra odmítla mírovou smlouvu, kterou sama navrhla, pokud některý kraj ještě držel poražený stát. Hráč musel podmínky ručně mazat. Opraveno, test bez opravy selže.

## Plynulost za běhu

- **Hodina po částech:** test `HourTests` počítá stejný svět po celých hodinách a po částech, včetně rozkazů uprostřed hodiny; otisky jsou stejné.
- **Automatické uložení:** zápis běží vedle hry. Test ověřuje, že soubor obsahuje stav své hodiny a že se neúspěch ohlásí.
- **Co zkoušky odhalily:** po první úpravě se panel mohl přestavět uprostřed kliknutí a klik se ztratil (`lhota10`). Opraveno.
- **Uváznutí zkoušek v okně:** zkoušky `lhota`, `ui`, `forces` a `world` ojediněle uvázly nebo minuly tlačítko, když někdo na počítači zároveň pracoval. Zakryté okno se nekreslilo a skutečná myš rušila zkušební kliknutí. Zkušební okno teď skutečnou myš a klávesnici nepřijímá a snímek si vynutí. Celé kolo potom prošlo; že šlo o jedinou příčinu, prokázané není.
- **Vývojové sestavení je pomalejší:** v zátěžovém světě běželo 45–50 hodin/s, stejný kód ve vydané hře 83–89.

## Rozhraní podle HoI4

- **Předloha a pravidla:** [UI.md](UI.md).
- **Příkazy:** všech čtrnáct zkoušek v okně, z toho `ui` v devíti kombinacích velikosti okna (1280, 1920, 2560) a měřítka (100, 125, 150 %).
- **Očekávaný výsledek:** hra jde celá ovládat z nových oken, tlačítka se nepřekrývají a snímková rychlost neklesne pod 60 za sekundu.
- **Skutečný výsledek:** prošlo, se zkouškou velení celkem 314 kontrol. Snímky jsme porovnali s veřejnými obrázky HoI4 očima; samotnou HoI4 jsme nespouštěli.
- **Co testy odhalily:** na malém okně výstrahy a karty velitelů ležely přes tlačítka širokého okna. Horní lišta při každém snímku znovu skládala celé rozložení. Prázdné tabulky dvou oken zůstávaly v paměti. Všechno je opravené.

## Operace s fázemi

Opravy z 1. 1. 2027. Testy v `OperationTests` a okenní zkouška `tools/autotest.sh ops` hlídají tyto chyby:

| Chyba | Co se ověřuje |
|---|---|
| letecká fáze skončila úspěchem bez letadla | křídla dostanou úkol a létají; bez křídel, doletu nebo paliva fáze neuspěje a řekne proč |
| číslo kraje čtené jako číslo sektoru | kraj, sektor a moře se stejným číslem jsou tři různá místa, podmínky měří totéž místo |
| ústup při soudržnosti 70 % a víc | porovnání z obou stran hranice, výchozí hodnoty, doba trvání, pauza |
| ztráty fáze proti mužům celé operace, „držet dní“ jako okamžitý konec | žádná obvyklá podmínka neukončí zdravou fázi hned |

Uložení, načtení, přehrání a pohled hráče po síti zachovají operaci beze změny. Plán ze starší verze se otevře a dostane správné porovnání.

- **Chování počítačových států se nezměnilo:** 150 dní kampaně 1941 má před opravou a po ní stejný deník (4 295 řádků). Otisk stavu je jiný kvůli novým polím. Celá sada T13 se po opravě neopakovala.

## Úklid paměti

- **Příkazy:** `tools/autotest.sh memory` pětkrát otevře kampaň, projde všechny knihy, uloží, načte a odejde do menu. Potom zavře okno.
- **Skutečný výsledek:** po každém kole zůstává 54 uzlů, 13 prostředků a 117 MB obrazové paměti, žádný prvek nezůstává mimo strom.
- **Při ukončení:** s `--verbose` nehlásí únik žádná z 19 okenních zkoušek. Dřív zůstávaly v paměti hrající zvuky a nepoužité seznamy v návrhářích a v okně loďstva. `tools/autotest.sh` teď při takovém hlášení selže.

## Velení vojskům podle HoI4

- **Předloha:** veřejné stránky wiki, deníky vývojářů a videa, seznam v [UI.md](UI.md#10-zdroje). Samotnou HoI4 jsme nespouštěli, shodu proto neposuzoval nikdo, kdo by měl obě hry vedle sebe. Okno bitvy, návrhář lodí, letiště a flotilu jsme porovnali se čtyřmi veřejnými snímky, výsledek je v [UI.md](UI.md#porovnání-se-snímky-hoi4).
- **Výchozí podmínky:** kampaň 1941, Německo; testy pravidel používají i Francii, Polsko a Spojené království.
- **Příkazy v okně** (`tools/autotest.sh forces`), jen myší a klávesnicí: fronta klikem na hranici, útočná linie tažením, spuštění a zastavení plánu, způsob útoku, soudržnost, cvičení, smazání rozkazu, ústupová linie, polovina armády na jinou linii, přesun s body cesty, nový generál, jeho přidělení a výběr vlastnosti, skupina armád, obrana území, vylodění, mise křídla a jeho rozdělení, oblasti flotily, hlídka a návrat do přístavu, fronta náboru s místem na mapě, výběr praporu a uložení změněného vzoru za zkušenosti, preferovaná taktika, skutečná bitva s taktikami, šířkou a zálohami, návrh lodi po modulech a její přestavba, kruh doletu porovnaný s pravidly, zvláštní rozkaz podle vlastnosti, návrh tanku a letadla, výrobní linka na nový stroj, jméno operace a jeho změna, čin divize, medaile, povýšení velitele divize na generála, uložení a načtení.
- **Povaha velitelů, vylodění a výsadky počítače** (`StrikeTests`, 6 testů): losování povah a doložené vlastnosti skutečných osob, účinky v boji, učení, přípravě a cenách, vylodění plánem s limitem a přípravou, návrat vyčerpaného vojska z pláže, výsadek plánem, kapitulace zbytku státu bez domova a bez spojence.
- **Taktiky, lodě a štáby** (`TacticTests`, 6 testů): podmínky a protitahy taktik, denní volba, preferovaná taktika, šířka a zálohy, limit speciálních jednotek, cena změny vzoru ve zkušenostech, uložitelnost všech výchozích vzorů, standardní loď shodná s třídou, moduly podle výzkumu, stavba podle návrhu, přestavba v loděnici, plány, vlastnosti a skupiny armád u vlád řízených počítačem.
- **Pravidla** (`PlanTests`, 14 testů): rozestavení fronty, růst bonusu, útok plánu (stejný začátek a postupně silnější obrana: útočný způsob útočí aspoň tak často jako opatrný), postup za 25 dnů, obrana, vylodění, výsadek, velitelé, nábor, podpora útoku, křídla, flotily, přesun do přístavu, dělení na moři, uložení a načtení hry z doby před bojovými plány.
- **Skutečný výsledek:** prošlo.
- **Co zkoušky odhalily:** výchozí pěší vzor nešel po úpravě uložit. Na nejmenším okně lišta plánu přesahovala okraj, výstražná zpráva ji zakrývala a fronta náboru začínala až pod vzory divizí. Všechno je opravené.

## Konec kampaně

- **Výchozí podmínky:** kampaň 1937, Československo, 70 dní hry. Potom zkouška posune hodiny na 30. 12. 1949, protože celá hra v okně by trvala hodiny. Skutečně odehrané celé kampaně ověřuje T13.
- **Příkazy:** `tools/autotest.sh final`: výběr tří cílů myší, vyhodnocení, šest stran závěrečné obrazovky, Pokračovat ve hře, další den a nové otevření z knihy Vláda.
- **Skutečný výsledek:** prošlo.

## Výkon

Cíle zadání platí pro šestijádrové PC se střední grafikou a 1920 × 1080. Takový počítač nebyl k dispozici. **Všechna čísla jsou z notebooku Apple M2** a okno mělo nejvýš 1920 × 1018 bodů. Zátěžový svět má 77 vlád, 5 061 sektorů, 3 000 divizí, 446 letek, 243 svazů, na začátku 10 000 zásilek (během měření nejméně 9 074) a pět válek.

| Měření | Cíl | Naměřeno na M2 |
|---|---|---|
| rychlost bez vykreslování, 30 dní, tři běhy | alespoň 24 hodin/s | 149, 345 a 357 hodin/s |
| jedna herní hodina | – | medián 2,0–4,5 ms, 95. percentil 6,7–18,1 ms, nejdelší 84,0 ms |
| posun mapy při pauze, čtyři přiblížení | 16,7 ms na snímek | medián 5,4–6,7 ms, 95. percentil 7,2–10,4 ms, nejdelší 41,0 ms |
| odezva výběru | pod 100 ms | medián 23–25 ms, 95. percentil 71–78 ms, nejdelší 87 ms; pomalejší jsou první výběry po načtení (dřív 95. percentil 47–48 ms) |
| hra v okně nejvyšší rychlostí, obraz podle displeje | bez zásadního zamrzání | 88–95 hodin/s, snímek medián 16,5 ms, 95. percentil 20,1–21,1 ms, nejdelší 93–96 ms |
| totéž bez omezení displejem | – | 87–88 hodin/s, snímek medián 16,5 ms, 95. percentil 20,4 ms, nejdelší 99–105 ms |
| uložení a načtení | – | 0,07 s a 0,07 s, soubor 1,5 MB, shodný stav |
| paměť | stabilní | živá data 103 MB bez grafiky, celá hra v okně 425–502 MB; dlouhý průběh viz T13 |

- První běh bez grafiky je pomalejší, protože se program teprve překládá do strojového kódu.
- Při nejvyšší rychlosti v tomto světě kreslí hra obvykle asi 60 snímků za sekundu (dřív 37). Zhruba každý dvacátý snímek je delší než 21 ms a ojedinělý přesáhne 100 ms. Cenou je pomalejší čas: 83–89 místo dřívějších 126–128 herních hodin za sekundu, pořád nejméně trojnásobek cíle.
- Největší část výpočtu zabírá zpravodajství (viditelnost), doprava, rozhodování AI a pozemní boj.
- Příkazy: `tools/run.sh stress --days 30 --runs 3` a zkouška `stress` v sestavené hře. Záznamy: [zaznamy/vykon.txt](zaznamy/vykon.txt), [zaznamy/vykon.csv](zaznamy/vykon.csv).

## Zkouška s novými hráči

Neprovedeno. Přesný postup, otázky a hranice úspěchu jsou v [USER_TESTING.md](USER_TESTING.md).
