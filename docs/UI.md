# Rozhraní: design systém

Rozhraní hry Hollow Armistice se od prosince 2026 řídí rozložením, hierarchií a ovládáním hry **Hearts of Iron IV** (dále HoI4). Tento dokument říká, co jsme v ní našli, co jsme převzali a co je u nás záměrně jiné. Nahrazuje starší požadavek zadání na „vzhled meziválečného atlasu“ s nástroji vlevo a panelem vpravo.

**Co je vlastní.** Žádný soubor ani obrázek z HoI4 ve hře není. Portréty, zbraně, budovy, zboží, ikony, odznaky, obrázky událostí i figurky na mapě jsou vlastní 3D modely ze skriptů v `tools/models` ([MODELS.md](MODELS.md)). Rámy a vlajky kreslí kód (`Skin.cs`, `Flags.cs`). Převzaté je uspořádání a chování, ne díla.

**Jak jsme měřili.** Podle veřejných snímků a wiki při 1920 × 1080. Rozměry i barvy jsou odečtené z obrázků, takže mohou být o několik bodů a odstínů vedle. Samotnou HoI4 jsme nespouštěli.

## 1. Co dělá rozhraní HoI4

1. **Mapa je pořád vidět.** Okna leží u levého okraje. Téměř celou obrazovku zabírá jen strom technologií a strom cílů.
2. **Každý okraj má svůj úkol.** Nahoře čísla, správa státu a výstrahy. Vlevo otevřené okno. Vpravo bojiště a armády. Dole uprostřed velitelé. Vpravo dole režimy mapy.
3. **Ikona a číslo místo věty.** V řádku je obrázek, krátké číslo a proužek. Souvislý text mají jen události, popis státu a vysvětlivky.
4. **Podrobnosti až po najetí myší.** Vysvětlivka je skoro černá, text bílý, klíčové hodnoty žluté, obvykle tři až pět řádků.
5. **Barva nese význam.** Zelená je dobře, červená špatně, žlutá číslo nebo výběr. Bronz je ozdoba a ovládání. Papír je jen tam, kde se čte příběh.
6. **Materiál.** Tmavý kov se zrnem, nýty, zapuštěná černá pole a psací stroj v nadpisech.

## 2. Barvy

| Úloha | HoI4 (odečteno) | U nás (`Ui.cs`) |
|---|---|---|
| okno | `#1b1b19`–`#23221f` | `Win #211F1C` |
| zapuštěné pole | `#0d0d0c` | `Deep #131211` |
| řádek, deska | `#3a3833` | `Plate #2D2B27`, vybraný `Lit #41372A` |
| text | `#e8e6df` | `Text #ECE7DA`, vedlejší `Soft #A8A08F` |
| číslo, výběr | `#f0c040` | `Gold #F0BE4B` |
| dobře, špatně | `#3fae5a`, `#d8452e` | `Green #6FBF62`, `Red #DB5A42` |
| bronz | `#b08a55`–`#c9a26b` | `Accent #C8A469` |
| otevřená záložka | měď `#6b4030` | tlačítko „copper“ |
| potvrzení | `#2b3d2c` | tlačítko „green“ |
| papír a písmo na něm | `#d9bd8a`, `#2c2318` | `Paper #D3B782`, `Pen #2B2117` |
| moře | tmavě modrá | `Water #16283A` |

Při barvosleposti nahradí zelenou a červenou modrá a oranžová. Stav navíc vždy říká i tvar, znaménko nebo číslo.

## 3. Písmo

| Použití | Velikost | Řez |
|---|---|---|
| titul okna | 17, verzálky | psací stroj, proložený |
| nadpis oddílu | 13 | tučné bezpatkové, na hnědém pruhu |
| běžný text, řádek | 13 | bezpatkové |
| číslo | 13–15 | tučné, žluté |
| popisek pod číslem | 11–12 | tlumené |
| názvy států na mapě | podle velikosti státu | psací stroj, verzálky |

Psací stroj se bere ze systému (American Typewriter, Rockwell, Courier New, Noto Serif). S hrou se nešíří, takže se nadpisy mezi systémy trochu liší.

## 4. Stavební prvky

