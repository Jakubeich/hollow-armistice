# Situation on 1 July 1937. Fields: tag|capital|government|bloc|parties dem,con,soc,com,fas,agr|trust,stability,war support|corruption,reputation|
# forces (I infantry, O motorised, A armoured, C cavalry, H mountain, L marines, S garrison; q quality, r reserves in thousands; F B N T R aircraft; bb cv ca cl dd ss es ships; M tens of merchant ships)|technology year|laws|elections|people
# Numbers of units are the author's estimates based on common reference works; see docs/SOURCES.md.
D = """
ALB|Tirana|Authoritarian|Conservative|100,600,50,50,100,100|480,450,250|450,430|I1 S1 q300 r10|1933||
|head:Zog I.;pm:Koço Kota
AUT|Vienna|Authoritarian|Conservative|120,380,250,40,190,20|430,380,250|200,500|I7 O1 q450 r60 F40 B20 R20|1936||
|head:Wilhelm Miklas;pm:Kurt Schuschnigg;foreign:Guido Schmidt;staff:Alfred Jansa
BEL|Brussels|ConstitutionalMonarchy|Conservative|120,330,330,50,110,60|560,560,250|150,600|I14 C2 S3 q500 r250 F80 B40 R60 M8|1936|conscription_general|1939-04-02/4
|head:Leopold III.;pm:Paul van Zeeland:reformer;foreign:Paul-Henri Spaak:diplomat:Socialist
BUL|Sofia|Authoritarian|Conservative|150,420,120,60,100,150|500,480,300|280,470|I9 C2 q380 r120 F40 B30 M1|1934||
|head:Boris III.;pm:Georgi Kjoseivanov
CZE|Prague|Parliamentary|Agrarian|190,170,140,100,170,230|580,520,420|160,640|I20 O4 C4 H2 S6 q620 r500 F330 B150 T10 R200 M0|1937|conscription_general,economy_early,education_technical|1939-05-19/4
|head:Edvard Beneš:diplomat:Democratic;pm:Milan Hodža:organiser:Agrarian;foreign:Kamil Krofta:diplomat:Democratic;defence:František Machník:organiser:Agrarian;finance:Josef Kalfus:financier:Conservative;interior:Josef Černý:policeman:Agrarian;agriculture:Josef Zadina:agrarian:Agrarian;industry:Josef Václav Najman:industrialist:Conservative;transport:Rudolf Bechyně:organiser:Socialist;staff:Ludvík Krejčí:fortifier:Democratic;air:Jaroslav Fajfr:air_advocate:Democratic
DEN|København|ConstitutionalMonarchy|Socialist|100,250,430,30,20,170|650,650,100|100,620|I3 S2 q400 r60 F30 B10 R20 es4 dd6 ss6 M22|1936|conscription_limited|1939-04-03/4
|head:Christian X.;pm:Thorvald Stauning:reformer;foreign:Peter Munch:pacifist:Democratic
DNZ|Danzig|Authoritarian|Fascist|60,120,110,20,690,0|450,450,350|250,350|S1 q300 r5|1935||
|head:Arthur Greiser:hardliner
EST|Tallinn|Authoritarian|Agrarian|150,250,150,20,80,350|540,520,330|180,540|I3 q400 r60 F20 B10 ss2 M2|1935||
|head:Konstantin Päts:organiser;army:Johan Laidoner:strategist
FIN|Helsinki|Parliamentary|Agrarian|100,220,390,20,80,190|620,600,350|80,640|I9 C1 S2 q560 r250 F40 B30 R20 ss5 es2 M6|1936|conscription_general|1939-07-01/3
|head:Kyösti Kallio::Agrarian;pm:Aimo Kaarlo Cajander::Democratic;foreign:Rudolf Holsti:diplomat:Democratic;army:Carl Gustaf Mannerheim:strategist:Conservative
FRA|Paris|Parliamentary|Democratic|230,280,260,130,70,30|480,420,250|260,640|I34 O6 A1 C5 H4 L1 S10 q560 r2500 F500 B450 N60 T60 R350 bb6 cv1 ca7 cl10 dd60 ss75 es20 M70|1937|conscription_general,economy_early,workhours_forty,health_insurance|1940-05-01/4
|head:Albert Lebrun:cautious:Conservative;pm:Camille Chautemps:cautious;foreign:Yvon Delbos:diplomat;defence:Édouard Daladier:organiser;finance:Georges Bonnet:financier;interior:Marx Dormoy:policeman:Socialist;agriculture:Georges Monnet:agrarian:Socialist;transport:Henri Queuille:organiser;staff:Maurice Gamelin:fortifier;air:Pierre Cot:air_advocate;navy:François Darlan:sea_lord:Conservative
GER|Berlin|Fascist|Fascist|60,180,90,60,600,10|620,650,470|350,330|I32 O4 A3 C1 H1 S2 q640 r600 F700 B800 N60 T200 R250 bb2 ca3 cl6 dd10 ss36 es10 M78|1937|conscription_general,economy_partial,industry_directed,trade_limited,workhours_long,researchpolicy_military|
|head:Adolf Hitler:hardliner;foreign:Konstantin von Neurath:diplomat:Conservative;defence:Werner von Blomberg:organiser:Conservative;finance:Lutz Schwerin von Krosigk:financier:Conservative;industry:Hjalmar Schacht:financier:Conservative;transport:Julius Dorpmüller:organiser:Conservative;interior:Wilhelm Frick:policeman;agriculture:Richard Walther Darré:agrarian;staff:Ludwig Beck:strategist:Conservative;army:Werner von Fritsch:drillmaster:Conservative;air:Hermann Göring:air_advocate;navy:Erich Raeder:sea_lord:Conservative
GRE|Athens|Authoritarian|Conservative|200,430,80,60,100,130|460,480,330|300,520|I12 C1 S2 q430 r250 F40 B40 R30 ca1 dd10 ss6 M38|1935|conscription_general|
|head:Jiří II.;pm:Ioannis Metaxas:fortifier
HUN|Budapest|Authoritarian|Conservative|80,480,120,20,210,90|520,520,380|230,450|I7 C2 O1 q400 r120 F60 B40|1935||
|head:Miklós Horthy::Conservative;pm:Kálmán Darányi:organiser;foreign:Kálmán Kánya:diplomat;defence:Vilmos Rőder:organiser;finance:Tihamér Fabinyi:financier
IRL|Dublin|Parliamentary|Conservative|350,460,120,0,20,50|600,600,80|120,600|I2 q350 r20 F5 M2|1935|conscription_volunteer|1938-06-17/5
|pm:Éamon de Valera:populist;foreign:Éamon de Valera:diplomat;finance:Seán MacEntee:financier;defence:Frank Aiken:organiser
ITA|Rome|Fascist|Fascist|60,220,70,60,560,30|560,560,420|400,360|I44 O3 A2 C3 H5 L1 S6 q470 r1200 F600 B700 N150 T120 R300 bb4 ca7 cl12 dd60 ss85 es30 M64|1936|conscription_general,economy_early,industry_directed,trade_limited|
|head:Viktor Emanuel III.::Conservative;pm:Benito Mussolini:populist;foreign:Galeazzo Ciano:diplomat;finance:Paolo Thaon di Revel:financier;agriculture:Edmondo Rossoni:agrarian;transport:Antonio Stefano Benni:organiser;research:Giuseppe Bottai:reformer;staff:Pietro Badoglio:cautious:Conservative;army:Alberto Pariani:drillmaster;air:Giuseppe Valle:air_advocate;navy:Domenico Cavagnari:sea_lord
LAT|Riga|Authoritarian|Agrarian|130,250,150,30,80,360|530,520,320|190,530|I4 q400 r80 F30 B15 ss2 M4|1935||
|head:Kārlis Ulmanis:agrarian;foreign:Vilhelms Munters:diplomat;defence:Jānis Balodis:organiser
LIT|Kaunas|Authoritarian|Conservative|180,400,100,40,80,200|480,470,360|230,520|I3 C1 q380 r80 F30 B15|1935||
|head:Antanas Smetona;pm:Juozas Tūbelis:agrarian;foreign:Stasys Lozoraitis:diplomat
LUX|Luxembourg|ConstitutionalMonarchy|Conservative|170,480,280,40,20,10|650,650,60|80,620|q200 r1|1936|conscription_volunteer|1940-06-01/6
|head:Charlotte;pm:Joseph Bech:diplomat;foreign:Joseph Bech:diplomat
NED|Amsterdam|ConstitutionalMonarchy|Conservative|140,480,220,30,80,50|620,620,150|100,640|I8 S5 q400 r180 F80 B60 N30 R40 cl4 dd8 ss20 es6 M52|1936|conscription_limited,trade_free|1941-05-26/4
|head:Vilemína;pm:Hendrikus Colijn:financier
NOR|Oslo|ConstitutionalMonarchy|Socialist|170,240,420,10,20,140|660,650,90|70,650|I4 S2 q350 r60 F20 B15 N10 dd6 ss8 es4 M86|1936|conscription_limited,trade_free|1941-10-01/4
|head:Haakon VII.;pm:Johan Nygaardsvold:reformer;foreign:Halvdan Koht:pacifist
POL|Warsaw|Authoritarian|Conservative|110,430,150,30,110,170|520,500,460|230,520|I30 O1 C11 H1 S4 q500 r900 F250 B180 R200 dd4 ss3 es2 M5|1936|conscription_general,economy_early|1938-11-06/5
|head:Ignacy Mościcki:scientist;pm:Felicjan Sławoj Składkowski:organiser;foreign:Józef Beck:diplomat;defence:Tadeusz Kasprzycki:organiser;finance:Eugeniusz Kwiatkowski:industrialist;industry:Antoni Roman:industrialist;transport:Juliusz Ulrych:organiser;agriculture:Juliusz Poniatowski:agrarian;staff:Wacław Stachiewicz:strategist;army:Edward Rydz-Śmigły:hardliner;air:Ludomił Rayski:air_advocate;navy:Jerzy Świrski:sea_lord
POR|Lisbon|Authoritarian|Conservative|140,560,80,60,120,40|520,560,200|220,520|I6 S5 q330 r80 F20 B20 dd6 ss3 M6|1934||
|head:Óscar Carmona;pm:António de Oliveira Salazar:financier
ROM|Bucharest|ConstitutionalMonarchy|Democratic|330,150,60,20,200,240|450,430,350|430,520|I22 C4 H2 S2 q400 r600 F150 B120 R100 dd4 ss1 M4|1935|conscription_general|1937-12-20/4
|head:Karel II.:corrupt:Conservative;pm:Gheorghe Tătărescu:organiser;foreign:Victor Antonescu:diplomat
SOV|Moscow|Communist|Communist|10,20,40,880,10,40|520,560,430|330,350|I84 O2 A4 C24 H4 S6 q470 r3000 F2200 B2000 N300 T250 R900 bb3 ca1 cl4 dd20 ss110 es20 M26|1936|conscription_general,economy_partial,trade_closed,industry_nationalised,health_public,workhours_long|
|head:Josif Stalin:hardliner;pm:Vjačeslav Molotov:organiser;foreign:Maxim Litvinov:diplomat;defence:Kliment Vorošilov:drillmaster;finance:Grigorij Griňko:financier;industry:Valerij Mežlauk:industrialist;transport:Lazar Kaganovič:organiser;interior:Nikolaj Ježov:policeman;agriculture:Michail Černov:agrarian;staff:Boris Šapošnikov:strategist;air:Jakov Alksnis:air_advocate;navy:Vladimir Orlov:sea_lord
SPA|Barcelona|Parliamentary|Socialist|210,60,350,280,30,70|520,360,620|250,480|I34 O1 C1 S4 q400 r300 F200 B90 R60 bb1 cl3 dd13 ss6 M20|1936|conscription_general,economy_partial|
|head:Manuel Azaña:reformer:Democratic;pm:Juan Negrín:financier;foreign:José Giral:diplomat:Democratic;defence:Indalecio Prieto:organiser;interior:Julián Zugazagoitia:policeman;staff:Vicente Rojo:strategist
SPN|Salamanca|Military|Conservative|20,520,30,10,400,20|560,540,600|280,330|I36 O2 A1 C2 S3 L1 q480 r250 F220 B160 T30 R50 ca1 cl2 dd4 ss2 M10|1936|conscription_general,economy_partial|
|head:Francisco Franco:hardliner;pm:Francisco Franco:hardliner;staff:Fidel Dávila:organiser
SWE|Stockholm|ConstitutionalMonarchy|Socialist|120,250,460,40,10,120|700,700,120|60,680|I8 O1 S2 q480 r250 F70 B60 R40 ca1 cl2 dd16 ss16 es4 M30|1937|conscription_limited,trade_export,health_insurance|1940-09-15/4
|head:Gustav V.;pm:Per Albin Hansson:reformer;foreign:Rickard Sandler:diplomat;finance:Ernst Wigforss:financier
SUI|Bern|Parliamentary|Democratic|300,280,270,20,20,110|720,720,200|50,700|I8 H3 S3 q500 r300 F80 B20 R60|1937|conscription_general,trade_export|1939-10-29/4
|head:Giuseppe Motta:diplomat:Conservative;foreign:Giuseppe Motta:diplomat:Conservative
TUR|Ankara|Authoritarian|Conservative|120,640,90,20,40,90|600,600,320|260,580|I23 C5 H2 S4 q420 r600 F90 B80 R70 bb1 cl2 dd4 ss5 M8|1935|conscription_general,industry_directed|1939-03-26/4
|head:Kemal Atatürk:reformer;pm:İsmet İnönü:strategist;foreign:Tevfik Rüştü Aras:diplomat;finance:Fuat Ağralı:financier;industry:Celâl Bayar:industrialist;defence:Kâzım Özalp:organiser;interior:Şükrü Kaya:policeman;transport:Ali Çetinkaya:organiser;staff:Fevzi Çakmak:fortifier
UKG|London|ConstitutionalMonarchy|Conservative|110,530,310,10,20,20|600,620,200|120,650|I13 O2 A1 S14 L1 q600 r300 F600 B900 N220 T80 R300 bb15 cv5 ca15 cl38 dd150 ss50 es40 M350|1937|conscription_volunteer,economy_early,trade_export|1940-11-14/5
|head:Jiří VI.;pm:Neville Chamberlain:financier;foreign:Anthony Eden:diplomat;defence:Leslie Hore-Belisha:reformer:Democratic;finance:John Simon:financier:Democratic;interior:Samuel Hoare:policeman;industry:Oliver Stanley:industrialist;agriculture:William Morrison:agrarian;transport:Leslie Burgin:organiser:Democratic;staff:Cyril Deverell:drillmaster;air:vikomt Swinton:air_advocate;navy:Duff Cooper:sea_lord
YUG|Belgrade|Authoritarian|Conservative|200,360,80,60,60,240|430,400,360|330,520|I16 C2 H2 S3 q420 r600 F120 B120 R80 cl1 dd4 ss4 M16|1935|conscription_general|1938-12-11/4
|head:princ Pavel:diplomat;pm:Milan Stojadinović:financier;foreign:Milan Stojadinović:diplomat
AFG|Kabul|AbsoluteMonarchy|Conservative|100,700,20,20,60,100|500,520,250|350,480|I4 C2 q250 r40|1930||
|head:Muhammad Záhir Šáh;pm:Muhammad Hášim Chán:organiser
BHU|Punakha|AbsoluteMonarchy|Conservative|0,900,0,0,0,100|600,650,100|200,480|q200 r1|1925||
|head:Džigme Wangčhug
CHI|Nanking|Military|Conservative|110,480,60,120,110,120|480,360,560|520,560|I120 O1 C8 H4 S22 q330 r2000 F150 B120 R60 cl3 es8 M6|1933|conscription_general,economy_early|
|head:Lin Sen;pm:Čankajšek:hardliner;foreign:Wang Čchung-chuej:diplomat;defence:Che Jing-čchin:organiser;finance:Kchung Siang-si:corrupt;industry:Wu Ting-čchang:industrialist;transport:Čang Ťia-ao:financier;interior:Ťiang Cuo-pin:policeman;staff:Čcheng Čchien:strategist;navy:Čchen Šao-kchuan:sea_lord
PRC|Yulin|Communist|Communist|10,10,80,850,0,50|620,600,650|100,420|I5 C1 q380 r40|1932|conscription_general|
|head:Mao Ce-tung:strategist;foreign:Čou En-laj:diplomat;army:Ču Te:organiser
XIN|Tihwa|Authoritarian|Communist|50,250,100,350,50,200|420,430,300|400,400|I3 C2 q300 r30 F10|1932||
|head:Šeng Š'-cchaj:hardliner
IRN|Tehran|Authoritarian|Conservative|120,600,60,60,60,100|450,520,280|380,500|I12 C4 q320 r120 F40 B40 R40 es2|1933|conscription_general|
|head:Rezá Šáh Pahlaví:reformer;pm:Mahmúd Džam:organiser
IRQ|Baghdad|ConstitutionalMonarchy|Conservative|150,560,80,20,100,90|430,380,320|400,480|I3 C1 q330 r30 F30 B20|1934||
|head:Ghází I.;pm:Hikmat Sulajmán:organiser
JAP|Tokyo|ConstitutionalMonarchy|Conservative|190,370,60,10,300,70|580,520,560|250,380|I17 O1 A1 C4 L2 S5 q600 r900 F500 B550 N450 T60 R250 bb9 cv4 ca12 cl20 dd100 ss60 es12 M110|1937|conscription_general,economy_partial,trade_limited,industry_directed|1941-04-30/4
|head:Hirohito;pm:Fumimaro Konoe:populist;foreign:Kóki Hirota:diplomat;defence:Hadžime Sugijama:hardliner:Fascist;finance:Okinori Kaja:financier;industry:Šindži Jošino:industrialist;transport:Čikuhei Nakadžima:industrialist;interior:Eiiči Baba:policeman;agriculture:Jorijasu Arima:agrarian;staff:princ Kan'in Kotohito:drillmaster:Fascist;navy:Micumasa Jonai:sea_lord
MAN|Hsinking|Authoritarian|Fascist|40,350,20,30,450,110|350,420,300|450,250|I6 C3 S4 q300 r100 F20 M1|1934|conscription_limited,industry_directed|
|head:Pchu-i;pm:Čang Ťing-chuej:organiser
MEN|Paotow|Authoritarian|Conservative|50,550,20,30,250,100|380,400,300|400,300|C3 q280 r15|1932||
|head:Demčugdongrub:hardliner
MON|Ulan Bator|Communist|Communist|10,100,30,780,0,80|450,430,380|300,380|C6 I1 q340 r30 F10 B10|1932|conscription_general,industry_nationalised|
|head:Anandyn Amar;army:Chorlogín Čojbalsan:hardliner
NEP|Kathmandu|AbsoluteMonarchy|Conservative|50,850,0,0,0,100|520,600,200|300,520|I3 q380 r40|1928||
|head:Tribhuvan;pm:Džuddha Šamšér:organiser
OMA|Muscat|AbsoluteMonarchy|Conservative|0,900,0,0,0,100|450,480,200|350,480|S1 q200 r2|1926||
|head:Sa'íd bin Tajmúr
SAU|Riyadh|AbsoluteMonarchy|Conservative|0,900,0,0,0,100|520,560,250|350,500|I2 C2 q260 r20|1928||
|head:Abd al-Azíz ibn Saúd:diplomat;foreign:Fajsal:diplomat
SIA|Bangkok|ConstitutionalMonarchy|Democratic|360,320,40,30,170,80|500,480,300|320,510|I7 C1 q360 r90 F50 B40 es2 ss2 dd4 M1|1934|conscription_general|1942-11-01/4
|head:Ananda Mahidol::Conservative;pm:Phraja Phahon:organiser;defence:Plaek Phibunsongkhram:hardliner:Fascist
TIB|Lhasa|AbsoluteMonarchy|Conservative|0,900,0,0,0,100|560,520,150|250,480|I1 q220 r5|1922||
|head:Rating rinpočhe
TAN|Kyzyl|Communist|Communist|0,60,20,860,0,60|480,480,200|300,350|C1 q250 r2|1930||
|head:Salčak Toka:hardliner
YEM|Sana'a|AbsoluteMonarchy|Conservative|0,900,0,0,0,100|460,480,250|380,470|I3 q230 r20|1925||
|head:imám Jahjá
PHI|Manila|Presidential|Conservative|160,620,60,20,20,120|580,560,200|300,560|I2 S1 q340 r40 F10 M4|1935|conscription_limited|1941-11-11/4
|head:Manuel Quezon:populist
RAJ|New Delhi|Transitional|Conservative|380,300,100,40,20,160|430,480,200|300,520|I7 C4 S8 q470 r150 F20 B40 es5 M14|1935|conscription_volunteer|
|head:lord Linlithgow:organiser
EGY|Cairo|ConstitutionalMonarchy|Democratic|480,350,50,20,40,60|470,440,250|400,520|I3 q330 r40 F20 M5|1934|conscription_limited|1938-04-01/5
|head:Fárúk::Conservative;pm:Mustafá an-Nahhás:populist
ETH||Exile|Conservative|50,850,0,0,0,100|500,400,600|300,560|q300 r5|1928||
|head:Haile Selassie:diplomat
LIB|Monrovia|Presidential|Conservative|150,750,0,0,0,100|480,520,100|450,480|S1 q220 r2 M1|1928|conscription_volunteer|1939-05-01/4
|head:Edwin Barclay:organiser
SAF|Pretoria|Parliamentary|Conservative|250,450,60,10,110,120|540,540,180|180,580|I2 O1 S2 q440 r60 F20 B30 M5|1936|conscription_volunteer|1938-05-18/5
|pm:James Barry Munnik Hertzog:cautious
USA|Washington|Presidential|Democratic|560,360,20,10,20,30|600,620,80|180,640|I4 O1 C2 L1 S4 q520 r300 F500 B350 N500 T80 R300 bb15 cv4 ca16 cl12 dd150 ss70 es10 M190|1937|conscription_volunteer,trade_export,education_public|1940-11-05/4
|head:Franklin D. Roosevelt:reformer;foreign:Cordell Hull:diplomat;defence:Harry Woodring:pacifist;finance:Henry Morgenthau:financier;industry:Daniel Roper:industrialist;interior:Harold Ickes:reformer;agriculture:Henry Wallace:agrarian;staff:Malin Craig:organiser;navy:Claude Swanson:sea_lord
CAN|Ottawa|Parliamentary|Democratic|480,300,100,10,20,90|600,620,130|130,620|I2 S1 q460 r70 F30 B30 dd6 es2 M22|1936|conscription_volunteer,trade_export|1940-03-26/4
|pm:William Lyon Mackenzie King:cautious
MEX|Mexico City|Presidential|Socialist|180,170,430,60,40,120|580,540,120|380,540|I9 C5 q330 r120 F30 B30 es4 M3|1934|conscription_volunteer,industry_licensed|1940-07-07/6
|head:Lázaro Cárdenas:reformer
GUA|Guatemala City|Presidential|Conservative|120,650,30,20,80,100|450,520,120|400,470|I1 q260 r10|1930||1943-02-01/6
|head:Jorge Ubico:hardliner
HON|Tegucigalpa|Presidential|Conservative|180,600,20,10,50,140|440,500,100|450,470|I1 q240 r8 M10|1930||1943-02-01/6
|head:Tiburcio Carías Andino:hardliner
SAL|San Salvador|Presidential|Conservative|120,620,30,40,80,110|430,500,120|420,460|I1 q250 r8|1930||1939-03-01/6
|head:Maximiliano Hernández Martínez:hardliner
NIC|Managua|Presidential|Conservative|150,650,20,10,60,110|420,500,120|500,450|I1 q260 r6|1930||1943-01-01/6
|head:Anastasio Somoza García:corrupt
COS|San José|Presidential|Conservative|250,500,40,50,20,140|620,620,60|180,580|S1 q220 r3|1932|conscription_volunteer|1940-02-11/4
|head:León Cortés Castro:organiser
PAN|David|Presidential|Conservative|260,500,60,20,60,100|520,500,80|380,520|S1 q220 r2 M22|1932|conscription_volunteer|1940-06-02/4
|head:Juan Demóstenes Arosemena:organiser
CUB|Havana|Presidential|Conservative|270,420,110,80,30,90|450,440,110|430,500|I2 q300 r20 F5 es3 M2|1933|conscription_volunteer|1940-07-14/4
|head:Federico Laredo Brú:cautious
HAI|Port-au-Prince|Presidential|Conservative|180,600,50,20,30,120|400,430,100|500,470|S1 q220 r3|1928|conscription_volunteer|1941-05-15/5
|head:Sténio Vincent:populist
DOM|Ciudad Trujillo|Presidential|Conservative|60,800,10,10,60,60|460,560,180|520,400|I1 q270 r8|1931||1938-05-16/4
|head:Rafael Trujillo:hardliner
COL|Bogotá|Presidential|Democratic|540,320,60,20,10,50|580,560,110|280,580|I4 q320 r50 F15 es2 M2|1934|conscription_limited|1938-05-01/4
|head:Alfonso López Pumarejo:reformer
VEN|Caracas|Presidential|Conservative|210,560,70,30,30,100|500,500,110|400,520|I3 q290 r30 F10 es2 M6|1933|trade_export|1941-04-28/5
|head:Eleazar López Contreras:organiser
ECU|Quito|Military|Conservative|250,450,120,40,30,110|400,360,150|430,470|I2 q280 r25|1931||
|head:Federico Páez:hardliner
PER|Lima|Military|Conservative|170,560,100,40,70,60|450,470,180|380,500|I6 q340 r60 F30 B20 cl2 ss4 M3|1933|conscription_general|1939-10-22/6
|head:Óscar R. Benavides:organiser
BOL|La Paz|Military|Socialist|130,280,360,50,90,90|400,320,200|430,450|I4 q340 r60 F10|1932|conscription_general,industry_licensed|
|head:David Toro:reformer
PAR|Asunción|Military|Socialist|170,300,320,30,80,100|430,320,240|380,460|I3 C1 q370 r60 es2|1931|conscription_general|
|head:Rafael Franco:reformer
URU|Montevideo|Presidential|Conservative|360,420,80,30,20,90|580,560,80|200,600|I2 q300 r20 es1 M3|1934|conscription_volunteer,health_insurance|1938-03-27/4
|head:Gabriel Terra:organiser
ARG|Buenos Aires|Presidential|Conservative|340,420,90,20,60,70|520,520,130|330,560|I8 C3 q400 r200 F60 B40 R20 bb2 ca2 cl1 dd12 ss3 M12|1935|conscription_general,trade_export|1937-09-05/6
|head:Agustín Pedro Justo:organiser
BRA|Rio de Janeiro|Presidential|Conservative|250,350,60,60,150,130|480,430,150|350,560|I11 C4 q350 r200 F40 B40 R20 bb2 cl2 dd5 ss4 M24|1934|conscription_limited,trade_export|1938-01-03/4
|head:Getúlio Vargas:populist;foreign:Mário de Pimentel Brandão:diplomat;defence:Eurico Gaspar Dutra:drillmaster;finance:Artur de Sousa Costa:financier;staff:Pedro Aurélio de Góis Monteiro:strategist;navy:Henrique Aristides Guilhem:sea_lord
CHL|Santiago|Presidential|Conservative|250,390,180,60,70,50|510,480,120|280,560|I5 C2 q370 r90 F30 B20 bb1 cl2 dd8 ss9 M8|1934|conscription_limited,trade_export|1938-10-25/6
|head:Arturo Alessandri:populist
AUS|Canberra|Parliamentary|Conservative|130,430,370,10,10,50|600,600,160|120,620|I3 S1 q450 r80 F20 B30 ca2 cl2 dd5 M12|1936|conscription_volunteer,trade_export|1937-10-23/3
|pm:Joseph Lyons:financier
NZL|Wellington|Parliamentary|Socialist|60,380,480,10,0,70|660,660,150|80,640|I1 q440 r30 F10 B10 cl2 M6|1936|conscription_volunteer,health_public|1938-10-15/3
|pm:Michael Joseph Savage:reformer
"""
GENERALS = """
CZE|Vojtěch Luža,Lev Prchala,Sergej Vojcechovský,Josef Bílý,Hugo Vojta,Sergej Ingr
POL|Tadeusz Kutrzeba,Kazimierz Sosnkowski,Władysław Bortnowski,Juliusz Rómmel,Antoni Szylling,Kazimierz Fabrycy,Władysław Anders,Stanisław Maczek,Franciszek Kleeberg,Władysław Sikorski
GER|Gerd von Rundstedt,Fedor von Bock,Wilhelm von Leeb,Wilhelm List,Günther von Kluge,Walther von Reichenau,Heinz Guderian,Erich von Manstein,Franz Halder,Ewald von Kleist,Erich Hoepner,Johannes Blaskowitz
FRA|Alphonse Georges,Gaston Billotte,André-Gaston Prételat,Henri Giraud,Charles Huntziger,René Prioux,Georges Catroux,Charles Noguès
UKG|John Dill,Archibald Wavell,Edmund Ironside,John Vereker Gort,Alan Brooke,Harold Alexander,Claude Auchinleck,Bernard Montgomery
ITA|Rodolfo Graziani,Emilio De Bono,Ugo Cavallero,Mario Roatta,Ettore Bastico,Giovanni Messe,Alfredo Guzzoni
SOV|Semjon Buďonnyj,Semjon Timošenko,Georgij Žukov,Ivan Koněv,Kirill Mereckov,Nikolaj Vatutin,Ivan Tjuleněv,Grigorij Štern,Rodion Malinovskij,Vasilij Čujkov
USA|Douglas MacArthur,George Marshall,Walter Krueger,Joseph Stilwell,Dwight Eisenhower,George Patton,Omar Bradley
CHI|Paj Čchung-si,Li Cung-žen,Süe Jüe,Čchen Čcheng,Tchang En-po,Jen Si-šan,Wej Li-chuang,Čang C'-čung
JAP|Hisaiči Terauči,Iwane Macui,Seiširó Itagaki,Tomojuki Jamašita,Masaharu Homma,Šunroku Hata,Hideki Tódžó,Jasudži Okamura
BRA|João Batista Mascarenhas de Morais,Cordeiro de Farias
TUR|Fahrettin Altay,Asım Gündüz,İzzettin Çalışlar
SPA|José Miaja,Juan Modesto,Enrique Líster,Sebastián Pozas
SPN|Gonzalo Queipo de Llano,Juan Yagüe,José Enrique Varela,José Solchaga
FIN|Hugo Österman,Paavo Talvela,Hjalmar Siilasvuo
ROM|Ion Antonescu,Petre Dumitrescu
HUN|Gusztáv Jány,Henrik Werth
YUG|Milan Nedić,Dušan Simović
GRE|Alexandros Papagos
AUS|Thomas Blamey
NZL|Bernard Freyberg
PRC|Pcheng Te-chuaj,Lin Piao,Liou Po-čcheng,Che Lung
"""
SUBJECTS = "MAN>JAP:puppet MEN>JAP:puppet MON>SOV:puppet TAN>SOV:puppet PHI>USA:dominion RAJ>UKG:colony CAN>UKG:dominion AUS>UKG:dominion NZL>UKG:dominion SAF>UKG:dominion NEP>UKG:protectorate BHU>UKG:protectorate"
HOSTS = "ETH>UKG"
TREATIES = """Guarantee FRA POL;Guarantee POL FRA;Guarantee FRA CZE;Guarantee CZE FRA;Guarantee SOV CZE 4300;Guarantee FRA BEL;Guarantee UKG BEL;Guarantee UKG FRA;Guarantee UKG POR;Guarantee UKG EGY;MilitaryAccess UKG EGY;PortAccess UKG EGY;Guarantee UKG IRQ;MilitaryAccess UKG IRQ
Guarantee POL ROM;Guarantee ROM POL;NonAggression CZE ROM;NonAggression CZE YUG;NonAggression YUG ROM;NonAggression TUR GRE;NonAggression TUR YUG;NonAggression TUR ROM;NonAggression GRE YUG;NonAggression GRE ROM;NonAggression YUG BUL;NonAggression EST LAT;NonAggression LAT LIT
NonAggression GER POL 2400;NonAggression SOV POL 3000;NonAggression SOV FIN 3000;NonAggression SOV EST;NonAggression SOV LAT;NonAggression SOV LIT;NonAggression SOV TUR;NonAggression SOV FRA;NonAggression SOV ITA;NonAggression TUR IRN;NonAggression TUR IRQ;NonAggression IRN IRQ;NonAggression IRN AFG
Guarantee ITA AUT 260;Guarantee ITA ALB;MilitaryAccess JAP MAN;MilitaryAid ITA SPN 700;MilitaryAid GER SPN 700;MilitaryAid SOV SPA 600;Transit CZE GER;Transit SUI GER;Transit SUI FRA;Transit SUI ITA;Transit HUN GER;Transit AUT GER;Transit HUN YUG;Transit CZE ROM;Transit ROM CZE;Transit BOL CHL;Transit BOL ARG;Transit PAR ARG;Transit AFG RAJ;Transit NEP RAJ;Transit GER POL;Transit POL GER;Transit DNZ POL;Transit POL DNZ;Transit LUX BEL;Transit LUX FRA;Transit LUX GER;Transit TIB RAJ;Transit CZE POL;Transit AUT ITA;Transit HUN AUT;Transit CZE AUT;Transit HUN ROM"""
ALLIANCES = ""
WARS = "scw/spanish_war/SPN/SPA/annex"
RELATIONS = """GER CZE -350;GER POL -120;GER FRA -300;GER UKG -80;GER SOV -350;GER AUT -100;GER ITA 280;GER JAP 180;GER HUN 200;GER LIT -250;GER SPA -400;GER SPN 350;GER USA -80;GER BEL -60;GER DNZ 400;GER CHI 60
ITA FRA -180;ITA UKG -160;ITA YUG -120;ITA GRE -150;ITA ETH -700;ITA AUT 200;ITA HUN 250;ITA ALB 150;ITA SPN 400;ITA SPA -400
SOV POL -250;SOV ROM -250;SOV FIN -200;SOV JAP -450;SOV MAN -400;SOV CZE 250;SOV FRA 80;SOV SPA 350;SOV SPN -500;SOV CHI 80;SOV MON 500;SOV TUR 100;SOV XIN 250;SOV PRC 300;SOV UKG -80
JAP CHI -650;JAP USA -150;JAP UKG -100;JAP MAN 600;JAP MEN 500;JAP PRC -700;JAP MON -300;JAP SIA 100
FRA CZE 350;FRA POL 260;FRA UKG 330;FRA BEL 280;FRA ROM 200;FRA YUG 200;FRA SPA 120
UKG USA 280;UKG CAN 600;UKG AUS 600;UKG NZL 650;UKG SAF 400;UKG RAJ 200;UKG POR 250;UKG GRE 180;UKG NOR 180;UKG NED 180;UKG IRL -80;UKG EGY 60;UKG IRQ 80;UKG TUR 120;UKG CHI 120;UKG POL 100;UKG CZE 120
HUN CZE -380;HUN ROM -380;HUN YUG -220;HUN POL 200;HUN AUT 200;CZE ROM 320;CZE YUG 320;ROM YUG 260;CZE POL -200;CZE AUT 60;POL ROM 250;POL LIT -350;POL DNZ -150;BUL ROM -220;BUL GRE -200;BUL YUG 0;GRE TUR 180;GRE YUG 180;TUR ROM 150
CHI PRC -200;CHI XIN 50;CHI MAN -700;CHI MEN -500;CHI TIB -120;CHI USA 220;USA PHI 450;USA CUB 250;USA CAN 350;USA MEX 100;USA BRA 250;USA PAN 250;USA ARG 60;USA FRA 220
SPA SPN -900;SPA MEX 300;SPN POR 350;SPA POR -300;EST LAT 280;LAT LIT 180;FIN EST 280;FIN SWE 350;SWE NOR 350;SWE DEN 330;NOR DEN 330;NED BEL 250;BEL LUX 330;IRQ SAU 100;SAU YEM -60;EGY SAU 60;IRN AFG 120;IRN TUR 180;BOL PAR -450;PER ECU -300;PER COL -60;ARG BRA 80;ARG CHL 60;BRA URU 180;ARG URU 150;HAI DOM -200;GUA HON 60;NIC HON -120;PER CHL -80;BOL CHL -120;AUS NZL 500;PRC MON 100;SAF RAJ -60"""
CLAIMS = "GER>AUT GER>CZE GER>DNZ GER>LIT HUN>CZE HUN>ROM HUN>YUG BUL>ROM BUL>GRE SOV>ROM SOV>FIN JAP>CHI ITA>ALB ITA>GRE PER>ECU BOL>CHL POL>LIT"
