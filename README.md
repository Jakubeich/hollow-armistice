# Hollow Armistice

Historická strategie pro PC o vedení státu v letech 1937–1949. Hráč řídí vládu, hospodářství, dopravu, armádu i diplomacii kteréhokoli z přibližně osmdesáti států. Svět se počítá po hodinách a hra vždy ukáže, proč se něco stalo.

Tři věci odlišují hru od podobných titulů:

- **Závazky vlády.** Slib se počítá podle toho, co opravdu dorazilo, ne podle zmáčknutého tlačítka.
- **Společná doprava.** Obyvatelé, průmysl, obchod i armáda se dělí o stejné tratě, přístavy a lodě. Dva plány lze porovnat na sedm dní dopředu, aniž by se hra změnila.
- **Podmíněné operace.** Vojenský plán má fáze a podmínky. Když se rozkaz nesplní, hra napíše, která podmínka chyběla.

## Co je ve hře

| Část | Obsah |
|---|---|
| Kampaně | 1. 7. 1937 „Křehká rovnováha“, 1. 5. 1941 „Přetížené přístavy“; hodnocení 31. 12. 1949, potom lze pokračovat |
| Krátké scénáře | Most u Lhoty (výuka, s bojem o Sedlo), Ostrovy v mlze, Zimní kongres |
| Mapa | 734 krajů, 5 061 sektorů, 177 námořních zón, 20 mapových režimů |
| Hra více hráčů | 2–8 hráčů v místní síti nebo přes přímou adresu, společná vláda, pozorovatel, návrat po výpadku |
| Úpravy | modifikace jen z dat, správce modifikací, editor krátkých scénářů |
| Jazyky | čeština a angličtina |

Přesný stav, známé nedostatky a neověřené části jsou v [docs/STATUS.md](docs/STATUS.md).

## Spuštění ze zdrojů

Návod platí pro macOS. Nástroje v repozitáři nejsou, po stažení projektu je připraví jeden příkaz:

```bash
tools/setup.sh
```

Do složky `.tools` stáhne .NET SDK 10.0.405 a Godot 4.7.2 .NET (dohromady asi 410 MB, po rozbalení a sestavení asi 1,5 GB), ověří jejich kontrolní součty a připraví obrázky a zvuky. Potřebuje připojení k internetu. Do systému nic neinstaluje a lze ho pustit znovu, hotové věci přeskočí. Prostředí pak nastaví `env.sh`.

Hru sestavíte a spustíte takto:

```bash
source ./env.sh && dotnet build -c Debug src/Client && "$GODOT" --path src/Client
```

Testy pravidel:

```bash
source ./env.sh && dotnet test tests
```

Kampaň bez grafiky:

```bash
tools/run.sh campaign --scenario 1937 --days 90 --states 1
```

Celá automatická kampaň s denní kontrolou stavu a zátěžový svět:

```bash
tools/run.sh full --scenario 1937 --seed 1
```

```bash
tools/run.sh stress --days 30 --runs 3
```

Sestavení balíčku hry potřebuje navíc exportní šablony Godotu (stahuje se 1,1 GB) a Mac s čipem Apple:

```bash
tools/setup.sh release
```

```bash
tools/release/build.sh macos
```

Pro Windows a Linux se při prvním sestavení stáhne i běhový balíček .NET:

```bash
tools/release/build.sh windows --download
```

Místo `windows` lze napsat `linux`. Podklady pro nové vygenerování mapy stáhne `tools/setup.sh map`; ke hraní nejsou potřeba, hotová mapa je v `data/map`.

Na Windows a Linuxu skripty připravené nejsou. Nainstalujte si .NET SDK 10.0.405 a Godot 4.7.2 ve verzi .NET a před prvním sestavením založte prázdnou složku `.tools/feed`. Hra se tam zatím nikdy nespouštěla.

Vývojářská diagnostika je ve hře pod F3. Data cizích států ukáže jen po spuštění s přepínačem `--dev`.

## Dokumentace

| Soubor | Pro koho |
|---|---|
| [docs/PRIRUCKA.md](docs/PRIRUCKA.md) | hráč |
| [docs/UI.md](docs/UI.md) | návrhář, design systém rozhraní a jeho předloha |
| [docs/SCENARE.md](docs/SCENARE.md) | hráč, popis všech scénářů a rady |
| [docs/MODDING.md](docs/MODDING.md) | autor modifikací a scénářů |
| [docs/MULTIPLAYER.md](docs/MULTIPLAYER.md) | hostitel síťové hry |
| [docs/RULES.md](docs/RULES.md) | přesná pravidla a vzorce |
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | programátor |
| [docs/MODELS.md](docs/MODELS.md) | grafik, výroba 3D modelů a obrázků |
| [docs/REFERENCES.md](docs/REFERENCES.md) | fotografie, podle kterých se modelovalo |
| [docs/STATUS.md](docs/STATUS.md) | stav projektu, chyby a další úkol |
| [docs/RELEASE_NOTES.md](docs/RELEASE_NOTES.md) | poznámky k vydání |
| [docs/TESTS.md](docs/TESTS.md) | záznamy přejímacích testů |
| [docs/USER_TESTING.md](docs/USER_TESTING.md) | vedoucí testování s lidmi |
| [docs/SOURCES.md](docs/SOURCES.md) | původ dat, odhady a licence |
| [docs/ROADMAP.md](docs/ROADMAP.md), [CHANGELOG.md](CHANGELOG.md) | vývoj |
