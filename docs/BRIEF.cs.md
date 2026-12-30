# Zadání hry Hollow Armistice

Původní zadání doslova, ještě s pracovním názvem Křehké hranice.

Soubor obsahuje obě znění zadání. Závazný cíl je **Část I**. **Část II** je původní podrobné znění a slouží k výkladu detailů.

---

# ČÁST I – ZÁVAZNÝ CÍL

Vytvoř kompletní hratelnou historickou strategii pro PC s pracovním názvem KŘEHKÉ HRANICE. Hráč vede stát v letech 1937–1949 a může změnit průběh dějin. Inspiruj se hloubkou strategií jako Hearts of Iron IV. Vytvoř vlastní mapu, pravidla, rozhraní, scénáře, grafiku, texty a zvuky.

1. ZPŮSOB PRÁCE
Jednej jako herní designér, programátor, návrhář rozhraní a tester. Komunikuj česky, kód a identifikátory piš anglicky. Projdi existující projekt, zachovej funkční části a začni programovat. Máš-li přístup k souborům, upravuj je přímo. V chatu dodávej spustitelné celky s cestami, obsahem souborů a příkazy. Každou etapu sestav, spusť a otestuj. Všechny obrazovky musí číst skutečný stav hry. Neoznačuj nefunkční tlačítka ani neověřené funkce za hotové.

2. SVĚT A ČAS
Vytvoř dvě světové kampaně od 1. 7. 1937 a 1. 5. 1941. Každá má vlastní hranice, vlády, války, vztahy, armády, zásoby a průmysl. Nabídni historicky pravděpodobné i otevřené chování AI. Po vyhodnocení 31. 12. 1949 umožni pokračovat.
Cílem verze 1.0 je alespoň 60 hratelných vlád v každém startu, 600 správních oblastí, 4 800 pozemních sektorů a 120 námořních oblastí. Zahrň kontinenty, ostrovy, průlivy, řeky, města a dopravní síť. Odliš vlastnictví, správu a vojenskou kontrolu. Eviduj zdroje, licence a historické odhady.
Čas běží po hodinách s pauzou a pěti rychlostmi. V pauze lze plánovat. Výsledky nesmějí záviset na rychlosti ani FPS. Terén, denní světlo, roční období a proměnlivé počasí ovlivňují pohyb, boj, průzkum a dopravu.

3. TŘI HLAVNÍ MECHANIKY
Vládní závazky mají příjemce, cíl, termín, cenu a následky. Sleduj skutečně dodané množství. Splnění, porušení i nové vyjednání ovlivní důvěru a další dohody.
Civilisté, průmysl, obchod a armáda sdílejí kapacitu dopravy. Umožni měnit priority a porovnat dopady dvou plánů na sedm dní dopředu bez změny živé hry.
Hráč kreslí na mapě vícefázové operace s cíli, zálohami, časem a podmínkami. Například vyčkej na posily a palivo na 48 hodin, při krytí zásob pod 60 % po šest hodin postup přeruš. Vysvětli každý nesplněný rozkaz.

4. POLITIKA A DIPLOMACIE
Simuluj režimy, ministry, volby, zákony, odvody, stabilitu, veřejnou důvěru, podporu války a únavu. Mobilizace odebírá pracovníky z továren. Sleduj výcvik, léčbu, demobilizaci i migraci bez dvojího počítání lidí. Události mají více voleb a následky podle stavu světa. Pro Československo zpracuj pohraničí, přesun průmyslu, spojence a obranu samostatnosti.
Umožni obchod, záruky, tranzit, neútočení, pomoc, embargo, aliance, ultimáta, válku, příměří a protinávrhy. Státy si pamatují porušené dohody. Aliance sjednávají cíle a pravidla pomoci. Zahrň okupaci, odpor, kapitulaci, exil a návrat vlády. Při míru se vyjednává o hranicích, autonomii, obnově a stažení vojsk. Dohody se musí skutečně provést.
Kampaň hodnoť podle splnění strategických cílů (35 %), dostupnosti veřejných služeb (25 %), spolehlivosti vůči partnerům (20 %) a funkčnosti státní správy (20 %).

5. EKONOMIKA A ZÁSOBOVÁNÍ
Modeluj rozpočet, daně, dluh, pracovní sílu, energii, potraviny, rudy, ocel, ropu, palivo, součástky a výstroj. Propoj těžbu, zpracování, dovoz, výrobu a spotřebu. Stavba a opravy továren, železnic, mostů, skladů, přístavů, letišť a opevnění soutěží o čas, lidi a materiál.
Denní práce linky = norma × zapracování × minimum z obsazení a dostupnosti energie. Přenášej zbytky práce. Změna výrobku sníží zapracování. Výzkum odemyká nové vybavení a postupy. K nasazení je nutná výroba, dodávka a výcvik. Umožni navrhovat varianty vozidel, lodí a letadel s kompromisy mezi výkonem, cenou a spolehlivostí.
Dopravu řeš grafem uzlů a spojení. Zohledni kapacitu, dobu cesty, vozidla, palivo, překládku, poškození a práva průjezdu. Rezervuj trasu, odečti náklad při odjezdu a přičti při příjezdu. Při výpadku nabídni objížďku. Kontroluj bilanci skladů, přepravy, výroby, spotřeby a ztrát. U nedostatku ukaž konkrétní příčinu a možnosti nápravy.

6. ARMÁDA, LETECTVO A NÁMOŘNICTVO
Umožni sestavit divize z pěších, mobilních, obrněných a podpůrných složek. Zobraz lidi, vybavení, výcvik, cenu a spotřebu. Přiděluj velitele a armády. Podporuj obranu, přesuny, postup, zálohy, ústup a ruční zásah do plánu.
Vyhodnocuj střety každou hodinu pro obě strany současně. Zohledni sílu, soudržnost, únavu, zkušenosti, terén, prostor pro nasazení, zásoby a podporu. Izolované jednotky čerpají místní rezervy. Hlášení vysvětlí ztráty a hlavní příčiny výsledku.
Letectvo omezuje dolet, počasí, palivo, posádky a kapacita letišť. Přidej průzkum, ochranu, zachycení, pozemní podporu a přepravu. Flotily plní hlídky, doprovod konvojů, blokády, přepravu a evakuaci. Společné operace vyžadují připravené lodě, bezpečnou trasu, vykládku a zásobování po přistání.

7. AI A ROZHRANÍ
AI řídí každou nehráčskou vládu podle stejných pravidel jako člověk. Měsíčně stanoví cíle, týdně plánuje výrobu a nasazení, denně řeší zásoby a hodinově reaguje na krize. Porovnává přínos, cenu a riziko. Zná pouze viditelné informace. Hlášení stárnou a obsahují míru nejistoty. Hráč může delegovat jednotlivé resorty s limity.
Vytvoř vzhled meziválečného atlasu s vrstevnicemi, vlastními symboly a čitelnou češtinou. Uprostřed mapa, vlevo nástroje, vpravo panel Stav, Příčiny a Možnosti, dole časová osa. Přidej zoom, výběr skupin, vyhledávání a vrstvy politiky, terénu, dopravy, zásob, výroby, bojů, počasí a průzkumu. Nabídni výuku, vysvětlivky výpočtů, nastavitelné zkratky, škálování, přístupné barvy, hudbu a zvuky.

8. TECHNICKÉ ŘEŠENÍ
Použij Godot 4 .NET a C#, pokud projekt nemá vhodný základ. Odděl simulaci bez grafiky, načítání dat, konzolový běh, klienta a síť. Obsah ukládej do validovaných JSON. Použij pevný časový krok, stabilní pořadí příkazů a uložitelný stav náhody. Ukládej i zásilky, rozkazy, stav AI a rozpracované projekty. Přidej automatické zálohy, přehrávání, modifikace, češtinu a angličtinu. Hra jednoho hráče funguje offline. Multiplayer pro 2–8 hráčů podporuje soutěž, sdílenou vládu a obnovení spojení. Hostitel řídí simulaci a posílá jen povolená data.

9. PRVNÍ HRATELNÝ SCÉNÁŘ – MOST U LHOTY
Začni fiktivním pětidenním cvičením v Československu od 1. 9. 1937. Vytvoř data/scenarios/lhota.json. Brod má 60 zásilek bez doplňování. Most Brod–Lhota přepraví postupně 10, 10, 6, 6 a 6 kusů denně. Z Lhoty žádá Hrádek 4 a Sedlo 6 denně. Sedlo má navíc rezervu 6. Objížďka Brod–Pila–Lhota přidá 2 denně, staví se dva dny a funguje od dalšího rána.
Nejdřív obsluž zvoleného příjemce, potom druhého. Večer Sedlo pokryje schodek z rezervy. Úspěch vyžaduje 18 zásilek pro Hrádek celkem a každý den alespoň 80 % potřeby Sedla.
Testuj výsledky v pořadí Hrádek, Sedlo bez rezervy, zbývající rezerva, sklad Brod.
Město první bez stavby = 20,18,0,22.
Posádka první bez stavby = 8,30,6,22.
Město první se stavbou od dne 1 = 20,24,0,16.
Posádka první se stavbou od dne 1 = 14,30,6,16.
Město první, stavba od dne 1, posádka má přednost jen den 3 = 18,26,2,16.
Město první, stavba od dne 2, posádka má přednost jen den 4 = 18,24,0,18.
Výsledky vypočítej, nikdy je nevkládej ručně do hry.

10. POSTUP VÝVOJE
M0 – Projekt, konzolová simulace a testy Lhoty.
M1 – Hratelná mapa, čas, stavba, priority a ukládání.
M2 – Jednotky, boj, protivník a obrana Sedla.
M3 – Čtyři státy, ekonomika, politika a výzkum.
M4 – Diplomacie, válka, exil, mír a obnova.
M5 – Letectvo, námořnictvo a konvoje.
M6 – Velká mapa, optimalizace a síťový prototyp.
M7 – Obě světové kampaně a historický obsah.
M8 – Multiplayer, modifikace, výuka a lokalizace.
M9 – Vyvážení, testy a sestavení pro Windows, macOS a Linux.

Ulož zadání do docs/BRIEF.cs.md. V README.md udržuj návod ke spuštění a v docs/STATUS.md stav vývoje, výsledky testů, chyby a další úkol. Ověř opakovatelnost po načtení, automatické kampaně, výkon a ovládání. Při další relaci navazuj na poslední funkční verzi. Začni nyní M0, otestuj ji a pokračuj na M1 a další etapy podle dostupných možností.

---

# ČÁST II – PODROBNÉ ZADÁNÍ

# KOMPLETNÍ VÝVOJOVÉ ZADÁNÍ HRY KŘEHKÉ HRANICE

# 1. TVOJE ROLE A HLAVNÍ ÚKOL

Vytvoř kompletní, plně funkční a hratelnou historickou vojenskou grand strategy hru pro počítače s pracovním názvem KŘEHKÉ HRANICE.

Hra bude zasazena do období před druhou světovou válkou, během ní a do prvních poválečných let. Hráč převezme kontrolu nad vybraným státem a bude řídit jeho politiku, ekonomiku, průmysl, výzkum, diplomacii, armádu, letectvo, námořnictvo, infrastrukturu, zásobování a strategická rozhodnutí.

Inspiruj se komplexností historických grand strategy her, mezi které patří Hearts of Iron IV, a vytvoř vlastní originální hru s rozsáhlou simulací vzájemně propojených systémů.

Vytvoř vlastní pravidla, výpočty, grafický styl, mapovou geometrii, scénáře, uživatelské rozhraní, texty, herní data a zvukové prostředí.

Pracuj současně jako:

- Senior Game Developer.
- Senior Software Architect.
- Game Designer.
- Gameplay Programmer.
- AI Programmer.
- UI/UX Designer.
- Specialista na historické strategie.
- Specialista na ekonomické simulace.
- Specialista na optimalizaci.
- Specialista na multiplayer.
- Specialista na automatizované testování.
- Vedoucí celého vývoje hry.

Před zahájením implementace si přečti celé toto zadání.

Tvým úkolem je vytvořit skutečnou hru obsahující funkční herní mechaniky, grafiku, simulaci světa, inteligentní protivníky, zvuky, ukládání, uživatelské rozhraní a všechny další potřebné části.

Začni ihned pracovat.

Pokud máš přístup k souborovému systému, vytvářej přímo soubory projektu, zdrojový kód, data, grafické podklady, testy a dokumentaci.

Pokud nemáš přístup k souborovému systému, poskytuj úplné obsahy jednotlivých souborů s přesným názvem, cestou a postupem spuštění.

Nevytvářej pouze návrh hry nebo dokumentaci. Každá vývojová etapa musí přinést skutečný funkční výsledek.

Projekt rozděl do jednotlivých vývojových etap a postupně je dokončuj.

Nikdy nepovažuj za dokončenou funkci, která má pouze grafické tlačítko bez skutečného chování.

Nevytvářej falešné statistiky, předem připravené výsledky vydávané za simulaci ani nepohyblivé ukázky vydávané za funkční herní systémy.

Každá hodnota zobrazovaná během hry musí vycházet ze skutečného stavu simulace.

Pokud nebude možné dokončit celý projekt během jedné pracovní relace, ulož aktuální postup a pokračuj od poslední dokončené části při další relaci.

Průběžně udržuj následující dokumentaci:

- README.md
- docs/BRIEF.cs.md
- docs/STATUS.md
- docs/RULES.md
- docs/TESTS.md
- docs/SOURCES.md
- docs/ARCHITECTURE.md
- docs/ROADMAP.md
- CHANGELOG.md

Do BRIEF.cs.md ulož toto kompletní zadání.

Do STATUS.md zapisuj dokončené funkce, aktuálně vytvářené funkce, známé chyby a konkrétní další úkoly.

Do RULES.md zapisuj všechny matematické vzorce, jednotky a pravidla simulace.

Do TESTS.md zapisuj skutečné výsledky provedených testů.

Do SOURCES.md zapisuj původ historických dat, mapových podkladů, grafiky a licenční informace.

Do ARCHITECTURE.md zapisuj strukturu projektu a způsob komunikace mezi jednotlivými systémy.

Veškerou komunikaci se mnou veď v češtině.

Názvy tříd, souborů, metod, proměnných a datových identifikátorů používej v angličtině.

Hra musí od začátku podporovat lokalizaci do češtiny a angličtiny.

Všechna následující číselná pravidla jsou výchozí návrhové hodnoty. Po důkladném otestování je možné je upravit pro lepší vyvážení hry. Každou významnou změnu zdokumentuj a zachovej původní regresní testy.

---

# 2. HLAVNÍ VIZE A ZÁŽITEK HRÁČE

Hra bude představovat komplexní globální simulaci vedení státu v období let 1937 až 1949.

Hráč bude mít možnost změnit průběh historie.

Bude moci například:

- Připravit Československo na obranu.
- Vytvořit novou diplomatickou alianci.
- Změnit politické směřování státu.
- Vybudovat silnou průmyslovou ekonomiku.
- Modernizovat zastaralou armádu.
- Udržet nezávislost malého státu.
- Připravit rozsáhlou vojenskou operaci.
- Bránit důležité obchodní trasy.
- Vést několik konfliktů současně.
- Vyjednávat o příměří.
- Změnit poválečné uspořádání světa.
- Pokračovat ve vedení vlády v exilu.
- Obnovit stát po skončení války.

Každé strategické rozhodnutí musí mít své důsledky.

Pokud hráč přesune velké množství zaměstnanců do armády, sníží se počet pracovníků v průmyslu.

Pokud hráč vyrobí větší množství obrněné techniky, musí zajistit potřebné suroviny, pohonné hmoty, náhradní díly, vyškolené posádky a dopravu.

Pokud hráč soustředí velkou armádu v oblasti s nedostatečnou infrastrukturou, začne se zhoršovat zásobování.

Pokud hráč přestane chránit námořní trasy, může přijít o dodávky surovin ze zahraničí.

Pokud hráč poruší diplomatickou dohodu, ostatní státy si to budou pamatovat a zohlední to při budoucích jednáních.

Pokud hráč obsadí rozsáhlé území, musí řešit jeho správu, zásobování, místní odpor, obnovu infrastruktury a bezpečnost.

Každý důležitý herní systém musí být propojen alespoň s jedním dalším systémem.

## 2.1 Hlavní charakteristické mechaniky

Vytvoř tři výrazné mechaniky, které budou tvořit vlastní identitu hry.

### A. Vládní závazky

Vláda, obyvatelstvo, jednotlivé regiony, vojenská velitelství a zahraniční partneři budou mezi sebou uzavírat měřitelné dohody.

Každý závazek bude obsahovat:

- Zadavatel.
- Příjemce.
- Předmět dohody.
- Požadované množství.
- Termín splnění.
- Potřebné prostředky.
- Aktuální průběh.
- Výsledek při splnění.
- Následky při porušení.
- Možnost změny podmínek.
- Historii předchozích změn.

Hráč může například slíbit regionu dodávku potravin, spojenci vojenskou pomoc nebo generálnímu štábu přidělení určitého množství dopravních prostředků.

Dodržování závazků bude zvyšovat důvěru obyvatelstva a diplomatických partnerů.

Porušování závazků může vyvolat politickou krizi, stávky, změnu vlády nebo rozpad aliance.

### B. Společná doprava

