#!/usr/bin/env python3
"""Czech exonyms for regions, sectors and towns, applied to data/map/world.json. Only display names change; numbers and links of the map stay the same. Can be run repeatedly."""
import json, os
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
CS = dict(l.split("|") for l in """
Hanover|Hannover
København|Kodaň
Luxembourg|Lucemburk
Liège|Lutych
Saarbrücken|Saarbrücken
Uzhgorod|Užhorod
Maladzyechna|Maladzečna
Rivne|Rovno
Lutsk|Luck
Klaipėda|Klajpeda
Rodos|Rhodos
Patra|Patras
Ioanina|Ioannina
Iraklio|Heraklion
Kavala|Kavala
Dobrich|Dobrič
Constanța|Konstanca
Brașov|Brašov
Izmayil|Izmajil
Pristina|Priština
Banja Luka|Banja Luka
Archangel|Archangelsk
Naryan Mar|Narjan-Mar
Petrozavodsk|Petrozavodsk
Cherepovets|Čerepovec
Bryansk|Brjansk
Lipetsk|Lipeck
Khmelnytskyy|Proskurov
Cherkasy|Čerkasy
Sevastopol|Sevastopol
Vitsyebsk|Vitebsk
Homyel|Gomel
Qaraghandy|Karaganda
Aqtobe|Akťubinsk
Oskemen|Usť-Kamenogorsk
Oral|Uralsk
Mirny|Mirnyj
Blagoveshchensk|Blagověščensk
Petropavlovsk-Kamchatsky|Petropavlovsk-Kamčatskij
Choibalsan|Čojbalsan
Shenyeng|Mukden
Dairen|Dairen
Granada\u200e|Granada
Havana|Havana
Mexico City|Ciudad de México
Beirut|Bejrút
Jerusalem|Jeruzalém
Tel Aviv|Tel Aviv
Medina|Medína
Basra|Basra
Mosul|Mosul
Kuwait City|Kuvajt
Doha|Dauhá
Giza|Gíza
Tabriz|Tabríz
Shiraz|Šíráz
Mashhad|Mašhad
Kerman|Kermán
Yazd|Jazd
Herat|Herát
Mazar-i-Sharif|Mazár-e Šaríf
Hyderabad|Hajdarábád
Srinagar|Šrínagar
Varanasi|Benáres
Kanpur|Kánpur
Jaipur|Džajpur
Jodhpur|Džódhpur
Ahmedabad|Ahmadábád
Patna|Patna
Bangkok|Bangkok
Manila|Manila
Montréal|Montreal
Asunción|Asunción
Yaoundé|Yaoundé
Taihoku|Tchaj-pej
Brest II|Brest
Birmingham II|Birmingham (Alabama)
Portland II|Portland (Oregon)
Barcelona II|Barcelona (Venezuela)
San Juan II|San Juan (Argentina)
Ft.  Worth|Fort Worth
Guatemala City|Ciudad de Guatemala
Odesa|Oděsa
Homs|Homs
""".strip().replace("\\u200e", "\u200e").split("\n"))
EN = {"København": "Copenhagen", "Brest II": "Brest (Brittany)", "Birmingham II": "Birmingham (Alabama)", "Portland II": "Portland (Oregon)", "Barcelona II": "Barcelona (Venezuela)", "San Juan II": "San Juan (Argentina)", "Ft.  Worth": "Fort Worth", "Granada\u200e": "Granada", "Göteborg": "Gothenburg", "Shenyeng": "Mukden", "Vitsyebsk": "Vitebsk", "Homyel": "Gomel", "Liège": "Liège", "Rivne": "Rovno", "Lutsk": "Lutsk", "Khmelnytskyy": "Proskurov"}


def apply(world):
    def name(s, table):
        base, dash, rest = s.partition(" – ")
        return table.get(base, base) + dash + rest
    n = 0
    for r in world["regions"]:
        # two towns share the name Brest: the one on the Bug keeps its older Czech name
        east = r["cs"] in ("Brest", "Brest Litevský") and world["sectors"]["x"][r["center"]] > 180
        for k, t in (("cs", CS), ("en", EN)):
            new = "Brest Litevský" if east and k == "cs" else "Brest-Litovsk" if east else name(r[k], t)
            n += new != r[k]; r[k] = new
        for c in r["cities"]:
            # the English name of a town is also its key in data/world (capitals, naval bases), so it stays as it is
            a = "Brest Litevský" if c[0] == "Brest" and r["cs"] == "Brest Litevský" else name(c[0], CS); n += a != c[0]; c[0] = a
    for i in range(len(world["sectors"]["cs"])):
        r = world["regions"][world["sectors"]["region"][i]]
        for k, t in (("cs", CS), ("en", EN)):
            s = world["sectors"][k][i]; base, dash, rest = s.partition(" – ")
            new = (r[k] if r["cs"] == "Brest Litevský" and base in ("Brest", r[k]) else t.get(base, base)) + dash + rest
            n += new != s; world["sectors"][k][i] = new
    return n


if __name__ == "__main__":
    path = ROOT + "/data/map/world.json"; w = json.load(open(path, encoding="utf-8")); n = apply(w)
    json.dump(w, open(path, "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":")); print("renamed", n)
