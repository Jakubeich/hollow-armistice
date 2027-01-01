# Seznam změn

Formát: verze, co je nové, co se opravilo. Starší verze uložených her se neotevírají, když se změní `Format` stavu; hra to při načtení napíše.

## Nevydáno

### Změny

- Hudba a zvukové efekty jsou zatím vypnuté, i se záložkou Zvuk v Nastavení. Soubory a kód zůstávají; místa k odkomentování mají značku `SOUND OFF`.

### Nové

- **3D modely místo kreslených obrázků.** Portréty státníků a velitelů, zbraně, tanky po modulech, letadla, lodě, zboží, budovy, ikony, odznaky, štítky praporů, obrázky událostí, krajiny, menu a ikona programu jsou rendery vlastních modelů vyrobených v Blenderu přes MCP server. Popis je v [docs/MODELS.md](docs/MODELS.md).
- **Modely na mapě**: pěšáci, jezdci, horští střelci, výsadkáři, tanky, auta, vlaky, lodě a letadla stojí nad žetony v barvě svého státu. Pochodují, střílejí a létají k cíli. V Nastavení se dají vypnout.
- **Realistické modely.** Všechny modely se předělaly podle dobových a současných fotografií (seznam je v [docs/REFERENCES.md](docs/REFERENCES.md)): lidé mají skutečné proporce, vrásky, vlasy a látky, stroje nýty, sváry a opotřebení, stavby okolí a události prostředí s počasím.
- **Portréty podle skutečných tváří.** U 487 státníků a velitelů je tvar hlavy, očí, nosu, úst a čelisti naměřený podle dobových fotografií. Celá hlava je postavená znovu podle skutečných rozměrů: nos s nosními dírkami, ústa, oči, tváře, vlasy, kníry a čepice.
- Krátké scénáře mají modely budov, vlaků, lodí a vojáků.

### Opravy

- **Letecká podpora v operacích skutečně létá.** Plánovač dával do letecké fáze divize místo křídel a fáze skončila úspěchem bez jediného letadla. Teď se vybírají křídla, hra ověří dolet a druh letadel a řekne, proč některé neletí. Cílem může být i moře.
- **Cíl letecké fáze je tam, kam hráč klikl.** Číslo kraje se místy četlo jako číslo sektoru, takže se Praha změnila v Hannover. Každá fáze má teď uložený druh místa a neplatný cíl nejde schválit.
- **Ústup nenastane u jednotek v plné síle.** U podmínek se vybírá porovnání a doba, po kterou musí platit. Staré uložené plány dostanou správné porovnání samy.
- Podmínka ztrát počítá muže celé operace, dřív srovnávala jednu fázi se všemi. Podmínka „držet dní“ už neukončí fázi hned na začátku a podmínka kontroly území hlídá všechny cíle fáze.
- Fáze stažení bez cíle opravdu vede divize k nejbližšímu skladu. Dřív skončila hned.
- Hra po sobě při ukončení uklidí zvuky a návrháře tanků, letadel a lodí i okno loďstva už nenechávají v paměti nepoužité prvky.
- Sestavená hra mohla vzácně zamrznout při otevírání světa: engine četl pole vrcholů, které už uklidila správa paměti. Hlídá to `autotest models`.

## 0.9.0 – 30. 12. 2026

První verze se všemi hlavními systémy.

### Nové

