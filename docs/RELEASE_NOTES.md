# Poznámky k vydání 0.9.0

Vydáno 30. 12. 2026. Obsahuje všechny hlavní systémy hry. Označení 1.0 zatím nemá, protože chybí zkouška s novými hráči a hra na Windows a Linuxu ještě nebyla spuštěna (viz [ROADMAP](ROADMAP.md) ve zdrojovém projektu).

## Co ve hře najdete

- **Křehká rovnováha** (1. 7. 1937) a **Přetížené přístavy** (1. 5. 1941): světové kampaně se závěrečným hodnocením 31. 12. 1949. Potom lze hrát dál.
- **Most u Lhoty**: výuka na 15–25 minut a její bojové pokračování.
- **Ostrovy v mlze**: konvoje, letectvo a jeden přístav.
- **Zimní kongres**: vyjednávání tří stran.
- Hra 2–8 hráčů, dvě ukázkové modifikace a editor krátkých scénářů.

## Opravy v sestavení z 1. 1. 2027

- Letecká fáze operace používá křídla, která jí přidělíte, a bez letu neskončí úspěchem. Cíl je přesně ten kraj nebo moře, na které kliknete.
- U podmínek operace volíte porovnání a počet hodin, po které musí platit. Ústup tak nastane při poklesu soudržnosti nebo zásobení, ne u jednotek v plné síle.
- Hra po sobě při ukončení uklidí paměť.
- Uložené hry z předchozího sestavení 0.9.0 se otevřou.

## Rozhraní

Ovládání a rozložení se řídí hrou Hearts of Iron IV: okna vlevo, armády vpravo, velitelé dole, režimy mapy vpravo dole. Všechny ikony, rámy a portréty jsou vlastní; portréty, zbraně, budovy a vojáci na mapě jsou 3D modely. Figurky na mapě se dají v Nastavení vypnout. Mapu posouvá WASD, okna otevírají klávesy Q, E, R, T, Y, U, I, O. Stejně se řídí i velení: bojové plány se kreslí na mapě pravým tlačítkem, generálové se přidělují kliknutím na portrét a letadla i lodě dostávají mise z lišty dole. Bitvy mají taktiky a protitahy, tanky, letadla i lodě se navrhují po modulech a vzory divizí stojí zkušenosti armády. Každá divize má velitele a pamatuje si své činy; udělíte jí medaili a zkušeného velitele povýšíte na generála. Vlády řízené počítačem hrají podle stejných pravidel. Postup je v příručce a v encyklopedii (F1).

Hollow Armistice není spojená se společností Paradox Interactive.

## Spuštění na macOS

Hra je sestavená pro počítače Apple s čipem M. Otevřete `Hollow Armistice.app`; složky `data` a `mods` musí zůstat vedle aplikace.

Aplikace má jen místní podpis bez ověření u Applu. Pokud ji přenesete na jiný počítač, macOS ji napoprvé odmítne. Povolení najdete v Nastavení systému → Soukromí a zabezpečení. Povolte ji jen tehdy, když víte, odkud ji máte.

## Spuštění na Windows a Linuxu

Obě verze jsou pro 64bitové procesory Intel a AMD. Rozbalte celý archiv; složky `data`, `mods` a `data_HollowArmistice.Client_…` musí zůstat vedle programu. .NET se instalovat nemusí.

- **Windows:** spusťte `HollowArmistice.exe`. Program není podepsaný, takže se Windows napoprvé zeptají, jestli ho chcete spustit. Povolte ho jen tehdy, když víte, odkud ho máte.
- **Linux:** spusťte `./HollowArmistice.x86_64`. Pokud chybí právo ke spuštění, přidá ho `chmod +x HollowArmistice.x86_64`.

Kdo chce verzi ověřit, spustí po sobě dvě vestavěné zkoušky (na Linuxu s názvem `./HollowArmistice.x86_64`):

```
HollowArmistice.exe -- --autotest first --out .
HollowArmistice.exe -- --autotest second --out .
```

První projde nabídku, nastavení, Lhotu, novou kampaň a uložení. Druhá po novém spuštění hru načte a pokračuje. Obě uloží snímky obrazovky do složky hry a samy se ukončí. Úspěch znamená návratový kód 0; na Linuxu je vidět i řádek `AUTOTEST … OK`.

## Uložené hry a nastavení

`~/Library/Application Support/HollowArmistice` (Windows `%APPDATA%\HollowArmistice`, Linux `~/.local/share/HollowArmistice`). Vestavěné zkoušky zapisují jen do podsložky `autotest`. Hra se sama nikam nepřipojuje a neposílá žádná data. Síť používá jen hra více hráčů.

## Známá omezení

- Verze pro Windows a Linux jsou sestavené, ale **nikdo je zatím nespustil**. Verze pro macOS je vyzkoušená.
- Hodnocení velitelů a jednotek jsou herní odhady, ne historické údaje. Vymyšlená jména jsou ve hře označená.
- Tři a víc vlastních událostí má 37 států, aspoň jednu 49. Ostatní malé státy mají jen společné krize a domácí úkoly.
- Průběh kampaně závisí na počáteční náhodě. V 19 z 20 celých automatických kampaní skončila válka v Evropě porážkou Osy, většinou v letech 1943–1945, jednou už v lednu 1942 a dvakrát až v letech 1947–1948. Jedna skončila roku 1947 dohodou. Z deseti kontrolních kampaní na nových semínkách prohrála Osa ve všech.
- Hra více hráčů je určená pro lidi, kteří si věří: hostitel vidí celý stav světa.