| Prvek | Vzhled | Kód |
|---|---|---|
| okno | kovový rám s nýty, lišta s titulem a křížkem vpravo | `Win`, `Skin.Window` |
| záložky | tlačítka pod titulem, otevřená je měděná | `Metal("copper")` |
| nadpis oddílu | hnědý pruh s bronzovou hranou | `Ui.H2` |
| zapuštěné číslo | černé pole, ikona a žlutá hodnota | `Fig`, `Num`, `Skin.Slot` |
| řádek | obrázek, název, proužek, číslo vpravo | `Ui.CardButton` |
| kulatý odznak | ikona v bronzovém prstenu, barva říká stav | `Art.Emblem` |
| papír | psaný list, jen pro příběh | `Ui.Paper` |
| vysvětlivka | černá, bílý text; klávesou P ji připnete | `TipLayer` |
| zelené tlačítko | hlavní potvrzení, v jednom okně nejvýš jedno | `Metal("green")` |

## 5. Obrazovka kampaně

| Místo | HoI4 | U nás |
|---|---|---|
| vlevo nahoře | vlajka, řada čísel, pod ní tlačítka oken | stejně, dvanáct tlačítek |
| za tlačítky | čtvercové výstrahy | stejně, klik otevře příslušné místo |
| vpravo nahoře | datum, pauza, rychlost, nabídka | stejně, navíc krok o hodinu a o den |
| vlevo | okno 540–680 bodů | 540–780 bodů, vždy jen jedno |
| vpravo | bojiště s armádami | seznam armád a křídel s proužkem stavu |
| dole uprostřed | karty velitelů, nad nimi lišta plánu | stejně: portrét, počet divizí, zelené tlačítko, lišta plánu, křídel nebo flotily |
| vpravo dole | režimy mapy, minimapa | stejně, navíc legenda |
| mapa | státy sytě, zářivé hranice, tmavé moře | stejně |
| žetony vojsk | tmavý štítek, dva proužky, číslo | stejně |

## 6. Která okna čemu odpovídají

| Okno HoI4 | Naše okno | Klávesa |
|---|---|---|
| Political | Vláda: kabinet, politika, zákony, předání správy | Q |
| National Focus | Cíle a závazky | Shift+Q |
| Research | Výzkum: týmy a stromy | Shift+W |
| Intelligence | Zpravodajství, okupace | Shift+E |
| Diplomacy | Diplomacie, bloky, války, mír | E |
| Trade | Obchod | R |
| Construction | Stavby | T |
| Production | Výroba | Y |
| Recruit & Deploy | Nábor, výcvik, vzor divize, mobilizace | U |
| Logistics | Zásoby, doprava | I |
| Theatres, armies | Armáda, operace, letectvo, loďstvo | O |
| Army, Air base, Navy | panel armády, letiště a flotily vlevo | klik na kartu, žeton nebo seznam vpravo |
| Division designer | Vzory divizí: pět pluků po pěti praporech a pět podpůrných jednotek | U |
| – | Hospodářství, rozpočet, statistiky, historie | Shift+R |
| Select Country | Výběr státu | – |
| Country event | Událost: obrázek, text, volby pod sebou | – |
| Battle | Okno bitvy: krajina, velitelé, poměr sil, jednotky | klik na bitvu |

## 7. Velení vojskům

Postupy jsou převzaté z HoI4: co se kde vybírá, pořadí nástrojů, kreslení pravým tlačítkem, práce s kartami velitelů. Ikony, texty a čísla jsou naše.

