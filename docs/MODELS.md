# 3D modely

Všechny obrázky ve hře kromě vlajek, rámů a mapového podkladu jsou rendery vlastních 3D modelů. Na mapě stojí modely přímo, vykresluje je grafická karta.

## Jak vznikají

Modely popisují skripty v Pythonu pro Blender (`tools/models`). Není v nich žádný stažený model, textura ani fotografie.

Tvary a rozměry se řídí skutečnými předměty a lidmi. Seznam fotografií, podle kterých se modelovalo, je v [REFERENCES.md](REFERENCES.md). Fotografie se jen prohlížely, součástí hry nejsou.

Hlavní cesta vede přes MCP server pro Blender (`uvx mcp-for-blender`). Každý model i obrázek je jedno volání jeho nástroje `execute_blender_code`:

```bash
python3 tools/models/mcp_build.py all --again --workers 2
python3 tools/models/mcp_build.py map --again              # jen modely na mapu, několik sekund
python3 tools/models/mcp_build.py pictures --again --only Rubber
```

`mcp_build.py` si otevře vlastní okno Blenderu s vlastním dočasným nastavením a portem 9877 (druhé okno 9878). Blenderu, který už je otevřený na portu 9876, se nedotkne. Telemetrie serveru i kontrola aktualizací jsou vypnuté. Bez `--again` se hotové portréty a tanky přeskakují. Přerušená stavba naváže s `--since <čas v sekundách>`: co vzniklo po tomto čase, se nedělá znovu.

Server čeká na odpověď nejvýš tři minuty. Velkým scénám to nestačí, proto skript počká, až se objeví hotový obrázek.

Bez MCP serveru dělá totéž `build.sh` v Blenderu na pozadí a bez okna:

```bash
tools/models/build.sh            # všechno, několik hodin
tools/models/build.sh map        # modely na mapu
tools/models/build.sh pictures   # zboží, budovy, ikony, zbraně, události, krajiny, menu
tools/models/build.sh portraits  # portréty
```

Hotové portréty a kombinace tanků se přeskakují. Kdo chce obrázek vyrobit znovu, smaže jeho soubor. Jinou cestu k Blenderu nastaví proměnná `BLENDER`.

| Skript | Obsah |
|---|---|
| `kit.py`, `solid.py`, `field.py` | společné nástroje: materiály, světla, tělesa, hladké tvary |
| `skull.py`, `heads.py` | tvar hlavy z naměřených bodů, nos, víčka, rty, vrásky, barva kůže, vlasy a vousy po pramenech |
| `wear.py`, `portrait.py` | oblek, uniforma, čepice, řády, ateliérové světlo |
| `people.py` | kdo jak vypadá: rysy, vlasy, brýle, pokrývky hlavy a národní uniformy |
| `seen.txt` | co je vidět na fotografiích: věk, účes, vousy, brýle, čepice (jeden řádek na osobu) |
| `faces.json` | naměřené proporce 487 tváří, jen čísla |
| `likeness.py` | převod naměřených bodů na tvar hlavy a ohnutí modelu do tohoto tvaru |
| `collect.py` | sběr naměřených rozdílů mezi lidmi do `faces.json` |
| `armour.py`, `ordnance.py`, `aircraft.py`, `ships.py` | tanky po modulech, děla, pušky, auta, vlak, letadla, lodě |
| `machines.py`, `weapons.py` | společný přístup ke strojům a jejich obrázky |
| `nature.py` | stromy, tráva, voda, kouř, mraky, obloha, terén |
| `civic.py`, `buildings.py` | zdivo, okna, střechy; 30 staveb s okolím |
| `goods.py` | zboží |
| `troops.py` | vojáci, jezdci, horští střelci, výsadkáři |
| `things.py` | obrázky zboží a budov, reliéfy ikon, prsteny odznaků, štítky praporů |
| `scenes.py` | obrázky událostí, krajiny, obraz v menu, ikona programu |
| `export.py` | modely na mapu (GLB) |
| `mcp_build.py` | výroba všeho přes MCP server |

## Kde jsou výsledky

- `src/Client/assets/models/*.glb`: modely na mapu, 350 až 8 000 trojúhelníků. Barvu státu dostávají látky, helmy a nátěry až ve hře (`FigureModel.Share`).
- `src/Client/assets/renders`: obrázky WebP, archy ikon PNG a seznam portrétů `portraits.json`.

Soubory `.import` vedle nich říkají Godotu, aby je nechal být (`importer="keep"`). Hra si je čte sama, takže se nic nepřipravuje předem a exportovaný balíček je obsahuje beze změny.

## Ve hře

- `UI/Renders.cs` čte obrázky, zmenšuje je na potřebnou velikost a hledá portrét ke jménu.
- `UI/Art.cs` a `UI/Icons.cs` dávají obrázky oknům. Cesty v `Icons.cs` jsou předloha, podle které `things.py` modeluje reliéfy; po přidání ikony je potřeba spustit `build.sh pictures`.
- `Map/Figures.cs` je vrstva modelů nad mapou: vlastní scéna s kamerou skloněnou k zemi, jeden bod scény je jeden bod obrazovky. Každý druh modelu se kreslí jedním voláním.
- Pěšáci při pochodu střídají dva postoje, v bitvě klečí a střílejí, letadla létají k cíli a zpět, vrtule se točí. Omezení animací v Nastavení pohyb zastaví.