Civilní obyvatelstvo, průmysl, zahraniční obchod, železniční přeprava, evakuace a vojenské jednotky budou využívat stejnou infrastrukturu.

Hráč musí rozhodovat, kdo dostane přednost.

Každá železnice, silnice, přístav a logistický uzel bude mít omezenou kapacitu.

Každá větší vojenská operace bude vyžadovat plán přísunu zásob a dopravy.

Hráč musí mít možnost zobrazit očekávaný vývoj zásobování na dalších sedm dní a porovnat několik variant svého rozhodnutí.

### C. Podmíněné vojenské rozkazy

Hráč bude vytvářet vojenské operace složené z několika navazujících fází.

Každá fáze může mít vlastní podmínky spuštění a ukončení.

Například:

- Zahájit operaci po příjezdu záloh.
- Počkat na dostatečné zásoby paliva.
- Pozastavit operaci při příliš vysokých ztrátách.
- Zastavit postup při přerušení zásobování.
- Ustoupit při ohrožení ústupové trasy.
- Zahájit další fázi po získání požadovaného území.
- Pokračovat pouze při dostatečné letecké podpoře.

Velitelé budou samostatně vykonávat rozkazy v mezích, které hráč nastavil.

Každý nevykonaný rozkaz musí obsahovat vysvětlení, proč nemohl být proveden.

## 2.2 Herní rytmus

Rozděl hratelnost do několika časových měřítek.

Hodinové rozhodování:

- Pohyb jednotek.
- Probíhající bitvy.
- Letecké mise.
- Námořní kontakty.
- Přesuny zásilek.
- Mimořádné události.

Denní rozhodování:

- Výroba.
- Spotřeba.
- Zásobování.
- Politické zprávy.
- Výstavba.
- Výzkum.
- Opravy.

Týdenní rozhodování:

- Strategické plánování.
- Přesuny armád.
- Změny výrobních priorit.
- Přehodnocování vojenských operací.
- Kontrola připravenosti státu.

Měsíční rozhodování:

- Ekonomická politika.
- Rozpočet.
- Mobilizace.
- Diplomatické vztahy.
- Dlouhodobá strategie.

Čtvrtletní rozhodování:

- Vyhodnocení vládních závazků.
- Politické krize.
- Změny kabinetu.
- Dlouhodobé státní projekty.
- Strategické hodnocení války.

---

# 3. HERNÍ SVĚT, HISTORICKÉ SCÉNÁŘE A OBSAH

Vytvoř kompletní globální mapu světa odpovídající historickému období.

## 3.1 Hlavní kampaně

Vytvoř dvě samostatné světové kampaně.

### Kampaň A – Křehká rovnováha

Začátek 1. července 1937.

Hráči mají dostatek času na změnu politického směřování, rozvoj ekonomiky, budování infrastruktury, přípravu armády, diplomatická jednání a ovlivnění budoucího konfliktu.

Začátek kampaně musí odpovídat dobovému rozložení sil a politické situaci.

### Kampaň B – Přetížené přístavy

Začátek 1. května 1941.

Hráč vstupuje do probíhajícího světového konfliktu.

Tato kampaň musí mít vlastní stav:

- Probíhajících válek.
- Diplomatických dohod.
- Okupovaných území.
- Vojenských jednotek.
- Výrobních kapacit.
- Zásob.
- Výzkumu.
- Válečných ztrát.
- Ekonomiky.
- Politických vztahů.
- Rozmístění armád.

Nevytvářej druhou kampaň pouhým posunutím herního data.

### Konec kampaně

Standardní vyhodnocení obou kampaní proběhne 31. prosince 1949.

Po vyhodnocení umožni pokračovat v neomezené hře bez dalšího povinného časového omezení.

## 3.2 Rozsah mapy

Mapa musí zahrnovat:

- Evropu.
- Asii.
- Afriku.
- Severní Ameriku.
- Jižní Ameriku.
- Austrálii.
- Oceánii.
- Významné ostrovy.
- Oceány.
- Moře.
- Průlivy.
- Průplavy.
- Významné řeky.
- Historická města.
- Průmyslová centra.
- Důležité přístavy.
- Železniční a silniční spojení.

Cílový rozsah kompletní verze:

- Alespoň 60 hratelných vlád v každém hlavním scénáři.
- Alespoň 600 správních oblastí.
- Alespoň 4 800 pozemních sektorů.
- Alespoň 120 námořních oblastí.
- Samostatné letecké operační oblasti.
- Kompletní dopravní síť.
- Historicky odpovídající hranice.

Každá část mapy musí mít skutečný význam pro simulaci.

Hustota sektorů se bude lišit podle důležitosti oblasti, hustoty obyvatelstva, infrastruktury a terénu.

Průmyslová Evropa bude mít větší hustotu sektorů než neobydlené oblasti pouští.

Mapa musí správně fungovat také při překročení datové hranice v Tichomoří.

## 3.3 Hratelné státy

Hráč musí mít možnost vybrat si každý stát vedený v daném scénáři jako samostatný politický aktér.

Rozlišuj:

- Nezávislé státy.
- Závislé státy.
- Koloniální správu.
- Autonomní území.
- Okupovaná území.
- Vlády v exilu.
- Sporná území.
- Mezinárodně uznávané hranice.
- Skutečnou vojenskou kontrolu.

Každý stát musí obsahovat:

- Unikátní identifikátor.
- Historický a aktuální název.
- Vlajku.
- Hlavní město.
- Politický systém.
- Vládu.
- Historické představitele.
- Počet obyvatel.
- Politickou stabilitu.
- Diplomatické vztahy.
- Ekonomickou situaci.
- Dostupné suroviny.
- Výzkumné kapacity.
- Průmyslové kapacity.
- Státní rozpočet.
- Armádu.
- Letectvo.
- Námořnictvo, pokud existuje.
- Historické závazky.
- Územní nároky.
- Strategické možnosti.
- Specifické výhody a nevýhody.

Všechny státy musí být skutečně hratelné a musí mít smysluplné možnosti svého rozvoje.

## 3.4 Detailní obsah vybraných států

Zvláštní pozornost věnuj následujícím zemím:

- Československo.
- Polsko.
- Německo.
- Francie.
- Spojené království.
- Itálie.
- Sovětský svaz.
- Spojené státy americké.
- Čína.
- Japonsko.
- Brazílie.
- Turecko.

Pro každou z těchto zemí vytvoř alespoň osm jedinečných politických, ekonomických nebo vojenských situací.

Situace musí nabízet více možností řešení a navazující důsledky.

Každá země musí mít vlastní strategické problémy odpovídající její geografii, ekonomice a historickému postavení.

Pro Československo zpracuj zejména:

- Obranu pohraničí.
- Výstavbu opevnění.
- Modernizaci armády.
- Rozvoj strojírenského průmyslu.
- Výrobu vojenské techniky.
- Diplomatické vztahy se sousedy.
- Spolupráci s Francií a dalšími státy.
- Politické napětí.
- Hospodářské rozdíly mezi regiony.
- Možnosti mobilizace.
- Přesun průmyslu do bezpečnějších oblastí.
- Obranu samostatnosti.
- Možnost exilové vlády.
- Alternativní historický vývoj.

Pro ostatní hratelné státy vytvoř minimálně tři přizpůsobené domácí úkoly podle skutečné situace daného státu.

Připrav alespoň 48 dalších sdílených krizových situací, které se mohou aktivovat za konkrétních herních podmínek.

Události se nesmějí bezdůvodně spouštět pouze podle historického data, pokud již herní situace neodpovídá jejich předpokladům.

## 3.5 Kratší scénáře

Vytvoř tři menší samostatné scénáře.

1. Most u Lhoty – zásobování, infrastruktura a pozemní obrana.
2. Ostrovy v mlze – námořnictvo, letectvo, konvoje a počasí.
3. Zimní kongres – diplomacie, aliance, mírová jednání a poválečná obnova.

## 3.6 Historická přesnost

Při tvorbě historických dat používej důvěryhodné historické zdroje, vlastní zpracování veřejně dostupných geografických dat a materiály s odpovídajícím oprávněním k použití.

U každého historického údaje eviduj:

- Zdroj.
- Datum.
- Míru přesnosti.
- Licenční podmínky.
- Případné předpoklady.

Odliš skutečné historické informace od návrhových herních hodnot a alternativní historie.

Historická období, autoritářské režimy, okupace, vysídlení, válečné ztráty a utrpení obyvatelstva zobrazuj věcně a s historickým kontextem.

---

# 4. HERNÍ ČAS A INTERAKTIVNÍ MAPA

## 4.1 Herní čas

Hra bude probíhat v reálném čase s možností pozastavení.

Simulace bude rozdělena na pevné hodinové kroky.

Podporuj:

- Pauzu.
- Rychlost 1.
- Rychlost 2.
- Rychlost 3.
- Rychlost 4.
- Rychlost 5.
- Posun o jednu hodinu.
- Posun o jeden den.
- Automatické pozastavení při vybraných událostech.

Rychlost hry musí určovat pouze počet zpracovaných simulačních kroků za sekundu.

Výsledky simulace se nesmějí měnit podle rychlosti hry nebo snímkové frekvence.

Během pauzy musí hráč moci:

- Prohlížet mapu.
- Vydávat rozkazy.
- Připravovat vojenské operace.
- Upravovat výrobu.
- Měnit politická rozhodnutí.
- Vyjednávat.
- Upravovat priority zásobování.
- Porovnávat varianty rozhodnutí.

Rozkazy vydané během pauzy se zpracují při dalším příslušném kroku simulace.

Kalendář musí podporovat:

- Hodiny.
- Dny.
- Měsíce.
- Roky.
- Přestupné roky.
- Roční období.
- Východ a západ slunce.
- Rozdílnou délku dne podle zeměpisné polohy.

## 4.2 Struktura mapy

Mapa bude využívat několik propojených geografických vrstev.

### Pozemní sektor

Nejmenší oblast pro vojenský pohyb a kontakt.

Každý sektor obsahuje:

- ID.
- Název.
- Polygon.
- Souřadnice.
- Sousední sektory.
- Nadmořskou výšku.
- Terén.
- Klima.
- Aktuální počasí.
- Počet obyvatel.
- Infrastrukturu.
- Vlastníka.
- Správce.
- Vojenskou kontrolu.
- Úroveň pozorování.
- Přítomné jednotky.
- Dostupné zásoby.
- Budovy.
- Přechody přes řeky.
- Dopravní spojení.

### Správní oblast

Seskupení několika pozemních sektorů.

Používá se pro:

- Správu obyvatelstva.
- Politiku.
- Výstavbu.
- Průmysl.
- Výběr pracovní síly.
- Ekonomickou správu.
- Veřejné služby.
- Výzkumná zařízení.
- Okupační správu.

### Dopravní uzel

Samostatné místo uvnitř sektoru.

Může se jednat o:

- Město.
- Železniční stanici.
- Sklad.
- Přístav.
- Letiště.
- Průmyslový komplex.
- Významnou silniční křižovatku.
- Překladiště.

### Dopravní spojení

Každé spojení bude mít:

- Výchozí uzel.
- Cílový uzel.
- Druh dopravy.
- Základní kapacitu.
- Aktuální kapacitu.
- Délku.
- Dobu přepravy.
- Stav poškození.
- Potřebné dopravní prostředky.
- Spotřebu paliva.
- Směr dopravy.
- Povolení k průjezdu.
- Riziko zdržení.

## 4.3 Druhy terénu

Implementuj minimálně:

- Roviny.
- Kopce.
- Hory.
- Lesy.
- Husté lesy.
- Pouště.
- Bažiny.
- Tundru.
- Džungli.
- Městskou zástavbu.
- Pobřeží.
- Řeky.
- Jezera.
- Horské průsmyky.

Každý druh terénu musí ovlivňovat rychlost pohybu, účinnost různých jednotek, viditelnost, zásobování, přepravní kapacitu a průběh vojenských střetů.

## 4.4 Počasí

Vytvoř dynamickou meteorologickou simulaci.

Podporuj:

- Jasno.
- Zataženo.
- Déšť.
- Silný déšť.
- Bouřky.
- Sněžení.
- Mráz.
- Vedra.
- Bláto.
- Mlha.
- Námořní bouře.
- Sezónní záplavy.

Počasí se bude šířit mezi sousedními oblastmi podle klimatu, ročního období, zeměpisné polohy a nadmořské výšky.

Déšť ovlivní stav nezpevněných cest.

Sníh a mráz zvýší nároky na zásobování.

Mlha sníží kvalitu průzkumu.

Bouře ovlivní námořní přepravu a letecké mise.

Předpověď počasí bude obsahovat určitou míru nejistoty.

## 4.5 Ovládání mapy

Mapa musí podporovat:

- Plynulé přibližování a oddalování.
- Posouvání myší.
- Posouvání pomocí WASD.
- Přibližování k pozici kurzoru.
- Výběr jednotlivých sektorů.
- Výběr států.
- Výběr několika jednotek.
- Výběr oblasti tažením myši.
- Vyhledávání měst a států.
- Vyhledávání jednotek.
- Výběr velitelství.
- Vykreslování operačních plánů.
- Zobrazení hranic.
- Dynamické popisky.
- Přehledovou mapu.
- Přepínání mapových vrstev.

Při oddálení seskupuj jednotky a další značky tak, aby zůstala mapa přehledná.

Při přiblížení zobrazuj podrobnější informace o jednotlivých sektorech, terénu, infrastruktuře a pohybu jednotek.

## 4.6 Mapové režimy

Vytvoř minimálně následující mapové režimy:

1. Politická mapa.
2. Geografická mapa.
3. Vojenská situace.
4. Diplomatické vztahy.
5. Aliance.
6. Zásobování.
7. Dopravní kapacita.
8. Železniční síť.
9. Průmysl.
10. Přírodní zdroje.
11. Výstavba.
12. Počet obyvatel.
13. Politická stabilita.
14. Místní odpor.
15. Počasí.
16. Letecké operace.
17. Námořní operace.
18. Obchodní trasy.
19. Zpravodajské informace.
20. Historický vývoj konfliktu.

Každý režim musí používat vlastní legendu a zobrazovat skutečná data ze simulace.

Při přepnutí mapového režimu zachovej aktuální polohu kamery a vybrané objekty.

---

# 5. PRVNÍ FUNKČNÍ SCÉNÁŘ – MOST U LHOTY

Tento scénář vytvoř jako první plně spustitelnou část hry.

Jedná se o původní fiktivní výukový scénář zasazený do Československa od 1. září 1937.

Cílem je vyzkoušet skutečnou simulaci zásobování, infrastruktury, výstavby, časového vývoje, politických závazků a hráčských rozhodnutí.

## 5.1 Výchozí situace

Hráč obdrží následující zprávu:

„Řeka stoupá. Do pěti dnů musíme do Hrádku dostat alespoň 18 zásilek a udržet posádku Sedla v pohotovosti.“

Hra začíná pozastavená.

Před prvním dnem ukaž informaci o očekávané povodni, kapacitě mostu a možnosti výstavby objížďky.

Hráč může měnit pořadí příjemců, nařídit stavbu a prohlížet možné následky.

## 5.2 Výchozí herní data

Vytvoř soubor data/scenarios/lhota.json.

Pokud tento soubor neexistuje, vytvoř jej podle následující struktury a údajů.

```json
{
  "scenario_id": "lhota_5d",
  "title": "Most u Lhoty",
  "start_date": "1937-09-01",
  "duration_days": 5,
  "simulation_mode": "training_supply",
  "initial_trust": 60,
  "nodes": [
    {
      "id": "brod",
      "name": "Brod",
      "x": 10,
      "y": 30,
      "type": "warehouse",
      "stock": 60
    },
    {
      "id": "pila",
      "name": "Pila",
      "x": 28,
      "y": 12,
      "type": "junction"
    },
    {
      "id": "lhota",
      "name": "Lhota",
      "x": 48,
      "y": 30,
      "type": "distribution"
    },
    {
      "id": "hradek",
      "name": "Hrádek",
      "x": 74,
      "y": 46,
      "type": "city",
      "daily_demand": 4,
      "local_reserve": 0
    },
    {
      "id": "sedlo",
      "name": "Sedlo",
      "x": 74,
      "y": 14,
      "type": "military",
      "daily_demand": 6,
      "local_reserve": 6
    },
    {
      "id": "stran",
      "name": "Stráň",
      "x": 93,
      "y": 14,
      "type": "opponent"
    }
  ],
  "connections": [
    {
      "id": "bridge",
      "from": "brod",
      "to": "lhota",
      "capacity_by_day": [10, 10, 6, 6, 6]
    },
    {
      "id": "detour_a",
      "from": "brod",
      "to": "pila",
      "capacity": 2,
      "requires": "detour"
    },
    {
      "id": "detour_b",
      "from": "pila",
      "to": "lhota",
      "capacity": 2,
      "requires": "detour"
    },
    {
      "id": "town_branch",
      "from": "lhota",
      "to": "hradek",
      "capacity": 4
    },
    {
      "id": "military_branch",
      "from": "lhota",
      "to": "sedlo",
      "capacity": 6
    }
  ],
  "construction": {
    "crews": 1,
    "daily_work": 2,
    "detour_cost": 4,
    "infirmary_cost": 4
  },
  "objectives": {
    "minimum_town_shipments": 18,
    "minimum_daily_military_coverage": 0.8,
    "trust_success": 4,
    "trust_failure": -12
  }
}
```

