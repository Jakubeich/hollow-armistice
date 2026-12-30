"""Traits of origin of real commanders. Only facts that are well documented about their career; the character of a real person is never invented.
staff_school: served in the general staff before 1919 or was its chief · civil_war: fought in the Red Army in the Russian civil war · jaeger: Finnish Jaeger trained in Germany
freedom: the Czechoslovak legions, the Polish Legions or the Turkish war of independence · colonial: long service or command in colonies · academy: graduate of West Point
whampoa: teacher or graduate of the Whampoa academy · gallipoli: fought at Gallipoli in 1915 · lineage: a samurai family"""
NATURES = """
GER|Gerd von Rundstedt:staff_school;Fedor von Bock:staff_school;Wilhelm von Leeb:staff_school;Günther von Kluge:staff_school;Walther von Reichenau:staff_school;Franz Halder:staff_school;Heinz Guderian:staff_school,pioneer;Erwin Rommel:desert_fox;Eduard Dietl:mountaineer
SOV|Semjon Buďonnyj:civil_war;Semjon Timošenko:civil_war;Georgij Žukov:civil_war;Ivan Koněv:civil_war;Kirill Mereckov:civil_war;Ivan Tjuleněv:civil_war;Vasilij Čujkov:civil_war;Konstantin Rokossovskij:civil_war;Andrej Jerjomenko:civil_war
FIN|Hugo Österman:jaeger;Paavo Talvela:jaeger;Hjalmar Siilasvuo:jaeger;Erik Heinrichs:jaeger
CZE|Vojtěch Luža:freedom;Lev Prchala:freedom;Sergej Vojcechovský:freedom;Karel Klapálek:freedom;Ludvík Svoboda:freedom
POL|Kazimierz Sosnkowski:freedom;Kazimierz Fabrycy:freedom;Władysław Sikorski:freedom;Franciszek Kleeberg:freedom
TUR|Fahrettin Altay:freedom;Asım Gündüz:freedom;İzzettin Çalışlar:freedom
UKG|Archibald Wavell:colonial;Claude Auchinleck:colonial;William Slim:colonial
FRA|Georges Catroux:colonial;Charles Noguès:colonial;Henri Giraud:colonial
VIC|Alphonse Juin:colonial
ITA|Rodolfo Graziani:colonial;Emilio De Bono:colonial;Ettore Bastico:colonial;Amedeo Guillet:colonial
SPN|Juan Yagüe:colonial;José Enrique Varela:colonial
JAP|Hisaiči Terauči:lineage;Šunroku Hata:lineage;Hideki Tódžó:lineage
CHI|Čchen Čcheng:whampoa;Čang C'-čung:whampoa;Tu Jü-ming:whampoa
PRC|Lin Piao:whampoa
USA|Douglas MacArthur:academy;Joseph Stilwell:academy;Dwight Eisenhower:academy;George Patton:academy,pioneer;Omar Bradley:academy;Mark Clark:academy;Lesley McNair:academy
AUS|Thomas Blamey:gallipoli;Leslie Morshead:gallipoli
NZL|Bernard Freyberg:gallipoli
"""
BY = {(l.split('|')[0], x.split(':')[0]): x.split(':')[1].split(',') for l in NATURES.strip().split('\n') for x in l.split('|')[1].split(';')}
USED = set()
def general(tag, name):
    """Record of one general for the scenario file."""
    d = dict(name=name)
    if (tag, name) in BY: d['natures'] = BY[tag, name]; USED.add((tag, name))
    return d