| Činnost v HoI4 | U nás | Kde je to jiné |
|---|---|---|
| panel armády: generál, počet divizí, nástroje, úzké řádky divizí | stejně | nahoře zůstaly záložky Stav, Příčiny, Možnosti, Historie |
| lišta plánu: cvičení, způsob útoku, soudržnost, vylodění, výsadek, fronta, útok, průlom, ústupová linie, obrana území, přidat a odebrat divize, upravit, smazat | stejné pořadí | lišta je nad kartami velitelů |
| frontová linie klikem na hranici, část tažením | stejně | |
| útočná linie a průlom tažením pravým tlačítkem | stejně | |
| zelené tlačítko spustí plán, bonus z přípravy roste a po spuštění mizí | stejně | strop je 15 až 30 % podle velitele a doktrín |
| tři způsoby útoku a tři stupně soudržnosti | stejně | |
| vylodění: přístav, potom cizí pobřeží | stejně | potřebuje připravené lodě podle našich pravidel dopravy |
| výsadek: letiště, potom cíl | stejně | |
| generál 24 divizí, obrana území 72, maršál pět armád | stejně | |
| vlastnosti velitele: zkušenost z terénu bojem, ostatní vybírá hráč, pokročilé mají podmínku | stejně | šestnáct vlastností generála, čtyři maršála a sedm admirála, míst přibývá s úrovní |
| povaha a původ velitele: vrozené, bez volby, některé jen pro určitý stát | stejně | sedm povah, devět tradic států a tři vlastnosti jednotlivých osob; v okně vlastností mají vlastní oddíl |
| velitel každé divize s portrétem, hodností a zkušeností, tlačítko Povýšit | stejně | v panelu divize, sám bonus nedává |
| činy divize a medaile: ikona u činu, výběr medaile, cena roste s počtem medailí | stejně | pět vlastních medailí, platí se vlivem vlády; historie je v záložce Historie |
| okno velitelů divizí: druh, hledání, vyznamenání, zkušenost, Podrobnosti a Povýšit | stejně | záložka Důstojníci v okně Armáda a tlačítko ve výběru generála |
| nový generál vzniká povýšením velitele divize, zkušenost dá úroveň a vlastnost, medaile zůstanou připomenuté | stejně | admirálové se přijímají dál přímo |
| útoky, vylodění a výsadky mají samočinné jméno operace, hráč ho změní | stejně | 48 vlastních jmen |
| bojové taktiky: volba na začátku a každých 24 hodin, protitah podle průzkumu a velitele, preferovaná taktika generála a státu | stejně | seznam má stejný smysl, čísla jsou naše |
| okno bitvy: krajina a počasí, oba velitelé s úrovní, taktiky, využitá šířka, bojující divize a zálohy | stejně | je vlevo v panelu, nahoře má záložky Stav, Příčiny, Možnosti a Souvislosti |
| speciální jednotky nejvýš 5 % ostatních praporů, nejméně 24 | stejně | |
| velitelské body: nový velitel, povýšení, zvláštní rozkazy | stejně | devět rozkazů z deníku vývojářů; tři má každý generál, šest odemyká vlastnost |
| přímý rozkaz pravým tlačítkem, Shift body cesty, Ctrl podpora útoku | stejně | podrobná nabídka se otevře s klávesou Alt |
| skupiny Ctrl + číslo, dvojí stisk vycentruje mapu | stejně | |
| fronta náboru: počet, bez konce, najednou, místo, armáda, přednost | stejně | |
| návrhář: pluky po pěti praporech stejného druhu | stejně | změna stojí 5 zkušeností armády za prapor a 10 za podpůrnou rotu, kopie je zdarma |
| návrhář lodí: volitelná místa nad výkresem, pevná pod ním, vpravo hodnoty, cena v námořních zkušenostech, přestavba hotových lodí | stejně | 45 vlastních modulů, je to druhá záložka okna Výroba |
| návrhář tanků: hlavní zbraň, věž a zvláštní výbava nahoře, podvozek, pancíř a motor dole, stupně pancíře a motoru, úloha stroje, samočinný návrh, cena v armádních zkušenostech | stejně | je to záložka okna Výroba; čísla a kresby jsou naše |
| návrhář letadel: zbraně nad výkresem, motor a výbava pod ním, hmotnost nejvýš do tahu motorů, první zbraň určuje úlohu, výzbroj odemyká mise | stejně | |
| výrobní linka si vybere návrh, nové stroje se k vojskům dostávají postupně | stejně | účinek roste s podílem nových strojů |
| letiště: křídla, víc misí najednou, cíl pravým tlačítkem, dělení a slučování, doplňování | stejně | |
| letecké oblasti z více krajů a pokrytí podle doletu | stejně | 140 vlastních oblastí nad pevninou, nad mořem naše námořní zóny |
| flotila: admirál, nejvýš deset svazů, oblasti pravým tlačítkem, mise, síla protivníka, opravy, doplňování | stejně | |

Co se liší:

- **Hranice leteckých a námořních oblastí** jsou naše, protože vycházejí z naší mapy.
- **Čísla** (hodnoty modulů, bonusy, ceny) jsou naše a vyvážené pro naše bitvy.
- **Vlastnosti povahy a původu** fungují jako v HoI4: velitel si je přináší, nedají se naučit a nezabírají místo. Podle HoI4 jsou postavené Stará garda, Samurajský rod a vlastnosti, které řídí růst dovedností. Úplný seznam vlastností států se nám z veřejných zdrojů nepodařilo ověřit, ostatní jsme proto navrhli sami.
- **Skutečné osoby** mají jen to, co je o jejich dráze doložené. HoI4 jim dává i povahové rysy; my si je u skutečných lidí nevymýšlíme.

