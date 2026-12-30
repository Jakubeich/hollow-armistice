# Names of real ships used for the starting fleets (class|names) and for later launches.
FLEET = """
UKG/Battleship|Nelson,Rodney,Hood,Warspite,Queen Elizabeth,Valiant,Malaya,Barham,Royal Oak,Royal Sovereign,Revenge,Ramillies,Resolution,Repulse,Renown,King George V,Prince of Wales
UKG/Carrier|Courageous,Glorious,Furious,Eagle,Hermes,Ark Royal,Illustrious,Formidable,Victorious
UKG/HeavyCruiser|Norfolk,Dorsetshire,Devonshire,London,Sussex,Shropshire,Kent,Berwick,Cumberland,Cornwall,Suffolk,Exeter,York,Hawkins,Frobisher
UKG/LightCruiser|Southampton,Newcastle,Sheffield,Glasgow,Birmingham,Ajax,Achilles,Leander,Orion,Neptune,Arethusa,Galatea,Penelope,Aurora,Belfast,Edinburgh,Enterprise,Emerald
UKG|Vigilant,Swiftsure,Jervis,Kelly,Javelin,Tartar,Cossack,Sikh,Zulu,Mohawk,Nubian,Eskimo,Ashanti,Matabele,Somali,Maori,Bedouin,Gurkha
USA/Battleship|Pennsylvania,Arizona,Nevada,Oklahoma,Tennessee,California,Colorado,Maryland,West Virginia,New Mexico,Mississippi,Idaho,New York,Texas,Arkansas,North Carolina,Washington
USA/Carrier|Lexington,Saratoga,Ranger,Yorktown,Enterprise,Wasp,Hornet
USA/HeavyCruiser|Pensacola,Salt Lake City,Northampton,Chester,Louisville,Chicago,Houston,Augusta,Portland,Indianapolis,New Orleans,Astoria,Minneapolis,Tuscaloosa,San Francisco,Quincy,Vincennes,Wichita
USA/LightCruiser|Omaha,Milwaukee,Cincinnati,Raleigh,Detroit,Richmond,Concord,Trenton,Marblehead,Memphis,Brooklyn,Philadelphia,Savannah,Nashville,Phoenix,Boise,Honolulu,St. Louis,Helena
USA|Porter,Mahan,Cushing,Perkins,Dunlap,Bagley,Blue,Gridley,Craven,Benham,Ellet,Lang,Sims,Hughes,Anderson,Hammann,Benson,Gleaves
FRA/Battleship|Dunkerque,Bretagne,Provence,Lorraine,Courbet,Paris,Strasbourg
FRA/Carrier|Béarn
FRA/HeavyCruiser|Duquesne,Tourville,Suffren,Colbert,Foch,Dupleix,Algérie
FRA/LightCruiser|Duguay-Trouin,Lamotte-Picquet,Primauguet,Émile Bertin,La Galissonnière,Jean de Vienne,Marseillaise,Gloire,Montcalm,Georges Leygues
FRA|Le Fantasque,L'Audacieux,Le Triomphant,Le Malin,L'Indomptable,Vauquelin,Tartu,Kersaint,Cassard,Guépard,Bison,Verdun,Valmy,Jaguar,Panthère,Tigre
VIC/Battleship|Strasbourg,Richelieu,Jean Bart,Provence,Dunkerque
VIC/HeavyCruiser|Algérie,Foch,Dupleix,Colbert,Tourville,Duquesne,Suffren
VIC/LightCruiser|Marseillaise,Jean de Vienne,La Galissonnière,Gloire,Montcalm,Georges Leygues,Primauguet,Lamotte-Picquet,Émile Bertin,Duguay-Trouin
GER/Battleship|Gneisenau,Scharnhorst,Bismarck,Tirpitz
GER/HeavyCruiser|Deutschland,Admiral Scheer,Admiral Graf Spee,Admiral Hipper,Prinz Eugen
GER/LightCruiser|Emden,Königsberg,Karlsruhe,Köln,Leipzig,Nürnberg
GER|Leberecht Maass,Georg Thiele,Max Schultz,Richard Beitzen,Paul Jacobi,Theodor Riedel,Hermann Schoemann,Bruno Heinemann,Friedrich Ihn,Erich Steinbrinck,Friedrich Eckoldt,Karl Galster
ITA/Battleship|Conte di Cavour,Giulio Cesare,Caio Duilio,Andrea Doria,Littorio,Vittorio Veneto
ITA/HeavyCruiser|Trento,Trieste,Zara,Fiume,Gorizia,Pola,Bolzano
ITA/LightCruiser|Alberico da Barbiano,Alberto di Giussano,Bartolomeo Colleoni,Bande Nere,Armando Diaz,Luigi Cadorna,Raimondo Montecuccoli,Muzio Attendolo,Duca d'Aosta,Eugenio di Savoia,Duca degli Abruzzi,Garibaldi
ITA|Maestrale,Grecale,Libeccio,Scirocco,Folgore,Fulmine,Lampo,Baleno,Dardo,Freccia,Saetta,Strale,Aviere,Artigliere,Camicia Nera,Geniere
JAP/Battleship|Nagato,Mutsu,Fusó,Jamaširo,Ise,Hjúga,Kongó,Haruna,Kirišima,Hiei
JAP/Carrier|Akagi,Kaga,Hóšó,Rjúdžó,Sórjú,Hirjú,Šókaku,Zuikaku
JAP/HeavyCruiser|Mjókó,Nači,Haguro,Ašigara,Atago,Takao,Čókai,Maja,Furutaka,Kako,Aoba,Kinugasa,Mogami,Mikuma,Suzuja,Kumano,Tone,Čikuma
JAP/LightCruiser|Tenrjú,Tacuta,Kuma,Tama,Kitakami,Ói,Kiso,Nagara,Isuzu,Natori,Jura,Kinu,Abukuma,Sendai,Džincú,Naka,Júbari
JAP|Fubuki,Širajuki,Hacujuki,Mijuki,Ajanami,Šikinami,Hacuharu,Nenohi,Širacuju,Šigure,Asašio,Óšio,Kageró,Širanui,Jukikaze,Hamakaze
SOV/Battleship|Marat,Okťabrskaja revoljucija,Parižskaja kommuna
SOV/HeavyCruiser|Krasnyj Kavkaz
SOV/LightCruiser|Červona Ukrajina,Krasnyj Krym,Profintern,Kirov,Vorošilov,Maxim Gorkij
SOV|Leningrad,Moskva,Charkov,Minsk,Baku,Taškent,Gněvnyj,Gordyj,Gromkij,Grozjaščij,Bodryj,Bystryj,Razumnyj,Rěšitělnyj
POL|Burza,Wicher,Grom,Błyskawica,Garland,Piorun,Krakowiak,Kujawiak
ARG/Battleship|Rivadavia,Moreno
ARG/HeavyCruiser|Almirante Brown,Veinticinco de Mayo
BRA/Battleship|Minas Geraes,São Paulo
BRA/LightCruiser|Bahia,Rio Grande do Sul
CHL/Battleship|Almirante Latorre
TUR/Battleship|Yavuz
TUR/LightCruiser|Hamidiye,Mecidiye
SPA/Battleship|Jaime I
SPA/LightCruiser|Libertad,Miguel de Cervantes,Méndez Núñez
SPN/HeavyCruiser|Canarias,Baleares
SPN/LightCruiser|Almirante Cervera,Navarra,Galicia,Miguel de Cervantes,Méndez Núñez
NED/LightCruiser|Java,Sumatra,De Ruyter,Tromp
GRE/HeavyCruiser|Georgios Averof
SWE/HeavyCruiser|Gotland
SWE/LightCruiser|Fylgia,Sverige
AUS/HeavyCruiser|Australia,Canberra
AUS/LightCruiser|Sydney,Adelaide,Perth,Hobart
NZL/LightCruiser|Achilles,Leander
CHI/LightCruiser|Ning Hai,Ping Hai,Jing Žuej
PER/LightCruiser|Almirante Grau,Coronel Bolognesi
YUG/LightCruiser|Dalmacija
"""