- Hra se nově jmenuje **Hollow Armistice** (dříve pracovně Křehké hranice). Nastavení a uložené hry jsou nově ve složce `HollowArmistice`.
- Dvě světové kampaně (1. 7. 1937 a 1. 5. 1941), historický a otevřený režim, hodnocení 31. 12. 1949 a pokračování.
- Vlastní mapa: 734 krajů, 5 061 sektorů, 177 námořních zón, 20 mapových režimů.
- Závazky vlády, společná doprava s porovnáním dvou plánů, vícefázové podmíněné operace.
- Politika, diplomacie, války, okupace, kapitulace, exil, mír a obnova.
- Hospodářství od těžby po výzbroj, výzkum, návrhy vybavení, stavby a opravy.
- Pozemní armáda, letectvo, námořnictvo, vylodění a konvoje.
- AI všech vlád s viditelnými informacemi, pět obtížností, předávání úřadů.
- 321 událostí; vlastní události má 49 států.
- Rozdělené Německo: když ho na konci války drží SSSR i ostatní vítězové, vzniknou dva státy. Navazují na to události o měně, ústavě a sjednocení.
- Plynulejší hra při nejvyšší rychlosti: výpočet hodiny se rozkládá do více snímků a automatické uložení se zapisuje vedle hry.
- Scénáře Most u Lhoty (s desetidenní bojovou částí), Ostrovy v mlze a Zimní kongres.
- Hra 2–8 hráčů, modifikace, editor krátkých scénářů, přehrávání, diagnostika (F3).
- Sestavení pro Windows a Linux (zatím nespuštěná).
- Příkaz `tools/run.sh net` zkouší síťovou hru osmi samostatných programů.
- Nové rozhraní podle Hearts of Iron IV: horní lišta s čísly a výstrahami, okna vlevo, strom technologií, okno výroby a bitvy, karty velitelů, výběr státu s portréty, hlavní nabídka a události. Grafika je vlastní.
- Velení vojskům podle Hearts of Iron IV: panel armády, bojové plány kreslené na mapě (fronta, útok, průlom, ústupová linie, obrana území, vylodění, výsadek), způsob útoku, příprava plánu, cvičení, generálové, maršálové, skupiny armád, velitelské body a vlastnosti velitelů, které hráč vybírá.
- Bojové taktiky s protitahy a preferovanou taktikou, okno bitvy se šířkou boje a zálohami, limit speciálních jednotek.
- Návrhář lodí s pevnými a volitelnými místy, 45 modulů a přestavba hotových lodí.
- Změny vzorů divizí stojí zkušenosti armády.
- Návrháři tanků a letadel po modulech, letecké oblasti z více krajů, devět zvláštních rozkazů a 27 vlastností velitelů.
- Povaha a původ velitelů: 19 vrozených vlastností, z toho devět jen pro určité státy.
- Vlády řízené počítačem se vyloďují a vysazují vojsko stejnými plány jako hráč, shromažďují se ve spojeneckých zemích a útočí na víc pláží najednou.
- Velitelé divizí: zkušenost, činy divize, pět druhů medailí a povyšování na generály. Nakreslené útoky mají jméno operace.
- Vlády řízené počítačem používají bojové plány, vlastnosti velitelů, maršály, taktiky a návrhy lodí.
- Vybraná křídla ukazují na mapě dolet a cíl.
- Fronta náboru s místem na mapě a cílovou armádou, návrhář divizí s pluky po pěti praporech.
- Panel letiště s křídly a více misemi najednou, flotily s oblastmi, úderné svazy, miny, opravy a doplňování lodí.
- Klávesy pro rozkazy a rozkazy pravým tlačítkem s klávesami Shift, Ctrl a Alt.
- Čeština a angličtina, vlastní hudba a zvuky, palety pro poruchy barvocitu.

### Opravené při vyvažování

