# Pravidla simulace

Popisuje, jak hra opravdu počítá. Čísla jsou z `data/rules/balance.json` a z kódu; když se liší text a kód, platí kód a jde o chybu dokumentace.

## 1. Jednotky

- Zboží v tisícinách jednotky; jedna jednotka je zhruba 500 tun. Milion lidí spotřebuje denně jednu jednotku potravin.
- Podíly v promile, soudržnost 0–100, lidé po jednotlivcích, peníze v milionech.
- Dělení se zaokrouhluje dolů, zbytek výroby zůstává rozdělaný do dalšího dne.

## 2. Pořadí výpočtu

Hodina má pevné pořadí: příkazy, počasí, zásilky, operace, pozemní boj, letectvo, námořnictvo, denní výpočty států, války a diplomacie, události, zjišťování, taktická AI, hodnocení. Denní výpočet státu číslo *i* běží v hodině *i* mod 24. Rychlost času ani snímková frekvence výsledek nemění.

## 3. Hospodářství a doprava

**Výrobní linka:** `denní práce = základ × zapracování × min(pracovní síla, energie)`. Základ jednoho závodu je 40. Zapracování začíná na 0,35, roste o 0,01 za plný den, nejvýš na 1. Přechod na příbuzný výrobek nechá 85 %, na jiný vrací 0,35. Materiál se odebere při zahájení kusu; bez něj se práce neschovává.

**Doprava:** kraje spojují tratě a silnice (14 a 5 jednotek denně na úroveň), přístavy 30 na úroveň. Zásilka rezervuje místo na každý den cesty zvlášť, takže dvě zásilky nikdy nedostanou totéž místo. Loď uveze 24 jednotek, vlak 22. Když se trasa přeruší, zásilka hledá objezd, nebo čeká a hra uvede důvod.

**Pořadí přepravy** volí vláda ze sedmi druhů: potraviny, závazky, průmysl, armáda, humanitární pomoc, obchod, stavby. Při nedostatku zůstává nastavený podíl kapacity civilistům.

**Porovnání plánů** spočítá dvě kopie světa na sedm dní. Živá hra ani její generátory náhody se nezmění.

**Lidé:** každý člověk je v jednom účtu (závislí, základní služby, dělníci, odborníci, nezaměstnaní, uprchlíci, nováčci, vojáci, zálohy, ranění, zajatci, padlí). Účty se denně kontrolují. Odvod bere nejdřív nezaměstnané, potom dělníky, a tím snižuje obsazení směn.

Kraj objednává spotřební zboží a náhradní díly na polovinu rezervy a navíc na dobu cesty: jeden den za každých 250 km nad 1 500 km od hlavního města, nejvýš 30 dnů. Nejmenší objednávka je 0,15 jednotky, jinak by se malé kraje nikdy nedočkaly. Dovoz počítá i s materiálem pro rozestavěné stavby.

## 4. Pozemní boj

Účinnost divize:

`E = stav × (0,4 + 0,6 × soudržnost) × (0,5 + 0,5 × zásobení) × (1 − 0,4 × únava)`

Ztráta soudržnosti za hodinu je `min(8, 2 × tlak soupeře / vlastní odpor)`. V kampani se násobí 0,18, protože sektory jsou velké a bitvy trvají dny. Obě strany se počítají ze stejného stavu a změny se použijí najednou; pořadí jednotek v datech výsledek nemění.

- Do boje se vejde jen část divizí podle šířky: rovina 4, průsmyk 2, víc při útoku z více směrů. Ostatní čekají v záloze.
- Pod 20 % soudržnosti divize ustupuje. Bez cesty k ústupu složí zbraně.
- **Vzdálenost od základen:** útok na cizí území slábne o 6 % za každých 100 km nad 250 km od nejbližší základny, nejvýš o 48 %. Základnou je území spojenců a vlastní území, dobytý kraj po 150 dnech držení a dobytý přístav po 45 dnech. Hodnoty jsou herní odhad a leží v `data/rules/balance.json` (`stretch_*`, `base_*`).
- **Obklíčení:** jednotky odříznuté od zásob se pokusí společně probít nejslabším místem k zásobovanému území. Pokud do 25 dnů neuspějí a dojdou jim zásoby, vzdají se.
- Terén, řeka, opevnění, zakopání, denní doba, počasí, letecká podpora, ženisté, velitel a doktríny mění tlak nebo odpor.
- Ztráty se dělí na 30 % padlých, 52 % raněných a 18 % nezvěstných. Ranění se vracejí průměrně po 60 dnech.
- Každé hlášení o bitvě uvádí tři hlavní příčiny výsledku.