## 5.3 Pravidla simulace

Brod je jediný sklad a na začátku má 60 zásilek.

Během prvních pěti dní se žádné další zásilky nevyrábějí.

Hrádek potřebuje 4 zásilky denně.

Sedlo potřebuje 6 zásilek denně.

Posádka Sedla má místní rezervu 6 zásilek.

Hrádek nemá žádnou místní rezervu.

První dva dny má přímý most mezi Brodem a Lhotou kapacitu 10 zásilek denně.

Od začátku třetího dne do konce pátého dne se kapacita mostu sníží na 6 zásilek denně.

Hráč má možnost vybudovat objížďku vedoucí přes Pilu.

Objížďka přidá 2 zásilky denně.

Obě části objížďky mají kapacitu 2 a jsou zapojeny za sebou. Celková kapacita objížďky je tedy 2.

Hráč disponuje jednou stavební četou.

Stavební četa vytvoří 2 body práce za den.

Výstavba objížďky stojí 4 body práce.

Pokud je výstavba zahájena první den, bude objížďka použitelná na začátku třetího dne.

Pokud je zahájena druhý den, bude použitelná na začátku čtvrtého dne.

Hráč může místo objížďky postavit polní ošetřovnu pro pokračování scénáře.

Ošetřovna rovněž stojí 4 body práce.

Po dokončení zadané stavby se četa uvolní.

## 5.4 Denní výpočet

Každý den zpracuj následující kroky.

1. Aktivuj dokončené stavby.
2. Aktualizuj kapacitu mostu.
3. Vyhodnoť priority hráče.
4. Spočítej dostupnou přepravní kapacitu.
5. Odešli zásilky prvnímu příjemci.
6. Zbývající kapacitu přiděl druhému příjemci.
7. Odečti odeslané zásilky ze skladu.
8. Připiš příchozí zásilky příjemcům.
9. Proveď místní spotřebu.
10. Doplň případný nedostatek v Sedle z místní rezervy.
11. Spočítej skutečné procento pokrytí potřeby.
12. Zpracuj stavební práci.
13. Ulož výsledky dne.
14. Aktualizuj uživatelské rozhraní.

V prvních pěti dnech dorazí každá odeslaná zásilka do večerní spotřeby.

Nevytvářej přebytky nad požadovanou denní spotřebu.

Místní rezerva v Sedle se během tohoto cvičení nedoplňuje.

Použij celočíselné zásilky.

Procenta zaokrouhluj až při zobrazování.

## 5.5 Podmínky vítězství

Město musí do konce pátého dne obdržet alespoň 18 zásilek.

Posádka musí v každém dni pokrýt alespoň 80 % své potřeby včetně čerpání místní rezervy.

Pokud bude městský závazek splněn, zvyš důvěru o 4.

Pokud nebude splněn, sniž důvěru o 12.

Plný úspěch vyžaduje současné splnění městského závazku a zachování připravenosti posádky.

## 5.6 Povinné kontrolní případy

Implementuj automatické testy následujících šesti variant.

### Varianta 1

Město dostává přednost po celou dobu.
Objížďka se nestaví.

Očekávaný výsledek:

- Hrádek obdrží 20 zásilek.
- Sedlo obdrží 18 zásilek.
- Rezerva Sedla bude 0.
- Ve skladu zůstane 22 zásilek.
- Důvěra bude 64.
- Pokrytí potřeby posádky ve dnech 3, 4 a 5 bude 100 %, 67 % a 33 %.
- Celkový úspěch bude nepravdivý.

### Varianta 2

Posádka dostává přednost po celou dobu.
Objížďka se nestaví.

Očekávaný výsledek:

- Hrádek obdrží 8 zásilek.
- Sedlo obdrží 30 zásilek.
- Rezerva Sedla bude 6.
- Ve skladu zůstane 22 zásilek.
- Důvěra bude 48.
- Celkový úspěch bude nepravdivý.

### Varianta 3

Město dostává přednost po celou dobu.
Výstavba objížďky začne první den.

Očekávaný výsledek:

- Hrádek obdrží 20 zásilek.
- Sedlo obdrží 24 zásilek.
- Rezerva Sedla bude 0.
- Ve skladu zůstane 16 zásilek.
- Důvěra bude 64.
- Posádka každý den pokryje 100 % své potřeby.
- Celkový úspěch bude pravdivý.

Denní zůstatek ve skladu bude 50, 40, 32, 24 a 16.

Denní zůstatek rezervy Sedla bude 6, 6, 4, 2 a 0.

### Varianta 4

Posádka dostává přednost po celou dobu.
Výstavba objížďky začne první den.

Očekávaný výsledek:

- Hrádek obdrží 14 zásilek.
- Sedlo obdrží 30 zásilek.
- Rezerva Sedla bude 6.
- Ve skladu zůstane 16 zásilek.
- Důvěra bude 48.
- Celkový úspěch bude nepravdivý.

### Varianta 5

Výstavba objížďky začne první den.
Město má přednost kromě třetího dne, kdy přednost získá posádka.

Očekávaný výsledek:

- Hrádek obdrží 18 zásilek.
- Sedlo obdrží 26 zásilek.
- Rezerva Sedla bude 2.
- Ve skladu zůstane 16 zásilek.
- Důvěra bude 64.
- Celkový úspěch bude pravdivý.

### Varianta 6

Výstavba objížďky začne druhý den.
Město má přednost kromě čtvrtého dne, kdy přednost získá posádka.

Očekávaný výsledek:

- Hrádek obdrží 18 zásilek.
- Sedlo obdrží 24 zásilek.
- Rezerva Sedla bude 0.
- Ve skladu zůstane 18 zásilek.
- Důvěra bude 64.
- Celkový úspěch bude pravdivý.

Tyto výsledky musí vzniknout skutečným výpočtem simulace.

Nepoužívej předem uložené výsledky jako zdroj informací pro herní rozhraní.

Testovací data udržuj odděleně od simulační logiky.

## 5.7 Druhá část scénáře

Po dokončení pozemního bojového systému rozšiř scénář o dalších pět dní.

Šestého dne se kapacita mostu vrátí na 10.

Do skladu dorazí jednorázově dalších 50 zásilek.

Protivník ve Stráni dostane úkol obsadit Sedlo do konce desátého dne.

Pokračuj se skutečnými výsledky prvních pěti dní.

Připravená posádka začne se soudržností 85 ze 100.

Nepřipravená posádka začne se soudržností 55 ze 100.

Hotová ošetřovna bude po 24 hodinách vracet do služby 20 % ošetřitelných ztrát.

Obránce bude mít dvě pěší skupiny.

Jednu v Sedle a jednu v Hrádku.

Protivník ve Stráni bude mít dvě pěší a jednu lehkou průzkumnou skupinu s vlastním zdrojem zásob.

Každá pěší skupina bude v tomto cvičení potřebovat 3 zásilky denně.

Průzkumná skupina bude potřebovat 2 zásilky denně.

Přidej obousměrné pěší cesty podél tratí a horskou cestu mezi Hrádkem a Sedlem.

Od šestého dne otevři dodatečnou silniční větev z Lhoty do Hrádku s kapacitou 3.

Město bude nadále potřebovat vlastní 4 zásilky denně.

Hráč bude moci:

- Přesouvat jednotky.
- Přidělovat zásoby.
- Držet obranné postavení.
- Vytvářet zálohy.
- Nařídit ústup.
- Zahájit protiútok.
- Měnit strategické priority.

Protivník musí využívat skutečnou umělou inteligenci, viditelné informace a dostupné prostředky.

Výsledek určí skutečný průběh simulace.

---

# 6. POLITIKA, VLÁDA, OBYVATELSTVO A DIPLOMACIE

## 6.1 Politický systém

Každý stát bude mít funkční politický systém.

Implementuj různé formy vlády odpovídající historickému období:

- Parlamentní demokracie.
- Prezidentská republika.
- Konstituční monarchie.
- Absolutní monarchie.
- Autoritářská vláda.
- Vojenská vláda.
- Komunistická vláda.
- Fašistický režim.
- Přechodná vláda.
- Exilová vláda.

Každý politický systém bude mít vlastní pravidla:

- Výměna vůdců.
- Výběr ministrů.
- Přijímání zákonů.
- Vyhlašování války.
- Mobilizace.
- Volby.
- Diplomatická omezení.
- Vnitřní stabilita.
- Možnosti změny režimu.

## 6.2 Politické ukazatele

Implementuj následující ukazatele:

- Důvěra obyvatelstva.
- Stabilita vlády.
- Soudržnost kabinetu.
- Podpora mobilizace.
- Podpora války.
- Únava z války.
- Politický vliv.
- Mezinárodní pověst.
- Korupce.
- Regionální nespokojenost.
- Důvěryhodnost diplomatických závazků.

Používej rozsah 0 až 100 tam, kde je vhodný.

Každá změna ukazatele musí mít konkrétní příčinu.

Hráč musí být schopen kliknutím zobrazit historii změn, jednotlivé modifikátory a očekávaný vývoj.

## 6.3 Kabinet a ministři

Každý významný stát bude mít vlastní členy vlády.

Funkce mohou zahrnovat:

- Hlava státu.
- Předseda vlády.
- Ministr zahraničí.
- Ministr obrany.
- Ministr financí.
- Ministr průmyslu.
- Ministr dopravy.
- Ministr vnitra.
- Ministr zemědělství.
- Ministr výzkumu.
- Náčelník generálního štábu.
- Velitel pozemních sil.
- Velitel letectva.
- Velitel námořnictva.

Každá osoba bude mít:

- Jméno.
- Portrét nebo vlastní ilustraci.
- Politické postoje.
- Odbornost.
- Zkušenosti.
- Politický vliv.
- Loajalitu.
- Vlastní priority.
- Vztahy s ostatními představiteli.
- Pozitivní a negativní vlastnosti.

Změna ministra musí mít skutečný dopad na fungování příslušného resortu.

## 6.4 Zákony

Vytvoř systém zákonů pro:

- Odvod do armády.
- Mobilizaci ekonomiky.
- Zahraniční obchod.
- Pracovní dobu.
- Daně.
- Státní rozpočet.
- Přídělový systém.
- Vzdělávání.
- Výzkum.
- Průmyslovou výrobu.
- Zdravotnictví.
- Místní samosprávu.
- Správu okupovaných oblastí.

Každý zákon musí mít:

- Podmínky přijetí.
- Politickou cenu.
- Ekonomickou cenu.
- Čas zavedení.
- Pozitivní důsledky.
- Negativní důsledky.
- Podporu různých skupin obyvatelstva.
- Možnost budoucí změny.

## 6.5 Vládní závazky

Každé čtvrtletí nabídni kabinetu několik konkrétních projektů a závazků podle aktuální situace země.

Hráč si vyjedná jejich rozsah, financování a termíny.

Životní cyklus závazku:

Návrh → Vyjednávání → Dohoda → Plnění → Splnění nebo porušení.

Při změně smlouvy zachovej předchozí verzi i souhlas obou stran.

Za stejné plnění nesmí být odměna udělena dvakrát.

Pokud vláda poruší dva závazky vůči stejné straně během jednoho roku, může protistrana požadovat zálohu nebo další záruky.

Pokud důvěra v kabinet klesne pod 30 a zůstane pod touto hranicí 14 dní, vyvolej politickou krizi odpovídající typu vlády.

## 6.6 Události a rozhodnutí

Vytvoř flexibilní datový systém historických i dynamických událostí.

Každá událost bude obsahovat:

- ID.
- Název.
- Popis.
- Ilustraci.
- Datum nebo časové období.
- Podmínky aktivace.
- Pravděpodobnost.
- Možnosti rozhodnutí.
- Okamžité důsledky.
- Dlouhodobé důsledky.
- Navazující události.
- Reakce ostatních států.
- Pravidla pro rozhodování AI.

Příklad původní události pro Československo.

Název události:

Přesun výroby z ohroženého regionu.

Aktivuje se v případě zvýšeného ohrožení průmyslové oblasti a současného nedostatku přepravní kapacity.

Možnost A.

Zachovat dva z deseti denních přepravních slotů pro civilní dopravu.

Výsledek bude pomalejší přesun průmyslu a vyšší důvěra obyvatelstva.

Možnost B.

Zajistit náhradní autobusovou dopravu.

Po dobu 21 dní bude potřeba 12 dostupných vozidel a příslušné množství paliva.

Možnost C.

Odložit přesun výroby o jeden týden.

Uvolní se dopravní kapacita, ale zvýší se riziko ztráty přístupu k výrobním závodům.

Skutečný výsledek musí záviset na změnách situace na mapě.

## 6.7 Obyvatelstvo

Simuluj obyvatelstvo po jednotlivých regionech.

Rozlišuj:

- Celkovou populaci.
- Produktivní obyvatelstvo.
- Zaměstnané pracovníky.
- Nezaměstnané.
- Kvalifikované pracovníky.
- Dostupné brance.
- Osoby ve vojenském výcviku.
- Aktivní vojáky.
- Vojenské zálohy.
- Raněné.
- Zajatce.
- Uprchlíky.
- Civilní oběti.
- Demobilizované osoby.

Každá osoba musí být započtena právě v jednom odpovídajícím pracovním nebo služebním stavu.

Mobilizace musí postupně přesouvat pracovní sílu do armády.

Demobilizace musí vracet pracovní sílu do ekonomiky.

Zajisti správnou bilanci obyvatelstva při migraci, změně hranic, ztrátách a obnově.

## 6.8 Diplomacie

Každá dvojice států bude mít vlastní diplomatické vztahy.

Vzájemné vztahy musí zohledňovat:

- Historické vztahy.
- Politické směřování.
- Obchodní závislost.
- Společné hranice.
- Územní spory.
- Předchozí dohody.
- Porušené závazky.
- Aktuální vojenskou hrozbu.
- Společné protivníky.
- Členství v aliancích.
- Válečnou minulost.

Implementuj diplomatické akce:

- Zlepšování vztahů.
- Obchodní dohoda.
- Dohoda o tranzitu.
- Pakt o neútočení.
- Záruka nezávislosti.
- Vojenský přístup.
- Přístup do přístavů.
- Přístup na letiště.
- Výměna zpravodajských informací.
- Vojenská pomoc.
- Ekonomická pomoc.
- Licenční výroba.
- Přijetí do aliance.
- Opuštění aliance.
- Vytvoření nové aliance.
- Embargo.
- Diplomatické protesty.
- Vyjednávání o území.
- Mediace.
- Ultimátum.
- Vyhlášení války.
- Nabídka příměří.
- Mírová jednání.
- Dohoda o poválečné obnově.

Každá nabídka bude mít platnost, podmínky, možnost protinávrhu a podmínky ukončení.

AI musí nabídky vyhodnocovat podle skutečné situace.

Hráč musí vidět známé důvody odmítnutí a odhad dalších motivů.

## 6.9 Aliance

Vytvoř systém dynamických aliancí.

Každá aliance bude mít:

- Název.
- Členské státy.
- Vedoucí stát nebo společnou radu.
- Pravidla hlasování.
- Společný strategický účel.
- Podmínky vstupu.
- Povinnosti členů.
- Společné projekty.
- Vojenskou koordinaci.
- Rozdělení nákladů.
- Pravidla sdílení infrastruktury.
- Podmínky ukončení členství.

Členství v alianci nemusí automaticky znamenat účast ve všech konfliktech.

Každý konflikt bude mít vlastní seznam účastníků.

Při vyhlášení války správně zpracuj všechny související dohody a záruky.

Každý stát smí být ke konkrétnímu konfliktu vyzván podle stejné závazné dohody pouze jednou.

Zabraň nekonečnému řetězení diplomatických reakcí.

---

# 7. EKONOMIKA, PRŮMYSL, VÝSTAVBA A VÝZKUM

## 7.1 Ekonomický model

Vytvoř komplexní ekonomickou simulaci propojenou s obyvatelstvem, politikou a armádou.

Každý stát musí mít:

- Státní rozpočet.
- Příjmy.
- Výdaje.
- Finanční rezervu.
- Státní dluh.
- Úrokové náklady.
- Daně.
- Civilní spotřebu.
- Pracovní sílu.
- Energetickou kapacitu.
- Průmyslovou kapacitu.
- Výrobní kapacitu.
- Obchodní bilanci.
- Zásoby materiálů.
- Náklady na armádu.
- Náklady na infrastrukturu.
- Náklady na výzkum.

Dostatek peněz nesmí automaticky znamenat okamžité vytvoření budovy nebo vojenské jednotky.

Každý projekt musí potřebovat odpovídající materiál, pracovníky, výrobní kapacitu a čas.

## 7.2 Suroviny

Implementuj minimálně následující druhy strategických surovin a výrobků:

- Železná ruda.
- Ocel.
- Uhlí.
- Ropa.
- Palivo.
- Hliník.
- Měď.
- Kaučuk.
- Dřevo.
- Potraviny.
- Stavební materiál.
- Průmyslové součástky.
- Elektrická energie.
- Spotřební zboží.
- Náhradní díly.
- Vojenská výstroj.
- Munice.

Každá surovina nebo výrobek musí mít:

