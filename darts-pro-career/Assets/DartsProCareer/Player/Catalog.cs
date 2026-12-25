using System.Collections.Generic;
using System.Linq;

namespace DartsProCareer
{
    public static class Catalog
    {
        public static readonly List<Division> Divisions = new List<Division> {
            new Division("Liga Pubowa","Klubowy pub",38f,18f,2,90,70,6,new[]{"Marek „Piwny” Zieliński", "Tomek Rzutka", "Paweł Krótki", "Kuba Barowy"}),
            new Division("Liga Miejska","Hala sportowa",47f,24f,3,130,95,8,new[]{"Adam Szybki", "Michał Sektor", "Łukasz Double", "Rafał Tarcza"}),
            new Division("Liga Wojewódzka","Arena regionalna",56f,31f,3,185,125,10,new[]{"Damian Wiatr", "Piotr Linia", "Marcin Grott", "Sebastian Punkt"}),
            new Division("Polska Liga Darta","Telewizyjna scena",65f,38f,4,260,165,12,new[]{"Wojciech Orzeł", "Kamil Precyzja", "Dawid Tempo", "Artur Granica"}),
            new Division("Challenge Tour","Międzynarodowy tour",73f,44f,5,370,215,14,new[]{"Jonas Weber", "Ryan Cole", "Milan Novak", "Stefan Berg"}),
            new Division("Pro Tour","Profesjonalna arena",82f,50f,6,540,285,16,new[]{"Callum Reed", "Daan Verhoeven", "Nathan Cross", "Joshua Hart"}),
            new Division("Majors","Wielka scena",90f,56f,7,780,380,18,new[]{"Ethan King", "Lucas Storm", "Oliver Drake", "Felix Hartmann"}),
            new Division("Mistrzostwa Świata","Finałowa arena",97f,62f,8,1200,540,999,new[]{"Alexander Vale", "Jack Mercer", "Thomas Crown", "Victor Stone"}),
        };

        public static readonly List<TrainingDefinition> Trainings = new List<TrainingDefinition> {
            new TrainingDefinition("grouping","Grupowanie T20","9 lotek w treble 20. Liczy się wynik i odległość od środka pola.",9,45,42,"accuracy"),
            new TrainingDefinition("doubles","Pierścień double’i","Trafiaj kolejne double: D20, D16, D10, D8, D12 i D18.",12,55,52,"focus"),
            new TrainingDefinition("checkout121","Checkout 121","Skończ 121 w maksymalnie 9 lotkach. Double out, jak w meczu.",9,65,62,"focus"),
            new TrainingDefinition("bull","Bull Challenge","9 lotek w środek tarczy. Bull daje 50, outer bull 25.",9,50,48,"stability"),
            new TrainingDefinition("clock","Wokół tarczy","Single 1–12 po kolei. Precyzja ważniejsza niż siła.",18,60,58,"control"),
            new TrainingDefinition("scoring","Wyścig punktowy","12 lotek na maksymalny wynik. Buduj wizyty 100+ i 140+.",12,58,56,"consistency"),
            new TrainingDefinition("stability","Stability Training","Utrzymuj celownik w treble 20 mimo chwiania i zmęczenia.",9,50,50,"stability"),
            new TrainingDefinition("power","Power Training","Zatrzymuj wskaźnik mocy w zielonej strefie i trafiaj T20.",9,50,50,"powerControl"),
            new TrainingDefinition("focus","Focus Training","Double pod presją: D20, D16, D10, D8, D12, D18.",12,58,58,"focus"),
        };