Vlády řízené počítačem používají totéž co hráč: plány s přípravou včetně vylodění a výsadků, vlastnosti, maršály, taktiky, návrhy lodí, tanků a letadel i limit speciálních jednotek. Jejich armády útočí hlavně ve směru své nakreslené útočné linie; jinam vyrazí do prázdných míst, pro vlastní území nebo s výraznou převahou. Kolik převahy k útoku chtějí, rozhoduje vláda pro všechny armády společně.

### Porovnání se snímky HoI4

Porovnávali jsme očima veřejné snímky z deníků vývojářů s vlastními snímky ze zkoušky `forces`. Samotná HoI4 u nás neběžela.

| Okno | Co jsme podle předlohy změnili |
|---|---|
| bitva ([deník z 21. 8. 2015](https://forum.paradoxplaza.com/forum/threads/hearts-of-iron-iv-21st-development-diary-21st-of-august-2015.877882/)) | jména a úrovně velitelů, využitá šířka obou stran, bojující divize a zálohy zvlášť |
| návrhář lodí ([deník o návrháři](https://forum.paradoxplaza.com/forum/developer-diary/hoi4-dev-diary-ship-designer.1127181/)) | loď na technickém výkresu, volitelná místa nad ním a pevná pod ním, zamčená místa se zámkem, hodnoty rozdělené na základ, boj a ostatní |
| letectvo ([deník o letectvu](https://forum.paradoxplaza.com/forum/threads/hoi4-dev-diary-air-improvements.1022579/)) | vybrané křídlo ukazuje na mapě kruh doletu a široký zelený paprsek k cíli; poměr sil nad krajem je v jeho panelu |
| flotila ([deník o námořnictvu](https://forum.paradoxplaza.com/forum/threads/hoi-4-dev-diary-naval-rework-1.1130312/)) | portrét admirála má pevnou velikost, počty lodí podle tříd jsou v jednom řádku; pořadí mise, admirál, nástroje, svazy už odpovídalo |
| návrhář tanků ([deník o tancích](https://forum.paradoxplaza.com/forum/threads/hoi4-devdiary-tank-designer.1470406/)) | zbraň, věž a čtyři místa nad výkresem, podvozek, pancíř a motor pod ním, stupně pancíře a motoru šipkami, hodnoty na papíře vpravo |
| návrhář letadel ([deník o letadlech](https://forum.paradoxplaza.com/forum/developer-diary/developer-diary-plane-designer.1537609/)) | zbraně nad výkresem, motor a výbava pod ním, ukazatel hmotnosti a tahu, mise odemčené výzbrojí |
| zvláštní rozkazy a vlastnosti ([deník o velitelích](https://forum.paradoxplaza.com/forum/developer-diary/hoi-4-dev-diary-leaders-abilities-and-traits.1058045/)) | devět rozkazů, zamčené jsou v liště vidět zmenšené a vysvětlivka řekne, která vlastnost je odemkne |

| velitelé divizí a medaile ([deník o velitelích divizí](https://forum.paradoxplaza.com/forum/developer-diary/developer-diary-division-commanders-unit-medals.1538205/)) | pruhy na papíře s druhem divize, portrétem, medailemi a zkušeností, řazení nahoře; výběr medaile jako seznam s jedním bonusem u každé |

Klávesy (jdou změnit v Nastavení):

| Klávesa | Armáda | Letectvo | Loďstvo |
|---|---|---|---|
| Z | frontová linie | převaha | hlídka |
| X, Shift+X | útočná linie, průlom | obrana | úderný svaz |
| C | ústupová linie | podpora vojsk | útoky na konvoje |
| V, Shift+V | obrana území | strategické bombardování, útok na zásobování | doprovod |
| B, Shift+B | přesun po železnici | útok na přístav | kladení min, odminování |
| K, Shift+K | cvičení, do vycvičení | výcvik | výcvik |
| H | zastavit | odpočinek | do přístavu |
| G | sloučit divize | sloučit křídla | sloučit svazy |
| Delete | smazat rozkaz | | |

Shift+A vybere celou armádu, Shift+S polovinu výběru, Ctrl+H vyřadí divize z plánu. Ctrl a klik na linii k ní přidá vybrané divize, Ctrl a pravé tlačítko vybere divize, které ji drží.

## 8. Co je záměrně jiné

- **WASD posouvá mapu.** Žádá to zadání. Okna, která má HoI4 na W a E, proto otevírá Shift+W a Shift+E.
- **Panel vybrané věci** má záložky Stav, Příčiny, Možnosti, Historie a Souvislosti. HoI4 příčiny takhle pohromadě neukazuje. Panel nese hlavní myšlenku hry, proto zůstal.
- **Časová osa** je schovaná pod tlačítkem hodin v horní liště. V krátkých scénářích je vidět stále.
- **Místo národních cílů** jsou strategické cíle a závazky, protože strom cílů naše pravidla nemají.
- **Portréty** jsou busty vymodelované ve 3D. Známé osobnosti mají rysy, účes a uniformu nastavené podle své podoby, ostatní dostanou tvář podle původu jména. Proporce, stavba obličeje a oblečení se řídí dobovými fotografiemi, seznam je v [REFERENCES.md](REFERENCES.md); žádná z nich není součástí hry.
- **Figurky na mapě** stojí nad žetony od přiblížení 7. Celkový pohled na svět ukazuje jen žetony, aby zůstal čitelný. V Nastavení se dají vypnout.
- **Hranice textu.** Volby v událostech vypisují důsledky přímo, ne až ve vysvětlivce.
- **Velikost rozhraní a textu** jde měnit od 100 do 150 procent i na malém okně 1280 × 720.

## 9. Pravidla pro nové obrazovky

1. Nejdřív ikona a číslo. Větu přidejte, jen když bez ní není jasné, co dělat.
2. Vysvětlení patří do vysvětlivky, příběh na papír.
3. Jedno zelené tlačítko na okno. Otevřená záložka je měděná.
4. Barvu vždy doplňte tvarem nebo číslem.
5. Okno se otevírá vlevo a nezakrývá horní lištu. Bez zadaného důvodu není širší než 780 bodů.
6. Barvy a rámy berte z `Ui` a `Skin`, nezapisujte je přímo.
7. Pusťte `tools/autotest.sh ui`. Kontroluje devět kombinací velikosti okna a měřítka.

## 10. Zdroje

- [Hearts of Iron IV na Steamu](https://store.steampowered.com/app/394360/Hearts_of_Iron_IV/) – snímky z vydavatelství
- [Wiki: User interface](https://hoi4.paradoxwikis.com/User_interface), [Beginner's guide](https://hoi4.paradoxwikis.com/Beginner%27s_guide), [Map](https://hoi4.paradoxwikis.com/Map), [Land battle](https://hoi4.paradoxwikis.com/Land_battle), [Events](https://hoi4.paradoxwikis.com/Events), [Decisions](https://hoi4.paradoxwikis.com/Decisions)
- Velení vojskům: [Battle plan](https://hoi4.paradoxwikis.com/Battle_plan), [Hotkeys](https://hoi4.paradoxwikis.com/Hotkeys), [Command group](https://hoi4.paradoxwikis.com/Command_group), [Commander](https://hoi4.paradoxwikis.com/Commander), [Division](https://hoi4.paradoxwikis.com/Division), [Division designer](https://hoi4.paradoxwikis.com/Division_designer), [Air missions](https://hoi4.paradoxwikis.com/Air_missions), [Navy](https://hoi4.paradoxwikis.com/Navy), [Naval missions](https://hoi4.paradoxwikis.com/Naval_missions)
- Videa a deníky vývojářů: [ukázka velení na YouTube](https://www.youtube.com/watch?v=sVss1eOZwpw), [deník 45](https://forum.paradoxplaza.com/forum/threads/hearts-of-iron-iv-45th-development-diary-19th-of-february-2016.909353/), [přestavba námořnictva](https://forum.paradoxplaza.com/forum/threads/hoi-4-dev-diary-naval-rework-1.1130312/page-2), [změny letectva](https://forum.paradoxplaza.com/forum/threads/hoi4-dev-diary-air-improvements.1022579/page-5)
- Návrháři a velitelé: [tanky](https://forum.paradoxplaza.com/forum/threads/hoi4-devdiary-tank-designer.1470406/), [letadla](https://forum.paradoxplaza.com/forum/developer-diary/developer-diary-plane-designer.1537609/), [vlastnosti a rozkazy velitelů](https://forum.paradoxplaza.com/forum/developer-diary/hoi-4-dev-diary-leaders-abilities-and-traits.1058045/), [velitelé divizí a medaile](https://forum.paradoxplaza.com/forum/developer-diary/developer-diary-division-commanders-unit-medals.1538205/)
- [Gamepressure: Interface](https://www.gamepressure.com/heartsofiron4/interface/z78eb8)
