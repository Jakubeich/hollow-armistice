using System.Diagnostics;
using HollowArmistice.Content;
using HollowArmistice.Runner;

Console.OutputEncoding = System.Text.Encoding.UTF8;
var opts = new Args(args);
try
{
    return opts.Verb switch
    {
        "scenario" => ScenarioCommand.Run(opts),
        "campaign" => CampaignCommand.Run(opts),
        "resume" => ResumeCommand.Run(opts),
        "islands" => ShortCommand.Islands(opts),
        "congress" => ShortCommand.Congress(opts),
        "replay" => ReplayCommand.Run(opts),
        "stress" => StressCommand.Run(opts),
        "full" => FullRunCommand.Run(opts),
        "net" => NetCommand.Run(opts),
        "mesh" => MeshCommand.Run(opts),
        _ => Help(),
    };
}
catch (ContentException e) { Console.Error.WriteLine("Chyba dat: " + e.Message); return 2; }

static int Help()
{
    Console.WriteLine("""
    Hollow Armistice – konzolový běh simulace
      scenario [soubor] --case 1..6 [--days 5|10] [--lang cs|en]   Most u Lhoty podle připraveného plánu
      islands [--runs 20] [--log]                                   Ostrovy v mlze: automatické plány
      congress [--runs 20] [--log]                                  Zimní kongres: automatická jednání
      resume --scenario 1937|1941 --days N [--hourly]               shoda uložené a nepřerušené hry
      replay <soubor.khsave>                                         přehraje uloženou kampaň a porovná výsledek
      stress [--days 30] [--runs 3] [--save soubor.khsave] [--csv soubor]                   zátěžový svět podle zadání 16.4
      full --scenario 1937|1941 --seed N [--out soubor.json]        celá automatická kampaň s denní kontrolou (T13)
      net [--days 30]                                               síťová hra osmi samostatných programů na tomto počítači
      campaign --scenario 1937|1941 --days N [--every 30] [--mode historical|open] [--states 1|TAG,TAG] [--goods 1|TAG] [--log 0..4] [--perf]
    """);
    return 1;
}
