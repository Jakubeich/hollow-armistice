# Stav projektu

Verze **0.9.0**, stav k 31. 12. 2026. Etapy M0 až M8 jsou hotové, M9 (vyvážení, testy, sestavení) je hotová na macOS; pro Windows a Linux je hra sestavená, ale nespuštěná, a zkouška s hráči chybí. Proto verze není označená 1.0.

## 1. Co je dokončeno

- Obě světové kampaně (1. 7. 1937 a 1. 5. 1941) od výběru státu a tří cílů po závěrečnou obrazovku 31. 12. 1949 a pokračování.
- Tři hlavní mechaniky: závazky vlády, společná doprava s porovnáním dvou plánů, vícefázové podmíněné operace.
- Politika, zákony, diplomacie, aliance, obchod, výroba, stavby, výzkum, obyvatelstvo, mobilizace, pozemní vojsko, letectvo, námořnictvo, zpravodajství, okupace, exil, kapitulace, mír a obnova.
- Krátké scénáře Most u Lhoty (s bojovou částí), Ostrovy v mlze a Zimní kongres.
- AI všech vlád, předávání úřadů, historický a otevřený režim.
- Hra 2–8 hráčů, modifikace, editor krátkých scénářů, přehrávání, encyklopedie, výuka, čeština a angličtina.
- Rozhraní podle Hearts of Iron IV: horní lišta, okna vlevo, armády vpravo, velitelé dole, režimy mapy vpravo dole. Grafika je vlastní, popis v [UI.md](UI.md). Obrázky, portréty a figurky na mapě jsou 3D modely, viz [MODELS.md](MODELS.md).
- Velení vojskům podle Hearts of Iron IV: panely armády, letiště a flotily, bojové plány kreslené na mapě, generálové a maršálové, velitelské body, bojové taktiky, limit speciálních jednotek, fronta náboru, návrhář divizí, návrháři tanků, letadel a lodí po modulech, letecké oblasti, devět zvláštních rozkazů, velitelé divizí s činy a medailemi, povyšování na generály a jména operací. Srovnání po jednotlivých činnostech je v [UI.md](UI.md#7-velení-vojskům).
- Automatické testy, zkoušky v okně, celé automatické kampaně, sestavení pro macOS, Windows a Linux.

## 2. Co lze opravdu spustit

| Co | Čím |
|---|---|
| sestavená hra pro macOS (Apple M) | `build/release/HollowArmistice-0.9.0-macos/Hollow Armistice.app` |
| hra ze zdrojů | příkaz v [README](../README.md) |
| simulace bez grafiky | `tools/run.sh campaign`, `full`, `stress`, `resume`, `replay`, `net` |
| testy | `dotnet test tests`, `tools/autotest.sh <zkouška>`, `tools/release/t14.sh` |

Balíčky `build/release/HollowArmistice-0.9.0-windows.zip` a `…-linux.zip` jsou sestavené 1. 1. 2027 s opravou operací, ale žádný z nich zatím nikdo nespustil. Kontrolní součty všech tří archivů jsou v `build/release/SHA256SUMS.txt`.

## 3. Vytvořené a upravené soubory

Celý projekt vznikl v této práci: `src/` (simulace, obsah, relace, příkazový spouštěč, klient v Godotu), `tests/`, `data/`, `mods/`, `tools/` (generátory map, událostí, textů, zvuků, sestavení) a `docs/`. Popis složek je v [ARCHITECTURE.md](ARCHITECTURE.md), poslední změny v [CHANGELOG.md](../CHANGELOG.md).

## 4. a 5. Testy a výsledky

| Zkouška | Výsledek 30. 12. 2026 |
|---|---|
| portréty (1. 1. 2027) | vykreslování na přání uživatele ukončeno, portréty se dál nemění: 423 z 707 má poslední verzi hlavy, 284 (75 jmenovaných s čísly 423–497, 208 bezejmenných a prázdné místo) předchozí; balíčky pro macOS, Windows a Linux z 1. 1. 2027 obsahují tento stav, na sestavené hře pro macOS prošly zkoušky menu, art, world a models; ostatní okenní zkoušky proběhly 31. 12. 2026 s předchozí verzí všech portrétů |
| automatické testy pravidel (`dotnet test`, 1. 1. 2027) | 164 ze 164 prošlo |
| zkoušky v okně hry (14 běhů) | v posledním kole prošly všechny, 314 kontrol, žádná chyba enginu za běhu |
| celé automatické kampaně (T13) | 20 z 20 došlo do ledna 1950 bez zjištěného problému, stejně dalších 10 na nových semínkách; po opravě operací z 1. 1. 2027 se sada neopakovala |
| síťová hra osmi samostatných programů, 30 dní | 3 ze 3 v pořádku, jen uvnitř jednoho počítače |
| sestavená hra bez vývojového prostředí (T14) | prošlo na macOS, včetně všech 14 okenních zkoušek |
| zátěžový svět bez grafiky | 149–357 herních hodin/s, cíl 24 (Apple M2) |
| zátěžový svět v okně | posun mapy při pauze nad 60 snímků/s, při nejvyšší rychlosti hry obvykle asi 60 snímků/s, ojediněle snímek 80–106 ms |

Podrobné záznamy s výchozími podmínkami, příkazy a výsledky jsou v [TESTS.md](TESTS.md).

## 6. Co nebylo možné ověřit

- **Zkouška s novými hráči neproběhla.** Postup a formulář jsou v [USER_TESTING.md](USER_TESTING.md).
- Windows a Linux: hra je sestavená, ale nebyla na nich spuštěná.
- Hra více hráčů mezi dvěma skutečnými počítači a přes internet. Ověřené je jen spojení uvnitř jednoho počítače, naposledy s osmi samostatnými programy.
- Výkon na referenčním šestijádrovém PC. Všechna měření jsou z notebooku Apple M2.
- Plná výška oken 1920 × 1080 a 2560 × 1440; displej dovolí nejvýš 1018 bodů.
- Celá kampaň odehraná člověkem od začátku do konce. Celé kampaně odehrála jen AI, v okně se zkoušely dny až měsíce.
- Přesnost historických odhadů. Jsou označené v [SOURCES.md](SOURCES.md).

## 7. Známé chyby a nedostatky

- Okenní zkoušky klikají v pevných časech. Na hodně vytíženém počítači se kliknutí občas ztratí a zkouška selže, i když je hra v pořádku; pak je potřeba ji zopakovat.
- Při nejvyšší rychlosti ve velmi zatíženém světě se ojediněle objeví snímek 80–106 ms (krátké cuknutí).
- Zkoušky v okně dřív ojediněle uvázly, nejspíš když okno něco zakrylo nebo do něj zasáhla skutečná myš. Teď jsou proti tomu ošetřené.
- Po porážce Osy se mezi kampaněmi liší hranice východní Evropy, západní a jižní Evropa vychází téměř stejně. Německo se rozdělí, jen když ho obsadí SSSR i západní vítězové (v poslední sadě 20 kampaní ani jednou, dřív ve dvou); Korea se nedělí nikdy.
- Válka v Evropě skončila v 19 z 20 automatických kampaní porážkou Osy: ve 12 do konce roku 1944, v 17 do listopadu 1945, jednou už v lednu 1942 a dvakrát až v letech 1947–1948. V jedné skončila roku 1947 dohodou. Na deseti nových semínkách Osa prohrála pokaždé (duben 1943 až červen 1946).
- Ovládání vojsk jsme s HoI4 porovnali jen podle veřejných snímků, videí a popisů; vedle sebe hry neběžely. Rozdíly jsou v [UI.md](UI.md#7-velení-vojskům).
- Vlastní událost má 49 států, tři a víc jich má 37. Zbylé malé státy mají jen společné krize a domácí úkoly.
- Nadpisy používají písmo ze systému, na Windows a Linuxu proto budou vypadat trochu jinak.
- Balíček pro macOS má jen místní podpis, na jiném počítači ho systém napoprvé odmítne.

## 8. Etapa

M9. Podmínky jednotlivých etap jsou v [ROADMAP.md](ROADMAP.md).

## 9. Další úkol

1. Spustit hru na Windows a na Linuxu podle [RELEASE_NOTES.md](RELEASE_NOTES.md) (dvě vestavěné zkoušky) a opravit, co ukážou.
2. Provést zkoušku nejméně s pěti novými hráči a opravit, co ukáže.
3. Změřit výkon na referenčním PC.
4. Potom označit verzi 1.0.

## 10. Jak hru spustit

```bash
open "build/release/HollowArmistice-0.9.0-macos/Hollow Armistice.app"
```

Ze zdrojů:

```bash
source ./env.sh && dotnet build -c Debug src/Client && "$GODOT" --path src/Client
```