        public static readonly List<DartItem> Darts = new List<DartItem> {
            new DartItem("club-brass","Klubowe","Mosiężne Start",0,new float[]{22f},0,"straight",2,"center",54f,8.8f,"#b08a45","#5b421c","#d8dde8","Darmowy zestaw klubowy na początek kariery. Grubszy barrel i słabszy chwyt."),
            new DartItem("harrows-chizzy-alloy","Harrows","Chizzy High Grade Alloy",83,new float[]{22f},0,"straight",3,"center",52f,8.2f,"#c7ccd6","#f2c230","#f2c230","Tani zestaw treningowy z wyraźnym rowkowaniem."),
            new DartItem("winmau-maverick","Winmau","Maverick 80%",198,new float[]{22f, 24f},80,"straight",3,"center",50.8f,7.2f,"#d5d9e2","#20242e","#e8edf7","Minimalistyczny wolfram 80% i pewny, klasyczny profil."),
            new DartItem("red-dragon-dragonfly95","Red Dragon","Dragonfly 95 Black Parallel",215,new float[]{22f, 24f},95,"straight",4,"center",50.8f,6.3f,"#171a21","#f5b82e","#35d07f","Bardzo smukły barrel 95% z kolorowymi akcentami."),
            new DartItem("unicorn-sigma900","Unicorn","Sigma 900",248,new float[]{22f, 24f},90,"tapered",3,"center",50f,7f,"#cfd5df","#2878d8","#2878d8","Zbalansowany zestaw do płynnego, powtarzalnego rzutu."),
            new DartItem("harrows-chizzy80","Harrows","Chizzy 80%",248,new float[]{22f, 24f},80,"straight",4,"center",50.8f,7.1f,"#d7dce6","#f2c230","#171a21","Radełkowanie na całej długości i żółte paski Dave’a Chisnalla."),
            new DartItem("winmau-mvg-aspire","Winmau","MvG Aspire",248,new float[]{21f, 23f, 25f},80,"straight",3,"center",50.8f,7f,"#20242e","#35d07f","#35d07f","Model inspirowany Michaelem van Gerwenem, dobry na rozwój techniki."),
            new DartItem("red-dragon-jamie-hughes","Red Dragon","Jamie Hughes SE",248,new float[]{24f},90,"straight",4,"center",50.8f,6.6f,"#171a21","#d7dce6","#e8404f","Czarny barrel z mocnym rowkowaniem na całej długości."),
            new DartItem("unicorn-bob-anderson","Unicorn","World Champion Ambassador Bob Anderson",281,new float[]{22f, 24f},90,"straight",3,"center",50.8f,6.7f,"#d7dce6","#20242e","#f2f6ff","Klasyczny, czysty profil mistrza świata."),
            new DartItem("winmau-mvg-assault","Winmau","MvG Assault",282,new float[]{22f, 24f},90,"straight",4,"center",50.8f,6.5f,"#252a35","#35d07f","#35d07f","Agresywniejszy chwyt i sportowy, czarno-zielony wygląd."),
            new DartItem("red-dragon-jason-watt","Red Dragon","Jason Watt",292,new float[]{22f, 24f},90,"tapered",4,"front",50.8f,6.6f,"#171a21","#e8404f","#e8404f","Czarny barrel z czerwonymi paskami i pewnym przodem."),
            new DartItem("target-bolide-envy04","Target","Bolide Envy 04 Swiss Point",324,new float[]{23f, 25f},90,"torpedo",4,"front",48f,7.4f,"#c9972f","#3a2a08","#f5b82e","Złoty torpedo z wymiennymi grotami Swiss Point."),
            new DartItem("winmau-mvg-exact","Winmau","MvG Exact",331,new float[]{21.5f, 23f, 24f, 25f},90,"straight",3,"center",53f,6.25f,"#d7dce6","#20242e","#35d07f","Dokładny, smukły profil 53 mm i chwyt na całej długości."),
            new DartItem("winmau-cypher","Winmau","Cypher",331,new float[]{22f, 24f},90,"straight",4,"center",50.8f,6.5f,"#2a2f3a","#e8404f","#e8404f","Techniczne rowkowanie z czarnym wykończeniem i czerwonymi paskami."),
            new DartItem("red-dragon-vengeance","Red Dragon","Vengeance Red",332,new float[]{22f, 24f},90,"tapered",4,"center",50.8f,6.6f,"#3a1118","#e8404f","#e8404f","Sportowy model 90% dla graczy lubiących wyraźny punkt chwytu."),
            new DartItem("harrows-toro","Harrows","Toro",332,new float[]{22f, 24f},90,"torpedo",4,"front",48f,7.3f,"#8a4b2a","#d7dce6","#f07f3c","Miedziana powłoka i mocny, przedni rozkład masy."),
            new DartItem("harrows-chizzy2","Harrows","Chizzy Series 2",348,new float[]{22f, 24f},90,"straight",4,"center",50.8f,6.6f,"#c9972f","#3a2a08","#f2c230","Złota powłoka azotku tytanu i druga generacja modelu Chizzy."),
            new DartItem("winmau-mvg-trilogy","Winmau","MvG Trilogy",358,new float[]{21.5f, 23f, 25f},90,"straight",4,"center",53f,6.35f,"#20242e","#f5b82e","#35d07f","Czarny barrel ze srebrnymi i złotymi rowkami."),
            new DartItem("shot-celt-balor","Shot","Celt Balor",365,new float[]{22f, 23f, 24f, 25f},90,"bomb",3,"front",42f,7.9f,"#4a3520","#c9972f","#8b6cf0","Krótki, gruby bomb z ciężkim przodem i celtyckim charakterem."),
            new DartItem("unicorn-anderson-duo","Unicorn","Duo Gary Anderson",365,new float[]{21f, 23f, 25f},90,"torpedo",4,"center",50.7f,7.2f,"#c9972f","#2878d8","#2878d8","Złoty przód i niebieski tył barrela Gary’ego Andersona."),
            new DartItem("unicorn-anderson-noir6","Unicorn","Noir Gary Anderson Phase 6",381,new float[]{21f, 22f, 23f, 24f, 25f},90,"torpedo",4,"center",50.7f,7.2f,"#11141b","#d7dce6","#11141b","Czarne Phase 6 z dwoma srebrnymi paskami i dwiema strefami chwytu."),
            new DartItem("harrows-heta4","Harrows","Damon Heta Series 4 Quick Point",398,new float[]{21f, 23f, 25f},90,"straight",4,"center",50.8f,6.5f,"#252a35","#e8404f","#e8404f","Czerwono-czarne rowkowanie i wymienne groty Quick Point."),
            new DartItem("bulls-ratajski-g2","Bull’s","Krzysztof Ratajski G2 Polish Eagle",399,new float[]{22f, 24f, 26f},90,"straight",5,"center",51f,6.3f,"#171a21","#e8404f","#f2f6ff","Smukły polski model z bardzo gęstym ring gripem."),
            new DartItem("winmau-mvg-vantage","Winmau","MvG Vantage",448,new float[]{22f, 24f},90,"straight",5,"center",53f,6.4f,"#20242e","#35d07f","#35d07f","Premium profil MvG z agresywnym, precyzyjnym frezowaniem."),
            new DartItem("winmau-mvg-evox","Winmau","MvG EVO X",465,new float[]{22.5f, 24f},90,"straight",4,"center",53f,6.25f,"#596273","#f5b82e","#35d07f","Szary barrel ze srebrnymi detalami i złotymi rowkami."),
            new DartItem("shot-ai-mecha","Shot","AI Mecha",482,new float[]{22f, 24f},90,"tapered",5,"center",50.8f,6.6f,"#252a35","#22b8cf","#22b8cf","Futurystyczne frezowanie i bardzo wyraźne punkty odniesienia."),
            new DartItem("target-dimitri-95k","Target","Dimitri van den Bergh 95K Swiss Point",498,new float[]{22f, 24f},95,"straight",4,"center",52f,6.2f,"#2a2f3a","#d7dce6","#8b6cf0","Wolfram 95% i elegancki, turniejowy profil."),
            new DartItem("target-littler-g1","Target","Luke Littler G1 Swiss Point",549,new float[]{22f, 23f, 24f},90,"straight",3,"center",52f,6.5f,"#20242e","#f5b82e","#f5b82e","Generation One Luke’a Littlera, pixel grip i Swiss Point."),
            new DartItem("harrows-opus","Harrows","Opus",565,new float[]{22f, 24f},90,"tapered",5,"center",50.8f,6.5f,"#252a35","#c9972f","#f2f6ff","Najwyższa półka Harrowsa, precyzyjne cięcia i mocny chwyt."),
            new DartItem("red-dragon-supa-venom","Red Dragon","Peter Wright Snakebite Supa Venom",565,new float[]{22f, 24f},90,"tapered",5,"front",50.8f,6.6f,"#17352b","#35d07f","#8b6cf0","Kolorowy Snakebite z agresywnym, widowiskowym frezowaniem."),
            new DartItem("target-rove01","Target","Rove 01 Swiss Point",632,new float[]{22f, 24f},90,"straight",5,"center",52f,6.4f,"#20242e","#22b8cf","#22b8cf","Futurystyczny Rove z zaawansowanym, cyfrowym wzorem chwytu."),
            new DartItem("target-littler-prodigy","Target","Luke Littler G1 Prodigy Swiss Point",714,new float[]{22f, 23f, 24f},90,"straight",3,"center",52f,6.5f,"#20242e","#f5b82e","#171a21","Prodigy z pixel gripem i złotymi akcentami na powłoce."),
        };

