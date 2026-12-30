# Situation on 1 May 1941; only states that differ from 1937 in people or regime are fully written, the format is the same.
D = """
BEL|Léopoldville|Exile|Conservative|120,330,330,60,100,60|480,420,600|150,560|S3 q450 r30 F20 M9|1939|conscription_general|
|head:Hubert Pierlot:organiser;pm:Hubert Pierlot:organiser;foreign:Paul-Henri Spaak:diplomat:Socialist;finance:Camille Gutt:financier
BUL|Sofia|Authoritarian|Conservative|120,430,90,70,180,110|520,520,330|300,400|I15 C2 S2 q430 r250 F90 B60 M2|1938|conscription_general,economy_early|
|head:Boris III.;pm:Bogdan Filov:hardliner
CZE||Exile|Democratic|300,170,190,140,20,180|520,520,700|100,560|I1 q520 r8 F40|1939|conscription_general|
|head:Edvard Beneš:diplomat:Democratic;pm:Jan Šrámek:organiser:Conservative;foreign:Jan Masaryk:diplomat:Democratic;defence:Sergej Ingr:organiser:Democratic;interior:Juraj Slávik:organiser:Agrarian;finance:Eduard Outrata:financier:Democratic
DEN|København|ConstitutionalMonarchy|Socialist|110,260,420,40,30,140|430,480,120|120,480|S1 q350 r10 es2 M6|1938|conscription_volunteer,trade_limited|1943-03-23/4
|head:Christian X.;pm:Thorvald Stauning:reformer;foreign:Erik Scavenius:diplomat:Democratic
FIN|Helsinki|Parliamentary|Democratic|280,190,290,30,120,90|640,650,600|90,600|I16 C1 q640 r250 F170 B40 R40 ss5 es2 M7|1939|conscription_general,economy_war,rationing_basic|1945-03-17/3
|head:Risto Ryti:financier;pm:Johan Wilhelm Rangell:financier;foreign:Rolf Witting:diplomat;defence:Rudolf Walden:industrialist:Conservative;army:Carl Gustaf Mannerheim:strategist:Conservative
FRA|Brazzaville|Exile|Conservative|270,320,200,120,20,70|470,430,700|120,480|I2 O1 S3 q500 r25 F40 B25 cl1 dd4 ss4 es6 M8|1939|conscription_general|
|head:Charles de Gaulle:strategist;foreign:Maurice Dejean:diplomat;finance:René Pleven:financier;army:Georges Catroux:organiser;navy:Émile Muselier:sea_lord
GER|Berlin|Fascist|Fascist|40,140,60,50,700,10|660,700,620|420,180|I132 O12 A21 C1 H6 S24 q760 r1500 F1700 B2100 N120 T600 R700 bb3 ca4 cl4 dd16 ss110 es20 M50|1941|conscription_general,economy_war,industry_directed,trade_limited,workhours_long,researchpolicy_military,taxes_high,rationing_basic,occupation_extractive|
|head:Adolf Hitler:hardliner;foreign:Joachim von Ribbentrop:diplomat;defence:Wilhelm Keitel:organiser;finance:Lutz Schwerin von Krosigk:financier:Conservative;industry:Walther Funk:financier;transport:Julius Dorpmüller:organiser:Conservative;interior:Wilhelm Frick:policeman;agriculture:Richard Walther Darré:agrarian;staff:Franz Halder:strategist:Conservative;army:Walther von Brauchitsch:drillmaster:Conservative;air:Hermann Göring:air_advocate;navy:Erich Raeder:sea_lord:Conservative
GRE|Iraklio|Transitional|Democratic|320,320,100,140,20,100|520,360,640|220,620|I2 S1 q420 r20 F10 dd6 ss5 M34|1938|conscription_general|
|head:Jiří II.::Conservative;pm:Emmanouil Tsouderos:financier
HUN|Budapest|Authoritarian|Conservative|70,440,110,20,280,80|540,560,460|260,360|I20 C2 O2 H1 S2 q460 r350 F180 B90 R60|1938|conscription_general,economy_early|
|head:Miklós Horthy::Conservative;pm:László Bárdossy:hardliner;foreign:László Bárdossy:diplomat;defence:Károly Bartha:organiser;finance:Lajos Reményi-Schneller:financier
IRL|Dublin|Parliamentary|Conservative|330,480,120,0,20,50|630,640,80|120,560|I3 q370 r50 F10 M2|1938|conscription_volunteer,rationing_basic|1943-06-23/5
|head:Douglas Hyde;pm:Éamon de Valera:populist;foreign:Éamon de Valera:diplomat
ITA|Rome|Fascist|Fascist|80,240,80,70,500,30|450,480,360|460,240|I56 O4 A3 C3 H6 L1 S14 q500 r900 F900 B900 N250 T250 R450 bb5 ca5 cl12 dd70 ss90 es50 M48|1939|conscription_general,economy_partial,industry_directed,trade_limited,rationing_basic,occupation_military|
|head:Viktor Emanuel III.::Conservative;pm:Benito Mussolini:populist;foreign:Galeazzo Ciano:diplomat;finance:Paolo Thaon di Revel:financier;agriculture:Giuseppe Tassinari:agrarian;research:Giuseppe Bottai:reformer;staff:Ugo Cavallero:organiser;air:Francesco Pricolo:air_advocate;navy:Arturo Riccardi:sea_lord
LUX||Exile|Conservative|170,480,280,50,10,10|520,520,450|80,560|q200 r1|1938||
|head:Charlotte;pm:Pierre Dupong:financier;foreign:Joseph Bech:diplomat
NED|Batavia|Exile|Conservative|170,440,240,40,40,70|520,480,560|100,580|S6 I1 q400 r40 F80 B80 N40 cl3 dd9 ss18 es8 M46|1939|conscription_general|
|head:Vilemína;pm:Pieter Sjoerds Gerbrandy:hardliner;foreign:Eelco van Kleffens:diplomat
NOR||Exile|Socialist|180,240,400,20,20,140|520,520,560|70,580|q380 r8 F10 dd6 ss1 es10 M80|1939||
|head:Haakon VII.;pm:Johan Nygaardsvold:reformer;foreign:Trygve Lie:diplomat
POL||Exile|Democratic|250,280,190,20,60,200|500,460,760|120,580|I2 H1 q540 r25 F90 B20 dd7 ss2 M5|1939|conscription_general|
|head:Władysław Raczkiewicz:organiser:Conservative;pm:Władysław Sikorski:strategist;foreign:August Zaleski:diplomat:Conservative;navy:Jerzy Świrski:sea_lord
POR|Lisbon|Authoritarian|Conservative|140,580,70,60,110,40|540,600,150|220,520|I7 S8 q350 r120 F40 B30 dd6 ss3 M6|1937||
|head:Óscar Carmona;pm:António de Oliveira Salazar:financier
ROM|Bucharest|Military|Conservative|130,380,40,30,290,130|460,480,460|420,330|I26 A1 C6 H4 S4 q460 r500 F250 B200 R120 dd4 ss1 M4|1938|conscription_general,economy_partial|
|head:Michal I.;pm:Ion Antonescu:hardliner;foreign:Ion Antonescu:diplomat
SOV|Moscow|Communist|Communist|10,20,20,910,10,30|540,600,500|320,330|I160 O24 A48 C13 H12 S10 q520 r4500 F5200 B4200 N900 T500 R1500 bb3 ca1 cl6 dd50 ss200 es50 M26|1940|conscription_general,economy_war,trade_closed,industry_nationalised,health_public,workhours_long|
|head:Josif Stalin:hardliner;pm:Vjačeslav Molotov:organiser;foreign:Vjačeslav Molotov:diplomat;defence:Semjon Timošenko:drillmaster;finance:Arsenij Zverev:financier;industry:Nikolaj Vozněsenskij:industrialist;transport:Lazar Kaganovič:organiser;interior:Lavrentij Berija:policeman;staff:Georgij Žukov:strategist;air:Pavel Žigarev:air_advocate;navy:Nikolaj Kuzněcov:sea_lord
SPN|Madrid|Military|Conservative|40,520,60,30,310,40|430,460,150|420,380|I22 C1 S6 q420 r400 F150 B120 R60 ca1 cl5 dd18 ss5 M18|1937|conscription_general,rationing_strict,trade_limited|
|head:Francisco Franco:hardliner;foreign:Ramón Serrano Suñer:diplomat:Fascist;army:José Enrique Varela:drillmaster
SWE|Stockholm|ConstitutionalMonarchy|Socialist|120,190,540,30,10,110|720,720,200|60,620|I16 O2 S3 q540 r300 F180 B120 R80 ca1 cl2 dd22 ss22 es8 M27|1940|conscription_general,trade_limited,rationing_basic,health_insurance|1944-09-17/4
|head:Gustav V.;pm:Per Albin Hansson:reformer;foreign:Christian Günther:diplomat:Conservative;defence:Per Edvin Sköld:organiser;finance:Ernst Wigforss:financier
SUI|Bern|Parliamentary|Democratic|310,280,260,20,20,110|720,730,260|50,680|I9 H3 S4 q540 r350 F150 B20 R60|1940|conscription_general,economy_early,rationing_basic|1943-10-31/4
|head:Ernst Wetter:financier;foreign:Marcel Pilet-Golaz:diplomat;army:Henri Guisan:fortifier
TUR|Ankara|Authoritarian|Conservative|130,640,80,20,40,90|600,620,250|260,580|I38 C4 H2 S6 q440 r500 F200 B120 R80 bb1 cl2 dd8 ss8 M8|1938|conscription_general,economy_early,industry_directed|1943-02-28/4
|head:İsmet İnönü:strategist;pm:Refik Saydam:reformer;foreign:Şükrü Saracoğlu:diplomat;defence:Saffet Arıkan:organiser;finance:Fuat Ağralı:financier;staff:Fevzi Çakmak:fortifier
UKG|London|ConstitutionalMonarchy|Conservative|120,450,380,20,10,20|720,720,720|110,640|I28 O4 A8 S22 L1 q640 r900 F2200 B1300 N450 T150 R600 bb13 cv7 ca14 cl45 dd240 ss60 es180 M330|1941|conscription_general,economy_war,trade_limited,taxes_war,rationing_basic,workhours_long,researchpolicy_military,industry_directed|1945-07-05/5
|head:Jiří VI.;pm:Winston Churchill:strategist;foreign:Anthony Eden:diplomat;defence:David Margesson:organiser;finance:Kingsley Wood:financier;industry:Oliver Lyttelton:industrialist;interior:Herbert Morrison:policeman:Socialist;agriculture:Robert Hudson:agrarian;transport:Frederick Leathers:organiser;staff:John Dill:strategist;air:Archibald Sinclair:air_advocate:Democratic;navy:Albert Victor Alexander:sea_lord:Socialist
YUG||Exile|Conservative|250,300,90,140,20,200|420,330,650|250,560|q380 r6 F10 cl0 dd1 ss1 M10|1938||
|head:Petr II.;pm:Dušan Simović:strategist
AFG|Kabul|AbsoluteMonarchy|Conservative|100,700,20,20,60,100|500,520,250|350,480|I5 C2 q260 r50|1932||
|head:Muhammad Záhir Šáh;pm:Muhammad Hášim Chán:organiser
CHI|Chungking|Military|Conservative|110,500,60,130,90,110|480,420,700|560,580|I170 O2 C10 H4 S20 q340 r2500 F90 B60 R20 M2|1936|conscription_general,economy_war,rationing_basic,taxes_high|
|head:Lin Sen;pm:Čankajšek:hardliner;foreign:Kuo Tchaj-čchi:diplomat;defence:Che Jing-čchin:organiser;finance:Kchung Siang-si:corrupt;staff:Paj Čchung-si:strategist
PRC|Yulin|Communist|Communist|10,10,80,850,0,50|660,650,720|80,440|I22 C2 S6 q360 r250|1934|conscription_general,economy_war|
|head:Mao Ce-tung:strategist;foreign:Čou En-laj:diplomat;army:Ču Te:organiser
IRN|Tehran|Authoritarian|Conservative|120,560,60,80,80,100|400,460,250|400,450|I14 C4 q330 r120 F70 B60 R60 es3|1936|conscription_general|
|head:Rezá Šáh Pahlaví:reformer;pm:Alí Mansúr:organiser
IRQ|Baghdad|Military|Fascist|100,350,60,30,390,70|460,360,520|400,380|I4 C1 q350 r40 F40 B20|1936|conscription_general|
|pm:Rašíd Alí al-Gajlání:hardliner
JAP|Tokyo|ConstitutionalMonarchy|Fascist|90,290,30,10,530,50|600,600,620|270,220|I46 O2 A2 C1 L3 S20 q640 r900 F1100 B1000 N1300 T150 R500 bb10 cv8 ca18 cl20 dd110 ss65 es20 M150|1940|conscription_general,economy_war,trade_limited,industry_directed,workhours_long,rationing_basic,occupation_military|1942-04-30/4
|head:Hirohito::Conservative;pm:Fumimaro Konoe:populist:Conservative;foreign:Jósuke Macuoka:diplomat;defence:Hideki Tódžó:hardliner;finance:Isao Kawada:financier:Conservative;interior:Kiičiró Hiranuma:policeman;staff:Hadžime Sugijama:drillmaster;navy:Koširó Oikawa:sea_lord:Conservative
MAN|Hsinking|Authoritarian|Fascist|30,320,20,40,480,110|350,460,320|470,220|I8 C5 S6 q340 r150 F30 M1|1937|conscription_limited,industry_directed|
|head:Pchu-i;pm:Čang Ťing-chuej:organiser
MEN|Paotow|Authoritarian|Conservative|50,550,20,40,240,100|360,420,300|420,260|C3 S2 q290 r15|1934||
|head:Demčugdongrub:hardliner
MON|Ulan Bator|Communist|Communist|0,60,20,860,0,60|480,520,420|300,380|C8 O1 q380 r40 F20 B20|1935|conscription_general,industry_nationalised|
|head:Chorlogín Čojbalsan:hardliner
SIA|Bangkok|ConstitutionalMonarchy|Fascist|240,280,30,20,360,70|540,540,480|320,440|I12 C1 q400 r120 F80 B70 es2 ss4 dd7 M1|1937|conscription_general,economy_early|1944-11-01/4
|head:Ananda Mahidol::Conservative;pm:Plaek Phibunsongkhram:hardliner
TIB|Lhasa|AbsoluteMonarchy|Conservative|0,900,0,0,0,100|560,520,150|250,480|I1 q220 r5|1924||
|head:Tagdag rinpočhe
RAJ|New Delhi|Transitional|Conservative|400,290,100,40,20,150|410,480,330|300,520|I14 O1 A1 C2 S10 q500 r500 F40 B60 es10 M14|1938|economy_partial|
|head:lord Linlithgow:organiser
EGY|Cairo|ConstitutionalMonarchy|Conservative|420,380,50,30,60,60|440,420,150|420,500|I3 q340 r40 F40 M4|1936|conscription_limited|1942-03-24/5
|head:Fárúk;pm:Husajn Sirrí:organiser
ETH||Transitional|Conservative|50,850,0,0,0,100|560,400,650|300,600|q320 r15|1930||
|head:Haile Selassie:diplomat
SAF|Pretoria|Parliamentary|Conservative|260,440,70,10,120,100|540,560,450|170,600|I3 O1 S2 q500 r80 F70 B60 es4 M5|1939|economy_partial|1943-07-07/5
|pm:Jan Smuts:strategist
USA|Washington|Presidential|Democratic|560,370,20,10,20,20|650,670,300|170,660|I27 O2 A4 C2 L2 S4 q540 r1200 F1100 B900 N1100 T250 R800 bb16 cv7 ca18 cl19 dd170 ss100 es20 M200|1941|conscription_limited,economy_early,trade_export,education_public,researchpolicy_mixed|1944-11-07/4
|head:Franklin D. Roosevelt:reformer;foreign:Cordell Hull:diplomat;defence:Henry Stimson:organiser:Conservative;finance:Henry Morgenthau:financier;industry:Jesse Jones:industrialist;interior:Harold Ickes:reformer;agriculture:Claude Wickard:agrarian;staff:George Marshall:organiser;air:Henry Arnold:air_advocate;navy:Frank Knox:sea_lord:Conservative
CAN|Ottawa|Parliamentary|Democratic|520,300,90,10,10,70|660,670,560|120,640|I5 A1 S1 q560 r250 F120 B100 R60 dd13 es60 M28|1940|economy_partial,trade_limited|1945-06-11/4
|pm:William Lyon Mackenzie King:cautious
MEX|Mexico City|Presidential|Conservative|200,330,300,50,30,90|600,580,150|380,560|I10 C5 q340 r140 F40 B30 es4 M3|1936|conscription_volunteer,industry_licensed|1946-07-07/6
|head:Manuel Ávila Camacho:cautious
COS|San José|Presidential|Conservative|230,500,60,70,10,130|620,620,60|180,580|S1 q220 r3|1934|conscription_volunteer|1944-02-13/4
|head:Rafael Ángel Calderón Guardia:reformer
PAN|David|Presidential|Conservative|230,470,60,20,140,80|480,440,80|380,460|S1 q220 r2 M35|1934|conscription_volunteer|1945-05-06/4
|head:Arnulfo Arias:populist
CUB|Havana|Presidential|Conservative|300,380,110,100,20,90|500,500,150|430,530|I2 q310 r25 F10 es3 M2|1935|conscription_volunteer|1944-06-01/4
|head:Fulgencio Batista:populist
DOM|Ciudad Trujillo|Presidential|Conservative|60,810,10,10,50,60|460,570,180|520,430|I1 q270 r8|1933||1942-05-16/5
|head:Manuel de Jesús Troncoso de la Concha:cautious
COL|Bogotá|Presidential|Democratic|540,330,60,20,10,40|600,600,110|260,600|I4 q330 r50 F20 es2 M2|1936|conscription_limited|1942-05-03/4
|head:Eduardo Santos:cautious
ECU|Quito|Presidential|Democratic|430,330,90,40,20,90|440,400,200|430,480|I2 q280 r25|1933||1944-06-02/4
|head:Carlos Arroyo del Río:cautious
PER|Lima|Presidential|Conservative|220,500,100,40,60,80|520,530,300|350,510|I7 q360 r60 F40 B30 cl2 ss4 M3|1936|conscription_general|1945-06-10/6
|head:Manuel Prado:financier
BOL|La Paz|Presidential|Conservative|200,420,190,50,60,80|430,400,170|430,470|I4 q340 r60 F10|1934|conscription_general,industry_licensed|1944-05-05/4
|head:Enrique Peñaranda:cautious
PAR|Asunción|Military|Conservative|180,420,110,30,150,110|430,440,220|380,440|I3 C1 q370 r60 es2|1933|conscription_general|
|head:Higinio Morínigo:hardliner
URU|Montevideo|Presidential|Conservative|400,400,80,30,10,80|620,600,100|180,620|I2 q310 r20 es1 M3|1936|conscription_volunteer,health_insurance|1942-11-29/4
|head:Alfredo Baldomir:reformer
ARG|Buenos Aires|Presidential|Conservative|350,390,90,30,80,60|480,450,130|350,530|I9 C3 q410 r220 F80 B50 R30 bb2 ca2 cl2 dd16 ss3 M13|1937|conscription_general,trade_export|1944-02-20/6
|head:Roberto Marcelino Ortiz:reformer;pm:Ramón Castillo:cautious
BRA|Rio de Janeiro|Authoritarian|Conservative|180,540,80,50,60,90|560,570,220|340,560|I13 C4 q370 r250 F60 B60 R30 bb2 cl2 dd9 ss4 es6 M25|1936|conscription_limited,trade_export,industry_licensed|
|head:Getúlio Vargas:populist;foreign:Oswaldo Aranha:diplomat;defence:Eurico Gaspar Dutra:drillmaster;finance:Artur de Sousa Costa:financier;staff:Pedro Aurélio de Góis Monteiro:strategist;navy:Henrique Aristides Guilhem:sea_lord;air:Joaquim Pedro Salgado Filho:air_advocate
CHL|Santiago|Presidential|Democratic|360,330,160,70,40,40|530,490,100|270,570|I5 C2 q370 r90 F40 B25 bb1 cl2 dd8 ss9 M8|1936|conscription_limited,trade_export|1942-02-01/6
|head:Pedro Aguirre Cerda:reformer
AUS|Canberra|Parliamentary|Conservative|100,440,390,10,0,60|640,640,600|110,640|I7 A1 S2 q560 r250 F120 B90 R50 ca2 cl5 dd10 es10 M13|1940|economy_partial,trade_limited|1943-08-21/3
|pm:Robert Menzies:financier
NZL|Wellington|Parliamentary|Socialist|60,390,480,10,0,60|680,680,600|80,660|I2 S1 q560 r60 F20 B30 cl2 es4 M6|1939|economy_partial,health_public|1943-09-25/3
|pm:Peter Fraser:reformer
SLO|Bratislava|Authoritarian|Fascist|50,430,40,60,360,60|470,480,280|350,280|I3 q400 r80 F40 B15|1938|conscription_general|
|head:Jozef Tiso:hardliner:Conservative;pm:Vojtech Tuka:hardliner
CRO|Zagreb|Fascist|Fascist|60,120,40,130,480,170|330,260,350|430,170|I3 S3 q330 r60 F20|1937|conscription_general|
|head:Ante Pavelić:hardliner
VIC|Lyon|Authoritarian|Conservative|100,470,110,90,190,40|450,470,120|280,300|I14 C4 H2 S12 q470 r300 F400 B250 N60 R120 bb5 ca7 cl10 dd45 ss50 es20 M38|1939|conscription_limited,economy_early,rationing_strict,trade_limited|
|head:Philippe Pétain:hardliner;pm:François Darlan:sea_lord;foreign:François Darlan:diplomat
RNG|Nanking|Authoritarian|Conservative|80,480,40,60,280,60|280,330,250|600,180|I10 S6 q280 r150|1934|conscription_limited|
|head:Wang Ťing-wej:diplomat
KOR|Keijo|Transitional|Conservative|150,300,200,250,0,100|480,420,400|200,350|I1 q300 r10|1937||
|head:Kim Ku:organiser
GDR|Berlin|Transitional|Communist|30,40,230,640,0,60|400,440,150|250,300|I1 q420 r10|1941||
|head:Wilhelm Pieck:organiser;pm:Otto Grotewohl:reformer;interior:Walter Ulbricht:hardliner
ICE|Reykjavík|Parliamentary|Agrarian|60,380,200,120,0,240|650,640,50|80,580|q200 r1 M1|1937|conscription_volunteer|1942-07-05/4
|pm:Hermann Jónasson:cautious
"""
GENERALS = """
GER|Gerd von Rundstedt,Fedor von Bock,Wilhelm von Leeb,Wilhelm List,Günther von Kluge,Walther von Reichenau,Heinz Guderian,Erich von Manstein,Ewald von Kleist,Erich Hoepner,Hermann Hoth,Erwin Rommel,Maximilian von Weichs,Eduard Dietl
UKG|Archibald Wavell,Alan Brooke,Harold Alexander,Claude Auchinleck,Bernard Montgomery,Henry Maitland Wilson,Bernard Paget,William Slim
ITA|Rodolfo Graziani,Ettore Bastico,Italo Gariboldi,Giovanni Messe,Carlo Geloso,Mario Roatta,Amedeo Guillet
SOV|Semjon Buďonnyj,Ivan Koněv,Kirill Mereckov,Nikolaj Vatutin,Konstantin Rokossovskij,Andrej Jerjomenko,Dmitrij Pavlov,Michail Kirponos,Fjodor Kuzněcov,Rodion Malinovskij,Vasilij Čujkov,Ivan Bagramjan
USA|Douglas MacArthur,Walter Krueger,Joseph Stilwell,Dwight Eisenhower,George Patton,Omar Bradley,Mark Clark,Lesley McNair
JAP|Šunroku Hata,Hisaiči Terauči,Tomojuki Jamašita,Masaharu Homma,Seiširó Itagaki,Jasudži Okamura,Šódžiró Iida
CHI|Li Cung-žen,Süe Jüe,Čchen Čcheng,Tchang En-po,Wej Li-chuang,Čang C'-čung,Tu Jü-ming
PRC|Pcheng Te-chuaj,Lin Piao,Liou Po-čcheng,Che Lung,Nie Žung-čen
FRA|Philippe Leclerc,Marie-Pierre Kœnig,Edgard de Larminat
VIC|Maxime Weygand,Alphonse Juin,Henri Dentz
FIN|Paavo Talvela,Hjalmar Siilasvuo,Erik Heinrichs
ROM|Petre Dumitrescu,Nicolae Ciupercă
HUN|Gusztáv Jány,Henrik Werth
POL|Władysław Anders,Stanisław Maczek,Stanisław Kopański
AUS|Thomas Blamey,Leslie Morshead,John Lavarack
NZL|Bernard Freyberg
CAN|Andrew McNaughton,Harry Crerar
TUR|Fahrettin Altay,Asım Gündüz
BRA|João Batista Mascarenhas de Morais,Cordeiro de Farias
CZE|Karel Klapálek,Ludvík Svoboda,Alois Liška
GRE|Alexandros Papagos
"""
SUBJECTS = "MAN>JAP:puppet MEN>JAP:puppet RNG>JAP:puppet MON>SOV:puppet TAN>SOV:puppet PHI>USA:dominion RAJ>UKG:colony CAN>UKG:dominion AUS>UKG:dominion NZL>UKG:dominion SAF>UKG:dominion NEP>UKG:protectorate BHU>UKG:protectorate SLO>GER:puppet CRO>GER:puppet DEN>GER:protectorate"
HOSTS = "CZE>UKG POL>UKG NOR>UKG LUX>UKG YUG>UKG FRA>UKG BEL>UKG NED>UKG GRE>UKG ETH>UKG"
TREATIES = """NonAggression GER SOV 3000;NonAggression SOV JAP 1800;NonAggression TUR GER 3650;NonAggression SOV TUR;Guarantee UKG TUR;Guarantee UKG EGY;MilitaryAccess UKG EGY;PortAccess UKG EGY;Guarantee UKG POR;MilitaryAccess GER ROM;MilitaryAccess GER HUN;MilitaryAccess GER BUL;MilitaryAccess GER FIN;MilitaryAccess GER SLO;MilitaryAccess ITA CRO;MilitaryAccess GER CRO;MilitaryAccess GER VIC;MilitaryAccess JAP VIC;MilitaryAccess UKG ICE;PortAccess UKG ICE;MilitaryAccess UKG ETH;MilitaryAccess JAP RNG;MilitaryAccess JAP MAN;MilitaryAccess JAP MEN;Transit BUL ROM;Transit GER SWE;PortAccess GER SWE;Transit SUI GER;Transit SUI ITA;Transit SUI VIC;Transit GER SOV;Transit SOV GER;Transit HUN ROM;Transit BOL CHL;Transit BOL ARG;Transit PAR ARG;Transit AFG RAJ;Transit NEP RAJ;Transit TIB RAJ;Transit ITA HUN;Transit ITA CRO;Transit GER ITA;Transit ITA GER;Transit SPN VIC;Transit GER DEN;Transit FIN SWE;Transit VIC GER;Transit CRO GER
MilitaryAid USA UKG 1500 Trucks 40;MilitaryAid USA CHI 1500 Munitions 3;EconomicAid USA UKG 1500;MilitaryAid USA GRE 700 SmallArms 5"""
ALLIANCES = "Osa|Axis|GER|GER,ITA,HUN,ROM,BUL,SLO,CRO"
WARS = "ww2/ww2/GER,ITA/UKG,FRA,CAN,AUS,NZL,SAF,RAJ,POL,NOR,NED,BEL,LUX,GRE,YUG,CZE,ETH/regions;sino/sino_war/JAP,MAN,MEN,RNG/CHI,PRC/regions"
RELATIONS = """GER UKG -800;GER POL -900;GER SOV -150;GER USA -350;GER ITA 450;GER JAP 300;GER HUN 350;GER ROM 330;GER BUL 330;GER FIN 220;GER SPN 280;GER VIC 40;GER TUR 40;GER SWE 40;GER SUI 0;GER FRA -700;GER SLO 450;GER CRO 450
ITA GRE -700;ITA UKG -700;ITA YUG -600;ITA VIC -80;ITA USA -250;SOV FIN -450;SOV ROM -350;SOV JAP -150;SOV UKG -60;SOV USA -60;SOV CHI 200;SOV MON 500;SOV PRC 400;SOV POL -400;SOV XIN 300;SOV TUR -60
UKG USA 550;UKG CAN 650;UKG AUS 620;UKG NZL 670;UKG SAF 480;UKG RAJ 200;UKG FRA 300;UKG VIC -350;UKG JAP -280;UKG IRQ -300;UKG IRN -120;UKG TUR 250;UKG IRL -100;UKG POR 280;UKG CHI 250;UKG EGY 60;UKG CZE 350;UKG POL 450;UKG NOR 450;UKG NED 420;UKG BEL 400;UKG GRE 500;UKG YUG 400;UKG ETH 350;UKG SWE 80;UKG FIN 0
JAP CHI -900;JAP USA -420;JAP NED -300;JAP PRC -850;JAP SIA 280;JAP VIC 0;JAP AUS -250;JAP MAN 600;JAP RNG 450;USA CHI 420;USA PHI 480;USA CAN 500;USA BRA 380;USA MEX 250;USA VIC -20;USA ARG 0;USA AUS 350;CHI PRC -300;CHI RNG -800
FRA VIC -800;IRQ GER 280;FIN SWE 350;SWE NOR 300;HUN ROM -350;HUN SLO -200;BUL ROM -120;BUL TUR -60;SPN POR 300;SPN VIC 100;BOL PAR -300;PER ECU -450;SIA VIC -300;ARG BRA 60;ARG CHL 80;AUS NZL 500;TUR GRE 200;POL CZE 100;IRN GER 120;EGY SAU 60"""
CLAIMS = "GER>SOV FIN>SOV ROM>SOV HUN>ROM JAP>CHI JAP>NED PER>ECU SOV>FIN BUL>YUG BUL>GRE"
