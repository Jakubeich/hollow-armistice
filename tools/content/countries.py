# States of the game. One line each, separated by "|".
# tag | cs | en | colour | flag | names | profile (AI and texts)
# flag language: h/v = horizontal/vertical stripes, x:cross, n:nordic cross, c:canton …; drawn by tools/content/make_flags.py
COUNTRIES = """
ALB|Albánie|Albania|#8f3b3b|h:#d8202f;eagle:#111|balkan|small
AUT|Rakousko|Austria|#c9a08f|h:#d8202f,#fff,#d8202f|german|small
BEL|Belgie|Belgium|#c8a13b|v:#111,#f2c400,#d8202f|french|colonial
BUL|Bulharsko|Bulgaria|#6f8f5a|h:#fff,#1a8f4c,#d8202f|slavic_south|small
CZE|Československo|Czechoslovakia|#4f86a8|cz|czech|industrial
DEN|Dánsko|Denmark|#b8696b|n:#c8202f,#fff|nordic|small
DNZ|Gdaňsk|Danzig|#a88a8a|h:#b5202f;danzig:#fff|german|small
EST|Estonsko|Estonia|#6b9bb3|h:#2f7fd0,#111,#fff|baltic|small
FIN|Finsko|Finland|#a9bfcf|n:#fff,#143a8c|finnish|small
FRA|Francie|France|#3f63a8|v:#1f3f94,#fff,#d8202f|french|great
GER|Německo|Germany|#6b6b66|h:#111,#fff,#c8202f|german|great
GRE|Řecko|Greece|#6fa3cf|gr|greek|small
HUN|Maďarsko|Hungary|#8a6f4d|h:#c8202f,#fff,#2f7f4c|hungarian|small
IRL|Irsko|Ireland|#5f9f6f|v:#1a8f4c,#fff,#ef8a2f|english|small
ITA|Itálie|Italy|#5c8a4f|v:#1a8f4c,#fff,#d8202f;shield:#d8202f|italian|great
LAT|Lotyšsko|Latvia|#8f5a5f|h:#8f1f2f,#8f1f2f,#fff,#8f1f2f,#8f1f2f|baltic|small
LIT|Litva|Lithuania|#c4b34d|h:#f2b400,#1a7f4c,#c8202f|baltic|small
LUX|Lucembursko|Luxembourg|#7fb8cf|h:#d8202f,#fff,#4fa8e0|french|small
NED|Nizozemsko|Netherlands|#d98b3a|h:#c8202f,#fff,#1f3f94|dutch|colonial
NOR|Norsko|Norway|#8f6f78|n:#c8202f,#fff,#1f3f7f|nordic|small
POL|Polsko|Poland|#c97f93|h:#fff,#d8203f|polish|industrial
POR|Portugalsko|Portugal|#4f7f5f|v:#1a6f3c,#1a6f3c,#d8202f,#d8202f,#d8202f;disc:#f2c400|iberian|colonial
ROM|Rumunsko|Romania|#c9b25a|v:#1f3f94,#f2c400,#c8202f|romanian|small
SOV|Sovětský svaz|Soviet Union|#a8443b|h:#c8202f;star:#f2c400|russian|great
SPA|Španělská republika|Spanish Republic|#9f6f9f|h:#d8202f,#f2c400,#5f2f7f|iberian|small
SPN|Španělsko (nacionalisté)|Nationalist Spain|#c0a24a|h:#c8202f,#f2c400,#f2c400,#c8202f|iberian|small
SWE|Švédsko|Sweden|#5f8fb8|n:#1f5fa8,#f2c400|nordic|industrial
SUI|Švýcarsko|Switzerland|#b05f5f|h:#d8202f;plus:#fff|german|small
TUR|Turecko|Turkey|#b87f5a|h:#d8202f;crescent:#fff|turkish|regional
UKG|Spojené království|United Kingdom|#b8606a|uk|english|great
YUG|Jugoslávie|Yugoslavia|#7f6fa8|h:#1f3f94,#fff,#c8202f|slavic_south|regional
AFG|Afghánistán|Afghanistan|#7f8f6a|v:#111,#c8202f,#1a7f4c|persian|small
BHU|Bhútán|Bhutan|#c99a4f|d:#f2b400,#e0602f|indian|small
CHI|Čína|China|#6fa07a|cn|chinese|great
PRC|Komunistická Čína|Communist China|#a85f4a|h:#d8202f;star:#f2c400|chinese|rebel
XIN|Sin-ťiang|Sinkiang|#8fa86f|h:#3f7fc0,#f2c400,#c8202f|chinese|warlord
IRN|Írán|Iran|#6f9f8f|h:#1a8f4c,#fff,#d8202f;disc:#e0b030|persian|small
IRQ|Irák|Iraq|#8f9f5f|h:#111,#fff,#1a7f4c;hoist:#c8202f|arabic|small
JAP|Japonsko|Japan|#c4746a|h:#fff;disc:#c8102e|japanese|great
MAN|Mandžukuo|Manchukuo|#b89f5f|h:#f2c400;cstripes:#c8202f,#1f3f94,#fff,#111|chinese|puppet
MEN|Meng-ťiang|Mengjiang|#8f8f4f|h:#f2c400,#3f7fc0,#fff,#c8202f,#fff,#3f7fc0,#f2c400|mongolian|puppet
MON|Mongolsko|Mongolia|#a87f5f|v:#c8202f,#c8202f,#c8202f;starh:#f2c400|mongolian|puppet
NEP|Nepál|Nepal|#9f5f6f|np|indian|small
OMA|Omán|Oman|#a86f5f|h:#c8202f|arabic|small
SAU|Saúdská Arábie|Saudi Arabia|#5f8f5f|h:#1a7f3c;bar:#fff|arabic|small
SIA|Siam|Siam|#8f7fb8|h:#c8202f,#fff,#1f2f6f,#1f2f6f,#fff,#c8202f|siamese|regional
TIB|Tibet|Tibet|#c99f7f|rays|tibetan|small
TAN|Tannu-Tuva|Tannu Tuva|#9f6f4f|h:#c8202f;disc:#f2c400|mongolian|puppet
YEM|Jemen|Yemen|#8f6f4f|h:#c8202f;bar:#fff|arabic|small
PHI|Filipíny|Philippines|#7f9fc0|h:#1f3f94,#c8202f;tri:#fff|filipino|puppet
RAJ|Britská Indie|British Raj|#c08a7f|h:#b8202f;ccan;disc:#f2c400|indian|dominion
EGY|Egypt|Egypt|#a8a86f|h:#1a7f4c;crescent:#fff|arabic|small
ETH|Etiopie|Ethiopia|#7f8f3f|h:#1a8f4c,#f2c400,#c8202f|ethiopian|small
LIB|Libérie|Liberia|#7f7fa0|us:11|english|small
SAF|Jižní Afrika|South Africa|#7fa060|h:#ef8a2f,#fff,#1f3f94;disc:#c8202f|dutch|dominion
USA|Spojené státy|United States|#4f7fb0|us:13|english|great
CAN|Kanada|Canada|#a0605f|h:#b8202f;ccan;shieldr:#1a7f3c|english|dominion
MEX|Mexiko|Mexico|#5f8f6f|v:#1a7f4c,#fff,#c8202f;disc:#8f6f3f|spanish|regional
GUA|Guatemala|Guatemala|#6fa8c8|v:#5fb0e0,#fff,#5fb0e0|spanish|small
HON|Honduras|Honduras|#5f8fc0|h:#1f5fb0,#fff,#1f5fb0;dots:#1f5fb0|spanish|small
SAL|Salvador|El Salvador|#7fa8d0|h:#1f4fa0,#fff,#1f4fa0;disc:#c0a030|spanish|small
NIC|Nikaragua|Nicaragua|#8fb0c8|h:#3f8fd0,#fff,#3f8fd0;tris:#c0a030|spanish|small
COS|Kostarika|Costa Rica|#5f7fa8|h:#1f3f94,#fff,#c8202f,#c8202f,#fff,#1f3f94|spanish|small
PAN|Panama|Panama|#a87f9f|pa|spanish|small
CUB|Kuba|Cuba|#6f7fb0|h:#1f3f94,#fff,#1f3f94,#fff,#1f3f94;tri:#c8202f|spanish|small
HAI|Haiti|Haiti|#5f5f8f|h:#1f3f94,#c8202f|french|small
DOM|Dominikánská republika|Dominican Republic|#8f5f6f|q:#1f3f94,#c8202f|spanish|small
COL|Kolumbie|Colombia|#c8a85f|h:#f2c400,#f2c400,#1f3f94,#c8202f|spanish|regional
VEN|Venezuela|Venezuela|#b88f4f|h:#f2c400,#1f3f94,#c8202f;dots:#fff|spanish|oil
ECU|Ekvádor|Ecuador|#b8a86f|h:#f2c400,#f2c400,#1f3f94,#c8202f;disc:#8f6f3f|spanish|small
PER|Peru|Peru|#b86f6f|v:#c8202f,#fff,#c8202f|spanish|small
BOL|Bolívie|Bolivia|#8f9f4f|h:#c8202f,#f2c400,#1a7f4c|spanish|small
PAR|Paraguay|Paraguay|#7f9f9f|h:#c8202f,#fff,#1f3f94;disc:#c0a030|spanish|small
URU|Uruguay|Uruguay|#8fb8c8|h:#fff,#3f7fc0,#fff,#3f7fc0,#fff,#3f7fc0,#fff;sunc:#f2c400|spanish|small
ARG|Argentina|Argentina|#8fbfe0|h:#7fbfe8,#fff,#7fbfe8;disc:#f2b400|spanish|regional
BRA|Brazílie|Brazil|#5fa05f|br|portuguese|regional
CHL|Chile|Chile|#a8605f|cl|spanish|small
AUS|Austrálie|Australia|#5f7fa0|h:#1f3f7f;ccan;stars:#fff|english|dominion
NZL|Nový Zéland|New Zealand|#6f8fa8|h:#1f3f7f;ccan;stars:#d8202f|english|dominion
SLO|Slovenský stát|Slovak State|#6f8fb8|h:#fff,#1f4fa0,#c8202f|slovak|puppet
CRO|Chorvatsko|Croatia|#8f5f7f|h:#c8202f,#fff,#1f4fa0;shield:#c8202f|slavic_south|puppet
VIC|Vichistická Francie|Vichy France|#5f6f9f|v:#1f3f94,#fff,#d8202f;disc:#c0a030|french|regional
RNG|Nankingská vláda|Nanking Government|#a8a05f|cn;penn:#f2c400|chinese|puppet
ICE|Island|Iceland|#6f8fb0|n:#1f4f9f,#fff,#c8202f|nordic|small
KOR|Korea|Korea|#7fa8c4|h:#fff;taeguk|korean|small
GDR|Východní Německo|East Germany|#a8705c|h:#111,#c8202f,#e8b820|german|regional
"""