**Zásobení:** divize odebírá ze skladu kraje, zásobu má na sedm dní. Vzdálenost od skladu a volná doprava rozhodují, kolik dostane.

**Operace** mají fáze. Fáze začne, když platí její podmínky: zásoby, soudržnost, stav, počasí, denní světlo, kontrola území, krytí ze vzduchu, vláda na moři, nejvyšší ztráty, datum a další. Nesplněný rozkaz vždy uvede podmínku a její současnou hodnotu.

- **Porovnání.** Číselná podmínka se porovnává slovy alespoň (`>=`), víc než (`>`), nejvýš (`<=`), méně než (`<`) nebo přesně (`=`), podmínka ano/ne slovy platí a neplatí. Nová podmínka zahájení čeká na dobrý stav (soudržnost alespoň 70 %), nová podmínka ukončení a ústupu na špatný (soudržnost méně než 30 %). Ztráty a čas ukončují fázi, když narostou.
- **Doba trvání.** Podmínka může platit až po zadaném počtu hodin bez přestávky (nejvýš 240). Jedna hodina, kdy neplatí, počítání vrátí na začátek. Pauza operace se do doby nepočítá. Příklad: ustoupit, když soudržnost klesne pod 30 %, nebo když je zásobení šest hodin pod 50 %.
- **Jedna nebo všechny.** Fáze začne, až platí všechny podmínky zahájení. Na ukončení nebo ústup stačí jedna.
- **Cíle.** Pozemní fáze míří na sektory. Letecká fáze míří na kraje, nebo na moře. Nad pevninou křídla létají nad celou leteckou oblastí kraje. Neplatný cíl se neschválí.
- **Letecká fáze** potřebuje přiřazená křídla. Úkol dostanou podle druhu letadel: stíhačky vzdušnou převahu, bombardéry podporu vojsk, průzkum průzkum, námořní letadla nad mořem hlídku. Schválí se, jen když aspoň jedno křídlo k cíli doletí a úkol umí. Dokončí se, až křídla úkol plní stanovený počet dní (bez zadání tři). Hodiny bez paliva, dráhy nebo letadel se nepočítají; čekání na počasí ano. Když křídla nelétají ani dva týdny po termínu, fáze se nezdaří. Po úspěchu křídla v úkolu pokračují, po neúspěchu nebo zrušení odpočívají.

**Bojové plány hráče:**

- Divize s rozkazem v plánu drží svá místa. Když má plán útok a neběží, roste jí bonus nejméně o 2,4 % denně do stropu 15 až 30 %; rychlost i strop zvyšuje plánování velitele, strop také doktríny. Po spuštění plánu bonus klesá o 0,8 % denně.
- Opatrný útok potřebuje 80 % soudržnosti a převahu 1,7 : 1, vyvážený 60 % a 1,2 : 1, útočný 40 % a 0,8 : 1. Útočný vyráží i se zásobami od 30 % (jinak 45 %).
- Generál zvládne 24 divizí, při obraně území 72, maršál pět armád. Nad mez se bonus velitele ředí.
- Velitelské body: na začátku 50, nejvýš 200, přibývá 0,35 denně a ve válce o 0,15 víc. Nový velitel stojí 5 bodů a za každého dalšího o 5 víc, povýšení 30 bodů a jednu úroveň.
- Zvláštní rozkazy trvají sedm dní a armáda má nejvýš jeden. Každému generálovi patří první tři, ostatní odemyká vlastnost:

  | Rozkaz | Body | Vlastnost | Účinek |
  |---|---|---|---|
  | Štábní plán | 25 | – | příprava dvakrát rychleji |
  | Útok za každou cenu | 40 | – | tlak +20 %, soudržnost neklesá, divize neustoupí; dvojnásobné ztráty, klesá podpora války |
  | Do posledního muže | 40 | – | odpor +20 %, soudržnost neklesá; dvojnásobné ztráty, klesá podpora války |
  | Průzkumný útok | 20 | Velitel pěchoty | útočící divize zůstane zakopaná, tlak −25 % |
  | Obléhací dělostřelectvo | 40 | Dobyvatel pevností | útok na opevnění +30 %, pevnost se ničí pětkrát rychleji |
  | Provizorní mosty | 25 | Ženista | postih za řeku klesne o 18 procentních bodů |
  | Zásoby navíc | 30 | Zásobovač | spotřeba zásob −45 % |
  | Kluzáky | 30 | Velitel výsadků | poloviční počet letadel, poloviční ztráty, víc soudržnosti po dopadu |
  | Plán vylodění | 25 | Velitel vylodění | příprava vylodění dvakrát rychleji |