## Portréty

Přesně pojmenovaní lidé z dat mají vlastní soubor. U 487 z nich je tvar tváře naměřený podle dobové fotografie; zbytek má rysy odvozené ze jména, státu a úřadu a tvar složený ze tří naměřených tváří. Vymyšlená jména dostanou jednu z obecných tváří podle původu jména, zvlášť v obleku a v uniformě armády, letectva a námořnictva. Prázdný úřad ukazuje hliněnou bustu.

Uniformy nemají symboly nacismu.

### Podoba

1. Na fotografii se najde 76 bodů obličeje a obrys hlavy (Apple Vision, běží přímo v počítači).
2. `likeness.Shape` z bodů dopočítá natočení hlavy a prostorový tvar. Hloubku, kterou jeden snímek neukáže, doplní podle toho, jak se tváře liší mezi sebou.
3. `collect.py` od tvaru člověka odečte střední tvar všech změřených lidí a uloží jen rozdíl do `faces.json`. Fotografie se do projektu neukládají.
4. Základní hlava (`skull.py`, `heads.py`) je střední dospělý muž s hloubkami podle antropometrie: oko leží asi 2,5 cm za kořenem nosu, koutek úst 1,5 cm za rty, lícní kost 2,5 cm za kořenem nosu.
5. `portrait.bust` podle nich ohne hlavu, vlasy i čepici ještě před oblečením.

Vlasy, vousy, brýle a čepice se neměří, jsou popsané v `seen.txt`. Příznak `cut` zkrátí bradu tomu, koho fotografovali zdola, `fh` zvýší čelo a `peak` vytáhne vlasy do špičky nad čelem. Kdo se na fotografii směje, má na modelu ústa zavřená (`people.calm`).

Podoba má meze: hlava má společný základ, takže se neliší kresbou vrásek ani tvarem ucha, a barvy očí a pleti jsou u černobílých snímků odhad.

## Na co si dát pozor

- Model se nesmí ohýbat, dokud na něm Apple Vision nenajde stejné body jako na fotografii. Na vykreslené hlavě hledá body trochu jinak a tato chyba by z každé tváře udělala karikaturu. Proto se používá jen rozdíl od průměru.
- Podobu kazí hlavně špatná základní hlava. Vady ukáže holá hlava bez kůže a vlasů, vykreslená zepředu, z boku a ze tří čtvrtin.
- Portrét s fotografií porovnávejte v šedi, stejně velký a zarovnaný na oči a ústa. V barvě model vypadá dobře i tehdy, když má hranatý nos, vysoko posazené obočí nebo rovnou štěrbinu místo úst. Rozměry přitom mohou sedět na milimetry.
- Hlavní světlo musí stát vysoko a stranou. Zepředu smaže lícní kosti, důlky očí i rýhy a z tváře udělá masku.
- Pod knírem se body rtů jen odhadují. `likeness.part` hlídá, aby se rty nepřekřížily.
- Z jedné fotografie se nepozná, jak hluboko v obličeji leží ústa. Když vyjdou moc hluboko, stín nosu vypadá jako knír. `likeness.sunk` je drží u spojnice nosu a brady.
- Ohnutí hlavy (`likeness.bend_scene`) působí na všechno, co ve scéně je. Busta se proto do scény staví jako první.
- Rýhy v obličeji (`heads.lines`) se přichytávají na skutečný povrch kůže. Body v kódu jsou jen přibližné.
- Opar ve scénách je v materiálech (`scenes.veil`), ne v objemu: vykreslení je až pětkrát rychlejší a obloha zůstane čistá.
- Nový obrázek vždy porovnejte s fotografií ze seznamu, zblízka a z několika stran. Většina vad byla vidět až zepředu nebo z profilu.

- Operace `bpy.ops` potřebují v okně Blenderu kontext (`kit.window()`). Na pozadí fungují i bez něj, takže chybu ukáže až stavba přes MCP.
- Blender občas spadne při překladu Metal shaderů. `mcp_build.py` okno obnoví a krok jednou zopakuje.
- Brýle se posouvají před obličej podle jeho tvaru (`portrait.glasses`), jinak se zanoří do obočí.

## Zkouška

`tools/autotest.sh models` ověří, že jdou načíst všechny modely, že má obrázek každé zboží, budova a drak letadla a že má portrét každý ministr světa v roce 1941. Snímky mapy uloží do `build/shots/models-*.png`.

## Výkon

Měřeno 30. 12. 2026 zkouškou `stress` (3 000 divizí, 10 000 zásilek, Apple M2, okno 1600 × 900, ladicí sestavení), stejný počítač a stejný uložený svět:

| | před modely | s modely |
|---|---|---|
| posun mapy, přiblížení 20, medián / 95. percentil | 5,5 / 8,0 ms | 7,9 / 11,5 ms |
| posun mapy, přiblížení 60, medián / 95. percentil | 7,7 / 11,0 ms | 10,7 / 15,6 ms |
| běh času při rychlosti 5 | 41–44 hodin/s | 37–39 hodin/s |

Limit 60 snímků za sekundu (16,7 ms) mapa drží. Téměř celou cenu tvoří druhé 3D plátno, ne počet modelů ani stíny. Když se kamera nehýbe, překresluje se proto jen 22krát za sekundu. Na slabším počítači pomůže modely v Nastavení vypnout.