NAMES = {  # pools for people the sources do not give; the game marks them as fictional
 'czech':("Josef,Karel,František,Jan,Antonín,Václav,Jaroslav,Rudolf,Otakar,Vladimír,Emil,Bohumil,Ladislav,Miloslav,Viktor,Alois,Zdeněk,Oldřich,Stanislav,Matěj,Vojtěch,Hynek,Jiří","Novotný,Dvořák,Hájek,Malý,Kučera,Vaněk,Horák,Beran,Kolář,Šimek,Zeman,Říha,Pokorný,Holub,Tichý,Bureš,Procházka,Veselý,Krejčí,Marek,Sedláček,Urban,Kříž,Bartoš,Vlček,Kopecký,Doležal,Jelínek"),
 'slovak':("Ján,Jozef,Štefan,Michal,Pavol,Juraj,Martin,Ondrej,Peter,Andrej,Matej,Anton,Vojtech,Ľudovít","Kováč,Horváth,Baláž,Hudák,Urban,Polák,Kráľ,Gajdoš,Sloboda,Lukáč,Varga,Kollár,Švec,Oravec,Hronec,Mráz,Krajčí"),
 'german':("Karl,Friedrich,Wilhelm,Hans,Otto,Ernst,Heinrich,Walter,Kurt,Paul,Franz,Georg,Johann,Richard,Ludwig,Hugo,Emil,August,Konrad,Gustav,Albert,Theodor,Rudolf,Anton","Schneider,Weber,Brandt,Keller,Vogel,Hartmann,Lange,Krüger,Winkler,Baumann,Seidel,Lorenz,Fischer,Schäfer,Koch,Richter,Wolf,Neumann,Schwarz,Zimmermann,Braun,Hofmann,Werner,Krause,Lehmann,Huber,Kaiser,Fuchs,Peters,Scholz,Möller,Sommer"),
 'french':("Jean,Pierre,Louis,André,Marcel,Henri,Paul,René,Georges,Jacques,Émile,Lucien,Robert,Maurice,Albert,Raymond,Roger,Gaston,Étienne,François,Edmond,Léon","Martin,Dubois,Lefèvre,Moreau,Girard,Bonnet,Mercier,Fontaine,Chevalier,Garnier,Perrin,Roussel,Bernard,Laurent,Lambert,Rousseau,Vincent,Muller,Faure,Blanc,Guérin,Boyer,Renaud,Colin,Vidal,Marchand,Lemoine,Barbier"),
 'english':("John,William,George,Arthur,Henry,Thomas,Charles,Frederick,Robert,Edward,Walter,Harold,James,Albert,Alfred,Ernest,Percy,Reginald,Leonard,Stanley,Francis,Richard","Clarke,Harris,Bennett,Turner,Palmer,Wright,Foster,Marshall,Hughes,Barrett,Collins,Sutton,Cooper,Ward,Morris,Baker,Carter,Phillips,Parker,Cook,Bailey,Shaw,Mason,Webb,Rogers,Chapman,Hunt,Fletcher,Dawson,Pearson"),
 'italian':("Giovanni,Carlo,Luigi,Mario,Antonio,Pietro,Enrico,Vittorio,Umberto,Alfredo,Giuseppe,Francesco,Angelo,Guido,Aldo,Renato,Bruno","Rossi,Bianchi,Ferrari,Conti,Marino,Greco,Ricci,Moretti,Barbieri,Colombo,Romano,Gallo,Costa,Fontana,Rinaldi,Caruso,Ferrara,Galli,Martini,Leone,Longo,Gentile,Vitale"),
 'polish':("Jan,Stanisław,Józef,Tadeusz,Kazimierz,Władysław,Stefan,Zygmunt,Bolesław,Wacław,Franciszek,Antoni,Henryk,Roman,Leon,Mieczysław,Czesław","Nowak,Kowalski,Wiśniewski,Zieliński,Lewandowski,Dąbrowski,Kamiński,Wójcik,Mazur,Krawczyk,Piotrowski,Grabowski,Pawłowski,Michalski,Król,Wieczorek,Jabłoński,Majewski,Olszewski,Stępień,Malinowski,Górski"),
 'russian':("Ivan,Nikolaj,Alexej,Dmitrij,Sergej,Vasilij,Pavel,Andrej,Fjodor,Michail,Grigorij,Pjotr,Konstantin,Alexandr,Viktor,Stěpan,Jegor,Roman,Leonid,Boris","Ivanov,Petrov,Smirnov,Kuzněcov,Sokolov,Morozov,Volkov,Lebeděv,Orlov,Zajcev,Popov,Vasiljev,Fjodorov,Michajlov,Novikov,Bělov,Gusev,Titov,Kuzmin,Kovaljov,Iljin,Gromov,Bykov,Fomin,Davydov,Melnikov,Ščerbakov,Blinov,Kolesnikov,Karpov"),
 'hungarian':("István,János,Ferenc,László,Gyula,Béla,Sándor,Zoltán","Nagy,Kovács,Tóth,Szabó,Varga,Molnár,Farkas,Balogh"),
 'romanian':("Ion,Gheorghe,Constantin,Nicolae,Mihai,Alexandru,Vasile,Radu","Popescu,Ionescu,Dumitrescu,Stoica,Marinescu,Radu,Diaconu,Enescu"),
 'slavic_south':("Petar,Ivan,Nikola,Dragan,Stojan,Dimitar,Georgi,Milan,Bogdan","Petrović,Jovanović,Nikolić,Dimitrov,Ivanov,Kovačević,Popović,Marinov"),
 'balkan':("Ahmet,Gjergj,Mehmet,Kol,Hasan,Ndue,Ali","Hoxha,Shehu,Leka,Dushku,Prifti,Kola,Gjoka"),
 'greek':("Georgios,Ioannis,Konstantinos,Dimitrios,Nikolaos,Panagiotis","Papadopoulos,Nikolaidis,Georgiou,Dimitriou,Vlachos,Karras,Pappas"),
 'baltic':("Jonas,Jānis,Karl,Juozas,Andrejs,August,Pēteris,Jaan","Kazlauskas,Bērziņš,Tamm,Petrauskas,Ozols,Saar,Kalniņš,Mägi"),
 'nordic':("Lars,Erik,Olav,Nils,Anders,Karl,Hans,Per,Johan","Hansen,Larsen,Johansson,Berg,Lindqvist,Dahl,Nielsen,Holm,Eriksen"),
 'finnish':("Juho,Matti,Eino,Väinö,Toivo,Antti,Kalle","Virtanen,Korhonen,Nieminen,Mäkinen,Laine,Heikkinen,Koskinen"),
 'dutch':("Jan,Pieter,Willem,Hendrik,Cornelis,Johan,Gerrit","de Vries,van Dijk,Bakker,Visser,Smit,Meijer,Mulder,van den Berg"),
 'iberian':("José,Manuel,Antonio,Francisco,Juan,Luis,Carlos,Rafael","García,Pereira,Martínez,Silva,Fernández,Santos,López,Costa"),
 'portuguese':("João,José,Antônio,Carlos,Paulo,Luís,Pedro,Francisco","da Silva,Oliveira,Souza,Pereira,Almeida,Ribeiro,Barbosa,Carvalho"),
 'spanish':("José,Luis,Carlos,Miguel,Juan,Alberto,Ramón,Ernesto","González,Rodríguez,Pérez,Ramírez,Torres,Flores,Vargas,Castillo,Rojas"),
 'turkish':("Ahmet,Mehmet,Mustafa,Hasan,Ali,Cemal,Refet,Nuri","Yılmaz,Demir,Kaya,Şahin,Çelik,Aydın,Özkan,Arslan"),
 'arabic':("Ahmad,Muhammad,Ali,Hasan,Ibrahim,Jusuf,Chálid,Sálih","al-Masrí,Haddád,Násir,al-Hášimí,Mansúr,Fárúkí,al-Džabrí,Šukrí"),
 'persian':("Mohammad,Ali,Hosejn,Rezá,Mahmúd,Ahmad,Abdolláh","Karímí,Ahmadí,Hosejní,Rahímí,Nórí,Sultání,Jazdí"),
 'indian':("Ram,Krišna,Hari,Mohan,Ganga,Bir,Prem,Lal","Singh,Šarma,Gupta,Rao,Das,Thapa,Mehta,Nair"),
 'chinese':("Wen-ming,Kuo-tung,Č'-jüan,Ťien-čung,Š'-čchang,Jung-fu,Pao-lin,Ming-te,Čung-šan,Wej-kuo,Čen-chua,Tung-šeng,Li-jen","Wang,Li,Čang,Liou,Čchen,Jang,Čao,Chuang,Wu,Čou,Sü,Sun,Ma,Ču,Chu,Kuo,Che,Lin,Luo,Liang"),
 'japanese':("Ičiró,Saburó,Kendži,Masao,Šigeru,Takeši,Kijoši,Hideo,Haruo,Jošio,Tadaši,Isamu,Minoru,Noboru,Šódži,Eidži","Tanaka,Suzuki,Jamamoto,Sató,Nakamura,Itó,Kobajaši,Mori,Watanabe,Jošida,Jamada,Sasaki,Jamaguči,Macumoto,Inoue,Kimura,Hajaši,Šimizu,Saitó,Abe,Ikeda,Hašimoto,Ogawa,Okada"),
 'mongolian':("Bátar,Dorž,Sucho,Cerendorž,Gombo,Damdin","Bajar,Dordži,Sambú,Luvsan,Namsrai,Ojun"),
 'siamese':("Somčaj,Prasert,Čaj,Vičaj,Sawat,Thanom","Sukčaj,Rattana,Phonphan,Suwan,Čaruvan,Thongdí"),
 'korean':("Sŏng-su,Man-sik,Tong-hjon,Čong-ho,Jŏng-min","Kim,Pak,Čö,Čŏng,Kang,Jun"),
 'tibetan':("Tändzin,Sonam,Lobsang,Dordže,Norbu","Phüncchog,Namgjal,Wangdu,Čhödag,Tašhi"),
 'filipino':("José,Manuel,Andrés,Emilio,Ramon,Vicente","Santos,Reyes,Cruz,Bautista,Ocampo,Mendoza"),
 'ethiopian':("Haile,Tesfaye,Desta,Kebede,Abebe,Mulugeta","Tadesse,Bekele,Wolde,Gebre,Alemu,Tessema"),
}
PARTIES = { # real parties of the detailed states: bloc: (cs, en)
 'CZE':dict(Democratic=("Národní socialisté","National Socialists (Czech)"),Conservative=("Lidovci a národní sjednocení","People's Party and National Union"),Socialist=("Sociální demokraté","Social Democrats"),Communist=("KSČ","Communist Party"),Fascist=("Sudetoněmecká strana","Sudeten German Party"),Agrarian=("Agrární strana","Agrarian Party")),
 'POL':dict(Democratic=("Stronnictwo Pracy","Labour Party"),Conservative=("Sanace (OZN)","Sanation Camp (OZN)"),Socialist=("PPS","Polish Socialist Party"),Communist=("KPP","Communist Party"),Fascist=("ONR","National Radical Camp"),Agrarian=("Stronnictwo Ludowe","People's Party")),
 'GER':dict(Democratic=("Demokratický odboj","Democratic opposition"),Conservative=("Konzervativní kruhy","Conservative circles"),Socialist=("SPD (zakázaná)","SPD (banned)"),Communist=("KPD (zakázaná)","KPD (banned)"),Fascist=("NSDAP","Nazi Party"),Agrarian=("Venkovské spolky","Rural leagues")),
 'FRA':dict(Democratic=("Radikálové","Radicals"),Conservative=("Demokratická aliance","Democratic Alliance"),Socialist=("SFIO","SFIO"),Communist=("PCF","French Communist Party"),Fascist=("PSF a PPF","PSF and PPF"),Agrarian=("Agrárníci","Agrarians")),
 'UKG':dict(Democratic=("Liberálové","Liberals"),Conservative=("Konzervativci","Conservatives"),Socialist=("Labouristé","Labour"),Communist=("CPGB","Communist Party"),Fascist=("BUF","British Union of Fascists"),Agrarian=("Nezávislí","Independents")),
 'ITA':dict(Democratic=("Liberální opozice","Liberal opposition"),Conservative=("Monarchisté","Monarchists"),Socialist=("PSI (zakázaná)","PSI (banned)"),Communist=("PCI (zakázaná)","PCI (banned)"),Fascist=("PNF","National Fascist Party"),Agrarian=("Katolický venkov","Catholic countryside")),
 'SOV':dict(Democratic=("Emigrace","Émigrés"),Conservative=("Duchovenstvo","Clergy"),Socialist=("Vnitřní opozice","Inner opposition"),Communist=("VKS(b)","Communist Party (Bolsheviks)"),Fascist=("Krajní pravice","Far right"),Agrarian=("Rolnictvo","Peasantry")),
 'USA':dict(Democratic=("Demokraté","Democrats"),Conservative=("Republikáni","Republicans"),Socialist=("Socialistická strana","Socialist Party"),Communist=("CPUSA","Communist Party"),Fascist=("Krajní pravice","Far right"),Agrarian=("Farmer-Labor","Farmer-Labor")),
 'CHI':dict(Democratic=("Demokratická liga","Democratic League"),Conservative=("Kuomintang","Kuomintang"),Socialist=("Třetí strana","Third Party"),Communist=("KS Číny","Communist Party"),Fascist=("Modré košile","Blue Shirts"),Agrarian=("Místní vládci","Regional leaders")),
 'JAP':dict(Democratic=("Rikken Minseitó","Rikken Minseitō"),Conservative=("Rikken Seijúkai","Rikken Seiyūkai"),Socialist=("Šakai Taišútó","Shakai Taishūtō"),Communist=("KS Japonska (zakázaná)","Communist Party (banned)"),Fascist=("Armádní frakce","Army factions"),Agrarian=("Venkovské svazy","Rural associations")),
 'BRA':dict(Democratic=("Ústavní liberálové","Constitutional liberals"),Conservative=("Zastánci Vargase","Vargas supporters"),Socialist=("Odborové hnutí","Labour movement"),Communist=("PCB (zakázaná)","PCB (banned)"),Fascist=("Integralisté","Integralists"),Agrarian=("Státní oligarchie","State oligarchies")),
 'TUR':dict(Democratic=("Liberální kruhy","Liberal circles"),Conservative=("Republikánská lidová strana","Republican People's Party"),Socialist=("Etatisté","Statists"),Communist=("TKP (zakázaná)","TKP (banned)"),Fascist=("Panturkisté","Pan-Turkists"),Agrarian=("Velkostatkáři","Landowners")),
}
