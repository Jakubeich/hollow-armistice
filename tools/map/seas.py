"""Naval zones: cs|en|lat|lon of the centre. Shapes grow from the centres over water only."""
SEAS = """
Severní moře – jih|Southern North Sea|53.2|3.0
Severní moře – střed|Central North Sea|56.0|3.2
Severní moře – sever|Northern North Sea|59.3|1.5
Německá zátoka|German Bight|54.4|7.2
Skagerrak a Kattegat|Skagerrak and Kattegat|57.4|10.2
Lamanšský průliv|English Channel|50.0|-1.5
Západní přístupy|Western Approaches|49.3|-7.5
Irské moře|Irish Sea|53.6|-5.0
Hebridské moře|Sea of the Hebrides|58.0|-8.5
Západní Balt|Western Baltic|54.9|13.6
Střední Balt|Central Baltic|56.6|18.8
Finský záliv|Gulf of Finland|59.8|25.0
Botnický záliv|Gulf of Bothnia|62.0|19.6
Rižský záliv|Gulf of Riga|57.6|23.5
Norské moře – jih|Southern Norwegian Sea|63.8|3.5
Norské moře – sever|Northern Norwegian Sea|69.0|8.0
Barentsovo moře – západ|Western Barents Sea|72.5|28.0
Barentsovo moře – východ|Eastern Barents Sea|71.5|46.0
Bílé moře|White Sea|65.9|38.0
Karské moře|Kara Sea|75.0|70.0
Moře Laptěvů|Laptev Sea|75.0|125.0
Východosibiřské moře|East Siberian Sea|73.0|162.0
Grónské moře|Greenland Sea|75.0|-6.0
Dánský průliv|Denmark Strait|66.5|-27.0
Islandské vody|Icelandic Waters|62.0|-18.0
Biskajský záliv|Bay of Biscay|45.5|-5.0
Portugalské pobřeží|Portuguese Coast|40.0|-11.5
Gibraltarský průliv|Strait of Gibraltar|35.8|-6.5
Alboránské moře|Alboran Sea|36.0|-2.8
Baleárské moře|Balearic Sea|40.2|3.2
Lví záliv|Gulf of Lion|42.6|4.6
Ligurské moře|Ligurian Sea|43.6|8.8
Tyrhénské moře|Tyrrhenian Sea|40.0|12.2
Sicilský průliv|Strait of Sicily|37.0|11.5
Jaderské moře|Adriatic Sea|43.0|15.2
Jónské moře|Ionian Sea|37.6|18.5
Zátoka Syrta|Gulf of Sirte|32.8|17.5
Egejské moře|Aegean Sea|38.3|25.2
Krétské moře|Sea of Crete|35.2|23.0
Libyjské pobřeží|Libyan Coast|33.3|23.8
Levantské moře|Levantine Sea|33.6|31.2
Marmarské moře|Sea of Marmara|40.7|28.2
Černé moře – západ|Western Black Sea|43.6|31.0
Černé moře – východ|Eastern Black Sea|43.3|37.6
Azovské moře|Sea of Azov|46.0|36.8
Kaspické moře|Caspian Sea|41.5|50.8
Severní Atlantik – střed|Central North Atlantic|52.0|-30.0
Severozápadní Atlantik|North-western Atlantic|53.0|-43.0
Labradorské moře|Labrador Sea|59.0|-53.0
Baffinův záliv|Baffin Bay|72.0|-65.0
Hudsonův záliv|Hudson Bay|59.0|-85.0
Arktické průjezdy|Arctic Passages|73.0|-105.0
Beaufortovo moře|Beaufort Sea|72.5|-140.0
Newfoundlandské mělčiny|Grand Banks|46.0|-50.0
Záliv svatého Vavřince|Gulf of St Lawrence|48.0|-61.5
Pobřeží Nového Skotska|Scotian Shelf|43.2|-64.0
Pobřeží Nové Anglie|New England Coast|40.0|-70.5
Pobřeží Karolíny|Carolina Coast|33.5|-75.5
Bermudské vody|Bermuda Waters|32.0|-64.0
Azorské vody|Azores Waters|39.0|-28.0
Severní Sargasové moře|Northern Sargasso Sea|33.0|-46.0
Madeirské vody|Madeira Waters|33.0|-17.0
Kanárské vody|Canary Waters|27.0|-17.5
Kapverdské vody|Cape Verde Waters|16.5|-23.0
Střední Atlantik|Middle Atlantic|20.0|-40.0
Floridský průliv|Straits of Florida|25.5|-78.0
Mexický záliv – východ|Eastern Gulf of Mexico|26.5|-85.5
Mexický záliv – západ|Western Gulf of Mexico|24.5|-94.0
Karibské moře – západ|Western Caribbean|17.5|-82.0
Karibské moře – střed|Central Caribbean|14.5|-74.0
Karibské moře – východ|Eastern Caribbean|14.5|-65.0
Panamský záliv – Atlantik|Panama Atlantic Coast|10.6|-79.8
Antilské vody|Antilles Waters|18.5|-57.0
Guyanské pobřeží|Guiana Coast|8.0|-50.0
Atlantické úžiny|Atlantic Narrows|0.0|-28.0
Sierraleonské pobřeží|Sierra Leone Coast|7.0|-16.0
Guinejský záliv|Gulf of Guinea|2.0|2.5
Severovýchodní Brazílie|North-eastern Brazil|-7.0|-32.0
Angolské pobřeží|Angolan Coast|-11.0|9.0
Vody Svaté Heleny|St Helena Waters|-16.0|-8.0
Pobřeží Rio de Janeira|Rio de Janeiro Coast|-24.0|-40.5
Jižní Atlantik – střed|Central South Atlantic|-30.0|-18.0
La Plata|River Plate|-36.5|-54.0
Argentinské pobřeží|Argentine Coast|-44.5|-61.0
Falklandské vody|Falkland Waters|-52.5|-57.0
Jihoafrické pobřeží – západ|Western Cape Waters|-32.5|13.5
Mys Dobré naděje|Cape of Good Hope|-38.0|23.0
Jižní Atlantik – jih|Far South Atlantic|-46.0|-15.0
Durbanské pobřeží|Durban Coast|-29.5|35.0
Mosambický průliv|Mozambique Channel|-18.5|41.0
Východní Madagaskar|Eastern Madagascar|-19.0|54.0
Zanzibarské pobřeží|Zanzibar Coast|-5.0|44.5
Somálské pobřeží|Somali Coast|5.5|52.5
Adenský záliv|Gulf of Aden|12.6|48.5
Rudé moře – jih|Southern Red Sea|16.5|40.8
Rudé moře – sever|Northern Red Sea|24.5|36.2
Ománský záliv|Gulf of Oman|23.5|61.0
Perský záliv|Persian Gulf|27.5|51.0
Arabské moře|Arabian Sea|16.0|66.0
Lakadivské moře|Laccadive Sea|8.5|74.0
Střední Indický oceán|Central Indian Ocean|-6.0|73.0
Jižní Indický oceán|Southern Indian Ocean|-32.0|75.0
Kergueleny|Kerguelen Waters|-47.0|60.0
Bengálský záliv – západ|Western Bay of Bengal|14.0|84.0
Bengálský záliv – sever|Northern Bay of Bengal|19.5|90.0
Andamanské moře|Andaman Sea|10.5|96.0
Východní Indický oceán|Eastern Indian Ocean|-12.0|95.0
Malacký průliv|Strait of Malacca|3.6|100.0
Západní Austrálie|Western Australian Coast|-28.0|110.0
Velký australský záliv|Great Australian Bight|-37.0|130.0
Jávské moře|Java Sea|-5.0|111.0
Jižní Java|South of Java|-11.5|111.0
Timorské moře|Timor Sea|-11.5|126.5
Bandské moře|Banda Sea|-5.5|127.0
Arafurské moře|Arafura Sea|-10.0|136.0
Makassarský průliv|Makassar Strait|-1.0|118.5
Celebeské moře|Celebes Sea|3.5|122.5
Suluské moře|Sulu Sea|8.5|120.0
Siamský záliv|Gulf of Siam|9.5|102.0
Jihočínské moře – jih|Southern South China Sea|7.0|109.5
Jihočínské moře – sever|Northern South China Sea|16.5|114.5
Tonkinský záliv|Gulf of Tonkin|19.8|107.8
Tchajwanský průliv|Formosa Strait|24.0|119.2
Východočínské moře|East China Sea|29.0|125.0
Žluté moře|Yellow Sea|36.0|123.0
Pochajský záliv|Gulf of Bohai|38.8|119.8
Korejský průliv|Korea Strait|34.3|129.0
Japonské moře – jih|Southern Sea of Japan|38.0|133.5
Japonské moře – sever|Northern Sea of Japan|43.5|138.0
Ochotské moře|Sea of Okhotsk|53.0|149.0
Kurilské vody|Kuril Waters|46.5|155.0
Pobřeží Honšú|Honshu Coast|35.5|143.5
Pobřeží Kjúšú|Kyushu Coast|30.0|133.5
Filipínské moře – sever|Northern Philippine Sea|21.5|129.0
Filipínské moře – jih|Southern Philippine Sea|11.0|131.5
Luzonský průliv|Luzon Strait|20.0|121.2
Mariánské vody|Mariana Waters|16.0|146.0
Karolínské vody|Caroline Waters|5.5|148.0
Boninské vody|Bonin Waters|27.5|146.0
Vody Wake|Wake Waters|21.0|165.0
Marshallovy vody|Marshall Waters|8.5|168.0
Bismarckovo moře|Bismarck Sea|-3.0|147.5
Šalomounské moře|Solomon Sea|-8.5|153.5
Vody Guadalcanalu|Guadalcanal Waters|-11.5|163.0
Korálové moře|Coral Sea|-16.5|151.0
Novokaledonské vody|New Caledonia Waters|-21.5|162.5
Tasmanovo moře|Tasman Sea|-35.0|158.0
Bassův průliv|Bass Strait|-40.0|146.0
Novozélandské vody|New Zealand Waters|-42.5|178.5
Fidžijské vody|Fiji Waters|-19.0|178.0
Samojské vody|Samoa Waters|-12.0|-172.0
Gilbertovy vody|Gilbert Waters|-1.5|178.0
Beringovo moře|Bering Sea|58.0|-177.0
Čukotské moře|Chukchi Sea|69.0|-171.0
Aleutské vody|Aleutian Waters|49.5|179.0
Aljašský záliv|Gulf of Alaska|56.5|-146.0
Severní Pacifik – západ|North-western Pacific|38.0|162.0
Severní Pacifik – střed|Central North Pacific|38.0|-172.0
Severní Pacifik – východ|North-eastern Pacific|42.0|-145.0
Midwayské vody|Midway Waters|27.0|-176.0
Havajské vody|Hawaiian Waters|21.0|-158.5
Pobřeží Britské Kolumbie|British Columbia Coast|49.0|-129.5
Pobřeží Kalifornie|California Coast|35.0|-124.5
Mexické pobřeží|Mexican Pacific Coast|19.0|-109.0
Kalifornský záliv|Gulf of California|26.5|-110.8
Středoamerické pobřeží|Central American Coast|10.5|-91.0
Panamský záliv – Pacifik|Gulf of Panama|7.0|-80.5
Galapážské vody|Galápagos Waters|-1.0|-91.0
Peruánské pobřeží|Peruvian Coast|-13.0|-80.5
Severní Chile|Northern Chilean Coast|-26.0|-74.5
Jižní Chile|Southern Chilean Coast|-42.0|-78.0
Drakeův průliv|Drake Passage|-56.5|-70.0
Tahitské vody|Tahiti Waters|-17.5|-149.0
Vody Line|Line Islands Waters|2.0|-158.0
Východní Pacifik|Eastern Pacific|8.0|-125.0
Jihovýchodní Pacifik|South-eastern Pacific|-28.0|-105.0
Jižní Pacifik|South Pacific|-40.0|-150.0
""".strip()
