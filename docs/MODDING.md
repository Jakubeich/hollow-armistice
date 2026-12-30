# Modifikace a vlastní scénáře

Modifikace mění jen data. Žádný kód se z ní nespouští.

## Kam patří

- dodané ukázky: složka `mods` vedle hry,
- vlastní: složka, kterou otevře **Modifikace → Otevřít složku**.

```
moje_uprava/
  mod.json
  data/
    scenarios/lhota.patch.json
    localization/cs/moje.json
```

## mod.json

| Pole | Význam |
|---|---|
| `name`, `name_en`, `description`, `description_en` | texty ve správci |
| `version`, `author` | zobrazí se |
| `game_version` | `*`, nebo verze hry, pro kterou je určená |
| `dependencies` | názvy složek modifikací, které musí být načtené dřív |

## Jak se mění data

Soubor `data/xyz.json` nahradí celý původní soubor. Soubor `data/xyz.patch.json` změní jen uvedené hodnoty:

```json
{
  "nodes": { "@id": { "brod": { "stock": 70 } } },
  "connections": { "@id": { "bridge": { "capacity_by_day": [10, 10, 6, 3, 3] } } }
}
```

- Objekt se spojí s původním po jednotlivých polích.
- Seznam se nahradí celý. Položku seznamu podle `id` změní zápis `"@id": { "jméno": { … } }`.
- Pozdější modifikace přepíše dřívější. Pořadí určuje správce.

Celou kampaň lze přidat v `data/world/extra_scenarios.json` jako seznam scénářů s polem `base` (například `"1937"`), který uvádí jen rozdíly. Jméno a popis dodají texty `scen.w<id>`, `scen.w<id>.s` a `scen.w<id>.d`.

Moduly tanků a letadel jsou v `data/rules/parts.json`, podvozky a draky s místy a standardní výbavou v `data/rules/frames.json`. Texty jsou `part.<id>` a `frame.<id>`. Letecké oblasti jsou v `data/map/air.json` jako seznam krajů; každý kraj smí být jen v jedné.

Moduly lodí jsou v `data/rules/modules.json` (druh, přínos k hodnotám, práce, potřebný výzkum), trupy a jejich místa v `data/rules/hulls.json`. Pole `std` určuje modul standardní lodi, `fixed` pevné místo, `optional` pevné místo, které smí zůstat prázdné, a `tech` výzkum, který místo otevře.

## Kontrola

**Zkontrolovat a použít** načte všechna data nanečisto. Při chybě hra napíše soubor a pole a nic nezmění. Když se poškozená modifikace objeví až při startu, hra vypne všechny a oznámí to.

Uložená hra si pamatuje seznam modifikací. Při načtení s jinou sestavou nabídne zapnutí té původní.

## Ukázky

- `nova_povoden`: čtvrtý den přijde druhá povodňová vlna.
- `drazsi_objizdka`: objížďka přes Pilu stojí šest jednotek práce místo čtyř.

Obě lze zapnout současně.

## Editor krátkých scénářů

**Vlastní scénáře** upraví Lhotu, Ostrovy i Kongres posuvníky. Výsledek je soubor JSON ve složce hráče, lze ho poslat dalšímu hráči nebo vložit do modifikace do `data/scenarios/custom/`.