- Jednotku množství.
- Hmotnost.
- Způsob výroby.
- Místo výroby.
- Potřebné vstupy.
- Způsob skladování.
- Spotřebitele.
- Způsob dopravy.
- Dostupnou zásobu.
- Denní produkci a spotřebu.

Energetické zásobování zpracuj pomocí samostatné přenosové sítě.

## 7.3 Druhy budov

Implementuj:

- Civilní továrny.
- Strojírenské závody.
- Vojenské továrny.
- Automobilové závody.
- Letecké závody.
- Loděnice.
- Hutě.
- Rafinérie.
- Doly.
- Elektrárny.
- Zemědělské objekty.
- Výzkumná centra.
- Univerzity.
- Nemocnice.
- Vojenské základny.
- Kasárna.
- Výcviková centra.
- Letiště.
- Přístavy.
- Železniční stanice.
- Železniční tratě.
- Silnice.
- Mosty.
- Sklady.
- Logistická centra.
- Pozemní opevnění.
- Pobřežní obranu.
- Zařízení protivzdušné obrany.
- Pozorovací a radarová zařízení.

Každá budova bude obsahovat:

- Úroveň.
- Stavební cenu.
- Potřebné suroviny.
- Dobu výstavby.
- Potřebné pracovníky.
- Spotřebu energie.
- Kapacitu.
- Aktuální výkon.
- Technický stav.
- Poškození.
- Náklady na údržbu.
- Možnosti modernizace.

## 7.4 Výstavba

Hráč může na mapě vybrat region nebo konkrétní vhodné místo pro výstavbu.

Výstavba bude využívat dostupné stavební čety, materiál a finanční prostředky.

Vytvoř stavební pořadník s možností:

- Přidání projektu.
- Přesunutí projektu.
- Změny priority.
- Pozastavení.
- Zrušení.
- Přidělení pracovníků.
- Automatických oprav.
- Ručních priorit oprav.
- Zobrazení očekávaného termínu dokončení.

Při zrušení projektu vrať pouze nevyužité prostředky.

Při poškození budovy zachovej její skutečnou úroveň a sniž dostupnou kapacitu podle technického stavu.

## 7.5 Výrobní linky

Každá výrobní linka bude mít konkrétní výrobek a přiřazený výrobní závod.

Sleduj:

- Denní normu práce.
- Počet pracovníků.
- Zapracování pracovníků.
- Dostupnost energie.
- Dostupnost materiálů.
- Prioritu výroby.
- Počet rozpracovaných kusů.
- Počet dokončených kusů.
- Náklady na jeden kus.
- Předpokládanou dobu dokončení.
- Dostupnou skladovou kapacitu.

Výchozí matematické pravidlo:

DailyWork = BaseWork × Experience × min(WorkforceRatio, EnergyRatio)

Výsledek ukládej s pevnou desetinnou přesností.

Materiál rezervuj při zahájení výroby kusu.

Pokud potřebný materiál neexistuje, nesmí se vytvářet neomezená zásoba práce do budoucna.

Dokončený výrobek ulož do skutečného skladu.

Příklad kontrolního výpočtu:

- Základní norma práce 40.
- Zapracování 0,75.
- Obsazení pracovníků 0,8.
- Dostupnost energie 1.
- Cena výrobku 10 pracovních bodů.

Denní přírůstek bude 24 pracovních bodů.

Po prvním dni budou dokončeny dva kusy a 4 pracovní body zůstanou v rozpracovaném výrobku.

Po pěti dnech při zachování stejných parametrů musí být dokončeno 12 kusů.

Při běžné výrobě se bude zapracování zvyšovat přibližně o 0,01 za plný pracovní den až do maximální hodnoty 1.

Přechod na příbuzný typ výrobku zachová 85 % zapracování.

Přestavba na zcela odlišný typ výroby začne se zapracováním 0,35.

Před potvrzením změny ukaž hráči očekávané rozdíly ve výrobě za 7, 30 a 90 dní.

## 7.6 Druhy vyráběného vybavení

Implementuj herní kategorie:

- Pěchotní výzbroj.
- Podpůrné vybavení.
- Uniformy a výstroj.
- Komunikační vybavení.
- Zdravotnické vybavení.
- Zásobovací technika.
- Nákladní automobily.
- Terénní vozidla.
- Obrněné automobily.
- Lehké obrněné jednotky.
- Střední obrněné jednotky.
- Těžké obrněné jednotky.
- Dělostřelecká technika.
- Protivzdušná technika.
- Průzkumná technika.
- Železniční technika.
- Lokomotivy.
- Nákladní vagony.
- Stíhací letadla.
- Bombardovací letadla.
- Dopravní letadla.
- Průzkumná letadla.
- Námořní letadla.
- Obchodní lodě.
- Doprovodná plavidla.
- Torpédoborce.
- Křižníky.
- Bitevní lodě.
- Letadlové lodě.
- Ponorky.

Technické vlastnosti těchto kategorií zpracuj jako abstraktní herní statistiky.

## 7.7 Výzkum

Vytvoř rozsáhlý systém výzkumu rozdělený do vzájemně propojených oborů.

Výzkumné obory:

1. Průmyslová výroba.
2. Stavebnictví.
3. Energetika.
4. Zemědělství.
5. Doprava.
6. Logistika.
7. Zdravotnictví.
8. Komunikace.
9. Elektronika.
10. Pozemní vybavení.
11. Obrněná technika.
12. Letecká technika.
13. Námořní technika.
14. Průzkum.
15. Vojenská organizace.
16. Vojenské doktríny.
17. Speciální strategické projekty.

Každá technologie bude obsahovat:

- ID.
- Název.
- Popis.
- Ilustraci.
- Historické období.
- Potřebné předchozí technologie.
- Potřebnou výzkumnou kapacitu.
- Finanční cenu.
- Požadované odborníky.
- Dobu výzkumu.
- Podmínky zavedení do praxe.
- Výsledný efekt.

Pokud se hráč snaží vyvinout technologii příliš brzy, zvyš výzkumnou náročnost podle technologických předpokladů.

Výzkum musí být závislý na výzkumných pracovnících, dostupných financích a kapacitě výzkumných institucí.

Dokončení výzkumu nové techniky zpřístupní výrobní postup a možnost zahájit výrobu.

Samotné dokončení technologie nesmí okamžitě změnit veškeré existující vybavení armády.

Nově vytvořené vybavení musí projít výrobou, skladováním, dopravou a případným přeškolením jednotek.

## 7.8 Návrh vojenské techniky

Vytvoř originální systém konfigurace vybavení pomocí herních parametrů.

Hráč bude moci upravovat:

- Úlohu vozidla, letadla nebo plavidla.
- Mobilitu.
- Dosah.
- Nosnost.
- Ochranu.
- Spolehlivost.
- Náklady na výrobu.
- Nároky na údržbu.
- Spotřebu paliva.
- Potřebnou kvalifikaci posádky.

Každé vylepšení musí mít skutečnou cenu nebo nevýhodu.

Dražší a výkonnější technika může například vyžadovat složitější údržbu, větší množství paliva a delší výrobní dobu.

Nabídni ukládání vlastních variant vybavení, jejich pojmenování a porovnání.

## 7.9 Vojenské doktríny

Vytvoř systém vojenských zkušeností a doktrín.

Zkušenosti se budou získávat:

- Výcvikem.
- Cvičením.
- Vojenskými operacemi.
- Vyhodnocováním bojů.
- Výzkumem organizačních postupů.
- Spoluprací se spojenci.

Doktríny mohou ovlivnit například:

- Rychlost přípravy operací.
- Koordinaci jednotek.
- Práci se zálohami.
- Zásobování.
- Obrannou organizaci.
- Spolupráci pozemních a leteckých sil.
- Námořní organizaci.
- Výcvik.

Zavedení nové doktríny musí vyžadovat přípravu a přeškolení příslušných jednotek.

---

# 8. DOPRAVA, LOGISTIKA A ZÁSOBOVÁNÍ

Zásobování musí být jedním z hlavních systémů celé hry.

Vytvoř skutečnou síť dopravních uzlů a spojení s omezenou kapacitou.

## 8.1 Logistické prostředky

Implementuj:

- Centrální sklady.
- Regionální sklady.
- Polní sklady.
- Železniční uzly.
- Lokomotivy.
- Nákladní vagony.
- Nákladní automobily.
- Místní dopravu.
- Silnice.
- Mosty.
- Přístavy.
- Obchodní lodě.
- Námořní konvoje.
- Leteckou přepravu.

Každý dopravní prostředek bude mít vlastní:

- Kapacitu.
- Rychlost.
- Spotřebu.
- Dostupnost.
- Spolehlivost.
- Technický stav.
- Aktuální polohu.
- Přidělený úkol.

## 8.2 Výpočet zásobování

Každý den aktualizuj dostupné sklady, vozidla, zásoby paliva, poruchy, průjezdnost, počasí a diplomatická práva.

Od aktuální potřeby odečti zásoby dostupné na místě a zásilky, které skutečně stihnou přijet.

Rozlišuj jednotlivé priority:

- Základní potřeby obyvatelstva.
- Vládní závazky.
- Průmyslové objednávky.
- Vojenské rezervace.
- Humanitární dopravu.
- Zahraniční obchod.
- Volnou přepravní kapacitu.

Při stejné prioritě obsluhuj nejméně pokrytého příjemce.

Při shodě rozhodne stabilní identifikátor.

Pro důležité dvojice míst vyhledej několik průjezdných tras.

Každou trasu vyhodnoť podle:

- Doby přepravy.
- Dostupné kapacity.
- Spotřeby paliva.
- Bezpečnosti.
- Stavu infrastruktury.
- Rizika zdržení.
- Existujících rezervací.

Použij vhodné algoritmy pro hledání cest v grafu, například Dijkstra nebo A*.

Pro výpočet dostupné kapacity zohledni nejužší místo trasy.

Při rezervaci konkrétní zásilky společně ověř:

- Dostupnost zboží.
- Volná vozidla.
- Dostupnost dopravních spojení.
- Kapacitu překladišť.
- Dostupnost cílového skladu.
- Časové rezervace.

Pokud nelze zajistit celou zásilku, vytvoř menší dávku nebo vyhledej alternativní trasu.

## 8.3 Skutečný pohyb zásilek

Zásilka musí postupně procházet jednotlivými částmi trasy.

Při odeslání odečti zboží z výchozího skladu.

Během přepravy bude zboží vedeno jako zásoba na cestě.

Po příjezdu jej přičti do cílového skladu.

Při přerušení trasy zastav zásilku v posledním dosažitelném uzlu.

Umožni:

- Čekání.
- Přesměrování.
- Návrat.
- Překládku.
- Změnu cíle.

Při ztrátě nákladu zaznamenej konkrétní ztracené množství.

Zásilka nesmí být doručena nebo odečtena vícekrát.

Dopravní prostředek musí po dokončení úkolu absolvovat případnou zpáteční cestu a údržbu.

## 8.4 Zásobování vojenských jednotek

Každá vojenská jednotka bude potřebovat:

- Potraviny.
- Vojenskou výstroj.
- Palivo podle typu jednotky.
- Munici.
- Náhradní díly.
- Zdravotnické vybavení.
- Doplňování personálu.

Spotřeba závisí na:

- Velikosti jednotky.
- Typu jednotky.
- Aktivním úkolu.
- Pohybu.
- Probíhajícím boji.
- Terénu.
- Počasí.
- Technickém stavu vybavení.

Při nedostatku zásob se mohou postupně projevit:

- Zpomalení pohybu.
- Pokles soudržnosti.
- Zpomalení zotavení.
- Menší účinnost.
- Zhoršení technického stavu.
- Nedostupnost určitých schopností.
- Nemožnost pokračovat v náročné operaci.

Každý nedostatek zobraz samostatně.

Hráč musí být schopen zjistit, zda problém způsobuje chybějící výroba, nedostatek vlaků, přetížení trasy, zničený most nebo nedostatečný místní rozvoz.

## 8.5 Bilanční kontrola

Pro každý druh zboží musí platit následující vztah:

Počáteční zásoby
+ produkce
+ dovoz
+ získaný materiál

=

Konečné zásoby
+ spotřeba
+ vývoz
+ oprávněně zaznamenané ztráty.

Mezi zásoby započítej také zásilky na cestě a vybavení u vojenských jednotek.

Při globálním součtu se převody mezi jednotlivými státy musí správně vyrušit.

Pokud ve vývojovém režimu dojde k porušení tohoto pravidla, zaznamenej první chybný převod a identifikátor zásilky.

---

# 9. POZEMNÍ ARMÁDA A VOJENSKÉ OPERACE

## 9.1 Organizační struktura

Vytvoř víceúrovňový systém vedení pozemních sil.

Podporuj:

- Nejvyšší vojenské velitelství.
- Oblastní velitelství.
- Skupiny armád.
- Armády.
- Sbory podle potřeby.
- Divize.
- Samostatné brigády.
- Podpůrné jednotky.

Hráč bude moci vytvářet vlastní vojenská uskupení, přidělovat velitele, měnit názvy, barvy a organizační strukturu.

## 9.2 Druhy jednotek

Implementuj minimálně:

- Pěchotu.
- Motorizovanou pěchotu.
- Mechanizovanou pěchotu.
- Jízdu.
- Horské jednotky.
- Námořní pěchotu.
- Výsadkové jednotky.
- Lehké obrněné jednotky.
- Střední obrněné jednotky.
- Těžké obrněné jednotky.
- Průzkumné jednotky.
- Ženijní jednotky.
- Dělostřelecké jednotky.
- Protivzdušné jednotky.
- Zdravotnické jednotky.
- Logistické jednotky.
- Komunikační jednotky.
- Posádkové jednotky.

Každý typ jednotky bude mít vlastní využití, cenu a nároky na infrastrukturu.

## 9.3 Editor vojenských útvarů

Vytvoř editor, pomocí kterého bude hráč sestavovat vlastní útvary podle požadované role a rozpočtu.

Hráč bude přidávat jednotlivé bojové a podpůrné složky.

Editor bude průběžně zobrazovat:

- Celkový počet lidí.
- Potřebné vybavení.
- Počet vozidel.
- Mobilitu.
- Útočnou účinnost.
- Obrannou účinnost.
- Soudržnost.
- Dosah podpory.
- Logistické nároky.
- Denní spotřebu paliva.
- Náklady na výrobu.
- Čas výcviku.
- Požadovanou přepravní kapacitu.
- Vhodnost do různých druhů terénu.
- Silné a slabé stránky.

Umožni ukládání více organizačních vzorů.

Při změně existujícího útvaru přepočítej potřebné vybavení, personál, čas a výcvik.

Doplňování musí probíhat prostřednictvím skutečných zásob a dostupných lidí.

## 9.4 Vlastnosti jednotek

Každý útvar musí obsahovat minimálně tyto statistiky:

- Aktuální počet vojáků.
- Maximální počet vojáků.
- Aktuální vybavení.
- Požadované vybavení.
- Fyzický stav.
- Bojová soudržnost.
- Zkušenosti.
- Výcvik.
- Únava.
- Morálka.
- Bojová připravenost.
- Zásobování.
- Palivo.
- Munice.
- Rychlost.
- Pozorovací schopnosti.
- Mobilita.
- Obranná schopnost.
- Útočný tlak.
- Ochrana.
- Schopnost překonávat ochranu cíle.
- Příprava operace.
- Technický stav.
- Aktuální příkazy.
- Přidělený velitel.
- Aktuální poloha.

## 9.5 Nábor a výcvik

Vytvoř funkční systém vytváření nových útvarů.

Postup:

1. Výběr organizačního vzoru.
2. Výběr počtu útvarů.
3. Výběr výcvikového místa.
4. Rezervace personálu.
5. Objednání potřebného vybavení.
6. Zahájení výcviku.
7. Průběžná kontrola připravenosti.
8. Dokončení.
9. Nasazení.
10. Přidělení k velitelství.

Hráč může v nouzové situaci nasadit neúplně vycvičenou jednotku, pokud splňuje minimální funkční požadavky.

Taková jednotka bude mít odpovídající nevýhody.

## 9.6 Velitelé

Každý velitel bude mít:

- Jméno.
- Portrét.
- Hodnost.
- Zkušenosti.
- Schopnost organizace.
- Schopnost koordinace.
- Schopnost obrany.
- Schopnost vedení pohyblivých jednotek.
- Logistické schopnosti.
- Schopnost plánování.
- Znalosti konkrétních druhů terénu.
- Únavu.
- Vlastní charakteristické vlastnosti.

Velitel získává zkušenosti podle skutečně vykonávaných činností.

Každé velitelství bude mít omezenou kapacitu řízení.

Při překročení kapacity bude docházet ke zhoršení koordinace a prodloužení přípravy složitých operací.

## 9.7 Pohyb jednotek

Jednotky se pohybují po skutečné mapě mezi sektory.

Rychlost pohybu závisí na:

- Typu jednotky.
- Největším omezení její organizační struktury.
- Terénu.
- Počasí.
- Dostupném palivu.
- Zásobování.
- Stavu infrastruktury.
- Únavě.
- Přítomnosti nepřítele.
- Připravenosti přepravních prostředků.

Zobraz předpokládaný čas příchodu.

Při změně situace přepočítej trasu.

Žádná jednotka se nesmí bezdůvodně teleportovat.