- Když začaly plány používat i vlády řízené počítačem, Německo v kampani 1937 častěji porazilo Sovětský svaz a válka uvázla do roku 1948. Útok daleko od základen teď slábne o něco rychleji a sovětské události Vlastenecká válka a Ani krok zpět dávají silnější obranu.
- Výchozí vzor pěší divize nešel v návrháři uložit, protože měl v podpoře dva dělostřelecké prapory. Jeden je teď v řadovém pluku a do sektoru se vejde stejně divizí jako dřív.
- Spojenci posílali do malého předmostí víc divizí, než dokázalo uživit, a válka v Tichomoří pak uvázla. Teď posilují, jen dokud zásoby stačí.
- Mírová konference odmítla návrh, který sama připravila, když některý kraj ještě držel poražený stát.
- Obrázek u rozhodnutí přetékal pod text.
- Účinek „rozvoj kraje“ u rozhodnutí neměl text.
- Kampaň 1937 neobsahovala Slovenský stát, vichistickou Francii a Island. Rozpad Československa a francouzské příměří proto proběhly jen zčásti.
- Vzdálené a málo rozvinuté kraje dostávaly příliš malé zásilky spotřebního zboží. Britské a francouzské impérium mělo od roku 1938 trvalý nedostatek.
- Vlády řízené počítačem si rušily vlastní závazek o podílu zboží pro obyvatele a slibovaly stavby, na které neměly materiál.
- Přestavba autobusů na dřevoplyn a zákaz soukromých jízd spotřebu paliva zvyšovaly místo snižování.
- Stát bez oceláren nikdy nedokončil stavbu, protože dovoz nepočítal s materiálem na staveniště.
- Vláda se po dohodě bez boje nemusela přestěhovat ze ztraceného hlavního města.
- Útok daleko od základen je slabší, obklíčená vojska se probíjejí společně a napadený stát rychleji doplňuje divize. Fronta na východě už se nehroutí během několika měsíců.
- Sestavená hra neotevřela světovou kampaň, protože v ní chybí české formáty systému. Našla to zkouška T14; hra si formáty nese sama.
- Separátní mír jednoho státu zrušil závěrečné vyrovnání celé války. Německo pak zůstalo roky bez vlády i bez míru.
- Spojenci se nevyloďovali v Evropě ani v Japonsku, protože se dosah měřil od vlastního hlavního města.
- USA nevstoupily do války, když Čína kapitulovala před prosincem 1941.
- Poražený stát s posledním ostrovem držel válku otevřenou celé roky. Teď bez domova kapituluje a vláda bez naděje složí zbraně.
- Letecké útoky ničily průmysl za několik dní. Účinek je menší a na poškozeném cíli dál klesá.
- Válka v Číně: Japonsko v kampani 1937 sotva postupovalo a v kampani 1941 ztratilo okupovaný sever během půl roku. Chudé armády mají menší divize, Japonsko se smí vylodit u Šanghaje a obě strany od konce roku 1938 drží linii.
- Čína uzavírala s Japonskem mír beze změn, i když s ním bojovaly Spojené státy.
- Japonsko a další vyčerpané státy držely vůli bojovat i proti drtivé převaze, takže válka v Tichomoří někdy trvala do roku 1949.
- Část historických událostí nemohla nikdy nastat, například zákon o půjčce a pronájmu, Marshallův plán nebo československá mobilizace.
- Poválečná Evropa vycházela po porážce Osy vždy stejně. O východním Polsku, Pobaltí, Slezsku, Pomořansku a Královci teď rozhoduje, kdo je na konci války drží.
- Závěrečné hodnocení počítalo i státy, které v kampani nikdy nevznikly.
- Vestavěné zkoušky přepisovaly nastavení hráče a pracovaly s jeho vlastními scénáři. Teď mají vlastní složku `autotest`.
- Okno bitvy vypisuje příčiny a vítěze česky; dříve ukazovalo vnitřní klíče.
- Závěrečné vyrovnání nechávalo poraženým jejich výboje. Německo si drželo Rakousko a Sudety, Vichy existovalo vedle Francie a Mandžukuo přežilo Japonsko. Teď platí poválečné uspořádání řízené daty, obnoví se Rakousko a Albánie a vznikne Korea.
- Oddělený mír posledního spojence dřív ukončil válku i za poražený stát, který tak dostal zpět všechno území. Příměří se navíc mohla opakovat celé roky, aniž by vznikl mír.
- Dvě oddělené války už nemohou nést stejný název „Druhá světová válka“.
- Pozdní válka běží na volném počítači několikanásobně rychleji: smlouvy mají rejstřík, trasy se hledají jen tehdy, když je co poslat, a jen do vlastních krajů.
- Strana, která jasně vítězí, už nepřijme příměří, a za celou stranu nemůže rozhodnout malý nebo exilový stát. Přísaha boje do konce přestane platit, když vláda ztratí téměř celou zemi.
- Vyčerpaná a osamocená vláda kapituluje i při menší přesile, pokud hlavní válka trvá přes tisíc dní. Válka bez rozhodnutí skončí po devíti letech kompromisem.
- Obnovené Německo už nevstoupí do války kvůli záruce, kterou dala Japonsku předchozí vláda.
- Po změně nastavení během kampaně (například měřítka rozhraní) se na mapě nevykreslila část názvů. Zkoušky v okně teď navíc selžou při každé chybě enginu.
- Závěrečné hodnocení málo rozlišovalo. Spolehlivost už neroste do sta drobnými sliby a pozvolna se vrací k 50, služby a cíle v procentech mají nulu při poloviční hodnotě a pět společných cílů je náročnějších. V automatických kampaních dosáhne na 70 bodů 63 % států místo 84 %.
- Konec kampaně se jen zapsal do záznamů. Teď se otevře závěrečná obrazovka se šesti stranami.
- Do hodnocení se počítaly všechny cíle státu. Hráč teď vybírá tři, jak žádá zadání.
- Československu, Rakousku, Maďarsku nebo Dánsku docházely bez zásahu hráče potraviny. Výroba potravin teď odpovídá tomu, kdo je dovážel a kdo vyvážel.
- Vlády řízené počítačem podepisovaly obchod s prodejci, ke kterým nevedla volná cesta, a jeden odmítnutý prodejce zmizel i ostatním zájemcům.
- Záznam rozhodnutí ukazoval místo názvu kraje značku `{0}`.
- Okna bez tlačítek a tabulky zavřených knih zůstávaly v paměti do ukončení hry.
- Mapa se kreslí po dlaždicích, takže posun zvládá i velmi oddálený pohled.
