"""Air zones: groups of regions an air wing is sent to. Named regions first, then the rest of each area. Output data/map/air.json."""
import json, os
root = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
m = json.load(open(os.path.join(root, 'data/map/world.json'))); R = m['regions']; A = m['areas']
Z = '''
Severní Německo|Northern Germany|GERMANY:Hannover+Brémy+Hamburk+Rostock
Západní Německo|Western Germany|GERMANY:Essen+Frankfurt nad Mohanem+Saarbrücken+Stuttgart,LUXEMBOURG
Jižní Německo|Southern Germany|GERMANY:Mnichov+Řezno+Norimberk
Střední Německo|Central Germany|GERMANY,G_POMERANIA
Východní Prusko a Pobaltí|East Prussia and the Baltic|G_EASTPRUSSIA,L_MEMEL,LITHUANIA,LATVIA,ESTONIA
Alpy|The Alps|AUSTRIA,SWITZERLAND
Čechy a Slezsko|Bohemia and Silesia|CZ_BOHEMIA,CZ_SUDETEN,CZ_TESIN,G_SILESIA,P_SILESIA
Karpaty a Uhry|Carpathians and Hungary|SK_NORTH,SK_SOUTH,CZ_RUTHENIA,HUNGARY
Polsko|Poland|P_WARTHE,P_CORRIDOR,DANZIG,P_GENGOV
Východní Polsko|Eastern Poland|P_BIALYSTOK,P_VILNIUS,P_WBELARUS,P_WUKRAINE
Finsko|Finland|FINLAND,FI_KARELIA
Laponsko|Lapland|FI_PETSAMO,S_RUSSIA_NW:Murmansk
Švédsko|Sweden|SWEDEN
Norsko|Norway|NORWAY,FAROE
Dánsko|Denmark|DENMARK
Island a Grónsko|Iceland and Greenland|ICELAND,GREENLAND
Benelux|Low Countries|NETHERLANDS,BELGIUM
Severní Francie|Northern France|F_OCC:Lille+Rouen+Reims+Paříž+Troyes+Nancy,F_ALSACE
Západní Francie|Western France|F_OCC
Jižní Francie|Southern France|F_FREE
Jižní Anglie|Southern England|GREATBRITAIN:Londýn+Southend-on-Sea+Cardiff+Birmingham
Severní Anglie a Skotsko|Northern England and Scotland|GREATBRITAIN
Irsko|Ireland|IRELAND,N_IRELAND
Severní Španělsko|Northern Spain|SPAIN_NAT:Zaragoza+León+Valladolid+Salamanca+Vigo+Bilbao,SPAIN_NORTH,SPAIN_REP:Barcelona+Madrid
Jižní Španělsko|Southern Spain|SPAIN_NAT:Granada+Sevilla+Palma,SPAIN_REP,GIBRALTAR
Portugalsko|Portugal|PORTUGAL
Severní Itálie|Northern Italy|ITALY:Benátky+Janov+San Marino+Bologna+Turín+Milán,I_ISTRIA
Střední Itálie|Central Italy|ITALY:Neapol+Salerno+Řím+Perugia
Sicílie a Sardinie|Sicily and Sardinia|ITALY,MALTA
Západní Balkán|Western Balkans|Y_SLOVENIA_N,Y_SLOVENIA_S,Y_DALMATIA,Y_CROATIA,Y_BACKA
Srbsko a Albánie|Serbia and Albania|Y_SERBIA,Y_MONTENEGRO,Y_MACEDONIA,ALBANIA
Řecko|Greece|G_MAINLAND,G_WEST,G_THRACE,G_CRETE,I_DODEC
Bulharsko|Bulgaria|BULGARIA,R_SDOBRUJA
Rumunsko|Romania|ROMANIA,R_NTRANS,R_BESSARABIA,R_BUKOVINA,R_BUDJAK
Západní Turecko|Western Turkey|TURKEY:Konya+Istanbul+Ankara+İzmir
Východní Turecko|Eastern Turkey|TURKEY,HATAY
Leningrad|Leningrad|S_RUSSIA_NW:Leningrad+Novgorod+Pskov+Petrozavodsk+Čerepovec
Severní Rusko|Northern Russia|S_RUSSIA_NW
Bělorusko|Belarus|S_BELARUS,S_RUSSIA_C:Smolensk+Brjansk
Moskva|Moscow|S_RUSSIA_C:Kalinin+Kostroma+Moskva+Ivanovo+Rjazaň
Střední Rusko|Central Russia|S_RUSSIA_C
Západní Ukrajina|Western Ukraine|S_UKRAINE:Černihiv+Kyjev+Proskurov+Čerkasy+Oděsa
Východní Ukrajina|Eastern Ukraine|S_UKRAINE,S_CRIMEA
Dolní Don a Kubáň|Lower Don and Kuban|S_RUSSIA_S:Rostov na Donu+Krasnodar+Elista,S_VOLGA:Stalingrad+Astrachaň
Kavkaz|The Caucasus|S_CAUCASUS,S_RUSSIA_S
Povolží|The Volga|S_VOLGA
Ural|The Urals|S_URAL
Západní Turkestán|Western Turkestan|S_CENTRALASIA:Akťubinsk+Uralsk+Mangyshlak+Ašchabad
Východní Turkestán|Eastern Turkestan|S_CENTRALASIA
Západní Sibiř|Western Siberia|S_SIBERIA:Surgut+Novosibirsk+Omsk+Krasnojarsk+Noginsk
Východní Sibiř|Eastern Siberia|S_SIBERIA
Bajkal|Baikal|S_SIBERIA:Irkutsk+Ulan-Ude,S_FAREAST:Čita
Dálný východ|Soviet Far East|S_FAREAST:Vladivostok+Blagověščensk,KARAFUTO
Ochotské pobřeží|Okhotsk coast|S_FAREAST
Mongolsko|Mongolia|MONGOLIA,TANNU,MENGJIANG
Severní Mandžusko|Northern Manchuria|MANCHURIA:Hailar+Genhe+Yakeshi – sever+Yichun+Charbin+Mudangiang
Jižní Mandžusko|Southern Manchuria|MANCHURIA,KWANTUNG
Severní Čína|Northern China|C_HEBEI,C_SHANDONG,C_SHANXI,C_HENAN_N
Východní Čína|Eastern China|C_JIANGNAN,C_ZHEJIANG_S,C_JIANGXI_N,C_JIANGXI,C_FUJIAN,TAIWAN
Střední Čína|Central China|C_HENAN,C_WUHAN,C_HUBEI,C_HUNAN
Jižní Čína|Southern China|C_CANTON,C_GUANGDONG,C_HAINAN,C_GUANGXI,HONGKONG,MACAU
S’-čchuan a Jün-nan|Sichuan and Yunnan|C_SICHUAN,C_YUNNAN,C_GUIZHOU
Severozápadní Čína|North-western China|C_SHAANXI,C_YANAN,C_GANSU
Sin-ťiang|Xinjiang|XINJIANG
Tibet|Tibet|TIBET
Korea|Korea|KOREA
Severní Japonsko|Northern Japan|JAPAN:Asahikawa+Sapporo+Sendai+Niigata
Jižní Japonsko|Southern Japan|JAPAN
Severní Indočína|Northern Indochina|INDOCHINA_N
Jižní Indočína a Siam|Southern Indochina and Siam|INDOCHINA_S,SIAM
Barma|Burma|BURMA
Malajsko|Malaya|MALAYA
Sumatra|Sumatra|NEI_SUMATRA
Jáva|Java|NEI_JAVA
Borneo|Borneo|N_BORNEO,NEI_BORNEO
Východní Indie (ostrovy)|Eastern Indies|NEI_EAST,PORT_TIMOR
Filipíny|Philippines|PHILIPPINES
Indus|The Indus|RAJ_NORTH:Quetta+Turbat+Quetta – západ+Láhaur+Karáčí+Saidu+Gilgit+Šrínagar
Severní Indie|Northern India|RAJ_NORTH,NEPAL
Bengálsko a Ásám|Bengal and Assam|RAJ_GANGES:Kalkata+Itanagar+Guwahati+Dháka+Aizawl+Jamshedpur+Patna,BHUTAN
Střední Indie|Central India|RAJ_GANGES,RAJ_SOUTH:Bombaj+Nagpur+Surat
Jižní Indie|Southern India|RAJ_SOUTH,GOA,CEYLON
Afghánistán|Afghanistan|AFGHANISTAN
Írán|Iran|IRAN
Irák a Záliv|Iraq and the Gulf|IRAQ,KUWAIT,GULF
Arábie|Arabia|SAUDI,YEMEN,ADEN,OMAN
Levanta|The Levant|SYRIA,PALESTINE,CYPRUS
Egypt|Egypt|EGYPT
Súdán|Sudan|SUDAN
Kyrenaika|Cyrenaica|LIBYA:Al Jawf+Benghází
Tripolsko|Tripolitania|LIBYA
Tunisko a Alžírsko|Tunisia and Algeria|TUNISIA,ALGERIA:Alžír+Constantine+Oran
Sahara|The Sahara|ALGERIA
Maroko|Morocco|MOROCCO,SP_MOROCCO,SP_SAHARA,SPAIN_NAT:Las Palmas
Západní Afrika|West Africa|FR_WAFRICA,BR_WAFRICA,LIBERIA,PORT_WAFRICA
Rovníková Afrika|Equatorial Africa|FR_EQAFRICA,CAMEROON,SP_GUINEA
Kongo|The Congo|CONGO
Východní Afrika|East Africa|BR_EAFRICA
Africký roh|Horn of Africa|ETHIOPIA,ERITREA,IT_SOMALIA,BR_SOMALIA,DJIBOUTI
Angola a Rhodesie|Angola and Rhodesia|ANGOLA,RHODESIA
Mosambik a Madagaskar|Mozambique and Madagascar|MOZAMBIQUE,MADAGASCAR
Jižní Afrika|South Africa|SOUTHAFRICA,SWAFRICA,BECHUANALAND
Nová Anglie|New England|USA_NE:New York+Filadelfie+Portland+Boston
Chesapeake a Karolíny|Chesapeake and the Carolinas|USA_NE,USA_SOUTH:Raleigh+Virginia Beach+Atlanta+Louisville
Velká jezera|Great Lakes|USA_MIDWEST:Detroit+Milwaukee+Chicago+Cleveland+Indianapolis
Velké pláně|Great Plains|USA_MIDWEST
Jih Spojených států|American South|USA_SOUTH:Miami+Birmingham (Alabama)+Jackson+New Orleans+Memphis+Little Rock
Texas|Texas|USA_SOUTH
Kalifornie|California|USA_WEST:Los Angeles+San Francisco+Reno+Phoenix
Severozápad Spojených států|Pacific Northwest|USA_WEST:Portland (Oregon)+Seattle+Boise+Missoula
Skalnaté hory|Rocky Mountains|USA_WEST
Aljaška|Alaska|ALASKA
Havaj|Hawaii|HAWAII
Východní Kanada|Eastern Canada|CANADA_E,NEWFOUNDLAND
Západní Kanada|Western Canada|CANADA_W:Terrace+Vancouver+Whitehorse+Calgary
Střední Kanada|Central Canada|CANADA_W
Severní Mexiko|Northern Mexico|MEXICO:Ciudad Juárez+Culiacán+Monterrey+Tijuana
Jižní Mexiko|Southern Mexico|MEXICO
Střední Amerika|Central America|GUATEMALA,BR_HONDURAS,HONDURAS,SALVADOR,NICARAGUA,COSTARICA,PANAMA,PANAMA_CANAL
Velké Antily|Greater Antilles|CUBA,HAITI,DOMINICANA,PUERTORICO
Malé Antily|Lesser Antilles|BR_WINDIES,FR_WINDIES,CURACAO
Kolumbie a Venezuela|Colombia and Venezuela|COLOMBIA,VENEZUELA,ECUADOR
Guyana|The Guianas|BR_GUIANA,SURINAME,FR_GUIANA
Peru a Bolívie|Peru and Bolivia|PERU,BOLIVIA
Amazonie|Amazonia|BRAZIL_N
Severovýchodní Brazílie|North-eastern Brazil|BRAZIL_NE
Jihovýchodní Brazílie|South-eastern Brazil|BRAZIL_SE
Chile|Chile|CHILE
La Plata|River Plate|ARGENTINA:Buenos Aires+Rosario+Resistencia+Córdoba,URUGUAY,PARAGUAY
Severozápadní Argentina|North-western Argentina|ARGENTINA:Salta+Tucumán+San Juan (Argentina)+Mendoza
Patagonie|Patagonia|ARGENTINA,FALKLANDS
Queensland|Queensland|AUSTRALIA_E:Longreach+Mackay+Port Douglas+Mount Isa+Cairns+Brisbane
Jihovýchodní Austrálie|South-eastern Australia|AUSTRALIA_E,AUSTRALIA_W:Adelaide
Západní Austrálie|Western Australia|AUSTRALIA_W:Geraldton+Perth
Severní teritorium|Northern Territory|AUSTRALIA_W
Nová Guinea|New Guinea|NEWGUINEA
Nový Zéland|New Zealand|NEWZEALAND
Střední Tichomoří|Central Pacific|PACIFIC_MANDATE,USA_PACIFIC
Jižní Tichomoří|South Pacific|NZ_PACIFIC,BR_PACIFIC,FR_PACIFIC
Indický oceán|Indian Ocean|INDIANOCEAN
'''
zones = []; taken = {}; by = {}
for i, r in enumerate(R): by.setdefault(A[r['area']]['id'], []).append(i)
rows = [l.split('|') for l in Z.strip().split('\n')]
for k, (cs, en, parts) in enumerate(rows):
    for p in parts.split(','):
        if ':' in p:
            a, names = p.split(':')
            for n in names.split('+'):
                hit = [i for i in by[a] if R[i]['cs'] == n]; assert len(hit) == 1, (cs, a, n, hit); assert hit[0] not in taken, n; taken[hit[0]] = k
for k, (cs, en, parts) in enumerate(rows):
    for p in parts.split(','):
        if ':' not in p:
            for i in by[p]:
                if i not in taken: taken[i] = k
            by[p + '*'] = 1
assert len(taken) == len(R), [(R[i]['cs'], A[R[i]['area']]['id']) for i in range(len(R)) if i not in taken]
for k, (cs, en, _) in enumerate(rows):
    g = sorted(i for i, z in taken.items() if z == k); assert g, cs; zones.append(dict(cs=cs, en=en, regions=g))
json.dump(zones, open(os.path.join(root, 'data/map/air.json'), 'w'), ensure_ascii=False, separators=(',', ':'))
print(len(zones), 'air zones, largest', max(len(z['regions']) for z in zones))