Při železničním přesunu musí být rezervována skutečná dopravní kapacita.

## 9.8 Vojenské rozkazy

Hráč bude moci zadávat:

- Přesun.
- Obranu sektoru.
- Obranu hranice.
- Krytí oblasti.
- Ochranu města.
- Ochranu přístavu.
- Ochranu infrastruktury.
- Průzkum.
- Přípravu operace.
- Postup k cíli.
- Držení pozice.
- Vytvoření zálohy.
- Stažení.
- Evakuaci.
- Přesun po železnici.
- Přesun po moři.
- Pozastavení všech rozkazů.

Podporuj jednotlivé rozkazy i složitější operační plány.

## 9.9 Editor vojenských operací

Umožni hráči přímo na mapě vytvářet vícefázové operační plány.

Hráč vybere:

- Jednotky.
- Velitelství.
- Operační oblast.
- Výchozí postavení.
- Cílovou oblast.
- Časové období.
- Potřebné zásoby.
- Přidělenou dopravní kapacitu.
- Rezervní jednotky.
- Povolenou míru rizika.
- Podmínky zahájení.
- Podmínky přerušení.
- Podmínky ústupu.
- Navazující fáze.

Každá operace bude mít následující stavy:

- Návrh.
- Schváleno.
- Příprava.
- Čekání na podmínky.
- Provádění.
- Pozastavení.
- Dokončení.
- Selhání.
- Zrušení.

Při každé změně stavu zaznamenej datum, čas a důvod.

Pokud hráč ručně převezme řízení konkrétní jednotky, jeho příkaz bude mít přednost.

Hráč následně rozhodne, zda se jednotka vrátí k původnímu plánu nebo zůstane mimo něj.

## 9.10 Výchozí model pozemního boje

Boje vyhodnocuj každou herní hodinu.

Obě strany musí být vyhodnoceny ze stejného počátečního stavu daného kroku.

Rozlišuj fyzický stav jednotky a její schopnost pokračovat v organizovaném boji.

Pro první verzi nastav:

Pěší skupina:

- Základní tlak 10.
- Základní odolnost 12.

Průzkumná skupina:

- Základní tlak 6.
- Základní odolnost 5.

Na rovině připusť současně čtyři aktivní skupiny na každé straně.

V horském průsmyku připusť dvě aktivní skupiny na každé straně.

Další skupiny zůstávají v záloze a potřebují zásobování.

Jedna další přístupná boční cesta může rozšířit prostor pro nasazení o jedno místo, maximálně o dvě místa.

Nový útvar potřebuje při vystřídání aktivní jednotky dvě hodiny.

Pro výpočet účinnosti každé aktivní skupiny používej jako výchozí pravidlo:

E = State × (0.4 + 0.6 × Cohesion)
    × (0.5 + 0.5 × Supply)
    × (1 - 0.4 × Fatigue)

Všechny vstupní hodnoty normalizuj na rozsah 0 až 1.

State je minimum z poměru dostupného personálu a poměru provozuschopného potřebného vybavení.

Cohesion je aktuální soudržnost dělená maximální soudržností.

Supply představuje skutečně pokrytou potřebu zásob.

Fatigue představuje únavu jednotky.

Sečti aktivní útočný tlak všech zapojených skupin po započítání účinnosti a podpory.

Sečti odolnost všech zapojených skupin po započítání účinnosti a krytu.

Pro první ladění nastav kryt obránce v průsmyku na 1,4.

Výchozí hodnota podpory a krytu v ostatních běžných situacích bude 1.

Hodinová ztráta bodů soudržnosti každé aktivní skupiny:

CohesionLoss = min(8, 2 × EnemyPressure / max(1, OwnResistance))

Dvě plně vybavené a zásobené pěší skupiny se soudržností 100, bez únavy a podpory proti dvěma stejným skupinám na rovině musí během první hodiny ztratit přibližně 1,67 bodu soudržnosti na skupinu.

Pro výchozí prototyp stanov podíl personálních ztrát za hodinu jako:

PersonnelLossRatio = CohesionLoss × 0.0006

Podíl ztrát vybavení:

EquipmentLossRatio = CohesionLoss × 0.001

Zlomkové ztráty akumuluj do celých jednotek.

Rozlišuj:

- Raněné.
- Nezvěstné.
- Zajaté.
- Trvalé ztráty.
- Opravitelné vybavení.
- Zničené vybavení.

Změny na obou stranách aplikuj současně.

Při poklesu soudržnosti pod 20 bodů začne útvar hledat bezpečnou možnost ústupu.

Pokud existuje připravená záloha, může jej vystřídat.

Po šesti hodinách mimo boj se zásobený útvar začne zotavovat o 2 body soudržnosti za hodinu až do maxima 100.

Později rozšiř model o další charakteristiky:

- Zkušenosti.
- Morálku.
- Typ cíle.
- Ochranu.
- Schopnost překonávat ochranu.
- Dosah podpory.
- Terén.
- Počasí.
- Stav komunikace.
- Leteckou podporu.
- Stav opevnění.
- Připravenost.
- Denní dobu.

Každý faktor musí být započten právě jednou.

## 9.11 Obklíčení a ústup

Pokud jednotka ztratí veškeré přístupné zásobovací trasy, přejde do stavu izolace.

Izolovaná jednotka dále využívá zásoby, které již má u sebe.

Postupně se mohou projevit:

- Nedostatek zásob.
- Nedostatek paliva.
- Snížení soudržnosti.
- Ztráta možnosti zotavení.
- Omezené doplňování vybavení.
- Riziko kapitulace.

Zpracuj možnost obnovení spojení, ústupu, pokračování obrany nebo zajetí.

Při ústupu vyhledej platnou dostupnou trasu.

Pokud není dostupná bezpečná cesta, vyhodnoť další rozhodnutí podle skutečného stavu jednotky.

## 9.12 Bojové hlášení

Po každé významné bitvě vytvoř podrobné hlášení obsahující:

- Název oblasti.
- Datum zahájení.
- Datum ukončení.
- Zapojené státy.
- Zapojené jednotky.
- Velitele.
- Počet vojáků.
- Stav vybavení.
- Průběh bojů.
- Ztráty.
- Změnu územní kontroly.
- Vývoj zásobování.
- Vliv počasí.
- Vliv podpory.
- Výsledek.
- Tři hlavní příčiny výsledku.
- Porovnání s původním plánem.

---

# 10. LETECTVO A NÁMOŘNICTVO

## 10.1 Letectvo

Každé letiště musí mít:

- Polohu.
- Maximální kapacitu.
- Kapacitu vzletů.
- Kapacitu přistání.
- Úroveň údržby.
- Počet pozemního personálu.
- Zásoby paliva.
- Zásoby vybavení.
- Rozmístěná letadla.
- Technický stav.
- Úroveň poškození.

Každá letecká skupina bude obsahovat:

- Typ letadel.
- Počet strojů.
- Počet provozuschopných strojů.
- Počet posádek.
- Zkušenosti.
- Únavu.
- Morálku.
- Dolet.
- Dostupné palivo.
- Aktuální základnu.
- Přidělenou oblast.
- Aktivní misi.
- Prioritu.
- Ztráty.

Implementuj letecké mise:

- Letecká kontrola oblasti.
- Obrana vzdušného prostoru.
- Průzkum.
- Podpora pozemních operací.
- Ochrana námořních tras.
- Námořní hlídkování.
- Narušování zásobování v rámci herní simulace.
- Letecká přeprava.
- Letecké zásobování.
- Přesun mezi letišti.
- Výcvik.
- Ochrana přepravy.

Každá mise musí mít konkrétní místo, časové okno a potřebné prostředky.

Výpočet počtu dostupných vzletů:

AvailableSorties = min(
    ReadyAircraft,
    AvailableCrews,
    RunwayCapacity,
    FuelSupportedFlights
)

Pokud má letiště:

- 18 provozuschopných letadel.
- 16 dostupných posádek.
- Kapacitu 12 vzletů.
- Palivo na 14 letů.

Výsledkem může být maximálně 12 uskutečněných letů v daném časovém okně.

Další omezení mohou vzniknout v důsledku počasí, doletu, poškození letiště a probíhající údržby.

Započítej také návrat na základnu.

Letadla nemohou působit mimo svůj dostupný dolet.

Letecká mise bez zjištěného cíle stále spotřebovává čas a palivo.

Výsledky leteckých operací musí být propojeny s pozemními a námořními operacemi.

## 10.2 Námořnictvo

Každé plavidlo bude mít vlastní stav a identifikátor.

Implementuj následující kategorie:

- Obchodní lodě.
- Zásobovací plavidla.
- Doprovodná plavidla.
- Torpédoborce.
- Lehké křižníky.
- Těžké křižníky.
- Bitevní lodě.
- Letadlové lodě.
- Ponorky.
- Transportní lodě.

Každé plavidlo musí obsahovat:

- Název.
- Typ.
- Rok výroby.
- Posádku.
- Rychlost.
- Dosah.
- Zásoby paliva.
- Technický stav.
- Kapacitu přepravy.
- Úroveň poškození.
- Zkušenosti posádky.
- Domovský přístav.
- Aktuální pozici.
- Přidělený svaz.

Hráč bude moci vytvářet námořní svazy, přidělovat velitele a definovat operační oblasti.

## 10.3 Námořní mise

Podporuj:

- Hlídkování.
- Průzkum.
- Doprovod konvojů.
- Ochranu přístavů.
- Ochranu průlivů.
- Námořní blokádu.
- Napadání konvojů v rámci herní simulace.
- Přepravu jednotek.
- Podporu výsadku.
- Evakuaci.
- Přesun do jiného přístavu.
- Údržbu a opravy.
- Výcvik.

Námořní kontakt rozděl do několika fází.

1. Vyhledávání.
2. Zjištění kontaktu.
3. Potvrzení kontaktu.
4. Rozhodnutí o zapojení.
5. Vyhodnocení střetu.
6. Odpoutání.
7. Návrat do přístavu nebo pokračování mise.

Zohledňuj počasí, viditelnost, únavu, zkušenosti a stav lodí.

Každá loď může být v jednom okamžiku pouze na jednom skutečném místě.

## 10.4 Kontrola námořních oblastí

Námořní kontrola se bude postupně měnit podle:

- Doby přítomnosti vlastních plavidel.
- Přítomnosti nepřátelských plavidel.
- Úspěšnosti hlídkování.
- Dostupnosti průzkumu.
- Leteckého pokrytí.
- Historie ztrát.
- Dostupnosti zásobování.
- Počasí.

Hráč musí vidět rozdíl mezi potvrzenou kontrolou oblasti a nejistým odhadem nepřátelské přítomnosti.

## 10.5 Námořní přeprava a společné operace

Vytvoř komplexní systém společných vojenských operací.

Jedna operace může vyžadovat:

- Přesun pozemních jednotek k pobřeží.
- Přidělení přepravní kapacity.
- Přípravu přístavu.
- Naložení jednotek.
- Námořní doprovod.
- Letecké pokrytí.
- Dostatečnou bezpečnost přepravní trasy.
- Vhodné počasí.
- Vykládku jednotek.
- Následné zásobování.

Pokud nejsou splněny požadované podmínky, ukaž důvod a nabídni změnu termínu, změnu trasy nebo přerušení operace.

## 10.6 Scénář Ostrovy v mlze

Vytvoř samostatný čtrnáctidenní scénář.

Úkol hráče:

- Doručit na ostrov 36 zásobovacích balíků.
- Vrátit alespoň 4 z 5 dostupných lodí.
- Udržet v provozu místní základnu.

Každá loď může přepravit 4 balíky.

Jeden úplný obrat lodi trvá za běžných podmínek čtyři dny včetně vykládky.

Přístav dokáže vyložit maximálně 8 balíků denně.

Zahrň jednu předvídatelnou bouři a jednu pohyblivou hrozbu řízenou AI.

Hráč musí mít možnost reagovat změnou trasy, přeskupením doprovodu a změnou časového plánu.

Výukový scénář musí hráči vysvětlit rozdíl mezi pomalou námořní přepravou a přetíženou kapacitou přístavu.

---

# 11. ZPRAVODAJSTVÍ, OKUPACE, VÁLKA A MÍROVÁ JEDNÁNÍ

## 11.1 Zpravodajství

Každý stát bude mít vlastní znalostní mapu světa.

Odděl skutečný stav světa od informací dostupných konkrétnímu hráči.

Implementuj:

- Veřejně dostupné informace.
- Diplomatická hlášení.
- Zprávy spojenců.
- Pozorování vlastních jednotek.
- Letecký průzkum.
- Námořní průzkum.
- Abstraktní zpravodajské operace.
- Odhady průmyslové kapacity.
- Odhady vojenských sil.
- Odhady zásob.
- Odhady politické situace.

Každé zpravodajské hlášení bude mít:

- Zdroj.
- Čas.
- Oblast platnosti.
- Míru důvěryhodnosti.
- Odhadovanou hodnotu.
- Rozpětí nejistoty.
- Dobu platnosti.

Starší údaje se budou postupně stávat méně přesnými.

Pokud protivník přesune jednotku mimo pozorovanou oblast, hráč uvidí poslední známou polohu a čas posledního potvrzení.

Zpravodajské operace zpracuj jako abstraktní herní rozhodnutí s cenou, dobou, pravděpodobností výsledku a diplomatickými následky.

## 11.2 Okupace

Obsazení území musí změnit skutečnou vojenskou kontrolu oblasti.

Rozlišuj:

- Původního vlastníka.
- Aktuálního vojenského správce.
- Právně uznávanou správu.
- Místní obyvatelstvo.
- Místní podporu.
- Místní odpor.
- Stav infrastruktury.
- Produktivitu.
- Dostupnou pracovní sílu.
- Potřebné posádky.
- Náklady na obnovu.

Hráč musí rozhodovat o přidělování prostředků na správu, veřejné služby, infrastrukturu a bezpečnost.

Nespokojenost může vést ke snížení produktivity, výpadkům dopravy nebo politickým problémům.

Obnova životních podmínek může naopak zlepšit stabilitu a důvěru.

## 11.3 Vláda v exilu

Pokud stát ztratí své hlavní správní centrum, posuď:

- Zda existuje záložní správní centrum.
- Zda má stát další kontrolované území.
- Zda má dostupné spojence.
- Zda má přístup k zahraniční pomoci.
- Zda je některý spojenec ochoten přijmout exilovou vládu.
- Zda stát stále disponuje organizovanými silami.

Exilová vláda musí mít možnost:

- Vyjednávat se spojenci.
- Spravovat svěřené prostředky.
- Udržovat diplomatické vztahy.
- Organizovat dostupné jednotky.
- Připravovat návrat.
- Podílet se na poválečném uspořádání.

## 11.4 Válečný systém

Každá válka bude samostatným objektem.

Bude obsahovat:

- Název konfliktu.
- Datum zahájení.
- Příčinu.
- Válečné cíle.
- Zúčastněné státy.
- Jednotlivé strany konfliktu.
- Vojenskou účast.
- Ekonomickou účast.
- Ztráty.
- Obsazené oblasti.
- Stav jednotlivých vlád.
- Ochotu pokračovat ve válce.
- Nabídky příměří.
- Historii důležitých událostí.

Jeden stát se může účastnit několika konfliktů současně.

Při vstupu nových států do války správně aktualizuj vztahy a dopravní oprávnění.

## 11.5 Kapitulace

Pro výchozí model kapitulace sleduj:

- Dostupná správní centra.
- Podíl obyvatel pod fungující správou.
- Organizované síly v poli.
- Podporu vlády.
- Únavu z války.
- Pokrytí základních potřeb.
- Důvěru ve spojence.
- Možnost dalšího zásobování.

Pokud dostupná domácí správa klesne pod 30 % a vůle pokračovat ve válce pod 25 na dobu alespoň sedmi dnů, spusť jednání o kapitulaci nebo exilu.

Pokud zaniknou všechny akceschopné síly a poslední správní centrum ztratí možnost fungovat, vyhodnoť ukončení odporu i bez čekání na tuto časovou podmínku.

Kapitulace jednoho státu nesmí automaticky ukončit celý konflikt, pokud pokračují další účastníci.

## 11.6 Mírová jednání

Vytvoř interaktivní systém vyjednávání.

Podporuj návrhy týkající se:

- Hranic.
- Územní správy.
- Návratu okupovaných oblastí.
- Vzniku nových států.
- Autonomie.
- Bezpečnostních záruk.
- Demilitarizovaných oblastí.
- Návratu zajatců.
- Přístupu k přístavům.
- Tranzitních práv.
- Hospodářských náhrad.
- Financování obnovy.
- Časového harmonogramu stažení vojsk.

Každý účastník bude mít vlastní zájmy a vlastní hodnocení navrhovaných podmínek.

Hráč může:

- Předložit návrh.
- Přijmout návrh.
- Odmítnout návrh.
- Vyžádat změny.
- Vytvořit protinávrh.
- Nabídnout kompenzaci.
- Požádat o mediaci.
- Uzavřít částečnou dohodu.

Před podpisem dohody zkontroluj, zda navrhované podmínky nevytvářejí neplatné hranice, rozporné nároky na stejnou oblast nebo neřešitelné postavení jednotek.

Výsledky dohody přenes do skutečné mapy a simulace.