- Vlastnosti velitele: jedno místo na první úrovni a další na každé druhé. Pokročilá vlastnost potřebuje základní nebo zkušenost z terénu (60 bitev), čtyři jsou jen pro polní maršály. V boji přidávají 6 až 15 % podle druhu divize, útoku, opevnění, řeky nebo terénu; maršál jimi pomáhá z poloviny. Admirálovy vlastnosti mění hledání, palbu, boj proti ponorkám nebo utrpěné škody.
- **Povaha a původ.** Tyhle vlastnosti si velitel přináší, nedají se naučit a nezabírají místo. Smyšlený velitel dostane losem jednu povahu a v každém třetím případě i tradici svého státu. Skutečné osoby mají jen to, co je o jejich dráze doložené.

  | Vlastnost | Kdo | Co dělá |
  |---|---|---|
  | Odvážný / Opatrný | kdokoli | útok +4 % a obrana −4 %, nebo naopak |
  | Útočný / Neústupný stratég | kdokoli | s úrovní spíš roste útok a plánování, nebo obrana a zásobování |
  | Stará garda / Učenlivý | kdokoli | zkušenosti −25 % / +15 % |
  | Politické styky | kdokoli | povýšení na maršála za polovinu |
  | tradice státu | Japonsko, Německo, SSSR, Finsko, nové státy, koloniální mocnosti, USA, Čína, Austrálie a Nový Zéland | jeden menší bonus: příprava, strop přípravy, ceny rozkazů, les a bažiny, vlastní půda, poušť a džungle, zásoby, soudržnost, nebo vylodění |
  | Průkopník tanků, Pouštní liška, Velitel horských vojsk | jednotlivé osoby | rychlé divize +6 %, poušť +10 %, hory +8 % |

- **Velitelé divizí.** Každá divize má svého velitele. Sám bonus nedává. Zkušenost (0 až 1000) získá za každých šest hodin boje 1, za čin divize 15 a za medaili 100. Povýšením se z něj stane generál: začíná na úrovni 1 a za každých 200 zkušeností má o úroveň víc, nejvýš 4. Od 200 zkušeností má také vlastnost podle druhu divize. Stojí stejně velitelských bodů jako dosud nový generál a divize dostane nového velitele. Tlačítko Nový generál povýší nejzkušenějšího.
- **Činy a medaile.** Divize si zapíše podíl na obsazení hlavního města nebo města nad 400 tisíc obyvatel, prolomení obrany po sedmi dnech, udržení pozic proti přesile aspoň čtyři dny, vylodění a výsadek; nejvýš jeden čin za pět dní. Za čin jde udělit jedna medaile. Stojí 2,5 bodu vlivu vlády a za každou další medaili téže divize o 1,5 víc.

  | Medaile | Účinek na divizi |
  |---|---|
  | Kříž za statečnost | soudržnost se obnovuje o 10 % rychleji |
  | Průzkumná medaile | průzkum +15 % |
  | Medaile za věrnou službu | spotřeba zásob −7,5 % |
  | Útočná hvězda | útok +5 % |
  | Obranný štít | obrana +5 % |

  Druhá medaile stejného druhu pomáhá z poloviny, třetí ze čtvrtiny. Počítačové vlády udělují nejvýš tři medaile měsíčně a jen s vlivem aspoň 55 %.
