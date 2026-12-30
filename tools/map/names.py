"""Czech and period names. key = Natural Earth name | cs | en (period name when it differs)"""
NAMES = {}
for line in """
Pizen|Plzeň|Plzeň
Prague|Praha|Prague
Vienna|Vídeň|Vienna
Warsaw|Varšava|Warsaw
London|Londýn|London
Paris|Paříž|Paris
Berlin|Berlín|Berlin
Rome|Řím|Rome
Moscow|Moskva|Moscow
St. Petersburg|Leningrad|Leningrad
St.  Petersburg|Leningrad|Leningrad
Washington,  D.C.|Washington|Washington
Velikiy Novgorod|Novgorod|Novgorod
New Taipei|Tan-šuej|Tamsui
Volzhskiy|Bezrodnoje|Bezrodnoye
Novokuybishevsk|Lipjagi|Lipyagi
Naberezhnyye Chelny|Čelny|Chelny
Severodvinsk|Molotovsk|Molotovsk
Saint Petersburg|Leningrad|Leningrad
Budapest|Budapešť|Budapest
Bucharest|Bukurešť|Bucharest
Belgrade|Bělehrad|Belgrade
Zagreb|Záhřeb|Zagreb
Ljubljana|Lublaň|Ljubljana
Sofia|Sofie|Sofia
Athens|Atény|Athens
Thessaloniki|Soluň|Salonika
Istanbul|Istanbul|Istanbul
Copenhagen|Kodaň|Copenhagen
Brussels|Brusel|Brussels
Antwerpen|Antverpy|Antwerp
Antwerp|Antverpy|Antwerp
The Hague|Haag|The Hague
Lisbon|Lisabon|Lisbon
Geneva|Ženeva|Geneva
Zürich|Curych|Zurich
Basel|Basilej|Basel
Milan|Milán|Milan
Turin|Turín|Turin
Genoa|Janov|Genoa
Venice|Benátky|Venice
Naples|Neapol|Naples
Florence|Florencie|Florence
Trieste|Terst|Trieste
Rijeka|Fiume|Fiume
Munich|Mnichov|Munich
Hamburg|Hamburk|Hamburg
Cologne|Kolín nad Rýnem|Cologne
Frankfurt|Frankfurt nad Mohanem|Frankfurt
Nürnberg|Norimberk|Nuremberg
Dresden|Drážďany|Dresden
Leipzig|Lipsko|Leipzig
Hannover|Hannover|Hanover
Chemnitz|Saská Kamenice|Chemnitz
Görlitz|Zhořelec|Görlitz
Regensburg|Řezno|Regensburg
Passau|Pasov|Passau
Bremen|Brémy|Bremen
Mainz|Mohuč|Mainz
Trier|Trevír|Trier
Salzburg|Salcburk|Salzburg
Linz|Linec|Linz
Graz|Štýrský Hradec|Graz
Wrocław|Vratislav|Breslau
Wroclaw|Vratislav|Breslau
Gdańsk|Gdaňsk|Danzig
Gdansk|Gdaňsk|Danzig
Szczecin|Štětín|Stettin
Kaliningrad|Královec|Königsberg
Olsztyn|Olštýn|Allenstein
Elbląg|Elbing|Elbing
Opole|Opolí|Oppeln
Gliwice|Hlivice|Gleiwitz
Legnica|Lehnice|Liegnitz
Wałbrzych|Valbřich|Waldenburg
Jelenia Góra|Jelení Hora|Hirschberg
Jelenia Gora|Jelení Hora|Hirschberg
Gorzów Wielkopolski|Landsberg|Landsberg
Zielona Góra|Zelená Hora|Grünberg
Zielona Gora|Zelená Hora|Grünberg
Koszalin|Köslin|Köslin
Słupsk|Stolp|Stolp
Kraków|Krakov|Kraków
Krakow|Krakov|Kraków
Katowice|Katovice|Katowice
Poznan|Poznaň|Poznań
Poznań|Poznaň|Poznań
Łódź|Lodž|Łódź
Lodz|Lodž|Łódź
Bydgoszcz|Bydhošť|Bydgoszcz
Torun|Toruň|Toruń
Lublin|Lublin|Lublin
Rzeszow|Řešov|Rzeszów
Lviv|Lvov|Lwów
Ternopil|Tarnopol|Tarnopol
Ivano-Frankivsk|Stanislavov|Stanisławów
Vilnius|Vilno|Wilno
Kaunas|Kaunas|Kaunas
Klaipeda|Klajpeda|Memel
Brest|Brest|Brest
Hrodna|Grodno|Grodno
Riga|Riga|Riga
Tallinn|Tallinn|Tallinn
Helsinki|Helsinky|Helsinki
Vyborg|Vyborg|Viipuri
Oslo|Oslo|Oslo
Stockholm|Stockholm|Stockholm
Göteborg|Göteborg|Gothenburg
Kiev|Kyjev|Kiev
Kyiv|Kyjev|Kiev
Kharkiv|Charkov|Kharkov
Odessa|Oděsa|Odessa
Dnipro|Dněpropetrovsk|Dnepropetrovsk
Dnipropetrovsk|Dněpropetrovsk|Dnepropetrovsk
Donetsk|Stalino|Stalino
Luhansk|Vorošilovgrad|Voroshilovgrad
Zaporizhzhya|Záporoží|Zaporozhye
Zaporizhzhia|Záporoží|Zaporozhye
Mykolayiv|Nikolajev|Nikolaev
Mariupol|Mariupol|Mariupol
Chernivtsi|Černovice|Cernăuți
Chernihiv|Černihiv|Chernigov
Chisinau|Kišiněv|Chișinău
Chișinău|Kišiněv|Chișinău
Minsk|Minsk|Minsk
Gomel|Homel|Gomel
Vitebsk|Vitebsk|Vitebsk
Mahilyow|Mogilev|Mogilev
Volgograd|Stalingrad|Stalingrad
Samara|Kujbyšev|Kuybyshev
Nizhny Novgorod|Gorkij|Gorky
Nizhniy Novgorod|Gorkij|Gorky
Tver|Kalinin|Kalinin
Yekaterinburg|Sverdlovsk|Sverdlovsk
Perm|Molotov|Molotov
Orenburg|Čkalov|Chkalov
Vladikavkaz|Ordžonikidze|Ordzhonikidze
Krasnodar|Krasnodar|Krasnodar
Rostov|Rostov na Donu|Rostov-on-Don
Rostov-on-Don|Rostov na Donu|Rostov-on-Don
Voronezh|Voroněž|Voronezh
Smolensk|Smolensk|Smolensk
Arkhangelsk|Archangelsk|Arkhangelsk
Arkhangel'sk|Archangelsk|Arkhangelsk
Murmansk|Murmansk|Murmansk
Yaroslavl|Jaroslavl|Yaroslavl
Vladivostok|Vladivostok|Vladivostok
Khabarovsk|Chabarovsk|Khabarovsk
Irkutsk|Irkutsk|Irkutsk
Yakutsk|Jakutsk|Yakutsk
Novosibirsk|Novosibirsk|Novosibirsk
Novokuznetsk|Stalinsk|Stalinsk
Kemerovo|Kemerovo|Kemerovo
Chelyabinsk|Čeljabinsk|Chelyabinsk
Tolyatti|Stavropol na Volze|Stavropol-on-Volga
Chita|Čita|Chita
Ulan Ude|Ulan-Ude|Ulan-Ude
Astana|Akmolinsk|Akmolinsk
Nur-Sultan|Akmolinsk|Akmolinsk
Almaty|Alma-Ata|Alma-Ata
Shymkent|Čimkent|Chimkent
Tashkent|Taškent|Tashkent
Samarqand|Samarkand|Samarkand
Dushanbe|Stalinabad|Stalinabad
Bishkek|Frunze|Frunze
Ashgabat|Ašchabad|Ashkhabad
Tbilisi|Tbilisi|Tbilisi
Yerevan|Jerevan|Yerevan
Baku|Baku|Baku
Ganca|Kirovabad|Kirovabad
Ankara|Ankara|Ankara
Izmir|Izmir|Izmir
Beijing|Peking|Peiping
Shanghai|Šanghaj|Shanghai
Nanjing|Nanking|Nanking
Tianjin|Tiencin|Tientsin
Guangzhou|Kanton|Canton
Chongqing|Čchung-čching|Chungking
Chengdu|Čcheng-tu|Chengtu
Wuhan|Wu-chan|Hankow
Xian|Si-an|Sian
Xi'an|Si-an|Sian
Qingdao|Čching-tao|Tsingtao
Jinan|Ťi-nan|Tsinan
Taiyuan|Tchaj-jüan|Taiyuan
Kunming|Kchun-ming|Kunming
Changsha|Čchang-ša|Changsha
Hangzhou|Chang-čou|Hangchow
Fuzhou|Fu-čou|Foochow
Xiamen|Sia-men|Amoy
Nanchang|Nan-čchang|Nanchang
Zhengzhou|Čeng-čou|Chengchow
Luoyang|Luo-jang|Loyang
Kaifeng|Kchaj-feng|Kaifeng
Lanzhou|Lan-čou|Lanchow
Guiyang|Kuej-jang|Kweiyang
Nanning|Nan-ning|Nanning
Guilin|Kuej-lin|Kweilin
Hefei|Che-fej|Hofei
Shenyang|Mukden|Mukden
Changchun|Sin-ťing|Hsinking
Harbin|Charbin|Harbin
Dalian|Dairen|Dairen
Jilin|Ťi-lin|Kirin
Hohhot|Kuej-suej|Kweisui
Baotou|Pao-tchou|Paotow
Urumqi|Ti-chua|Tihwa
Ürümqi|Ti-chua|Tihwa
Lhasa|Lhasa|Lhasa
Ulaanbaatar|Ulánbátar|Ulan Bator
Hong Kong|Hongkong|Hong Kong
Macau|Macao|Macau
Taipei|Taihoku|Taihoku
Kaohsiung|Takao|Takao
Seoul|Keidžó|Keijo
Pusan|Fuzan|Fusan
Busan|Fuzan|Fusan
Pyongyang|Heidžó|Heijo
Inchon|Džinsen|Jinsen
Tokyo|Tokio|Tokyo
Osaka|Ósaka|Osaka
Kyoto|Kjóto|Kyoto
Yokohama|Jokohama|Yokohama
Hiroshima|Hirošima|Hiroshima
Nagoya|Nagoja|Nagoya
Sapporo|Sapporo|Sapporo
Yuzhno-Sakhalinsk|Tojohara|Toyohara
Hanoi|Hanoj|Hanoi
Ho Chi Minh City|Saigon|Saigon
Da Nang|Tourane|Tourane
Phnom Penh|Phnompenh|Phnom Penh
Phnom Penh|Phnompenh|Phnom Penh
Vientiane|Vientiane|Vientiane
Bangkok|Bangkok|Bangkok
Rangoon|Rangún|Rangoon
Yangon|Rangún|Rangoon
Mandalay|Mandalaj|Mandalay
Singapore|Singapur|Singapore
Kuala Lumpur|Kuala Lumpur|Kuala Lumpur
Jakarta|Batávie|Batavia
Bandung|Bandung|Bandoeng
Surabaya|Surabaja|Soerabaja
Medan|Medan|Medan
Makassar|Makassar|Makassar
Ujungpandang|Makassar|Makassar
Banjarmasin|Banjarmasin|Banjarmasin
Jayapura|Hollandia|Hollandia
Manila|Manila|Manila
Delhi|Dillí|Delhi
New Delhi|Nové Dillí|New Delhi
Mumbai|Bombaj|Bombay
Kolkata|Kalkata|Calcutta
Chennai|Madrás|Madras
Bengaluru|Bangalúr|Bangalore
Karachi|Karáčí|Karachi
Lahore|Láhaur|Lahore
Dhaka|Dháka|Dacca
Colombo|Kolombo|Colombo
Kathmandu|Káthmándú|Kathmandu
Faisalabad|Lyallpur|Lyallpur
Islamabad|Rávalpindí|Rawalpindi
Kabul|Kábul|Kabul
Tehran|Teherán|Tehran
Isfahan|Isfahán|Isfahan
Baghdad|Bagdád|Baghdad
Basra|Basra|Basra
Mosul|Mosul|Mosul
Riyadh|Rijád|Riyadh
Jeddah|Džidda|Jeddah
Makkah|Mekka|Mecca
Sanaa|San'á|Sana'a
Aden|Aden|Aden
Muscat|Maskat|Muscat
Damascus|Damašek|Damascus
Beirut|Bejrút|Beirut
Aleppo|Halab|Aleppo
Jerusalem|Jeruzalém|Jerusalem
Tel Aviv-Yafo|Tel Aviv|Tel Aviv
Haifa|Haifa|Haifa
Amman|Ammán|Amman
Cairo|Káhira|Cairo
Alexandria|Alexandrie|Alexandria
Port Said|Port Saíd|Port Said
Khartoum|Chartúm|Khartoum
Omdurman|Omdurmán|Omdurman
Tripoli|Tripolis|Tripoli
Banghazi|Benghází|Benghazi
Benghazi|Benghází|Benghazi
Tubruq|Tobruk|Tobruk
Tunis|Tunis|Tunis
Algiers|Alžír|Algiers
Oran|Oran|Oran
Casablanca|Casablanca|Casablanca
Rabat|Rabat|Rabat
Tangier|Tanger|Tangier
Addis Ababa|Addis Abeba|Addis Ababa
Asmara|Asmara|Asmara
Mogadishu|Mogadišo|Mogadishu
Nairobi|Nairobi|Nairobi
Harare|Salisbury|Salisbury
Lusaka|Lusaka|Lusaka
Maputo|Lourenço Marques|Lourenço Marques
Kinshasa|Léopoldville|Léopoldville
Lubumbashi|Élisabethville|Élisabethville
Kisangani|Stanleyville|Stanleyville
Luanda|Luanda|Luanda
Lagos|Lagos|Lagos
Dakar|Dakar|Dakar
Accra|Akkra|Accra
Antananarivo|Tananarive|Tananarive
Djibouti|Džibuti|Djibouti
Cape Town|Kapské Město|Cape Town
Pretoria|Pretorie|Pretoria
Washington, D.C.|Washington|Washington
New York|New York|New York
Philadelphia|Filadelfie|Philadelphia
Mexico City|Ciudad de México|Mexico City
Havana|Havana|Havana
Santo Domingo|Ciudad Trujillo|Ciudad Trujillo
Panama City|Panama|Panama City
Bogota|Bogotá|Bogotá
Brasilia|Goiás|Goiás
Brasília|Goiás|Goiás
Goiania|Goiânia|Goiânia
Asuncion|Asunción|Asunción
Canberra|Canberra|Canberra
Port Moresby|Port Moresby|Port Moresby
Yuzhno Sakhalinsk|Tojohara|Toyohara
Kosice|Košice|Košice
Košice|Košice|Košice
Bratislava|Bratislava|Bratislava
Uzhhorod|Užhorod|Užhorod
Plzen|Plzeň|Plzeň
Plzeň|Plzeň|Plzeň
Usti Nad Labem|Ústí nad Labem|Ústí nad Labem
Ústí nad Labem|Ústí nad Labem|Ústí nad Labem
Zlin|Zlín|Zlín
Ceske Budejovice|České Budějovice|České Budějovice
Hradec Kralove|Hradec Králové|Hradec Králové
Strasbourg|Štrasburk|Strasbourg
Marseille|Marseille|Marseille
Nice|Nice|Nice
Bordeaux|Bordeaux|Bordeaux
Dublin|Dublin|Dublin
Edinburgh|Edinburgh|Edinburgh
Seville|Sevilla|Seville
Reykjavík|Reykjavík|Reykjavík
Tirana|Tirana|Tirana
Skopje|Skopje|Skopje
Sarajevo|Sarajevo|Sarajevo
Novi Sad|Novi Sad|Novi Sad
Podgorica|Podgorica|Podgorica
Iași|Jasy|Iași
Iasi|Jasy|Iași
Cluj-Napoca|Kluž|Cluj
Timișoara|Temešvár|Timișoara
Timisoara|Temešvár|Timișoara
Brasov|Brašov|Brașov
Constanta|Constanța|Constanța
Varna|Varna|Varna
Szeged|Segedín|Szeged
Debrecen|Debrecín|Debrecen
Nicosia|Nikósie|Nicosia
Tiraspol|Tiraspol|Tiraspol
Kyzyl|Kyzyl|Kyzyl
Thimphu|Punakha|Punakha
Izhevsk|Iževsk|Izhevsk
Kazan|Kazaň|Kazan
Saratov|Saratov|Saratov
Astrakhan|Astrachaň|Astrakhan
Ulyanovsk|Uljanovsk|Ulyanovsk
Kursk|Kursk|Kursk
Ryazan|Rjazaň|Ryazan
Tula|Tula|Tula
Groznyy|Groznyj|Grozny
Makhachkala|Machačkala|Makhachkala
Stavropol|Vorošilovsk|Voroshilovsk
Sevastopol|Sevastopol|Sevastopol
Simferopol|Simferopol|Simferopol
Magnitogorsk|Magnitogorsk|Magnitogorsk
Ufa|Ufa|Ufa
Omsk|Omsk|Omsk
Krasnoyarsk|Krasnojarsk|Krasnoyarsk
""".strip().split('\n'):
    a, b, c = line.split('|'); NAMES[a] = (b, c)