        public static readonly List<AccessoryItem> Accessories = new List<AccessoryItem> {
            new AccessoryItem("flight-standard","flight","Winmau","Prism Alpha Standard",0,"Klasyczne piórka standard. Stabilny lot.",0f,0f,"#e8edf7","standard",0f),
            new AccessoryItem("flight-slim","flight","Target","Pro Ultra Slim",35,"Węższe piórka, szybszy i flatter lot.",-0.4f,0.8f,"#f5b82e","slim",0f),
            new AccessoryItem("flight-kite","flight","Harrows","Prime Kite",42,"Kite daje spokojniejsze grupowanie.",0.8f,0.2f,"#35d07f","kite",0f),
            new AccessoryItem("flight-pear","flight","Shot","Tribal Pear",48,"Pear dla graczy lubiących wyższy łuk lotki.",0.5f,0.5f,"#8b6cf0","pear",0f),
            new AccessoryItem("shaft-nylon","shaft","Unicorn","Gripper Nylon Medium",0,"Lekki, klasyczny shaft.",0f,0f,"#151923","standard",45f),
            new AccessoryItem("shaft-carbon","shaft","Harrows","Carbon ST Midi",55,"Sztywniejszy shaft, mniej drgań po wypuszczeniu.",0.7f,0.4f,"#20242e","standard",40f),
            new AccessoryItem("shaft-aluminium","shaft","Winmau","Vecta Aluminium Short",68,"Krótszy i cięższy tył, bardziej bezpośredni lot.",0.3f,0.9f,"#aeb8c8","standard",35f),
            new AccessoryItem("shaft-titanium","shaft","Target","Titanium Pro Short",115,"Premium tytan, maksymalna powtarzalność setupu.",1.1f,0.8f,"#d7dce6","standard",35f),
            new AccessoryItem("point-standard","point","Winmau","High Tensile 32 mm",0,"Standardowy grot stalowy.",0f,0f,"#c7ccd6","standard",32f),
            new AccessoryItem("point-swiss35","point","Target","Swiss Point 35 mm",75,"Dłuższy grot, lotka siada pewniej i płycej w grupie.",0.5f,0.3f,"#d7dce6","standard",35f),
            new AccessoryItem("point-quick40","point","Harrows","Quick Point 40 mm",95,"Bardzo długi grot dla ciasnego grupowania.",0.7f,0.5f,"#20242e","standard",40f),
            new AccessoryItem("point-gold","point","Red Dragon","Switch Point Gold 40 mm",125,"Złoty, agresywny grot premium.",0.9f,0.6f,"#c9972f","standard",40f),
        };