- **Jména operací.** Útočná linie, průlom, vylodění a výsadek dostanou jméno samy. Hráč ho může změnit, čin divize si ho pamatuje.
- Cvičení zvyšuje zkušenost, stojí palivo a techniku a drží soudržnost na 20 %.
- Vlády řízené počítačem používají stejné plány i ceny. Každá jejich armáda na frontě má frontovou linii a útočnou linii k hlavnímu městu nepřítele. Mezi vlnami útoků se připravuje a pak plán spustí. Na bráněná cizí místa útočí hlavně ve směru útočné linie. Mimo něj zaútočí jen s převahou o polovinu větší, než jakou by jinak chtěla, vstoupí do prázdných míst a bere zpět vlastní území. Potřebnou převahu určuje vláda podle cílů, poměru sil a munice a všechny její armády si útoky rozdělují společně. Vlády také vybírají vlastnosti velitelů, povyšují maršály, tvoří skupiny armád a volí preferovanou taktiku.
- Připravované tažení: německá vláda v historickém režimu dostane od 18. 12. 1940 událost „Směrnice číslo 21“ a s ní příkaz shromažďovat vojska u sovětské hranice. Platí to i za války se vzdáleným nepřítelem. Fronta, na které se zrovna bojuje, má dál přednost.
- Kdo bojuje na pevnině doma nebo připravuje takové tažení, neposílá další divize za moře, pokud jich má mimo domácí pevninu aspoň desetinu.

**Bojové taktiky.** Každá strana si na začátku bitvy a potom každých 24 hodin vylosuje taktiku. Kdo má lepší průzkum a velitele (průzkum + trojnásobek úrovně), může místo svého losu odpovědět protitahem: šance je 10 % a 1,5 % za každý bod náskoku, nejvýš 50 %. Protitah soupeřovu taktiku zruší. Taktika, kterou preferuje generál, má trojnásobnou váhu, taktika státu dvojnásobnou. Některé taktiky převedou bitvu na den do boje zblízka, ústupu nebo boje o most, kde se losuje z jiných.

| Taktika | Strana | Škody útočníka | Škody obránce | Místo | Ruší | Podmínka |
|---|---|---|---|---|---|---|
| Útok | útok | +5 % | – | – | – | – |
| Zteč | útok | +10 % | +5 % | +10 % | – | město, les nebo kopce |
| Úder | útok | +15 % | +5 % | – | Zdržovací boj | velitel aspoň 3. úrovně |
| Obchvat | útok | +15 % | – | +10 % | – | divize s dobrým průzkumem |
| Průlom | útok | +20 % | – | – | Pružná obrana | aspoň čtvrtina rychlých divizí |
| Bleskový útok | útok | +25 % | – | – | Taktický ústup | aspoň sedmina tankových divizí |
| Drtivá palba | útok | +15 % | −5 % | – | Protiútok | silné dělostřelectvo |
| Infiltrace | útok | +15 % | −5 % | −10 % | Léčka | speciální jednotky v těžkém terénu |
| Přechod řeky | útok | +5 % | −5 % | – | – | útok přes řeku |
| Obrana | obrana | – | +5 % | – | – | – |
| Zdržovací boj | obrana | −15 % | −5 % | −10 % | Obchvat | – |
| Taktický ústup | obrana | −20 % | −10 % | – | Zteč | velitel aspoň 3. úrovně |
| Protiútok | obrana | – | +15 % | – | Úder | velitel aspoň 3. úrovně |
| Léčka | obrana | −20 % | – | – | Průlom | krytý terén |
| Pružná obrana | obrana | −15 % | +10 % | – | Bleskový útok | velitel aspoň 5. úrovně |
| Úder ze zálohy | obrana | −5 % | +25 % | – | Průlom | aspoň sedmina tankových divizí |
| Palebná přehrada | obrana | −5 % | +15 % | – | Zteč | silné dělostřelectvo |

V těchto třech fázích je dalších 12 taktik; jejich čísla ukáže hra po najetí myší. Čísla jsou naše, ne z HoI4.

**Šířka boje.** Sektor pojme podle terénu a počtu směrů útoku jen určitou šířku. Divize, na které nezbude místo, čekají v záloze. Okno bitvy ukazuje využité místo obou stran, bojující divize i zálohy.

**Speciální jednotky** (horské, námořní a výsadkové prapory) smějí tvořit nejvýš dvacetinu ostatních řadových praporů, nejméně ale 24. Nad mez nejde založit novou divizi ani změnit vzor.