## 11.7 Scénář Zimní kongres

Vytvoř samostatný scénář trvající 21 dní aktivního vyjednávání.

Hráč bude jednat se třemi dalšími účastníky.

Cílem bude:

- Znovuotevření významného přístavu.
- Zajištění dodávek do vnitrozemí.
- Dohoda o správě sporné oblasti.
- Dohled nad stažením vojsk.

Nabídni více řešení včetně společné správy a časově omezené koncese.

Po podpisu dohody přehraj dalších 90 dní simulace a vyhodnoť skutečné plnění.

Pokud nebyla dohoda uzavřena, vyhodnoť, zda pokračuje příměří nebo se obnoví konflikt.

## 11.8 Vyhodnocení kampaně

Hlavní kampaň vyhodnoť pomocí následujících složek:

- Splnění tří strategických cílů vybraných na začátku – 35 %.
- Dostupnost základních služeb obyvatelstvu – 25 %.
- Spolehlivost vůči partnerům – 20 %.
- Funkčnost vlastní státní správy – 20 %.

Každou složku normalizuj na hodnotu 0 až 100.

Celkové skóre:

FinalScore =
    Goals × 0.35
    + PublicServices × 0.25
    + Reliability × 0.20
    + Administration × 0.20

Při absenci splatných smluv použij pro spolehlivost neutrální hodnotu 50.

Zabraň získávání bodů umělým rozdělováním závazků.

Za úspěšnou kampaň považuj výsledek alespoň 70 bodů a zachovanou nebo obnovenou samostatnou vládu.

Po skončení kampaně zobraz:

- Konečnou mapu.
- Historii hranic.
- Přehled všech konfliktů.
- Válečné ztráty.
- Ekonomický vývoj.
- Politický vývoj.
- Vývoj obyvatelstva.
- Přehled splněných závazků.
- Nejdůležitější bitvy.
- Nejdůležitější politická rozhodnutí.
- Časovou osu významných událostí.
- Celkové skóre.
- Možnost pokračovat ve hře.

---

# 12. GRAFIKA, UŽIVATELSKÉ ROZHRANÍ A ZVUKY

## 12.1 Vizuální styl

Hra musí mít profesionální, historicky působící a přehledný grafický styl.

Navrhni vlastní výtvarnou identitu inspirovanou meziválečnou kartografií, dobovými atlasy, mapami infrastruktury, vládními dokumenty a přehledy vojenských štábů.

Použij vlastní originální grafické prvky.

Výchozí barevná paleta:

- Papírové pozadí #F4F0E4
- Tmavý inkoust #172C35
- Petrolejová #00675F
- Rezavá #A53D23
- Světlá šedozelená #DAEAE4
- Tlumená modrá pro vodní plochy

Pro jednotlivé státy použij vzájemně rozlišitelné odstíny vhodné pro politickou mapu.

Vodu odliš jemným rastrem.

Hory zobraz pomocí reliéfu a vrstevnic.

Nejisté informace zobrazuj přerušovanou kresbou a vhodnými symboly.

Důležité zprávy odlišuj barvou, ikonou a textovým popisem.

Použij čitelné písmo s českou diakritikou.

Vytvoř vlastní sadu:

- Ikon.
- Tlačítek.
- Mapových symbolů.
- Značek jednotek.
- Ilustrací.
- Historických portrétů.
- Symbolů infrastruktury.
- Symbolů průmyslu.
- Symbolů počasí.
- Symbolů politických rozhodnutí.

## 12.2 Hlavní menu

Hlavní menu musí obsahovat:

- Nová hra.
- Pokračovat.
- Načíst hru.
- Hra více hráčů.
- Výuka.
- Vlastní scénáře.
- Modifikace.
- Historický přehled.
- Nastavení.
- Informace o hře.
- Ukončit.

Pozadí hlavního menu může zobrazovat vlastní animovaný historický atlas s postupně se měnícími trasami a mapovými značkami.

Přidej originální hudební doprovod.

## 12.3 Výběr kampaně

Při zahájení nové hry nabídni:

- Výběr scénáře.
- Výběr státu kliknutím na mapu.
- Vyhledání státu.
- Historické informace.
- Přehled vlády.
- Výchozí ekonomickou situaci.
- Přehled armády.
- Hlavní politické problémy.
- Dostupné spojence.
- Doporučenou obtížnost.
- Výběr strategických cílů.
- Výběr herních pravidel.

Podporuj historicky pravděpodobné chování AI i otevřenou alternativní historii.

## 12.4 Hlavní herní obrazovka

Střed obrazovky musí tvořit interaktivní mapa.

Na levé straně vytvoř úzký svislý pruh nástrojů.

Na pravé straně vytvoř výsuvný kontextový panel.

Ve spodní části vytvoř časovou osu dopravy, operací a závazků.

Vedle časové osy umísti:

- Datum.
- Čas.
- Pauzu.
- Rychlost hry.
- Přechod na aktuální den.
- Přehled důležitých událostí.

Kontextový panel bude zobrazovat informace o právě vybraném objektu.

Rozděl jej na karty:

- Stav.
- Příčiny.
- Možnosti.
- Historie.
- Související objekty.

Hráč musí mít možnost zobrazit vedle sebe dva panely při porovnávání variant.

Po uzavření panelu obnov předchozí pohled a výběr.

## 12.5 Obrazovky jednotlivých systémů

Vytvoř kompletní funkční obrazovky pro:

1. Vládu.
2. Politiku.
3. Zákony.
4. Diplomatické vztahy.
5. Aliance.
6. Obchod.
7. Ekonomiku.
8. Rozpočet.
9. Výstavbu.
10. Výrobu.
11. Výzkum.
12. Dopravu.
13. Zásobování.
14. Sklady.
15. Obyvatelstvo.
16. Mobilizaci.
17. Nábor.
18. Výcvik.
19. Editor vojenských útvarů.
20. Velitelství.
21. Pozemní operace.
22. Letecké operace.
23. Námořní operace.
24. Zpravodajství.
25. Okupační správu.
26. Vládní závazky.
27. Probíhající války.
28. Mírová jednání.
29. Historii událostí.
30. Statistické přehledy a grafy.

Každá obrazovka musí být propojena se skutečnou simulací.

Při provedení akce okamžitě aktualizuj všechny ovlivněné přehledy.

## 12.6 Kontextové informace

Každý důležitý údaj musí podporovat podrobnou vysvětlivku po najetí myší.

Vysvětlivka má podle potřeby obsahovat:

- Aktuální hodnotu.
- Maximální hodnotu.
- Základní hodnotu.
- Pozitivní modifikátory.
- Negativní modifikátory.
- Výpočet výsledku.
- Příčiny problému.
- Možnosti nápravy.
- Odkaz na související herní obrazovku.

Umožni připnutí vysvětlivky.

Příklad skutečného hlášení:

„Sedlo dnes dostalo 2 ze 6 zásilek. Další 2 vzala posádka z rezervy. Na mostě zbývá 0 volných míst. Hrádek dnes využil 4.“

Nabídni dostupné akce:

- Ukázat trasu.
- Změnit přednost.
- Porovnat zítřek.
- Zobrazit sklad.
- Zkontrolovat stavbu.

## 12.7 Systém upozornění

Vytvoř několik úrovní závažnosti:

- Informace.
- Doporučení.
- Varování.
- Kritická situace.
- Událost vyžadující rozhodnutí.

Automaticky seskupuj opakující se upozornění se stejnou příčinou.

Při kliknutí na upozornění zaměř odpovídající místo na mapě nebo otevři související obrazovku.

Umožni hráči určit, které druhy událostí budou automaticky pozastavovat hru.

## 12.8 Ovládání

Výchozí ovládání:

- Levé tlačítko myši vybírá objekt.
- Tažení levým tlačítkem vybírá skupinu.
- Pravé tlačítko otevírá nabídku kontextových rozkazů.
- Kolečko myši přibližuje a oddaluje mapu.
- Prostřední tlačítko posouvá mapu.
- WASD posouvá mapu.
- Mezerník pozastavuje hru.
- Čísla 1 až 5 mění rychlost.
- F otevírá vyhledávání.
- Tab přepíná upozornění.
- Escape zavírá aktuální panel.
- Shift rozšiřuje výběr.
- Ctrl umožňuje ovládat uložené skupiny.

Umožni změnu všech klávesových zkratek.

Při psaní do textového pole musí být herní zkratky deaktivované.

## 12.9 Přístupnost

Podporuj:

- Zvětšení textu.
- Změnu měřítka rozhraní.
- Alternativní barevné palety.
- Režimy pro různé druhy barvosleposti.
- Ovládání klávesnicí.
- Omezení animací.
- Nastavení množství upozornění.
- Přizpůsobení rychlosti pohybu kamery.
- Přizpůsobení velikosti mapových značek.

## 12.10 Zvukové prostředí

Vytvoř profesionální zvukový systém.

Implementuj:

- Originální hudební doprovod.
- Zvuk tlačítek.
- Zvuk výběru jednotek.
- Zvuk potvrzení rozkazu.
- Zvuk diplomatické zprávy.
- Zvuk dokončení výzkumu.
- Zvuk dokončení výroby.
- Zvuk výstavby.
- Zvuk železniční dopravy.
- Vzdálené zvuky konfliktu.
- Zvuky leteckých operací.
- Zvuky počasí.
- Zvuky přístavu.
- Kritická upozornění.

Zvuk prostředí přizpůsob vzdálenosti kamery a aktuálně sledované oblasti.

Přidej samostatnou regulaci hlasitosti hudby, prostředí, akcí a upozornění.

Každý důležitý zvuk musí mít také vizuální odezvu.

## 12.11 Výukový režim

Vytvoř interaktivní výukový režim, který bude hráče postupně seznamovat s jednotlivými systémy.

Prvních deset minut výuky zaměř na scénář Most u Lhoty.

Hráč se naučí:

1. Pohybovat mapou.
2. Vybírat objekty.
3. Číst hodnoty zásobování.
4. Rozpoznat přetížený most.
5. Změnit prioritu.
6. Zahájit výstavbu.
7. Spustit čas.
8. Vyhodnotit denní výsledky.
9. Zjistit příčinu problému.
10. Opakovat scénář s jiným rozhodnutím.

Výuka musí reagovat na skutečný stav hry.

Pokud hráč splní úkol jiným platným způsobem, uznej jeho řešení.

Přidej vyhledatelnou herní encyklopedii všech důležitých pojmů.

---

# 13. UMĚLÁ INTELIGENCE

Umělá inteligence je jednou z nejdůležitějších částí hry.

Každý nehráčský stát musí samostatně řídit svou ekonomiku, diplomacii, politiku, výzkum a vojenské síly.

Použij víceúrovňovou rozhodovací architekturu.

Pro běžné fungování hry nevyžaduj externí jazykový model, připojení k internetu ani placené API.

## 13.1 Strategická AI

Každý stát bude mít vlastní strategický profil.

Strategická AI bude vyhodnocovat:

- Bezpečnost státu.
- Ekonomickou sílu.
- Dostupné zdroje.
- Vojenské možnosti.
- Hrozby ze zahraničí.
- Politické cíle.
- Potřeby obyvatelstva.
- Diplomatické příležitosti.
- Stav spojenců.
- Dlouhodobé cíle.

Strategická AI bude přehodnocovat své cíle každý měsíc a při zásadní změně situace.

## 13.2 Ekonomická AI

Ekonomická AI musí:

- Vyhodnocovat nedostatek surovin.
- Spravovat státní rozpočet.
- Plánovat výstavbu.
- Přidělovat pracovní sílu.
- Rozhodovat o dovozu.
- Optimalizovat výrobní linky.
- Udržovat rezervní zásoby.
- Opravovat poškozenou infrastrukturu.
- Přizpůsobovat ekonomiku válce.
- Připravovat poválečnou obnovu.

AI nesmí vyrábět vybavení bez potřebných surovin nebo prostředků.

## 13.3 Politická AI

Politická AI například rozhoduje:

- Které zákony přijmout.
- Které ministry jmenovat.
- Jak reagovat na nespokojenost.
- Kdy mobilizovat.
- Jak řešit politickou krizi.
- Které státní projekty podpořit.
- Jak plnit nebo vyjednávat závazky.

## 13.4 Diplomatická AI

Diplomatická AI musí analyzovat jednotlivé nabídky podle vlastních zájmů.

Rozhodnutí o přijetí smlouvy může zohlednit:

- Výhodnost.
- Bezpečnost.
- Politickou přijatelnost.
- Náklady.
- Dostupné kapacity.
- Předchozí chování partnera.
- Alternativní nabídky.
- Vztahy se spojenci.
- Riziko porušení smlouvy.

AI musí být schopná navrhovat vlastní diplomatické nabídky a protinávrhy.

## 13.5 Vojenská AI

Vojenská AI bude používat informace dostupné danému státu.

Musí umět:

- Vyhodnotit význam jednotlivých oblastí.
- Přidělovat jednotky velitelstvím.
- Plánovat obranu.
- Využívat dostupné zálohy.
- Přesouvat jednotky podle potřeb.
- Zajišťovat zásobování.
- Vyhodnotit proveditelnost vojenské operace.
- Zabránit zbytečnému přetížení infrastruktury.
- Rozpoznat hrozící izolaci vlastních jednotek.
- Přerušit neúspěšnou operaci.
- Organizovat ústup.
- Koordinovat pozemní, letecké a námořní síly.

## 13.6 Časové úrovně rozhodování AI

Měsíční plánovač:

- Strategické cíle.
- Politika.
- Dlouhodobé investice.
- Diplomatické směřování.

Týdenní plánovač:

- Výrobní priority.
- Zajištění dopravy.
- Rozmístění sil.
- Příprava operací.
- Přehodnocení proveditelných variant.

Denní plánovač:

- Přidělení zásob.
- Přidělení rezerv.
- Aktualizace rozkazů.
- Reakce na výpadky.

Hodinová reakce:

- Neočekávaný kontakt.
- Ztráta důležitého uzlu.
- Hrozící izolace.
- Přerušení zásobování.
- Mimořádná událost.

## 13.7 Rozhodovací model AI

Použij systém hodnocení užitku jednotlivých akcí.

Každá kandidátní akce musí obsahovat:

- Požadované prostředky.
- Předpokládaný přínos.
- Předpokládanou cenu.
- Riziko.
- Potřebný čas.
- Politické následky.
- Dopad na zásobování.
- Dopad na dlouhodobé cíle.

Nejdříve odstraň neproveditelné možnosti.

Poté seřaď zbývající možnosti podle váženého hodnocení.

Zabraň tomu, aby AI neustále přepínala mezi téměř stejně výhodnými plány.

Změnu aktivního plánu proveď tehdy, když:

- Nový plán poskytuje alespoň o 15 % vyšší užitek při kladném skóre původního plánu.
- Původní plán nelze dokončit.
- Nastala mimořádná situace.
- Výrazně se změnily dostupné informace.

## 13.8 Profily států

Vytvoř různé strategické profily AI.

Například:

- Průmyslová velmoc.
- Ostrovní obchodní stát.
- Země závislá na dovozu.
- Vnitrozemský obránce.
- Ohrožený malý stát.
- Regionální mocnost.
- Koloniální mocnost.
- Země v politické krizi.
- Exilová vláda.

Každý profil bude mít jiné strategické priority, toleranci rizika, preference při vyjednávání a podmínky pro mír.

## 13.9 Obtížnost

Podporuj minimálně pět úrovní obtížnosti.

- Začátečník.
- Snadná.
- Normální.
- Těžká.
- Expertní.

Obtížnost bude ovlivňovat zejména kvalitu plánování, hloubku výhledu, četnost chyb a koordinaci AI.

AI na normální obtížnosti musí používat stejná pravidla a dostupné informace jako lidský hráč.

Skryté informace o nepřátelských jednotkách nesmí být automaticky dostupné AI.

## 13.10 Automatizace pro hráče

Hráč bude moci delegovat jednotlivé části řízení státu.

Například:

- Automatické opravy.
- Automatický dovoz.
- Automatické doplňování jednotek.
- Automatickou správu zásob.
- Automatickou správu letectva.
- Automatické řízení vybraného velitelství.
- Automatické předkládání návrhů výroby.

Každá automatizace musí mít nastavitelné limity a možnost okamžitého vypnutí.

---

# 14. TECHNICKÁ ARCHITEKTURA

## 14.1 Doporučená technologie

Pokud projekt nemá již zavedený funkční technologický základ, použij:

- Godot Engine 4 ve vydání .NET.
- C#.
- Kompatibilní stabilní .NET SDK.
- Nativní 2D mapu.
- Vlastní vykreslování mapových vrstev.
- Godot Control pro uživatelské rozhraní.
- JSON pro herní data a definice.
- Vhodný relační nebo binární formát pro rozsáhlé uložené hry.
- Automatizované testy pomocí vhodného .NET testovacího frameworku.

Před implementací ověř kompatibilitu nástrojů a používaných verzí.

Cílové platformy:

- Windows.
- macOS včetně Apple Silicon.
- Linux.

Odděl simulační jádro od grafického enginu.

Hlavní simulace musí být schopna fungovat samostatně bez spuštěného grafického rozhraní.

## 14.2 Struktura projektu

Vytvoř přehlednou modulární strukturu podobnou této:

```text
KrehkeHranice/
├── src/
│   ├── Simulation/
│   │   ├── Core/
│   │   ├── Time/
│   │   ├── World/
│   │   ├── Geography/
│   │   ├── Countries/
│   │   ├── Politics/
│   │   ├── Diplomacy/
│   │   ├── Economy/
│   │   ├── Population/
│   │   ├── Construction/
│   │   ├── Production/
│   │   ├── Research/
│   │   ├── Logistics/
│   │   ├── Transportation/
│   │   ├── Military/
│   │   ├── LandCombat/
│   │   ├── AirCombat/
│   │   ├── NavalCombat/
│   │   ├── Intelligence/
│   │   ├── Weather/
│   │   ├── Events/
│   │   ├── Occupation/
│   │   ├── Peace/
│   │   ├── AI/
│   │   ├── Commands/
│   │   └── Statistics/
│   ├── Content/
│   │   ├── Loading/
│   │   ├── Validation/
│   │   ├── Localization/
│   │   └── Schemas/
│   ├── Runner/
│   ├── Client/
│   │   ├── Scenes/
│   │   ├── Map/
│   │   ├── Rendering/
│   │   ├── Camera/
│   │   ├── Input/
│   │   ├── UI/
│   │   ├── Audio/
│   │   └── Assets/
│   └── Session/
│       ├── Multiplayer/
│       ├── SaveSystem/
│       └── Replay/
├── data/
│   ├── countries/
│   ├── map/
│   ├── regions/
│   ├── sectors/
│   ├── resources/
│   ├── buildings/
│   ├── technologies/
│   ├── equipment/
│   ├── units/
│   ├── commanders/
│   ├── governments/
│   ├── events/
│   ├── scenarios/
│   └── localization/
├── assets/
│   ├── graphics/
│   ├── icons/
│   ├── portraits/
│   ├── textures/
│   ├── music/
│   └── sounds/
├── mods/
├── tests/
│   ├── Unit/
│   ├── Integration/
│   ├── Simulation/
│   ├── Performance/
│   └── Scenarios/
├── tools/
├── docs/
├── README.md
└── CHANGELOG.md
```

Strukturu můžeš přizpůsobit potřebám skutečného projektu, pokud zachováš jasné oddělení odpovědností jednotlivých částí.

## 14.3 Hlavní datové objekty

Navrhni minimálně následující hlavní třídy nebo datové struktury:

- GameState
- World
- GameClock
- Country
- Government
- Cabinet
- PoliticalParty
- Politician
- Region
- Sector
- Terrain
- WeatherCell
- MapNode
- Connection
- Railway
- Road
- Bridge
- Port
- Airfield
- Warehouse
- Inventory
- Resource
- PopulationAccount
- Budget
- BudgetEntry
- Facility
- Building
- ConstructionProject
- ProductionLine
- ProductionOrder
- EquipmentType
- EquipmentBatch
- ResearchProject
- Technology
- Doctrine
- Shipment
- TransportPool
- Route
- Demand
- CapacityReservation
- Division
- Formation
- Battalion
- SupportComponent
- Army
- ArmyGroup
- Commander
- MilitaryOrder
- Operation
- OperationPhase
- OperationCondition
- Engagement
- AirWing
- AirMission
- Aircraft
- Ship
- Fleet
- TaskForce
- NavalMission
- IntelligenceReport
- DiplomaticOffer
- Treaty
- Alliance
- Promise
- Conflict
- Occupation
- PeacePackage
- GameEvent
- Decision
- Objective
- AIController
- StrategicPlanner
- EconomicPlanner
- MilitaryPlanner
- Command
- ChangeSet
- PlayerView
- Explanation
- SaveHeader
- ScenarioManifest

Každý objekt musí mít jasně definovanou odpovědnost.

Vyhni se jedné obrovské třídě obsahující veškerou herní logiku.

## 14.4 Datově řízený vývoj

Herní obsah ukládej odděleně od zdrojového kódu.

Samostatné datové soubory musí obsahovat:

- Státy.
- Historické scénáře.
- Vojenské jednotky.
- Výrobky.
- Výzkum.
- Budovy.
- Terény.
- Zákony.
- Události.
- Vojenské doktríny.
- Politické představitele.
- Vlastnosti velitelů.
- Ekonomické parametry.
- Konfigurační hodnoty.

Úprava ceny budovy, vlastností jednotky nebo podmínek události nesmí vyžadovat přepisování celého zdrojového kódu.

Vytvoř validační nástroje, které při načítání odhalí neexistující odkazy, duplicitní identifikátory, chybějící data a neplatné hodnoty.

## 14.5 Tok herních příkazů

Použij jednosměrný tok dat.

Hráč provede akci v rozhraní.

Rozhraní vytvoří příkaz.

Simulace ověří oprávnění, dostupnost příslušných prostředků a platnost příkazu.

Simulace provede změnu stavu.

Simulace vytvoří přehled změn a jejich důvodů.

Rozhraní zobrazí aktualizovaný stav.

Uživatelské rozhraní nesmí samostatně přidávat zásoby, měnit peníze nebo rozhodovat výsledky bojů.

Příklad příkazu:

```json
{
  "schema": 1,
  "player": "host",
  "sequence": 1,
  "executeAtHour": 0,
  "type": "StartProject",
  "payload": {
    "project": "detour",
    "crew": "crew_1"
  }
}
```

Každý příkaz musí obsahovat unikátní pořadové číslo.

Opakované přijetí stejného příkazu nesmí způsobit jeho opakované provedení.

## 14.6 Pořadí simulačního kroku

Každou herní hodinu zpracuj systémy ve stabilním a zdokumentovaném pořadí.

1. Aktivuj dokončené stavby.
2. Zpracuj časově podmíněné změny světa.
3. Zpracuj příkazy hráčů.
4. Aktualizuj počasí.
5. Zpracuj dostupné zásilky a vykládku.
6. Proveď rezervace přepravní kapacity.
7. Aktivuj platné vojenské rozkazy.
8. Vyhodnoť pohyb.
9. Aktualizuj pozorování.
10. Vyhodnoť kontakty.
11. Spočítej účinky vojenských střetů.
12. Aplikuj souběžné změny.
13. Zpracuj příslušnou spotřebu.
14. Aktualizuj výrobu a výstavbu.
15. Aktualizuj výzkum a výcvik.
16. Zpracuj splatné smlouvy a události.
17. Aktualizuj politickou situaci.
18. Aktualizuj pohled dostupný jednotlivým hráčům.
19. Vyhodnoť reakce AI.
20. Ověř bilanční a stavová pravidla.
21. Ulož historii změn.
22. Připrav data pro vykreslení.
23. Posuň čas na další hodinu.

Denní, týdenní a měsíční systémy spouštěj pouze v příslušných intervalech.

Zabraň dvojímu započtení denní a hodinové spotřeby stejného předmětu.

---

# 15. UKLÁDÁNÍ, MULTIPLAYER A MODIFIKACE

## 15.1 Opakovatelnost simulace

Pro hlavní simulační výpočty používej celočíselné hodnoty nebo pevnou desetinnou přesnost s přenosem zbytků.

Definuj jednotné zaokrouhlování.

Používej oddělené generátory náhodných čísel pro:

- Počasí.
- Politické události.
- Rozhodování AI.
- Vojenské střety.
- Další náhodné události.

Každý generátor musí mít uložitelný stav.

Stejný výchozí stav a stejné časované příkazy musí vytvořit stejný výsledek simulace.

Výsledky nesmějí záviset na pořadí položek v nesetříděném slovníku ani na rychlosti počítače.

## 15.2 Ukládání hry

Implementuj:

- Ruční ukládání.
- Automatické ukládání.
- Rychlé uložení.
- Rychlé načtení.
- Tři střídající se automatické pozice.
- Obnovitelnou zálohu.
- Přehled uložených her.
- Informace o verzi uložené hry.
- Náhled mapy uložené kampaně.
- Kontrolu kompatibility.
- Migraci starších verzí.

Uložená hra musí obsahovat:

- Herní datum a čas.
- Stav všech států.
- Stav všech regionů.
- Stav všech sektorů.
- Vojenské jednotky.
- Velitele.
- Vybavení.
- Ekonomiku.
- Výrobní linky.
- Výzkum.
- Stavby.
- Sklady.
- Zásilky na cestě.
- Rezervace dopravy.
- Politické závazky.
- Diplomatické nabídky.
- Válečné konflikty.
- Historii událostí.
- Rozpracované operace.
- Stav AI.
- Stav generátorů náhody.
- Zpravodajské informace.
- Naplánované příkazy.
- Aktivní modifikace.
- Zbytky matematických výpočtů.

Uložení nejdříve zapisuj do dočasného souboru.

Ověř jeho zpětné načtení a teprve poté nahraď předchozí uloženou verzi.

Poškozené uložení nesmí zničit poslední funkční zálohu.

## 15.3 Multiplayer

Vytvoř síťovou hru pro 2 až 8 hráčů.

Podporuj:

- Lokální síť.
- Přímé připojení.
- Soukromou herní místnost.
- Kooperativní hru.
- Soutěžní hru.
- Pozorovatelský režim.
- Výběr států.
- Připravenost hráčů.
- Nastavení scénáře.
- Nastavení pravidel.
- Synchronizaci herního času.
- Síťovou pauzu.
- Obnovení spojení.
- Ukládání společné kampaně.
- Pokračování rozehrané hry.

Použij architekturu s autoritativním hostitelem.

Hostitel bude provozovat rozhodující simulaci světa.

Ostatní hráči budou odesílat herní příkazy a přijímat pouze informace, ke kterým mají přístup.

Neposílej klientovi skryté údaje protivníků, pokud je nemá podle pravidel hry znát.

Umožni více hráčům řídit jednu vládu rozdělením odpovědností.

Například:

- První hráč řídí politiku a diplomacii.
- Druhý hráč řídí ekonomiku.
- Třetí hráč řídí pozemní armádu.
- Čtvrtý hráč řídí letectvo a námořnictvo.

Před začátkem hry ověř kompatibilitu verzí a použitých herních dat.

Vyřeš konflikty při současném vydání rozkazů.

Při ztrátě spojení nabídni možnost opětovného připojení.

Po pádu hostitele umožni obnovit předchozí relaci z posledního platného uložení.

Celá hra jednoho hráče musí fungovat bez internetového připojení a bez povinného uživatelského účtu.

## 15.4 Modifikace

Vytvoř podporu pro uživatelské úpravy hry.

Umožni vytvářet vlastní:

- Státy.
- Scénáře.
- Události.
- Politické představitele.
- Technologie.
- Vybavení.
- Jednotky.
- Budovy.
- Herní pravidla.
- Lokalizace.
- Grafické podklady.

Každá modifikace bude obsahovat manifest s názvem, verzí, autorem, popisem, požadovanou verzí hry a závislostmi.

Vytvoř správce modifikací s možností aktivace, deaktivace a změny pořadí načítání.

Používej omezenou datovou strukturu pro definování podmínek a účinků událostí.

Nespouštěj libovolný programový kód z datových balíčků.

Při neplatné modifikaci zobraz konkrétní chybu včetně názvu souboru a problematického pole.

Připrav dvě ukázkové modifikace.

První přidá novou povodeň do krátkého scénáře.

Druhá změní cenu výstavby objížďky.

---

# 16. OPTIMALIZACE, VÝKON A VÝVOJOVÉ NÁSTROJE

Hra musí být od začátku navržena pro rozsáhlou simulaci.

## 16.1 Optimalizace simulace

Odděl simulační logiku od vykreslování.

Nepoužívej samostatnou grafickou herní instanci pro každého jednotlivého vojáka, obyvatele nebo přepravovanou zásilku.

Používej vhodné datové struktury.

Optimalizuj:

- Vyhledávání sousedních sektorů.
- Hledání dopravních tras.
- Vyhodnocování viditelnosti.
- Aktualizaci zásobování.
- Přepočty AI.
- Aktualizaci mapy.
- Vykreslování jednotek.
- Výpočty ekonomiky.
- Zpracování událostí.
- Ukládání a načítání.

Přepočítávej pouze oblasti a systémy, které se skutečně změnily.

Používej mezipaměť pro opakovaně použitelné výsledky, pokud lze zaručit jejich platnost.

Náročné výpočty rozděl mezi více procesorových jader tam, kde je možné zachovat stabilní výsledky simulace.

## 16.2 Optimalizace mapy

Mapu rozděl na vykreslované části.

Používej:

- Vykreslování pouze viditelných oblastí.
- Seskupování objektů při oddálení.
- Různé úrovně detailů.
- Vlastní mapové vrstvy.
- Efektivní vykreslování hranic.
- Aktualizaci pouze změněných sektorů.
- Opakované využívání grafických prostředků.

Nevytvářej tisíce samostatných uživatelských tlačítek pro jednotlivé mapové sektory.

Pro výběr sektorů použij vhodné prostorové indexování a geometrické testy.

## 16.3 Výkonnostní cíle

Jako výchozí referenční počítač použij:

- Šestijádrový procesor.
- 16 GB operační paměti.
- Grafickou kartu střední třídy.
- Rozlišení 1920 × 1080.

Cílové hodnoty:

- Plynulý pohyb mapy při 60 snímcích za sekundu.
- 95. percentil odezvy výběru pod 100 ms.
- Minimálně 24 herních hodin za sekundu při nejvyšší rychlosti bez vykreslování.
- Stabilní využití operační paměti při dlouhých kampaních.
- Žádné zásadní zamrzání rozhraní při denním přepočtu.

Tyto hodnoty představují výkonnostní cíle.

Nikdy je nevydávej za skutečně naměřené výsledky, dokud neproběhne odpovídající měření.

## 16.4 Zátěžový scénář

Vytvoř automatický zátěžový scénář obsahující:

- 60 vlád.
- 4 800 pozemních sektorů.
- 3 000 pozemních útvarů.
- 300 leteckých skupin.
- 150 námořních svazů.
- 10 000 aktivních zásilek.
- Několik probíhajících válek.
- Aktivní diplomacii.
- Aktivní výrobní linky.
- Aktivní politické rozhodování.
- Dynamické počasí.

Změř minimálně 30 herních dní ve třech opakováních.

Zaznamenej:

- Čas simulačního kroku.
- Čas logistických výpočtů.
- Čas rozhodování AI.
- Čas vykreslování.
- Využití operační paměti.
- Čas ukládání.
- Čas načítání.
- Největší zjištěná výkonnostní omezení.

Před každou optimalizací ověř její potřebu měřením.

Po optimalizaci ověř, že se nezměnily výsledky simulace.

## 16.5 Vývojové nástroje

Vytvoř diagnostický režim obsahující:

- Statistiky simulace.
- Přehled výkonu.
- Zobrazení jednotlivých zásilek.
- Zobrazení všech rezervací.
- Přehled změn zásob.
- Vysvětlení rozhodnutí AI.
- Přehled aktuálních rozkazů.
- Informace o chybějících dopravních trasách.
- Historii změn hodnot.
- Validaci dat.
- Kontrolu ekonomické bilance.
- Zastavení simulace při porušení pravidla.
- Export výsledků do CSV.
- Přehled chyb a výjimek.

Ve standardní hře nesmí být zpřístupněny skryté informace z diagnostických nástrojů.

---

# 17. POVINNÉ POŘADÍ VÝVOJE

Celý projekt rozděl do následujících etap.

V každé etapě zachovej funkčnost předchozích etap.

Nevytvářej obrovské množství nepřipojených systémů bez možnosti je spustit a otestovat.

## ETAPA M0 – Základní projekt a simulační jádro

Vytvoř:

- Strukturu repozitáře.
- Projekt v Godotu.
- Samostatnou C# knihovnu simulace.
- Konzolovou aplikaci pro testování.
- Automatické testy.
- Načítání JSON dat.
- Herní čas.
- Základní systém příkazů.
- Datové modely.
- První scénář Most u Lhoty.

Jako první implementuj pět dní zásobování z oddílu 5.

Vytvoř automatický test pro čtvrtý večer bez objížďky.

Potom jej splň skutečným výpočtem.

Implementuj všech šest kontrolních variant.

Po dokončení musí být možné spustit celý pětidenní scénář bez grafického rozhraní.

Připrav obdobné příkazy:

```sh
dotnet build
dotnet test
dotnet run --project src/Runner -- scenario data/scenarios/lhota.json --case 3 --days 5
```

Přizpůsob je skutečné struktuře projektu.

Podmínka dokončení:

Všech šest testovacích variant musí dávat správné výsledky a celý projekt se musí úspěšně sestavit.

## ETAPA M1 – První hratelná grafická verze

Vytvoř:

- Hlavní menu.
- Interaktivní mapu šesti uzlů.
- Kameru.
- Přibližování.
- Výběr objektů.
- Ovládání času.
- Zobrazení zásob.
- Zobrazení železnic.
- Zobrazení kapacity mostu.
- Změnu priorit.
- Zahájení výstavby.
- Denní výsledky.
- Závěrečné vyhodnocení.
- Možnost zopakovat scénář.
- Uložení a načtení.

Propoj grafiku se skutečným simulačním jádrem.

Podmínka dokončení:

Hráč musí být schopen dokončit první scénář pouze pomocí grafického rozhraní bez použití konzole.

## ETAPA M2 – Pozemní armáda a boj

Implementuj:

