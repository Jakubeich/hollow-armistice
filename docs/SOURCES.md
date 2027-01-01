# Prameny, odhady a licence

## Mapa

Pobřeží, řeky, jezera, dnešní hranice provincií a města pocházejí z **Natural Earth** (naturalearthdata.com), která jsou volným dílem. Historické hranice let 1937 a 1941 jsou složené z dnešních provincií a ručně opravené v `tools/map/areas.py`. V některých místech se proto od skutečné čáry liší o desítky kilometrů. Zeměpisná jména jsou z větší části z Natural Earth, česká podoba je doplněná u známých míst.

Reliéf, vrstevnice, stromy a lesní plochy jsou vypočtené, nejsou to výškové údaje.

## Historické údaje

Vlády, hlavy států, aliance, války a data událostí odpovídají všeobecně známým faktům z běžných encyklopedií a příruček k období. Projekt je při vzniku **neověřoval proti jednotlivým citovaným zdrojům**, proto u nich nejsou uvedené stránky knih. Před veřejným vydáním by je měl projít historik.

Jako **odhady autora** ber zejména:

- počty divizí, letadel a zálohy; vycházejí z řádu velikosti uváděného v literatuře, složení divizí je zjednodušené,
- průmysl; stupnice se opírá o přibližnou výrobu oceli v roce 1937 (USA 51 mil. tun, Německo 20, SSSR 18, Británie 13, Francie 8, Japonsko 6, Belgie 4),
- obyvatelstvo krajů; součet státu se blíží skutečnosti, rozdělení podle velikosti měst, plochy a podnebí je výpočet,
- ložiska surovin na úrovni kraje, peníze, dluhy, hodnoty důvěry, stability a dalších ukazatelů,
- hodnocení velitelů a ministrů; je to herní pomůcka, ne soud o jejich schopnostech,
- síla politických stran v zemích bez svobodných voleb,
- poválečné předání krajů. Tabulka vychází ze skutečného vývoje po roce 1945, zjednodušuje ho ale na celé kraje a na jediné předání při podpisu míru; rozdělení Německa závisí na tom, kdo ho v kampani obsadí, a nastane hned při podpisu míru, ne postupně jako v letech 1945–1949; čtyři zóny ani zvláštní postavení Berlína hra nemá a Koreu nedělí,
- podíl vlastních potravin států. Tabulka vystihuje rozdíl mezi dovozci a vývozci, ne přesnou statistiku, a schodek dovozců je záměrně menší než ve skutečnosti.

Kde není známá osoba, zůstává úřad volný, nebo ho obsadí smyšlené jméno. Taková osoba je ve hře označená.

## Zobrazení doby

Hra pojmenovává režimy, okupaci a zločiny tak, jak byly, a nedává za ně odměny. Holocaust a masové vraždy nejsou hratelná rozhodnutí; připomíná je historický přehled a texty událostí. Německo má ve hře černo-bílo-červenou vlajku bez nacistických symbolů.

## Grafika, hudba, písmo

- Portréty, technika, lodě, letadla, vojáci, budovy, zboží, ikony a obrázky událostí jsou vlastní 3D modely. Vytvářejí je skripty v `tools/models` v programu Blender přes MCP server `mcp-for-blender`, podle fotografií ze seznamu [REFERENCES.md](REFERENCES.md) (jen k prohlížení), bez stažených modelů, textur a fotografií. Popis je v [MODELS.md](MODELS.md).
- Vlajky, rámy oken a mapu kreslí kód projektu.
- Všechny zvuky a tři hudební skladby skládá `tools/audio/make_audio.py`, žádná nahrávka se nepoužívá.
- Písma se nešíří se hrou. Klient hledá vhodná písma nainstalovaná v systému a jinak použije písmo Godotu.

## Použitý software

Godot Engine 4.7.2 (MIT), .NET 10 (MIT), xUnit (Apache 2.0, jen pro testy), Python s knihovnami numpy a Pillow (jen pro výrobu dat), Blender 5.2 (GPL, jen pro výrobu modelů a obrázků; výsledky licence Blenderu neomezuje).