**Zkušenosti armády** stojí úprava vzoru divize: 5 za každý změněný prapor, 10 za podpůrnou rotu. Počítá se rozdíl od nejbližšího vlastního vzoru, kopie a nový název jsou zdarma. Stát začíná s 20 až 60 body, přibývá 0,2 za den boje divize a podle počtu cvičících divizí, nejvýš 500.

**Evakuace závodu:** jedna úroveň továrny denně za každých započatých čtyřicet krajů, jen z kraje s funkční tratí. Závod dorazí zničený a musí se opravit.

## 5. Letectvo a námořnictvo

`dostupné lety = min(připravená letadla, posádky, kapacita drah, palivo)`, počítá se každých šest hodin. Výsledkem je vláda nad leteckou oblastí nebo mořskou zónou, podpora boje, průzkum a škody.

Námořní setkání postupuje od hledání přes kontakt, potvrzení, rozhodnutí o boji, palbu, škody až k odpoutání. V noci, v bouři nebo bez průzkumu se svazy často minou. Zónu ovládá ten, kdo v ní má výraznou převahu; podle toho riskují konvoje. Vylodění potřebuje přípravu (deset dní), lodě a průchodné moře. Přeplněný přístav vykládá s frontou.

Křídlo může mít víc misí najednou a létá tu, která má v cílové oblasti nebo moři smysl. Letecká oblast spojuje několik krajů; křídlo slouží celé, ale jen z té části, kam doletí (pokrytí v procentech). Strategické bombardování ničí stavby, útok na zásobování sklady a vlaky, útok na přístav lodě v něm.

Svazy flotily si rozdělí její oblasti. Úderný svaz čeká v přístavu a vypluje k nepříteli, kterého hlídka našla v oblastech flotily. Svaz na opravu odpluje, když stav trupu klesne pod nastavenou mez. Miny poškozují cizí lodě a odminování je odstraňuje. Hráč může svaz přesunout do vybraného přístavu; ten potom zůstane jeho domovem.

**Návrh tanků a letadel.** Podvozek nebo drak má místa pro moduly, celkem 80 modulů a 14 podvozků a draků. Pevné místo musí být obsazené.

- Tank má hlavní zbraň, věž, až čtyři místa pro zvláštní výbavu, podvozek, druh pancíře a motor. Věž omezuje velikost zbraně, pevná nástavba unese o stupeň větší. Pancíř a motor mají stupně; víc jich otevírá výzkum. Úlohy jsou tank, stíhač tanků, samohybné dělo a protiletadlový tank a každá má vlastní prapor.
- Letadlo nesmí být těžší než tah motorů, přebytek tahu přidává rychlost. První zbraň určuje úlohu, výzbroj odemyká mise.
- Tank stojí 2 armádní zkušenosti za změněný modul a půl za stupeň, letadlo 3 letecké zkušenosti za modul. Linka se po změně návrhu zpomalí.
- Návrh sám nic nezmění: hodnoty vojsk se posouvají podle podílu nově vyrobených strojů. Standardní provedení má přesně původní hodnoty, starší uložené hry proto pokračují beze změny.
- Vlády řízené počítačem kreslí nové návrhy dvakrát ročně podle svého výzkumu.

**Návrh lodí.** Trup má pevná a volitelná místa a do nich patří moduly (děla, protiletadlová výzbroj, torpéda, stroje, přístroje, pancíř, hangáry, miny a další, celkem 45). Pevné místo musí být obsazené, jen protiletadlové smí zůstat prázdné. Jedno volitelné místo se otevře s výzkumem svařovaných trupů. Lepší moduly odemyká výzkum. Nový návrh stojí 3 námořní zkušenosti za každý změněný modul; přibývají výcvikem svazů a námořními boji. Standardní návrh má přesně hodnoty třídy, takže starší uložené hry pokračují beze změny.

**Přestavba.** Hotovou loď lze v přístavu s loděnicí přestavět na jiný návrh. Stojí práci nových modulů a desetinu ceny lodi, nejvýš tři pětiny práce nové lodě, a ocel. Loděnice dá přestavbám třetinu výkonu. Loď mezitím nevypluje. Vlády řízené počítačem kreslí nové návrhy jednou za půl roku a v míru přestavují po jedné lodi.

## 6. Politika

Deset ukazatelů (důvěra, stabilita, soudržnost vlády, mobilizace, podpora války, únava, vliv, pověst, korupce, spolehlivost) má rovnovážnou hodnotu složenou z příčin. Hodnota k ní denně směřuje a každá změna se zapisuje s důvodem.