        public static DartItem DartById(string id) => Darts.FirstOrDefault(d => d.id == id) ?? Darts[0];
        public static AccessoryItem AccessoryById(string id) => Accessories.FirstOrDefault(a => a.id == id) ?? Accessories[0];
        public static TrainingDefinition TrainingById(string id) => Trainings.FirstOrDefault(t => t.id == id) ?? Trainings[0];

        public static DartItem EquippedDart(CareerProfile profile, out float weight)
        {
            weight = 22f;
            string key = profile != null ? profile.equippedDartKey : "club-brass@22";
            var parts = (key ?? "club-brass@22").Split('@');
            var dart = DartById(parts[0]);
            if (parts.Length > 1) float.TryParse(parts[1], System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out weight);
            // Snap to a real catalogue weight for this model.
            float best = dart.weights[0], bestDiff = float.MaxValue;
            foreach (float w in dart.weights)
            {
                float diff = System.Math.Abs(w - weight);
                if (diff < bestDiff) { bestDiff = diff; best = w; }
            }
            weight = best;
            return dart;
        }

        public static void EquipmentEffect(CareerProfile profile, out float stability, out float control)
        {
            var dart = EquippedDart(profile, out _);
            stability = (dart.grip - 3) * 0.45f + (dart.tungsten >= 90 ? 0.35f : dart.tungsten >= 80 ? 0.15f : -0.35f);
            control = (dart.grip - 3) * 0.30f;
            if (profile == null) return;
            foreach (string id in new[] { profile.equippedFlight, profile.equippedShaft, profile.equippedPoint })
            {
                var acc = AccessoryById(id);
                stability += acc.stability; control += acc.control;
            }
        }
    }
}