- Vojenské útvary.
- Vojenský pohyb.
- Soudržnost.
- Zkušenosti.
- Výcvik.
- Ztráty.
- Zásobování jednotek.
- Rozkazy.
- Zálohy.
- Terénní modifikátory.
- První bojový systém.
- Základní vojenskou AI.
- Desetidenní variantu Mostu u Lhoty.

Podmínka dokončení:

Hráč musí být schopen ubránit Sedlo nebo o něj přijít podle skutečných rozhodnutí a průběhu bojů.

## ETAPA M3 – Regionální kampaň

Vytvoř menší regionální mapu se čtyřmi funkčními vládami.

Implementuj:

- Správní oblasti.
- Obyvatelstvo.
- Hospodářství.
- Rozpočet.
- Průmysl.
- Výrobu.
- Výstavbu.
- Výzkum.
- Nábor.
- Výcvik.
- Vládní kabinet.
- Politické závazky.
- Obchod.
- Ekonomickou AI.
- Politickou AI.

Podmínka dokončení:

Odehraj automaticky alespoň 180 herních dní.

Změna dovozu musí ovlivnit výrobu, skladování, zásobování a následně skutečnou připravenost vojenského útvaru.

## ETAPA M4 – Diplomacie a úplný průběh konfliktu

Implementuj:

- Diplomatické nabídky.
- Aliance.
- Záruky.
- Vyhlášení války.
- Mobilizaci.
- Zpravodajství.
- Okupaci.
- Kapitulaci.
- Exil.
- Mírová jednání.
- Obnovu.
- Scénář Zimní kongres.

Podmínka dokončení:

Regionální kampaň musí být kompletně hratelná od mírového stavu přes vznik konfliktu až po ukončení války a poválečné vyhodnocení.

## ETAPA M5 – Letecké a námořní operace

Implementuj:

- Letiště.
- Letecké skupiny.
- Letecké mise.
- Leteckou podporu.
- Přístavy.
- Loděnice.
- Plavidla.
- Námořní svazy.
- Námořní mise.
- Konvoje.
- Námořní obchod.
- Námořní zásobování.
- Společné operace.
- Scénář Ostrovy v mlze.

Podmínka dokončení:

Hráč musí být schopen dokončit scénář Ostrovy v mlze a musí fungovat koordinace dopravy, námořnictva a letectva.

## ETAPA M6 – Velká mapa a výkon

Implementuj:

- Načítání velké mapy.
- Efektivní vykreslování mapových vrstev.
- Rozsáhlou logistickou síť.
- Globální AI.
- Výkonnostní testy.
- Automatické simulace.
- Editor a validační nástroje pro herní data.
- Základní prototyp síťové hry pro dva klienty.

Podmínka dokončení:

Velká mapa musí zvládnout zátěžový scénář bez zásadních chyb.

Musí být doloženo skutečné měření výkonu.

## ETAPA M7 – Kompletní světový obsah

Vytvoř:

- Kompletní globální mapu.
- Oba historické začátky.
- Všechny plánované státy.
- Historické hranice.
- Hlavní města.
- Regiony.
- Strategické suroviny.
- Historické politické představitele.
- Výchozí průmyslovou infrastrukturu.
- Výchozí dopravní sítě.
- Výchozí vojenské jednotky.
- Historické diplomatické vztahy.
- Unikátní události vybraných států.
- Dynamické krizové situace.
- Kompletní výzkumné obory.
- Grafické podklady.
- Zvuky a hudbu.

Podmínka dokončení:

Obě světové kampaně musí být hratelné od začátku do konce.

Každý hratelný stát musí mít platnou počáteční situaci a skutečnou možnost strategického rozhodování.

## ETAPA M8 – Multiplayer, modifikace a uživatelská přístupnost

Implementuj:

- Síťovou hru pro 2 až 8 hráčů.
- Kooperativní vedení jednoho státu.
- Soutěžní režim.
- Obnovení spojení.
- Synchronizaci světa.
- Správce modifikací.
- Ukázkové modifikace.
- Českou lokalizaci.
- Anglickou lokalizaci.
- Nastavení ovládání.
- Přístupnost.
- Kompletní interaktivní výuku.
- Herní encyklopedii.

Podmínka dokončení:

Musí fungovat síťová hra s osmi hráči nebo testovacími klienty.

Ověř načtení kampaně s vlastní modifikací i bez ní.

## ETAPA M9 – Dokončení a příprava vydání 1.0

Proveď:

- Kompletní kontrolu všech systémů.
- Odstranění závažných chyb.
- Vyvážení ekonomiky.
- Vyvážení vojenských jednotek.
- Vyvážení výzkumu.
- Vyvážení AI.
- Kontrolu historických scénářů.
- Kontrolu všech obrazovek.
- Kontrolu lokalizace.
- Optimalizaci výkonu.
- Uživatelské testování.
- Kontrolu ukládání.
- Kontrolu multiplayeru.
- Kontrolu licencí.
- Vytvoření výsledných sestavení hry.

Připrav spustitelné verze pro Windows, macOS a Linux.

Nikdy nepovažuj export pro konkrétní platformu za ověřený, dokud nebyl skutečně vyzkoušen v odpovídajícím prostředí.

---

# 18. POVINNÉ PŘEJÍMACÍ TESTY

Pro každý test zaznamenej:

- Výchozí podmínky.
- Vstupní data.
- Provedené příkazy.
- Očekávaný výsledek.
- Skutečný výsledek.
- Verzi sestavení.
- Výsledek testu.
- Odkaz na záznam testu.

## T01 – Zásobovací scénář

Otestuj všech šest variant Mostu u Lhoty.

Ověř každodenní dodávky, čerpání rezerv, stav skladů, důvěru a podmínky úspěchu.

## T02 – Omezená přepravní kapacita

Vytvoř dvě souběžné žádosti o poslední dostupný dopravní prostředek.

Ověř, že nedojde k dvojímu přidělení.

Přeruš dopravní trasu a ověř správnou reakci zásilek na cestě.

## T03 – Výroba

Otestuj výrobní linku s denní normou 40, zapracováním 0,75, pracovní silou 0,8, energií 1 a cenou výrobku 10.

Výsledkem musí být 12 dokončených výrobků za pět dní při pevných parametrech.

Dále otestuj výpadek energie, změnu typu výroby a nedostatek materiálu.

## T04 – Obyvatelstvo

Proveď mobilizaci kvalifikovaných pracovníků.

Ověř správný pokles obsazení směn v průmyslu.

Proveď návrat části raněných.

Ověř zachování celkové bilance obyvatelstva.

## T05 – Bojový systém

Vytvoř dva stejné střety s obráceným pořadím jednotek v datovém souboru.

Výsledky musí být shodné.

Ověř výchozí hodinové hodnoty soudržnosti.

## T06 – Letecké a námořní operace

Otestuj:

- Nedostatek paliva.
- Nedostatečný dolet.
- Poškozené letiště.
- Přetížený přístav.
- Ztracený kontakt.
- Přerušení námořní trasy.
- Přesměrování konvoje.

## T07 – Diplomacie

Otestuj:

- Porušení závazku.
- Protinávrh.
- Odchod člena aliance.
- Aktivaci záruky.
- Vyhlášení války.
- Kapitulaci.
- Exilovou vládu.
- Mírovou dohodu.

Zabraň opakovanému udělení odměn a nekonečnému řetězení diplomatických reakcí.

## T08 – Skryté informace

Přesuň skryté jednotky protivníka bez změny pozorování.

Při stejném stavu generátoru náhodných čísel musí do získání nové informace zůstat rozhodování druhého státu stejné.

## T09 – Uložení a načtení

Ulož hru během aktivní přepravy, hlasování a vojenské operace.

Načti ji a pokračuj dalších 90 herních dní.

Porovnej výsledky se simulací bez přerušení.

Výsledky musí být shodné.

Otestuj také poškozený soubor uložené hry.

## T10 – Multiplayer

Otestuj:

- Připojení hráče.
- Odpojení hráče.
- Opětovné připojení.
- Duplicitní příkaz.
- Opožděný rozkaz.
- Změnu rychlosti.
- Síťovou pauzu.
- Uložení a obnovení kampaně.

Každý hráč smí získat pouze povolené informace.

## T11 – Historické scénáře

Ověř všechny hratelné státy v obou hlavních scénářích.

Každý stát musí mít:

- Platnou vládu.
- Platnou geografickou polohu nebo odpovídající exilový stav.
- Funkční ekonomiku vzhledem ke své situaci.
- Platný první úkol.
- Dostupné herní akce.
- Smysluplné možnosti pokračování.

Ověř také všechny tři krátké scénáře.

## T12 – Uživatelské rozhraní

Otestuj minimálně:

- 1280 × 720.
- 1920 × 1080.
- 2560 × 1440.
- Měřítko rozhraní 100 %.
- Měřítko rozhraní 125 %.
- Měřítko rozhraní 150 %.
- Ovládání myší.
- Ovládání klávesnicí.
- Alternativní barevné režimy.

Žádná důležitá tlačítka se nesmějí překrývat.

Texty musí zůstat čitelné.

Delší seznamy musí umožňovat posouvání.

## T13 – Dlouhodobá simulace

Proveď minimálně deset úplných automatických průchodů každého hlavního scénáře.

Zkontroluj:

- Záporné hodnoty zásob.
- Neplatné pozice jednotek.
- Zacyklení systémů.
- Neřešitelné mírové konference.
- Neomezený růst paměti.
- Chyby AI.
- Neplatné politické stavy.
- Nemožnost dokončit kampaň.
- Nekontrolovaný růst ekonomiky.
- Ztrátu důležitých dat.

Vyhodnoť rozmanitost výsledků.

## T14 – Instalace a výsledná sestavení

Na každé dostupné cílové platformě otestuj:

- Spuštění hry bez vývojářského prostředí.
- Hlavní menu.
- Změnu nastavení.
- Novou hru.
- Načtení mapy.
- Odehrání scénáře.
- Uložení.
- Ukončení hry.
- Opětovné spuštění.
- Načtení uložené hry.

## Uživatelské testování

Připrav postup pro vyzkoušení hry alespoň pěti novými hráči.

Cílem je, aby nejméně čtyři z pěti nových hráčů dokázali během deseti minut ve výukovém scénáři rozpoznat příčinu nedostatku a změnit výsledek.

Pokud skutečné uživatelské testování nemůžeš provést, označ jej jako neprovedené a připrav přesné pokyny pro jeho pozdější provedení.

---

# 19. DEFINICE KOMPLETNÍ HRY A PRAVIDLA DALŠÍ PRÁCE

Kompletní verze hry 1.0 musí obsahovat:

- Funkční hlavní menu.
- Výběr scénáře.
- Výběr státu.
- Kompletní světovou mapu.
- Dvě hlavní historické kampaně.
- Tři menší scénáře.
- Funkční všechny hratelné státy.
- Politický systém.
- Diplomatický systém.
- Aliance.
- Obchod.
- Ekonomiku.
- Rozpočet.
- Průmysl.
- Výstavbu.
- Výrobu.
- Výzkum.
- Obyvatelstvo.
- Mobilizaci.
- Výcvik.
- Pozemní armádu.
- Letectvo.
- Námořnictvo.
- Vojenské operace.
- Vojenské střety.
- Zásobování.
- Dynamické počasí.
- Zpravodajství.
- Okupaci.
- Exil.
- Kapitulaci.
- Mírová jednání.
- Poválečnou obnovu.
- Inteligentní protivníky.
- Dynamické události.
- Historické a alternativní možnosti vývoje.
- Ukládání a načítání.
- Multiplayer.
- Modifikace.
- Výuku.
- Herní encyklopedii.
- Nastavení.
- Zvuky.
- Hudbu.
- Originální grafiku.
- Českou a anglickou lokalizaci.
- Závěrečné vyhodnocení kampaně.
- Automatické testy.
- Vývojovou dokumentaci.
- Spustitelné sestavení hry.

Všechny systémy musí být skutečně propojené.

Hráč musí být schopen začít novou hru, vybrat si stát, připravit jeho ekonomiku, provádět výzkum, řídit diplomacii, organizovat armádu, účastnit se konfliktů, uzavírat mírové dohody a dokončit celou kampaň.

Žádná důležitá část nesmí být nahrazena nefunkčním tlačítkem, statickým obrázkem nebo textem oznamujícím, že funkcionalita bude doplněna později.

Vývojové prototypy jsou povolené během jednotlivých etap, ale musí být jasně označené a před dokončením verze 1.0 nahrazené skutečnými funkcemi.

## 19.1 Pravidla kvality zdrojového kódu

Dodržuj následující pravidla:

- Používej modulární architekturu.
- Nepiš jednu obrovskou třídu obsahující celou hru.
- Vyhýbej se duplicitní logice.
- Používej jasné názvy metod a proměnných.
- Odděluj simulaci od grafiky.
- Odděluj herní data od zdrojového kódu.
- Eviduj verze datových formátů.
- Zapisuj důležité matematické vzorce do dokumentace.
- Ošetřuj neplatné vstupy.
- Ošetřuj chybějící soubory.
- Vytvářej automatické testy.
- Pravidelně ověřuj sestavitelnost projektu.
- Zachovávej funkční předchozí části.
- Neukončuj práci při první běžné programátorské chybě.
- Chyby diagnostikuj, opravuj a znovu testuj.
- Při změnách zachovávej existující uživatelská data.

## 19.2 Pravidla předávání výsledků

Po každé pracovní relaci zapiš:

1. Co bylo dokončeno.
2. Co lze skutečně spustit.
3. Které soubory byly vytvořeny nebo upraveny.
4. Jaké testy byly provedeny.
5. Jakých výsledků testy dosáhly.
6. Které části zatím nebylo možné ověřit.
7. Jaké chyby stále existují.
8. V jaké vývojové etapě se projekt nachází.
9. Co je potřeba dokončit jako další.
10. Jak se aktuální verze hry spouští.

Pokud máš stále dostupnou kapacitu a nástroje pro další vývoj, pokračuj přímo na následující úkol.

Neptej se mě na schválení každého běžného programátorského rozhodnutí.

Samostatně řeš technické detaily v souladu s tímto zadáním.

Pokud narazíš na problém, zkus nejprve najít funkční řešení v rámci existujícího projektu.

Nevzdávej celý vývoj při problému v jedné jeho části.

Pokračuj ve všech ostatních nezávislých částech, které lze dokončit.

## 19.3 Pokračování při další pracovní relaci

Pokud se projekt otevře v nové konverzaci nebo nové relaci, nejprve načti:

- docs/BRIEF.cs.md
- docs/STATUS.md
- docs/RULES.md
- docs/TESTS.md
- docs/ARCHITECTURE.md
- docs/ROADMAP.md
- CHANGELOG.md
- Aktuální zdrojový kód projektu.

Ověř poslední úspěšný výsledek.

Najdi první nedokončenou podmínku vývojových etap M0 až M9.

Pokračuj přímo od posledního funkčního stavu.

Nezačínej celý projekt znovu, pokud již obsahuje funkční části.

## 19.4 Konečný výstup projektu

Po skutečném dokončení kompletní hry předej:

- Veškerý zdrojový kód.
- Kompletní projekt v Godotu.
- Všechna herní data.
- Grafické podklady.
- Zvukové podklady.
- Historické scénáře.
- Ukázkové modifikace.
- Automatické testy.
- Dokumentaci zdrojového kódu.
- Dokumentaci architektury.
- Návod ke spuštění.
- Návod k sestavení.
- Uživatelskou příručku.
- Návod k tvorbě vlastních scénářů.
- Přehled zdrojů a licencí.
- Přehled známých omezení.
- Poznámky k vydání.
- Výsledné spustitelné sestavení pro podporované platformy.

---

# ZÁVĚREČNÝ PŘÍKAZ

Nyní začni skutečně vytvářet tuto hru.

Nejdříve si přečti celé zadání a zkontroluj dostupné programovací prostředí, pracovní adresář a existující soubory.

Potom vytvoř potřebnou strukturu projektu a ulož toto zadání jako dlouhodobý vývojový dokument.

Pokud je projekt prázdný, začni etapou M0.

Jako první vytvoř funkční simulační jádro s herním časem, systémem příkazů, načítáním dat, dopravní sítí a pětidenním scénářem Most u Lhoty.

Použij výchozí data uvedená v oddílu 5.

Implementuj všech šest automatických testovacích variant.

Spusť testy, diagnostikuj případné chyby a oprav je.

Jakmile simulační jádro funguje správně, pokračuj etapou M1 a vytvoř první skutečně hratelnou grafickou verzi s interaktivní mapou.

Poté postupně pokračuj etapami M2, M3, M4, M5, M6, M7, M8 a M9.

Každou další část připojuj k existující funkční hře.

Nevytvářej pouze dlouhý plán toho, co by bylo možné naprogramovat. Začni vytvářet skutečné soubory, skutečný zdrojový kód a skutečnou fungující hru.

Konečným cílem tohoto projektu je rozsáhlá, propracovaná, profesionálně působící historická vojenská grand strategy hra s hlubokou ekonomickou, politickou, diplomatickou a vojenskou simulací, vysokou znovuhratelností a možností ovlivnit průběh světových dějin.

ZAČNI NYNÍ PRVNÍ VÝVOJOVOU ETAPOU.