- Důvěra pod 30 po čtrnáct dní vyvolá krizi vlády.
- **Závazek** počítá jen skutečně doručené zboží, dokončenou stavbu nebo splněnou podmínku. Odměna je jednorázová. Po dvou porušeních vůči jedné straně během roku smí tato strana žádat zálohu.
- Volby se konají podle ústavy, kampaň trvá 60 dní.
- Zákon potřebuje vliv, podporu v parlamentu a čas na zavedení.

## 7. Diplomacie a válka

Každý návrh má platnost, bodové hodnocení druhé strany a důvody. Protinávrh mění podmínky, ne cíl. Porušení smlouvy si partner pamatuje a ostatní vidí nižší spolehlivost.

Každá povinnost pomoci se v jednom konfliktu použije nejvýš jednou, řetěz výzev tedy vždy skončí. Odmítnutí spojence stojí spolehlivost a pověst.

**Kapitulace:** domácí správa pod 30 % a vůle pod 25 po sedm dní. Vláda může odejít do exilu, pokud má hostitele. Po osvobození hlavního území se vrací. Když domova zbývá méně než 6 %, stačí šedesát dní bez ohledu na vůli. Vláda vedená počítačem, která po ztrátě domova drží jen zbytek cizího území, se po šedesáti dnech vzdá, jakmile po jejím boku už nebojuje žádný stát, který sám ještě stojí.

**Uznání porážky:** vláda vedená počítačem, která má i se spojenci méně než 18 % síly nepřátel po dobu 270 dní, složí zbraně. Platí to i tehdy, když ještě drží část země. Hráč o tom rozhoduje vždy sám.

**Vylodění počítačem vedených států** jsou stejné plány, jaké kreslí hráč: samostatná armáda s velitelem, shromáždění v přístavu, příprava podle počtu divizí, stejný limit a nutná převaha na celé cestě. Cíl musí být do 4 500 km od nejbližšího spojeneckého přístavu. Moře před ním má být pod kontrolou; při útoku na hlavní území nepřítele stačí, když mu tam nepřítel nevládne naplno, a loďstvo pak cestu vyčistí. Pláže blízko sebe se napadají ve stejný den. Stát, který doma nemá frontu, nejdřív shromáždí až 60 divizí ve spojenecké zemi blíž k nepříteli (třeba v Británii), vyloďuje se odtud a posiluje předmostí. Na evropském nebo domácím území nepřítele se vyloďují jen s jasnou převahou, po letech války stačí vyrovnané síly. V historickém režimu to platí nejdříve od června 1943. Předmostí dostává posily, dokud v něm není víc než 48 divizí a 10 za každý sektor, a od osmi divizí jen tehdy, když mají zásobování alespoň 25 %. Na úzkou frontu jde nejvýš 12 divizí a 7 na každý její sektor; kdo je navíc, chystá se na další vylodění.

**Výsadky počítačem vedených států:** stát s výsadkovou technikou postaví za každých 40 dopravních letadel jednu výsadkovou divizi, nejvýš tři. Jednou týdně vybere neobsazené město, přístav nebo hlavní město těsně za frontou či u chystaného vylodění. Platí stejný dolet, sedm dní přípravy i zákaz výsadku pod nepřátelskou převahou ve vzduchu jako pro hráče. Letadla se podle potřeby přesunou blíž.

**Mír** se podepisuje jako balík podmínek. Každý účastník ho hodnotí proti vyhlídkám dalšího boje. Nelze přidělit území dvakrát ani dát cizí. Podepsaný balík se provede: území, reparace, vojska na cestě domů, odzbrojení, pomoc.

**Trh:** jednou týdně si vlády řízené počítačem a hráčem pověřený úřad obchodu doplní, co chybí do zásoby na nastavený počet dní. Smlouva vznikne jen s prodejcem, ke kterému vede volná cesta, a stát nepřeprodává zboží, které sám dováží. Kolik potravin stát vypěstuje, udává tabulka v `tools/content/economy.py` (průmysloví dovozci, podunajští a pobaltští vývozci).

**Uspořádání po úplné porážce:** když jedna strana ztratí všechny vlády, vítězové podepíšou závěrečné vyrovnání. Hráč mezi hlavními vítězi ho může upravit na mírové konferenci. Návrh má pevné pořadí:

1. kraje, které vítěz získal až po 1. 7. 1937 a na konci války je z větší části drží jiní vítězové, se vrátí státu, kterému patřily v roce 1937 (východ Polska, Pobaltí, Těšínsko); zaniklý stát se obnoví, jen když získá i hlavní město,
2. ostatní okupovaná území se vrátí vlastníkům,
3. splní se válečné cíle vítězů,
4. výboje poražených připadnou tomu, kdo je vlastnil 1. 7. 1937 (například Rakousko, Sudety, Alsasko); zaniklý stát se obnoví jen tehdy, když získá i své hlavní město,
5. závislé státy poražených připadnou nástupci (Slovensko Československu, Chorvatsko Jugoslávii, Vichy Francii, Mandžukuo Číně),
6. několik krajů přejde k vítězům podle tabulky (například Tchaj-wan Číně, Korea se osamostatní); Slezsko a Pomořansko dostane Polsko a Královec SSSR jen tehdy, když SSSR podržel větší část východního Polska, jinak obě země zůstanou Německu a Královec připadne Polsku,
7. zbytek poražené země dostane novou vládu pod dohledem vítěze a platí reparace.

**Rozdělené Německo:** když na konci války drží část Německa komunistický vítěz (obvykle SSSR) a část ostatní vítězové, vzniknou v bodě 7 dva státy, Německo a Východní Německo. Každá strana musí držet aspoň tři kraje a 15 % obyvatel, jinak zůstane jeden stát. Kraj odříznutý od své strany se počítá k sousedům. Reparace se dělí podle počtu obyvatel a stát, který přišel o Berlín, má trvalé hlavní město jinde. Na rozdělení navazují události o vztahu obou vlád, nové měně, ústavě a nabídce SSSR sjednotit zemi jako neutrální; sjednocení může poválečnou mapu ještě změnit. Koreu hra nedělí.

**Podpis na konferenci:** hráč může rozdělit území, které drží kterákoli strana skončené války, a všechno, co obsahuje připravený návrh. Kraj v rukou státu, který ve válce nebyl, rozdat nejde.

Stát, který z prohrané strany vystoupil dřív odděleným mírem, si nechá vše, co měl 1. 7. 1937 nebo co mu smlouva výslovně potvrdila. Pozdější výboje se při závěrečném vyrovnání vrátí.

**Oddělený mír:** když mír uzavře poslední spojenec státu, který už kapituloval, platí jen pro něj. Poražený stát čeká na závěrečné vyrovnání. 

**Mír z vyčerpání:** když se vlády vedené počítačem v jedné válce podruhé dohodnou na příměří, uzavřou mír. Pokud útočník už kapituloval, odcházejí jeho spojenci z války jeden po druhém. Pokud obě strany ještě stojí, válka skončí pro všechny. Strana si nechá držené kraje, které byly jejím válečným cílem, když je víc než 1,5krát silnější. Stačí i menší síla, pokud není třikrát slabší a původní vlastník drží méně než 40 % své země. Oblast s hlavním městem protivníka se vrací vždy, stejně jako všechno ostatní. Stejně skončí i válka, která se bez rozhodnutí táhne přes devět let.

Strana, která jasně vítězí (poměr sil nad 1,1), příměří odmítá tím spíš, čím větší má převahu. Za celou stranu rozhoduje jen její vůdčí stát, a pokud už nebojuje, její nejsilnější člen.

**Společný nepřítel:** dokud proti témuž nepříteli bojuje ve vlastní válce jiná dost silná mocnost (aspoň polovina jeho síly), vlády vedené počítačem s ním samy neuzavřou příměří ani mír beze změn. Nabídku příměří od hráče hodnotí o 200 bodů hůř; nabídky míru od hráče se pravidlo netýká. Čína proto neskončí válku s Japonskem ve chvíli, kdy s ním bojují Spojené státy.

**Ztráta víry ve vítězství:** když hlavní válka trvá přes 1 000 dní a poměr sil klesne pod 0,45, klesá vůle bojovat o to víc, čím větší je převaha nepřítele.

**Beznadějná válka:** vláda vedená počítačem kapituluje, když 270 dní čelí víc než 5,5násobné přesile (poměr sil do 0,18). Při zlomené vůli pod 25 % stačí přesila 2,2 : 1 (poměr do 0,45), ale nejdřív po tisíci dnech války s nejsilnějším protivníkem. Každý týden, kdy se poměr zlepší, vrátí počítadlo o tři týdny zpět.

Vlády obnovené po porážce pod dohledem vítěze nejsou vázané zárukami a vojenskými smlouvami svých předchůdců.

**Přísaha boje do konce** (některé historické volby) drží vůli vlády nejméně na 28 % po dobu pěti let. Přestane platit, když vláda ovládá méně než pětinu země a protivník je téměř třikrát silnější.

Tabulku nástupců a předaných krajů najdete v `tools/content/economy.py`.

V historickém režimu velké války nekončí běžnou nabídkou příměří mezi unavenými vládami.

## 8. Informace

O cizích vojskách stát ví jen to, co viděl nebo dostal od spojence: poloha, odhad síly, stáří a spolehlivost. Odhad se při stejném stavu nemění podle skutečnosti. AI používá tatáž data; přesun skrytých jednotek její rozhodnutí nezmění.

## 9. Události

Událost má podmínky, období, možnosti a účinky (`tools/content/events/*.ev`). Historické události mají i věcnou podmínku, například trvající válku nebo držené území, a bez ní nenastanou. V otevřeném režimu AI volí podle situace, v historickém dává přednost skutečné volbě. Počítač nikdy nevolí za hráče dřív, než vyprší lhůta.

Některá rozhodnutí v událostech mění chování vojska vedeného počítačem na delší dobu:

- **rozhodující útok** (Japonsko 1937): 450 dní bez přestávek v ofenzivě;
- **vylodění u nepřátelského hlavního města** (Šanghaj 1937): jinak se AI takovým vyloděním vyhýbá;
- **držení linie** (Čína a Japonsko od konce roku 1938): AI útočí jen v krajích, které sama spravuje, a proti danému nepříteli se nevyloďuje;
- **omezená válka** (Japonsko do prosince 1941): AI staví nejvýš 45 % divizí, které by jinak chtěla, dokud drží přes 90 % domova.

Hráče žádné z těchto rozhodnutí neomezuje, dostane jen vypsané účinky.

## 10. Hodnocení

`35 % cíle + 25 % veřejné služby + 20 % spolehlivost + 20 % správa`. Do cílů se počítá průměr tří hlavních cílů. Hráč je vybírá během prvních sedmi dní, ostatní cíle jsou vedlejší: za splnění dají vliv a důvěru, skóre nemění. Spolehlivost začíná na neutrálních 50. Splněný závazek ji zvýší, ale nad 50 tím méně, čím je vyšší: přírůstek se násobí `(100 − spolehlivost) / 50`. Každý měsíc se o 1/120 rozdílu vrací k 50, protože partneři zapomínají dobré i špatné. Mnoho drobných slibů tak plný počet bodů nedá. U cílů v procentech (potraviny, zboží, zdraví, energie, důvěra, stabilita, spolehlivost, pověst) se postup počítá od poloviny cílové hodnoty. Služby mají nulu při poloviční dostupnosti a sto bodů při plné, protože poloviční zásobení už je rozvrat. Úspěch je od 70 bodů a jen se samostatnou vládou na vlastním území, částečný úspěch od 45. Hodnotí se 31. 12. 1949, hrát lze dál.

## 11. Krátké scénáře

**Most u Lhoty:** pět dní, most 10, od třetího dne 6 zásilek. Hrádek chce denně 4, Sedlo 6 a má rezervu 6. Objížďka stojí 4 jednotky práce, četa udělá 2 denně, objížďka přidá 2 zásilky. Druhá část přidává pět dní obrany Sedla podle vzorců z kapitoly 4 bez násobku 0,18.

**Ostrovy v mlze:** čtrnáct dní, pět lodí po čtyřech balících, cíl 36 balíků. Molo vyloží osm balíků denně. Křižník hledá jen tam, kde něco viděl nebo kde konvoje pluly pravidelně.

**Zimní kongres:** 21 dní, tři jednání denně, čtyři sporné otázky a tři delegace. Delegace podepíše, když je návrh spolu s její důvěrou lepší než odchod. Dalších 90 dní se počítá, co se opravdu splnilo.
